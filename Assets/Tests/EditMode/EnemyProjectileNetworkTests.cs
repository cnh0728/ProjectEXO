using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class EnemyProjectileNetworkTests
    {
        [Test]
        public void EnemyRangedAttacks_UseProjectilePrefab_WithoutNetworkObject()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:EnemyCombatData"))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                FEnemyAttackDefinition[] Attacks = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(Path).Config.Attacks;
                for (int I = 0; I < Attacks.Length; I++)
                {
                    if (!Attacks[I].bIsRanged) continue;
                    GameObject Prefab = Attacks[I].ProjectilePrefab;
                    Assert.IsTrue(Prefab.TryGetComponent(out Projectile _), $"{Path} {Attacks[I].Name}: 투사체 프리팹에 Projectile이 없다.");
                    Assert.IsFalse(Prefab.TryGetComponent(out NetworkObject _), $"{Path} {Attacks[I].Name}: 투사체는 각 피어가 만든다 — 네트워크 오브젝트가 아니다 (DEC-134).");
                    Assert.IsTrue(Attacks[I].Hits <= byte.MaxValue && I <= byte.MaxValue, "발사 메시지는 행동·발 번호를 byte로 보낸다");
                }
            }
        }
    }
}
