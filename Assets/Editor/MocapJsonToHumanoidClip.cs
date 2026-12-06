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

        private struct Limb
        {
            public HumanBodyBones Upper;
            public HumanBodyBones Lower;
            public HumanBodyBones End;
            public int Root;
            public int Mid;
            public int Tip;
            public string BendMuscle;
        }

        // MediaPipe landmark indices: 11/12 shoulders, 13/14 elbows, 15/16 wrists, 17/18 pinky, 19/20 index, 23/24 hips, 25/26 knees, 27/28 ankles, 31/32 toes.
        private static readonly Limb[] Limbs =
        {
            new Limb { Upper = HumanBodyBones.LeftUpperArm, Lower = HumanBodyBones.LeftLowerArm, End = HumanBodyBones.LeftHand, Root = 11, Mid = 13, Tip = 15, BendMuscle = "Left Forearm Stretch" },
            new Limb { Upper = HumanBodyBones.RightUpperArm, Lower = HumanBodyBones.RightLowerArm, End = HumanBodyBones.RightHand, Root = 12, Mid = 14, Tip = 16, BendMuscle = "Right Forearm Stretch" },
            new Limb { Upper = HumanBodyBones.LeftUpperLeg, Lower = HumanBodyBones.LeftLowerLeg, End = HumanBodyBones.LeftFoot, Root = 23, Mid = 25, Tip = 27, BendMuscle = "Left Lower Leg Stretch" },
            new Limb { Upper = HumanBodyBones.RightUpperLeg, Lower = HumanBodyBones.RightLowerLeg, End = HumanBodyBones.RightFoot, Root = 24, Mid = 26, Tip = 28, BendMuscle = "Right Lower Leg Stretch" },
        };

        private static readonly Segment[] Segments =
        {
            new Segment { Bone = HumanBodyBones.LeftHand, Child = HumanBodyBones.LeftMiddleProximal, From = 15, To = 17, ToB = 19 },
            new Segment { Bone = HumanBodyBones.RightHand, Child = HumanBodyBones.RightMiddleProximal, From = 16, To = 18, ToB = 20 },
            new Segment { Bone = HumanBodyBones.LeftFoot, Child = HumanBodyBones.LeftToes, From = 27, To = 31, ToB = -1 },
            new Segment { Bone = HumanBodyBones.RightFoot, Child = HumanBodyBones.RightToes, From = 28, To = 32, ToB = -1 },
        };

        // Below this sin(elbow/knee angle) the limb is too straight to tell which way it bends.
        private const float MinBendSine = 0.15f;
        private const float ClearBendSine = 0.5f;
        private const float MaxMuscleStep = 1.5f; // more than this in one video frame is a tracking wrap, not motion

        // Toe landmarks are too noisy to read foot twist from video.
        private static readonly string[] ZeroedMuscles = { "Left Foot Twist In-Out", "Right Foot Twist In-Out" };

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

                // Each limb's bend-plane normal in its upper bone's local space, measured by bending the elbow/knee muscle.
                var LocalAim = new Vector3[Limbs.Length];
                var LocalNormal = new Vector3[Limbs.Length];
                var PrevNormal = new Vector3[Limbs.Length];
                Handler.GetHumanPose(ref Pose);
                HumanPose RestPose = Pose;
                RestPose.muscles = (float[])Pose.muscles.Clone();
                for (int i = 0; i < Limbs.Length; i++)
                {
                    int Muscle = Array.IndexOf(HumanTrait.MuscleName, Limbs[i].BendMuscle);
                    float BestSine = -1f;
                    foreach (float Value in new[] { -1f, 1f })
                    {
                        Pose.muscles = (float[])RestPose.muscles.Clone();
                        Pose.muscles[Muscle] = Value;
                        Handler.SetHumanPose(ref Pose);
                        Transform U = Anim.GetBoneTransform(Limbs[i].Upper), L = Anim.GetBoneTransform(Limbs[i].Lower), E = Anim.GetBoneTransform(Limbs[i].End);
                        Vector3 UpperDir = (L.position - U.position).normalized, LowerDir = (E.position - L.position).normalized;
                        Vector3 Normal = Vector3.Cross(UpperDir, LowerDir);
                        if (Normal.magnitude <= BestSine) continue;
                        BestSine = Normal.magnitude;
                        LocalAim[i] = Quaternion.Inverse(U.rotation) * UpperDir;
                        LocalNormal[i] = Quaternion.Inverse(U.rotation) * Normal.normalized;
                    }
                }
                foreach (KeyValuePair<Transform, Quaternion> Pair in Rest) Pair.Key.localRotation = Pair.Value;
                Hips.localPosition = RestHipsLocal;
                Instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                int BodyMuscles = Mathf.Min(HumanTrait.MuscleCount, 55); // finger muscles use different clip binding names; leave them at default
                var Curves = new AnimationCurve[7 + BodyMuscles];
                for (int i = 0; i < Curves.Length; i++) Curves[i] = new AnimationCurve();
                Quaternion PrevRootQ = Quaternion.identity;
                float Dt = 1f / (Data.fps > 0 ? Data.fps : 30f);
                int FrameCount = Data.frames.Length;
                var Muscles = new float[BodyMuscles, FrameCount];

                for (int FrameIndex = 0; FrameIndex < Data.frames.Length; FrameIndex++)
                {
                    PoseFrame F = Data.frames[FrameIndex];
                    foreach (KeyValuePair<Transform, Quaternion> Pair in Rest) Pair.Key.localRotation = Pair.Value;
                    Hips.localPosition = RestHipsLocal;

                    Vector3 TorsoUp = Torso(P(F, 11), P(F, 12), P(F, 23), P(F, 24));
                    Hips.rotation = Basis(P(F, 24) - P(F, 23), TorsoUp) * Quaternion.Inverse(RestHipsBasis) * RestHipsRot;
                    Chest.rotation = Basis(P(F, 12) - P(F, 11), TorsoUp) * Quaternion.Inverse(RestChestBasis) * RestChestRot;

                    for (int i = 0; i < Limbs.Length; i++)
                    {
                        Limb L = Limbs[i];
                        Transform Upper = Anim.GetBoneTransform(L.Upper), Lower = Anim.GetBoneTransform(L.Lower), End = Anim.GetBoneTransform(L.End);
                        Vector3 UpperTarget = P(F, L.Mid) - P(F, L.Root), LowerTarget = P(F, L.Tip) - P(F, L.Mid);
                        Vector3 Normal = Vector3.Cross(UpperTarget, LowerTarget);
                        float Sine = Normal.magnitude / Mathf.Max(UpperTarget.magnitude * LowerTarget.magnitude, 1e-6f);
                        if (PrevNormal[i] == Vector3.zero) PrevNormal[i] = Upper.rotation * LocalNormal[i];
                        // Elbows and knees cannot bend backwards, so a flipped normal on a near-straight limb is noise.
                        bool bFlipped = Vector3.Dot(Normal, PrevNormal[i]) < 0f;
                        if (Sine > MinBendSine && (!bFlipped || Sine > ClearBendSine))
                        {
                            float Trust = Mathf.Clamp01((Sine - MinBendSine) / (ClearBendSine - MinBendSine));
                            PrevNormal[i] = Vector3.Slerp(PrevNormal[i], Normal.normalized, bFlipped ? 1f : Trust);
                        }
                        Upper.rotation = Quaternion.LookRotation(UpperTarget, PrevNormal[i]) * Quaternion.Inverse(Quaternion.LookRotation(LocalAim[i], LocalNormal[i]));
                        Lower.rotation = Quaternion.FromToRotation(End.position - Lower.position, LowerTarget) * Lower.rotation;
                    }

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
                    foreach (string Name in ZeroedMuscles) Pose.muscles[Array.IndexOf(HumanTrait.MuscleName, Name)] = 0f;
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
                    for (int m = 0; m < BodyMuscles; m++) Muscles[m, FrameIndex] = Pose.muscles[m];
                }
                Handler.Dispose();

                // A twist pushed past its limit wraps to the other end in one frame; undo the wrap, then hold at the joint limit.
                for (int m = 0; m < BodyMuscles; m++)
                {
                    float HalfRange = (HumanTrait.GetMuscleDefaultMax(m) - HumanTrait.GetMuscleDefaultMin(m)) * 0.5f;
                    float Period = HalfRange > 1f ? 360f / HalfRange : 0f;
                    float Offset = 0f;
                    for (int f = 1; f < FrameCount; f++)
                    {
                        float Value = Muscles[m, f] + Offset, Jump = Value - Muscles[m, f - 1];
                        if (Period > 0f && Mathf.Abs(Jump) > MaxMuscleStep)
                        {
                            float Turns = Mathf.Round(Jump / Period);
                            if (Turns != 0f && Mathf.Abs(Jump - Turns * Period) < Mathf.Abs(Jump))
                            {
                                Offset -= Turns * Period;
                                Value -= Turns * Period;
                            }
                        }
                        Muscles[m, f] = Value;
                    }
                    for (int f = 0; f < FrameCount; f++) Muscles[m, f] = Mathf.Clamp(Muscles[m, f], -1f, 1f);
                }

                // Spins confuse the tracker for a frame or two; a 5-frame median drops those pops but keeps real accents.
                var Window = new float[5];
                for (int m = 0; m < BodyMuscles; m++)
                {
                    for (int f = 0; f < FrameCount; f++)
                    {
                        for (int k = 0; k < Window.Length; k++) Window[k] = Muscles[m, Mathf.Clamp(f + k - 2, 0, FrameCount - 1)];
                        Array.Sort(Window);
                        Curves[7 + m].AddKey(f * Dt, Window[2]);
                    }
                }

                var Clip = new AnimationClip { frameRate = Data.fps > 0 ? Data.fps : 30f };
                string[] RootNames = HumanoidClipAsset.RootCurveNames;
                for (int i = 0; i < Curves.Length; i++)
                {
                    string Name = i < 7 ? RootNames[i] : HumanTrait.MuscleName[i - 7];
                    AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), Name), Curves[i]);
                }

                HumanoidClipAsset.BakeRootIntoPose(Clip);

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

                Clip = HumanoidClipAsset.Save(Clip, ClipPath);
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
