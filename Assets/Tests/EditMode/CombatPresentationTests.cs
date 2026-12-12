using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    // DEC-200·201·208~212: 벽력일섬 돌진, 화살 꽂힘, 스탑모션, 오행 스파크, 오행주머니, 물 튀김.
    public sealed class CombatPresentationTests
    {
        private static T Load<T>(string Path) where T : Object
        {
            T Asset = AssetDatabase.LoadAssetAtPath<T>(Path);
            Assert.IsNotNull(Asset, Path);
            return Asset;
        }

        private static FEnemyAttackDefinition FlashDash()
        {
            foreach (FEnemyAttackDefinition Attack in Load<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_FinalBoss.asset").Config.Attacks)
            {
                if (Attack.bSweepsPath) return Attack;
            }

            Assert.Fail("경로 스윕 공격(FB_P08a)이 없다");
            return default;
        }

        [Test]
        public void SweptBox_HitsBehind_OnlyWithBackLength()
        {
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 1f, 1f, 0f, -3f, 0.3f));
            Assert.IsTrue(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 1f, 1f, 0f, -3f, 0.3f, 4f), "한 프레임에 지나친 자리도 맞는다");
            Assert.IsFalse(EnemyHitShapeRules.Contains(EEnemyHitShape.Box, 0f, 0f, 1f, 1f, 1.2f, -3f, 0.3f, 4f), "옆으로 피하면 안 맞는다");
        }

        [Test]
        public void FlashDash_IsFast_PassesThrough_AndCanBeParried()
        {
            FEnemyAttackDefinition Dash = FlashDash();
            Assert.IsTrue(Dash.bParryable && Dash.bGuardable, "패링·가드 가능");
            Assert.Less(Dash.MoveTargetGap, 0f, "대상을 지나쳐 선다");
            Assert.IsFalse(Dash.bChainsToNext, "돌진 뒤 추가 공격 없음");
            Assert.AreEqual(Dash.TotalDuration, Dash.Clip.length, 0.05f, "클립 길이 = 공격 시간");

            AnimationCurve Curve = Dash.MoveCurve;
            float Start = 0f, End = 0f, Peak = 0f;
            while (Curve.Evaluate(Start + 0.01f) < 0.001f) Start += 0.01f;
            while (Curve.Evaluate(End) < 0.999f) End += 0.01f;
            Assert.LessOrEqual(Dash.MoveAimUntil, Start, "달리기 시작하면 방향을 안 바꾼다");
            Assert.GreaterOrEqual(Start, 0.7f, "준비 자세가 보인다");
            Assert.That(End - Start, Is.InRange(0.2f, 0.5f), "빠르지만 눈에 보인다");
            for (float T = Start; T < End; T += 0.01f) Peak = Mathf.Max(Peak, (Curve.Evaluate(T + 0.01f) - Curve.Evaluate(T)) / 0.01f);
            Assert.That(Peak * Dash.MoveDistance, Is.InRange(25f, 45f), "최고 속도 m/s");
        }

        [Test]
        public void ArrowTip_EntersOnlyByHeadDepth()
        {
            Vector3 Tip = BodyStick.TipOnSurface(Vector3.zero, 0.14f, new Vector3(0f, 0f, -5f), Vector3.forward, 0.08f);
            Assert.AreEqual(-0.06f, Tip.z, 1e-4f, "표면(-0.14)에서 0.08m만 들어간다");

            Vector3 Missed = BodyStick.TipOnSurface(Vector3.zero, 0.14f, new Vector3(0.5f, 0f, -5f), Vector3.forward, 0.08f);
            Assert.Less(Missed.magnitude, 0.14f, "비껴간 화살도 몸에 꽂힌다");
        }

        [Test]
        public void Arrow_StaysThirtySeconds()
        {
            SerializedObject Arrow = new SerializedObject(Load<GameObject>("Assets/Prefabs/Weapons/PF_Projectile_Arrow.prefab").GetComponent<Projectile>());
            Assert.AreEqual(30f, Arrow.FindProperty("StickSeconds").floatValue, 1e-4f);
            Assert.IsTrue(Arrow.FindProperty("BodyStickConfig.bEnabled").boolValue);
            Assert.Greater(Arrow.FindProperty("BodyStickConfig.HeadDepth").floatValue, 0f);
        }

        [Test]
        public void Player_HasHealthPouch()
        {
            GameObject Player = Load<GameObject>("Assets/Prefabs/PF_Player.prefab");
            HealthPouch Pouch = Player.GetComponentInChildren<HealthPouch>(true);
            Assert.IsNotNull(Pouch, "오행주머니");
            Assert.AreEqual(Pouch, new SerializedObject(Player.GetComponent<Networking.NetworkPlayer>()).FindProperty("Pouch").objectReferenceValue);
        }

        [Test]
        public void HealthPouch_CordIsClothAndClipsByHealth()
        {
            GameObject Prefab = Load<GameObject>("Assets/Prefabs/PF_HealthPouch.prefab");
            MagicaCloth2.ClothSerializeData Cloth = Prefab.GetComponentInChildren<MagicaCloth2.MagicaCloth>(true).SerializeData;
            Assert.AreEqual(MagicaCloth2.ClothProcess.ClothType.BoneCloth, Cloth.clothType);
            Assert.AreEqual(2, Cloth.rootBones.Count);
            Assert.AreNotEqual(MagicaCloth2.InertiaConstraint.TeleportMode.None, Cloth.inertiaConstraint.teleportMode, "순간이동 때 끈이 튀지 않는다");

            SkinnedMeshRenderer Cord = Prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Assert.AreEqual(1f, Cord.sharedMaterial.GetFloat("_IsCord"));
            Assert.IsFalse(ShaderUtil.ShaderHasError(Cord.sharedMaterial.shader));
            foreach (Transform Bone in Cord.bones) Assert.IsNotNull(Bone, "끈 뼈");

            GameObject Instance = Object.Instantiate(Prefab);
            GameObject Owner = new GameObject("Owner");
            try
            {
                Transform View = Camera.main != null ? Camera.main.transform : Owner.transform;
                if (View != Owner.transform) Owner.transform.rotation = Quaternion.Euler(0f, View.eulerAngles.y + 180f, 0f);
                Instance.GetComponent<HealthPouch>().Bind(Owner.transform, 0.25f);
                MaterialPropertyBlock Block = new MaterialPropertyBlock();
                Instance.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(Block);
                Assert.AreEqual(0.25f, Block.GetFloat("_Fill"), 1e-4f, "체력 25%면 끈도 25%");
                Assert.Less(Vector3.Dot(Instance.transform.position, View.right), 0f, "카메라를 보고 서도 화면 왼쪽");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
                Object.DestroyImmediate(Owner);
            }
        }

        [TestCase("FinalBoss")]
        [TestCase("MiniBoss01")]
        [TestCase("MiniBoss02")]
        public void MarkSpark_IsTheElementSpark(string Boss)
        {
            GameObject Spark = Load<GameObject>("Assets/VFX/Enemy/PF_FX_ElementSpark.prefab");
            foreach (FEnemyOneShotCue OneShot in Load<EnemyFeedbackData>($"Assets/Data/Feedback/DA_EnemyFeedback_{Boss}.asset").OneShots)
            {
                if (OneShot.Cue != EEnemyCue.MarkHit) continue;
                Assert.AreEqual(Spark, OneShot.Entry.VfxPrefab);
                return;
            }

            Assert.Fail("MarkHit 항목이 없다");
        }

        [TestCase("L")]
        [TestCase("S")]
        public void WaterSplash_HasEveryLayerWithWaterMaterial(string Size)
        {
            GameObject Prefab = Load<GameObject>($"Assets/VFX/Player/PF_FX_WaterSplash_{Size}.prefab");
            ParticleSystemRenderer[] Layers = Prefab.GetComponentsInChildren<ParticleSystemRenderer>(true);
            Assert.AreEqual(4, Layers.Length, "방울·물 시트·물안개·물결 고리");
            foreach (ParticleSystemRenderer Layer in Layers)
            {
                Assert.IsNotNull(Layer.sharedMaterial, Layer.name);
                Assert.AreEqual("ProjectEXO/FX/WaterSplash", Layer.sharedMaterial.shader.name, Layer.name);
                Assert.IsNotNull(Layer.sharedMaterial.GetTexture("_MainTex"), Layer.name);
            }
        }
    }
}
