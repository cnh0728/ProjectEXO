using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public class MocapJsonToHumanoidClip : EditorWindow
    {
        [Serializable]
        private class PoseFile
        {
            public float fps;
            public PoseFrame[] frames;
        }

        [Serializable]
        private class PoseFrame
        {
            public float[] p;
            public float[] root;
        }

        private struct Segment
        {
            public HumanBodyBones Bone;
            public HumanBodyBones Child;
            public int From;
            public int To;
            public int ToB;
        }

        // MediaPipe landmark indices: 11/12 shoulders, 13/14 elbows, 15/16 wrists, 17/18 pinky, 19/20 index, 23/24 hips, 25/26 knees, 27/28 ankles, 31/32 toes.
        private static readonly Segment[] Segments =
        {
            new Segment { Bone = HumanBodyBones.LeftUpperArm, Child = HumanBodyBones.LeftLowerArm, From = 11, To = 13, ToB = -1 },
            new Segment { Bone = HumanBodyBones.LeftLowerArm, Child = HumanBodyBones.LeftHand, From = 13, To = 15, ToB = -1 },
            new Segment { Bone = HumanBodyBones.LeftHand, Child = HumanBodyBones.LeftMiddleProximal, From = 15, To = 17, ToB = 19 },
            new Segment { Bone = HumanBodyBones.RightUpperArm, Child = HumanBodyBones.RightLowerArm, From = 12, To = 14, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightLowerArm, Child = HumanBodyBones.RightHand, From = 14, To = 16, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightHand, Child = HumanBodyBones.RightMiddleProximal, From = 16, To = 18, ToB = 20 },
            new Segment { Bone = HumanBodyBones.LeftUpperLeg, Child = HumanBodyBones.LeftLowerLeg, From = 23, To = 25, ToB = -1 },
            new Segment { Bone = HumanBodyBones.LeftLowerLeg, Child = HumanBodyBones.LeftFoot, From = 25, To = 27, ToB = -1 },
            new Segment { Bone = HumanBodyBones.LeftFoot, Child = HumanBodyBones.LeftToes, From = 27, To = 31, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightUpperLeg, Child = HumanBodyBones.RightLowerLeg, From = 24, To = 26, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightLowerLeg, Child = HumanBodyBones.RightFoot, From = 26, To = 28, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightFoot, Child = HumanBodyBones.RightToes, From = 28, To = 32, ToB = -1 },
        };

        private TextAsset PoseJson;
        private GameObject Model;
        private string OutputPath = "Assets/Art/Animation/FinalBoss/A_FinalBoss_IntroGut.anim";
        private AnimationClip StandingReference;
        private bool bKeepHorizontalRoot;

        [MenuItem("ProjectEXO/Animation/Mocap JSON → Humanoid Clip")]
        private static void Open() => GetWindow<MocapJsonToHumanoidClip>("Mocap → Humanoid");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Tools/Mocap/extract_pose.py 결과 JSON을 휴머노이드 모델에 입혀 근육 커브 클립으로 굽는다.", MessageType.None);
            PoseJson = (TextAsset)EditorGUILayout.ObjectField("Pose JSON", PoseJson, typeof(TextAsset), false);
            Model = (GameObject)EditorGUILayout.ObjectField("Humanoid Model", Model, typeof(GameObject), false);
            OutputPath = EditorGUILayout.TextField("Output .anim", OutputPath);
            StandingReference = (AnimationClip)EditorGUILayout.ObjectField(new GUIContent("Standing Reference", "이 클립 첫 프레임의 발목 높이에 맞춘다 (비우면 보정 안 함)"), StandingReference, typeof(AnimationClip), false);
            bKeepHorizontalRoot = EditorGUILayout.Toggle("Keep Horizontal Root", bKeepHorizontalRoot);
            using (new EditorGUI.DisabledScope(PoseJson == null || Model == null))
            {
                if (GUILayout.Button("Bake")) Bake(PoseJson, Model, OutputPath, bKeepHorizontalRoot, StandingReference);
            }
        }

        public static AnimationClip Bake(TextAsset Json, GameObject ModelAsset, string ClipPath, bool bKeepRootX, AnimationClip StandingClip)
        {
            PoseFile Data = JsonUtility.FromJson<PoseFile>(Json.text);
            if (Data?.frames == null || Data.frames.Length == 0) throw new ArgumentException("pose JSON has no frames", nameof(Json));

            GameObject Instance = (GameObject)UnityEngine.Object.Instantiate(ModelAsset);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Animator Anim = Instance.GetComponentInChildren<Animator>();
                if (Anim == null || Anim.avatar == null || !Anim.avatar.isHuman) throw new ArgumentException("model needs a humanoid Animator", nameof(ModelAsset));

                var Rest = new Dictionary<Transform, Quaternion>();
                foreach (Transform T in Instance.GetComponentsInChildren<Transform>()) Rest[T] = T.localRotation;
                Transform Hips = Anim.GetBoneTransform(HumanBodyBones.Hips);
                Vector3 RestHipsLocal = Hips.localPosition;

                Transform Chest = Anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? Anim.GetBoneTransform(HumanBodyBones.Chest) ?? Anim.GetBoneTransform(HumanBodyBones.Spine);
                Transform Head = Anim.GetBoneTransform(HumanBodyBones.Head);
                Vector3 Bone(HumanBodyBones B) => Anim.GetBoneTransform(B).position;

                Quaternion RestHipsBasis = Basis(Bone(HumanBodyBones.RightUpperLeg) - Bone(HumanBodyBones.LeftUpperLeg), Torso(Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.RightUpperArm), Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.RightUpperLeg)));
                Quaternion RestChestBasis = Basis(Bone(HumanBodyBones.RightUpperArm) - Bone(HumanBodyBones.LeftUpperArm), Torso(Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.RightUpperArm), Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.RightUpperLeg)));
                Quaternion RestHipsRot = Hips.rotation, RestChestRot = Chest.rotation, RestHeadRot = Head.rotation;
                float RestFootY = Mathf.Min(Bone(HumanBodyBones.LeftFoot).y, Bone(HumanBodyBones.RightFoot).y);
                float ModelLeg = Vector3.Distance(Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.LeftFoot));

                float ActorLeg = 0f;
                foreach (PoseFrame F in Data.frames) ActorLeg += Vector3.Distance(P(F, 23), P(F, 27));
                float RootScale = ModelLeg / Mathf.Max(ActorLeg / Data.frames.Length, 0.01f);

                var Handler = new HumanPoseHandler(Anim.avatar, Anim.transform);
                var Pose = new HumanPose();
                int BodyMuscles = Mathf.Min(HumanTrait.MuscleCount, 55); // finger muscles use different clip binding names; leave them at default
                var Curves = new AnimationCurve[7 + BodyMuscles];
                for (int i = 0; i < Curves.Length; i++) Curves[i] = new AnimationCurve();
                Quaternion PrevRootQ = Quaternion.identity;
                float Dt = 1f / (Data.fps > 0 ? Data.fps : 30f);

                for (int FrameIndex = 0; FrameIndex < Data.frames.Length; FrameIndex++)
                {
                    PoseFrame F = Data.frames[FrameIndex];
                    foreach (KeyValuePair<Transform, Quaternion> Pair in Rest) Pair.Key.localRotation = Pair.Value;
                    Hips.localPosition = RestHipsLocal;

                    Vector3 TorsoUp = Torso(P(F, 11), P(F, 12), P(F, 23), P(F, 24));
                    Hips.rotation = Basis(P(F, 24) - P(F, 23), TorsoUp) * Quaternion.Inverse(RestHipsBasis) * RestHipsRot;
                    Chest.rotation = Basis(P(F, 12) - P(F, 11), TorsoUp) * Quaternion.Inverse(RestChestBasis) * RestChestRot;

                    foreach (Segment S in Segments)
                    {
                        Transform B = Anim.GetBoneTransform(S.Bone), C = Anim.GetBoneTransform(S.Child);
                        if (B == null || C == null) continue;
                        Vector3 Target = (S.ToB < 0 ? P(F, S.To) : (P(F, S.To) + P(F, S.ToB)) * 0.5f) - P(F, S.From);
                        B.rotation = Quaternion.FromToRotation(C.position - B.position, Target) * B.rotation;
                    }

                    // Neck direction + ear axis; the nose sits below the ears so using it would pitch the head down.
                    Vector3 Ears = (P(F, 7) + P(F, 8)) * 0.5f, Shoulders = (P(F, 11) + P(F, 12)) * 0.5f;
                    Head.rotation = Basis(P(F, 8) - P(F, 7), Ears - Shoulders) * RestHeadRot;

                    // Ground lock: video depth is unreliable, so keep the lower foot on the rest floor height.
                    float FootY = Mathf.Min(Bone(HumanBodyBones.LeftFoot).y, Bone(HumanBodyBones.RightFoot).y);
                    Vector3 Shift = new Vector3(bKeepRootX && F.root != null && F.root.Length > 0 ? F.root[0] * RootScale : 0f, RestFootY - FootY, 0f);
                    Hips.position += Shift;

                    Handler.GetHumanPose(ref Pose);
                    Quaternion RootQ = Pose.bodyRotation;
                    if (Quaternion.Dot(RootQ, PrevRootQ) < 0f) RootQ = new Quaternion(-RootQ.x, -RootQ.y, -RootQ.z, -RootQ.w);
                    PrevRootQ = RootQ;

                    float Time = FrameIndex * Dt;
                    Curves[0].AddKey(Time, Pose.bodyPosition.x);
                    Curves[1].AddKey(Time, Pose.bodyPosition.y);
                    Curves[2].AddKey(Time, Pose.bodyPosition.z);
                    Curves[3].AddKey(Time, RootQ.x);
                    Curves[4].AddKey(Time, RootQ.y);
                    Curves[5].AddKey(Time, RootQ.z);
                    Curves[6].AddKey(Time, RootQ.w);
                    for (int m = 0; m < BodyMuscles; m++) Curves[7 + m].AddKey(Time, Pose.muscles[m]);
                }
                Handler.Dispose();

                var Clip = new AnimationClip { frameRate = Data.fps > 0 ? Data.fps : 30f };
                string[] RootNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
                for (int i = 0; i < Curves.Length; i++)
                {
                    string Name = i < 7 ? RootNames[i] : HumanTrait.MuscleName[i - 7];
                    AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), Name), Curves[i]);
                }

                // Same root setup as the other boss clips: turn and height live in the pose, the transform stays put.
                AnimationClipSettings Settings = AnimationUtility.GetAnimationClipSettings(Clip);
                Settings.loopBlendOrientation = true;
                Settings.keepOriginalOrientation = true;
                Settings.loopBlendPositionY = true;
                Settings.keepOriginalPositionY = true;
                Settings.keepOriginalPositionXZ = true;
                AnimationUtility.SetAnimationClipSettings(Clip, Settings);

                // Playback height differs from bake space by a constant, so match the lowest ankle to a standing clip the model already uses.
                if (StandingClip != null)
                {
                    float Delta = LowestAnkle(StandingClip, Anim) - LowestAnkle(Clip, Anim);
                    AnimationCurve RootY = Curves[1];
                    Keyframe[] Keys = RootY.keys;
                    for (int k = 0; k < Keys.Length; k++) Keys[k].value += Delta / Anim.humanScale;
                    RootY.keys = Keys;
                    AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), RootNames[1]), RootY);
                }

                AnimationClip Existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
                if (Existing != null)
                {
                    Clip.name = Existing.name;
                    EditorUtility.CopySerialized(Clip, Existing); // keeps the GUID so controller references survive a re-bake
                    UnityEngine.Object.DestroyImmediate(Clip);
                    Clip = Existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(Clip, ClipPath);
                }
                AssetDatabase.SaveAssets();
                Debug.Log($"[{nameof(MocapJsonToHumanoidClip)}] {Data.frames.Length} frames → {ClipPath} ({Clip.length:F2}s)", Clip);
                return Clip;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(Instance);
            }
        }

        private static float LowestAnkle(AnimationClip Source, Animator Anim)
        {
            Source.SampleAnimation(Anim.gameObject, 0f);
            float Y = Mathf.Min(Anim.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, Anim.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
            return Y - Anim.transform.position.y;
        }

        private static Vector3 P(PoseFrame F, int Index) => new Vector3(F.p[Index * 3], F.p[Index * 3 + 1], F.p[Index * 3 + 2]);

        private static Vector3 Torso(Vector3 LeftShoulder, Vector3 RightShoulder, Vector3 LeftHip, Vector3 RightHip) =>
            (LeftShoulder + RightShoulder) * 0.5f - (LeftHip + RightHip) * 0.5f;

        private static Quaternion Basis(Vector3 Right, Vector3 Up)
        {
            Vector3 Forward = Vector3.Cross(Right, Up);
            return Forward.sqrMagnitude < 1e-8f ? Quaternion.identity : Quaternion.LookRotation(Forward, Up);
        }
    }
}
