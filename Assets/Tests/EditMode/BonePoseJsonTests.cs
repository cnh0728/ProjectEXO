using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BonePoseJsonTests
    {
        [Serializable]
        private class BonePoseFile
        {
            public string model;
            public string clip;
            public string[] bones;
            public int frameCount;
            public float[] values;
            public bool rootXZInPose;
        }

        private static string[] JsonPaths() => AssetDatabase.FindAssets("t:TextAsset")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(P => P.EndsWith(".bonepose.json", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        [Test]
        public void EveryBonePoseJson_MatchesItsModelAndClip()
        {
            string[] Paths = JsonPaths();
            Assert.IsNotEmpty(Paths, "굿 춤 편집본 JSON이 없다");
            foreach (string Path in Paths)
            {
                var Data = JsonUtility.FromJson<BonePoseFile>(AssetDatabase.LoadAssetAtPath<TextAsset>(Path).text);
                var Model = AssetDatabase.LoadAssetAtPath<GameObject>(Data.model);
                Assert.IsNotNull(Model, $"{Path}: 모델 {Data.model} 없음");
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimationClip>(Data.clip), $"{Path}: 클립 {Data.clip} 없음");
                Assert.AreEqual(Data.frameCount * Data.bones.Length * 7, Data.values.Length, $"{Path}: 값 개수가 프레임×뼈×7이 아니다");

                var Names = Model.GetComponentsInChildren<Transform>(true).Select(T => T.name).ToHashSet();
                string[] Missing = Data.bones.Where(B => !Names.Contains(B)).ToArray();
                Assert.IsEmpty(Missing, $"{Path}: 모델에 없는 뼈 — Blender 리그와 모델 뼈 이름이 어긋났다");
            }
        }

        [Test]
        public void RootXZInPoseJson_ClipKeepsHorizontalMoveInPose()
        {
            int Checked = 0;
            foreach (string Path in JsonPaths())
            {
                var Data = JsonUtility.FromJson<BonePoseFile>(AssetDatabase.LoadAssetAtPath<TextAsset>(Path).text);
                if (!Data.rootXZInPose) continue;
                var Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Data.clip);
                Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(Clip).loopBlendPositionXZ, $"{Data.clip}: 다시 굽지 않아 보스가 루트 모션 없이 발이 미끄러진다");
                Checked++;
            }

            Assert.Greater(Checked, 0, "원거리B(FanTriple) JSON에 rootXZInPose가 빠졌다");
        }
    }
}
