using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public static class HumanoidClipAsset
    {
        public static readonly string[] RootCurveNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

        // Same root setup as the other boss clips: turn and height live in the pose, the transform stays put.
        public static void BakeRootIntoPose(AnimationClip Clip)
        {
            AnimationClipSettings Settings = AnimationUtility.GetAnimationClipSettings(Clip);
            Settings.loopBlendOrientation = true;
            Settings.keepOriginalOrientation = true;
            Settings.loopBlendPositionY = true;
            Settings.keepOriginalPositionY = true;
            Settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(Clip, Settings);
        }

        public static AnimationClip Save(AnimationClip Clip, string ClipPath)
        {
            AnimationClip Existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (Existing != null)
            {
                Clip.name = Existing.name;
                EditorUtility.CopySerialized(Clip, Existing); // keeps the GUID so controller references survive a re-bake
                Object.DestroyImmediate(Clip);
                Clip = Existing;
            }
            else
            {
                AssetDatabase.CreateAsset(Clip, ClipPath);
            }
            AssetDatabase.SaveAssets();
            return Clip;
        }
    }
}
