using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // Bakes a hand-edited dance (Blender → *.bonepose.json) into a humanoid clip through the target model's own avatar.
    public static class BonePoseJsonToHumanoidClip
    {
        public const string FileSuffix = ".bonepose.json";
        private const int ValuesPerBone = 7;

        [Serializable]
        private class BonePoseFile
        {
            public string model;
            public string clip;
            public float fps;
            public string[] bones;
            public int frameCount;
            public float[] values; // per frame, per bone: model-space position xyz + rotation from rest xyzw (Unity axes)
            public bool rootXZInPose; // bosses run without root motion, so steps and lunges must stay in the pose or the feet slide
        }

        [MenuItem("ProjectEXO/Animation/Bake Selected Bone Pose JSON")]
        private static void BakeSelected()
        {
            foreach (UnityEngine.Object Selected in Selection.objects)
            {
                string Path = AssetDatabase.GetAssetPath(Selected);
                if (Path.EndsWith(FileSuffix, StringComparison.OrdinalIgnoreCase)) Bake(Path);
            }
        }

        public static AnimationClip Bake(string JsonPath)
        {
            var Json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            BonePoseFile Data = Json != null ? JsonUtility.FromJson<BonePoseFile>(Json.text) : null;
            if (Data?.bones == null || Data.values == null || Data.values.Length != Data.frameCount * Data.bones.Length * ValuesPerBone)
                throw new ArgumentException($"{JsonPath}: bones/frameCount/values do not match");
            var ModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Data.model);
            if (ModelAsset == null) throw new ArgumentException($"{JsonPath}: model '{Data.model}' not found");

            var Scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var Instance = (GameObject)PrefabUtility.InstantiatePrefab(ModelAsset, Scene);
                Transform Root = Instance.transform;
                Animator Anim = Instance.GetComponentInChildren<Animator>();
                if (Anim == null || Anim.avatar == null || !Anim.avatar.isHuman) throw new ArgumentException($"{Data.model} needs a humanoid Animator");

                var ByName = new Dictionary<string, Transform>();
                foreach (Transform T in Instance.GetComponentsInChildren<Transform>(true)) ByName[T.name] = T;
                var Bones = new Transform[Data.bones.Length];
                for (int b = 0; b < Bones.Length; b++)
                {
                    if (!ByName.TryGetValue(Data.bones[b], out Bones[b])) throw new ArgumentException($"{JsonPath}: bone '{Data.bones[b]}' not in {Data.model}");
                }
                // World rotations must be set parents first or a later parent would drag its children off.
                int[] Order = Enumerable.Range(0, Bones.Length).OrderBy(b => Depth(Bones[b], Root)).ToArray();
                var RestModel = Bones.Select(T => Quaternion.Inverse(Root.rotation) * T.rotation).ToArray();
                int HipsIndex = Array.IndexOf(Bones, Anim.GetBoneTransform(HumanBodyBones.Hips));

                int BodyMuscles = Mathf.Min(HumanTrait.MuscleCount, 55); // finger muscles use different clip binding names; leave them at default
                var Curves = new AnimationCurve[7 + BodyMuscles];
                for (int i = 0; i < Curves.Length; i++) Curves[i] = new AnimationCurve();
                float Dt = 1f / (Data.fps > 0 ? Data.fps : 30f);
                var Handler = new HumanPoseHandler(Anim.avatar, Anim.transform);
                var Pose = new HumanPose();
                Quaternion PrevRootQ = Quaternion.identity;

                for (int f = 0; f < Data.frameCount; f++)
                {
                    foreach (int b in Order)
                    {
                        int V = (f * Bones.Length + b) * ValuesPerBone;
                        var Delta = new Quaternion(Data.values[V + 3], Data.values[V + 4], Data.values[V + 5], Data.values[V + 6]);
                        Bones[b].rotation = Root.rotation * (Delta * RestModel[b]);
                        if (b == HipsIndex) Bones[b].position = Root.TransformPoint(new Vector3(Data.values[V], Data.values[V + 1], Data.values[V + 2]));
                    }
                    Handler.GetHumanPose(ref Pose);
                    Quaternion RootQ = Pose.bodyRotation;
                    if (Quaternion.Dot(RootQ, PrevRootQ) < 0f) RootQ = new Quaternion(-RootQ.x, -RootQ.y, -RootQ.z, -RootQ.w);
                    PrevRootQ = RootQ;

                    float Time = f * Dt;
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
                for (int i = 0; i < Curves.Length; i++)
                {
                    string Name = i < 7 ? HumanoidClipAsset.RootCurveNames[i] : HumanTrait.MuscleName[i - 7];
                    AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve("", typeof(Animator), Name), Curves[i]);
                }
                HumanoidClipAsset.BakeRootIntoPose(Clip);
                if (Data.rootXZInPose)
                {
                    AnimationClipSettings Settings = AnimationUtility.GetAnimationClipSettings(Clip);
                    Settings.loopBlendPositionXZ = true;
                    AnimationUtility.SetAnimationClipSettings(Clip, Settings);
                }
                Clip = HumanoidClipAsset.Save(Clip, Data.clip);
                Debug.Log($"[{nameof(BonePoseJsonToHumanoidClip)}] {Data.frameCount} frames → {Data.clip} ({Clip.length:F2}s)", Clip);
                return Clip;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(Scene);
            }
        }

        private static int Depth(Transform T, Transform Root)
        {
            int D = 0;
            for (; T != null && T != Root; T = T.parent) D++;
            return D;
        }
    }

    // Exporting from Blender is the only step the animator takes; the clip follows on the next import.
    internal class BonePoseJsonPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] Imported, string[] Deleted, string[] Moved, string[] MovedFrom)
        {
            foreach (string Path in Imported)
            {
                if (!Path.EndsWith(BonePoseJsonToHumanoidClip.FileSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                string Captured = Path;
                EditorApplication.delayCall += () => BonePoseJsonToHumanoidClip.Bake(Captured);
            }
        }
    }
}
