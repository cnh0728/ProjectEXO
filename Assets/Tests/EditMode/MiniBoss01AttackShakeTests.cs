using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01AttackShakeTests
    {
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const float SpeedWindow = 0.1f;
        private const float MinBurstSpeed = 4f;

        [TestCase("MB1_P03")]
        [TestCase("MB1_P04")]
        [TestCase("MB1_P07")]
        [TestCase("MB1_P05")]
        [TestCase("MB1_P06")]
        [TestCase("MB1_P08")]
        [TestCase("MB1_M02")]
        public void HeavyAttack_ActiveCue_ShakesCameraOnce(string AttackName)
        {
            FEnemyCueEntry Entry = FindActiveEntry(AttackName, out FEnemyAttackDefinition Attack);
            CameraShakeData Shake = LoadShake(Entry);

            Assert.IsFalse(Entry.bMuted);
            Assert.Less(Shake.Delay, Attack.Active + Attack.Recovery, "공격이 끝난 뒤에 흔들리면 안 된다.");
            Assert.Greater(Shake.Strength, 0f);
            Assert.Greater(Shake.ZeroDistance, Shake.FullDistance);
            Assert.LessOrEqual(Shake.Delay + Shake.Seconds, Entry.VfxLifetime, "풀로 돌아가기 전에 흔들림이 걸려야 한다.");
            Assert.AreEqual(1, Entry.VfxPrefab.GetComponentsInChildren<EnemyCameraShakeBurst>(true).Length);
            Assert.IsEmpty(Entry.VfxPrefab.GetComponentsInChildren<Renderer>(true));
        }

        [TestCase("MB1_P03")]
        [TestCase("MB1_P04")]
        [TestCase("MB1_P07")]
        public void Lunge_Shake_FiresWhileBossSpeedsUp(string AttackName)
        {
            FEnemyCueEntry Entry = FindActiveEntry(AttackName, out FEnemyAttackDefinition Attack);
            CameraShakeData Shake = LoadShake(Entry);
            float FireTime = Attack.Windup + Shake.Delay;
            float Before = Attack.GetLungeStep(FireTime, SpeedWindow) / SpeedWindow;
            float After = Attack.GetLungeStep(FireTime + SpeedWindow, SpeedWindow) / SpeedWindow;

            Assert.Less(Shake.Delay, Attack.Active);
            Assert.Greater(After, Before, "돌진 곡선이나 예비 동작 시간을 바꾸면 흔들림 지연도 맞춘다.");
            Assert.Greater(After, MinBurstSpeed, "흔들린 직후 보스가 빠르게 나가고 있어야 한다 (m/s).");
        }

        private static CameraShakeData LoadShake(FEnemyCueEntry Entry)
        {
            Assert.IsNotNull(Entry.VfxPrefab, "판정 칸에 흔들림 프리팹이 없다.");
            EnemyCameraShakeBurst Burst = Entry.VfxPrefab.GetComponent<EnemyCameraShakeBurst>();
            Assert.IsNotNull(Burst);
            Assert.IsNotNull(Burst.ShakeData, "흔들림 데이터가 비어 있다.");
            return Burst.ShakeData;
        }

        private static FEnemyCueEntry FindActiveEntry(string AttackName, out FEnemyAttackDefinition Attack)
        {
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            EnemyFeedbackData Feedback = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Combat, CombatPath);
            Assert.IsNotNull(Feedback, FeedbackPath);
            int Index = System.Array.FindIndex(Combat.Config.Attacks, A => A.Name == AttackName);
            Assert.GreaterOrEqual(Index, 0, AttackName);
            Assert.Less(Index, Feedback.AttackCues.Length, AttackName);
            Attack = Combat.Config.Attacks[Index];
            return Feedback.AttackCues[Index].Active;
        }
    }
}
