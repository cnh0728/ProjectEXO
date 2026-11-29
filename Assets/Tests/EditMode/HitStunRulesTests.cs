using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class HitStunRulesTests
    {
        [Test]
        public void Resolve_NoOverride_UsesPlayerDefault()
        {
            Assert.AreEqual(0.45f, HitStunRules.Resolve(0f, 0.45f), 0.0001f);
            Assert.AreEqual(0.45f, HitStunRules.Resolve(-1f, 0.45f), 0.0001f);
        }

        [Test]
        public void Resolve_WithOverride_UsesAttackValue()
        {
            Assert.AreEqual(0.2f, HitStunRules.Resolve(0.2f, 0.45f), 0.0001f);
        }

        [Test]
        public void MiniBoss01Data_OnlyComboAttacks_ShortenHitStun()
        {
            FEnemyCombatConfig Boss = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_MiniBoss01.asset").Config;
            FPlayerCombatConfig Player = AssetDatabase.LoadAssetAtPath<PlayerCombatData>("Assets/Data/Combat/DA_PlayerCombat.asset").Config;
            foreach (FEnemyAttackDefinition Attack in Boss.Attacks)
            {
                bool bCombo = Attack.Name == "MB1_P01" || Attack.Name == "MB1_P02";
                Assert.AreEqual(bCombo ? 0.2f : 0f, Attack.HitStunOverride, 0.0001f, Attack.Name);
                if (!bCombo) continue;
                Assert.Greater(Attack.Hits, 1, Attack.Name + ": 연타 공격이어야 한다");
                float Stun = HitStunRules.Resolve(Attack.HitStunOverride, Player.HitStunDuration);
                Assert.Less(Stun, Attack.GetHitStart(1) - Attack.GetHitStart(0), Attack.Name + ": 경직이 1·2타 간격보다 짧아야 연타 도중 빠져나갈 틈이 생긴다");
            }
        }
    }
}
