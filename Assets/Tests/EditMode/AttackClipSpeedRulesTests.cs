using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class AttackClipSpeedRulesTests
    {
        [Test]
        public void GetNormalSpeed_LeadAndSlow_FitsRestOfClipToRestOfTime()
        {
            // 클립 2.3초, 준비 0.333초를 1.5초로, 중간 0.2초를 0.4초로, 전체 3.6667초
            float Normal = AttackClipSpeedRules.GetNormalSpeed(2.3f, 3.6667f, 0.3333f, 1.5f, 0.2f, 0.4f);
            Assert.AreEqual(1f, Normal, 0.001f);
            Assert.AreEqual(2.3667f, AttackClipSpeedRules.GetSlowStart(0.3333f, 1.5f, 1.2f, Normal), 0.001f);
        }

        [Test]
        public void GetNormalSpeed_NoTimeLeft_ReturnsZero()
        {
            Assert.AreEqual(0f, AttackClipSpeedRules.GetNormalSpeed(2f, 1f, 0f, 0.5f, 0.2f, 0.5f));
        }

        [Test]
        public void GetSegment_Boundaries_LeadNormalSlowNormal()
        {
            Assert.AreEqual(AttackClipSpeedRules.Lead, AttackClipSpeedRules.GetSegment(0f, 1.5f, 2.3667f, 0.4f));
            Assert.AreEqual(AttackClipSpeedRules.Normal, AttackClipSpeedRules.GetSegment(1.5f, 1.5f, 2.3667f, 0.4f));
            Assert.AreEqual(AttackClipSpeedRules.Slow, AttackClipSpeedRules.GetSegment(2.3667f, 1.5f, 2.3667f, 0.4f));
            Assert.AreEqual(AttackClipSpeedRules.Normal, AttackClipSpeedRules.GetSegment(2.7667f, 1.5f, 2.3667f, 0.4f));
            Assert.AreEqual(AttackClipSpeedRules.Normal, AttackClipSpeedRules.GetSegment(5f, 0f, float.MaxValue, 0f), "느린 구간 없음");
        }

        [Test]
        public void FinalBossCombo13_SlowSegment_EndsOnLastHit()
        {
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_FinalBoss.asset");
            int Checked = 0;
            foreach (FEnemyAttackDefinition Attack in Data.Config.Attacks)
            {
                if (Attack == null || !Attack.bHasSlow)
                {
                    continue;
                }

                float ClipLength = Attack.Clip.length;
                float Normal = AttackClipSpeedRules.GetNormalSpeed(ClipLength, Attack.TotalDuration, Attack.LeadClipSeconds, Attack.LeadDuration, Attack.SlowClipSeconds, Attack.SlowDuration);
                Assert.Greater(Normal, 0f, Attack.Name);
                float SlowEnd = AttackClipSpeedRules.GetSlowStart(Attack.LeadClipSeconds, Attack.LeadDuration, Attack.SlowClipStart, Normal) + Attack.SlowDuration;
                Assert.AreEqual(Attack.GetHitStart(Attack.Hits - 1), SlowEnd, 0.01f, Attack.Name + ": 느린 구간이 끝나는 순간 마지막 타가 시작해야 클립과 맞는다");
                Assert.GreaterOrEqual(Attack.GetHitStart(Attack.Hits - 1) - Attack.GetHitStart(Attack.Hits - 2), 0.4f - 0.001f, Attack.Name + ": 마지막 타 간격");
                Checked++;
            }

            Assert.AreEqual(2, Checked, "FB_P01a·P02a");
        }
    }
}
