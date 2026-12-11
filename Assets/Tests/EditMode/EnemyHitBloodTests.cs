using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyHitBloodTests
    {
        private const string MiniBoss01Path = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string MiniBoss02Path = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string ArtBloodPath = "Assets/Art/VFX/Blood/FX_Blood_SlashMed_01.prefab";
        private const int LightParticleLimit = 60;
        private const int HeavyParticleLimit = 250;
        private const int HitPointPayloadBytes = 13;

        [Test]
        public void HitPointRules_IsWithin_UsesHorizontalDistance()
        {
            Vector3 Root = new Vector3(10f, 0f, 10f);
            Assert.IsTrue(EnemyHitPointRules.IsWithin(new Vector3(11f, 3f, 10f), Root, 2.5f, out float Sqr));
            Assert.AreEqual(1f, Sqr, 0.0001f);
            Assert.IsFalse(EnemyHitPointRules.IsWithin(new Vector3(13f, 0f, 10f), Root, 2.5f, out _));
            Assert.IsFalse(EnemyHitPointRules.IsWithin(Root, Root, 0f, out _));
        }

        [Test]
        public void HitPointRules_ResolveOutward_FacesFromRootToPoint()
        {
            Quaternion Fallback = Quaternion.Euler(0f, 123f, 0f);
            Quaternion Rotation = EnemyHitPointRules.ResolveOutward(new Vector3(2f, 1.5f, 0f), Vector3.zero, Fallback);
            Vector3 Forward = Rotation * Vector3.forward;
            Assert.AreEqual(1f, Forward.x, 0.001f);
            Assert.AreEqual(0f, Forward.y, 0.001f);
            Quaternion Same = EnemyHitPointRules.ResolveOutward(new Vector3(0f, 2f, 0f), Vector3.zero, Fallback);
            Assert.AreEqual(0f, Quaternion.Angle(Fallback, Same), 0.01f);
        }

        [Test]
        public void HitPointMessage_Payload_IsPositionPlusOneFlag()
        {
            FEnemyHitPointMessage Msg = new FEnemyHitPointMessage { Point = new Vector3(1f, 2f, 3f), bCoopCompleted = true };
            using (FastBufferWriter Writer = new FastBufferWriter(32, Allocator.Temp))
            {
                Writer.WriteNetworkSerializable(in Msg);
                Assert.AreEqual(HitPointPayloadBytes, Writer.Length);
            }
        }

        [Test]
        public void EnemyFeedbackData_Default_SkipsRangedHits()
        {
            EnemyFeedbackData Data = ScriptableObject.CreateInstance<EnemyFeedbackData>();
            try
            {
                Assert.IsFalse(Data.bRangedHitsPlayHitPoint);
                Assert.IsEmpty(Data.OneShots);
            }
            finally
            {
                Object.DestroyImmediate(Data);
            }
        }

        [TestCase(MiniBoss01Path)]
        [TestCase(MiniBoss02Path)]
        public void BossFeedback_PlayerHitBlood_IsLightShortAndFromArtBlood(string FeedbackPath)
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Data, FeedbackPath);
            Assert.Greater(Data.PlayerHitMaxDistance, 0f);
            Assert.IsFalse(Data.bRangedHitsPlayHitPoint, "화살 적중에는 타격 피를 내지 않는다 (DEC-093)");

            FEnemyCueEntry Entry = FindSingle(Data, EEnemyCue.PlayerHit);
            AssertBloodPrefab(Entry, LightParticleLimit);
            Assert.GreaterOrEqual(Entry.MinInterval, 0.05f);
        }

        [TestCase(MiniBoss01Path)]
        [TestCase(MiniBoss02Path)]
        public void BossFeedback_CoopBlood_IsHeavierThanPlayerHitBlood(string FeedbackPath)
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Data, FeedbackPath);

            FEnemyCueEntry Heavy = FindSingle(Data, EEnemyCue.CoopHit);
            FEnemyCueEntry Light = FindSingle(Data, EEnemyCue.PlayerHit);
            AssertBloodPrefab(Heavy, HeavyParticleLimit);
            Assert.GreaterOrEqual(SumMaxParticles(Heavy.VfxPrefab), SumMaxParticles(Light.VfxPrefab) * 3);
        }

        [TestCase(MiniBoss01Path)]
        [TestCase(MiniBoss02Path)]
        public void BossFeedback_PlayerAndCoopBlood_ShareBloodMaterials(string FeedbackPath)
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Data, FeedbackPath);
            GameObject Light = FindSingle(Data, EEnemyCue.PlayerHit).VfxPrefab;
            GameObject Heavy = FindSingle(Data, EEnemyCue.CoopHit).VfxPrefab;

            ParticleSystemRenderer[] HeavyRenderers = Heavy.GetComponentsInChildren<ParticleSystemRenderer>(true);
            foreach (ParticleSystemRenderer LightRenderer in Light.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                ParticleSystemRenderer Match = System.Array.Find(HeavyRenderers, R => R.name == LightRenderer.name || (R.transform.parent == null && LightRenderer.transform.parent == null));
                Assert.IsNotNull(Match, $"{Heavy.name}에 {LightRenderer.name}가 없다");
                Assert.AreSame(LightRenderer.sharedMaterial, Match.sharedMaterial, $"{LightRenderer.name}: 평소 피와 협동 피의 피 색이 갈라졌다");
            }
        }

        private static FEnemyCueEntry FindSingle(EnemyFeedbackData Data, EEnemyCue Cue)
        {
            FEnemyCueEntry Found = null;
            int Count = 0;
            for (int I = 0; I < Data.OneShots.Length; I++)
            {
                if (Data.OneShots[I] != null && Data.OneShots[I].Cue == Cue)
                {
                    Found = Data.OneShots[I].Entry;
                    Count++;
                }
            }

            Assert.AreEqual(1, Count, $"{Cue} 줄은 하나여야 한다");
            Assert.IsNotNull(Found.VfxPrefab, $"{Cue} 줄에 이펙트 프리팹이 없다");
            return Found;
        }

        private static void AssertBloodPrefab(FEnemyCueEntry Entry, int ParticleLimit)
        {
            GameObject Prefab = Entry.VfxPrefab;
            Assert.IsNotNull(Prefab.GetComponent<ParticleSystem>(), $"{Prefab.name}: 루트에 ParticleSystem이 있어야 재생기가 다시 재생한다");
            Assert.IsEmpty(Prefab.GetComponentsInChildren<Collider>(true), $"{Prefab.name}: 연출 프리팹에 충돌체가 있다");
            Assert.LessOrEqual(SumMaxParticles(Prefab), ParticleLimit, $"{Prefab.name}: 입자 상한 합");

            GameObject Source = PrefabUtility.GetCorrespondingObjectFromSource(Prefab);
            Assert.IsNotNull(Source, $"{Prefab.name}: 아트 피 프리팹의 베리언트여야 한다");
            Assert.AreEqual(ArtBloodPath, AssetDatabase.GetAssetPath(Source));

            ParticleSystem[] Systems = Prefab.GetComponentsInChildren<ParticleSystem>(false);
            for (int I = 0; I < Systems.Length; I++)
            {
                ParticleSystem.MainModule Main = Systems[I].main;
                Assert.IsFalse(Main.loop, $"{Prefab.name}/{Systems[I].name}: 반복 재생이면 풀에 돌아가지 않는다");
                Assert.LessOrEqual(Main.startDelay.constantMax + Main.startLifetime.constantMax, Entry.VfxLifetime, $"{Prefab.name}/{Systems[I].name}: 입자가 풀 반환 시간보다 오래 산다");
            }
        }

        private static int SumMaxParticles(GameObject Prefab)
        {
            int Sum = 0;
            ParticleSystem[] Systems = Prefab.GetComponentsInChildren<ParticleSystem>(false);
            for (int I = 0; I < Systems.Length; I++)
            {
                Sum += Systems[I].main.maxParticles;
            }

            return Sum;
        }
    }
}
