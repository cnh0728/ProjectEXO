using ProjectEXO.Combat.Data;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class WeaponStrategyTests
    {
        private sealed class FakeHost : IWeaponHost
        {
            public FPlayerCombatConfig Config { get; } = new FPlayerCombatConfig();
            public ItemStatSheet ItemStats { get; } = new ItemStatSheet();
            public float ComboGraceBonus => 0f;
            public Transform Root { get; }
            public float Stamina { get; set; } = 100f;
            public Transform MuzzleOrigin => null;
            public int LaunchCount;
            public Vector3 LastVelocity;
            public byte LastChargePercent;
            public uint LastInstanceId;
            public bool bDrained;
            private uint NextId = 1;

            public FakeHost(Transform InRoot)
            {
                Root = InRoot;
            }

            public bool TrySpendStamina(float Cost, float Time)
            {
                if (Stamina < Cost) return false;
                Stamina -= Cost;
                return true;
            }

            public void DrainStamina(float Time)
            {
                Stamina = 0f;
                bDrained = true;
            }

            public uint AllocateAttackInstanceId() => NextId++;

            public Vector3 ResolveAimDirection(Vector3 InputAim) => InputAim.sqrMagnitude > 0.0001f ? InputAim.normalized : Vector3.forward;

            public void LaunchProjectile(Projectile Prefab, Vector3 Origin, Vector3 Velocity, float Gravity, float Radius, float Lifetime, uint InstanceId, byte ChargePercent)
            {
                LaunchCount++;
                LastVelocity = Velocity;
                LastChargePercent = ChargePercent;
                LastInstanceId = InstanceId;
            }
        }

        private GameObject RootObject;
        private FakeHost Host;

        [SetUp]
        public void SetUp()
        {
            RootObject = new GameObject("WeaponStrategyTests_Root");
            Host = new FakeHost(RootObject.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(RootObject);
        }

        private static FCombatInput Press() => new FCombatInput { bAttack = true, bAttackHeld = true };
        private static FCombatInput Hold() => new FCombatInput { bAttackHeld = true };
        private static FCombatInput Release() => new FCombatInput { bAttackReleased = true };
        private static FCombatInput Nothing() => new FCombatInput();

        [Test]
        public void Melee_TapReleasedBeforeThreshold_StartsLightComboOne()
        {
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(new FMeleeWeaponConfig());
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            Assert.That(Strategy.TickIdle(0f, in In0).Kind, Is.EqualTo(EWeaponRequestKind.None));
            FCombatInput In1 = Release();
            FWeaponRequest Request = Strategy.TickIdle(0.1f, in In1);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.BeginAction));
            Assert.That(Request.Action.Skill, Is.EqualTo(EPlayerSkill.LightAttack));
            Assert.That(Request.Action.ComboIndex, Is.EqualTo(1));
            Assert.That(Request.Action.bMarkCondition, Is.False);
            Assert.That(Host.Stamina, Is.EqualTo(92f));
        }

        [Test]
        public void Melee_HeldPastThreshold_RequestsChargeWithoutSpendingStamina()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            Strategy.TickIdle(0f, in In0);
            FCombatInput In1 = Hold();
            FWeaponRequest Request = Strategy.TickIdle(Config.HeavyTapThreshold, in In1);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.BeginCharge));
            Assert.That(Host.Stamina, Is.EqualTo(100f));
            Assert.That(Strategy.bHasPendingInput, Is.False);
        }

        [Test]
        public void Melee_ReleaseAfterFullCharge_IsChargedHeavyWithMarkCondition()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            Strategy.TickIdle(0f, in In0);
            FCombatInput In1 = Hold();
            Strategy.TickIdle(Config.HeavyTapThreshold, in In1);
            Strategy.TickCharge(Config.HeavyChargeTime + 0.1f, in In1);
            Assert.That(Strategy.ChargeRatio, Is.EqualTo(1f));

            FCombatInput In2 = Release();
            FWeaponRequest Request = Strategy.TickCharge(Config.HeavyChargeTime + 0.2f, in In2);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.BeginAction));
            Assert.That(Request.Action.Skill, Is.EqualTo(EPlayerSkill.HeavyAttack));
            Assert.That(Request.Action.bMarkCondition, Is.True);
            Assert.That(Request.Action.ChargePercent, Is.EqualTo(100));
            Assert.That(Host.Stamina, Is.EqualTo(100f - Config.HeavyChargedStaminaCost));
        }

        [Test]
        public void Melee_ReleaseBeforeFullCharge_EndsChargeWithoutAttack()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            Strategy.TickIdle(0f, in In0);
            FCombatInput In1 = Hold();
            Strategy.TickIdle(Config.HeavyTapThreshold, in In1);
            FCombatInput In2 = Release();
            FWeaponRequest Request = Strategy.TickCharge(0.5f, in In2);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.EndCharge));
            Assert.That(Host.Stamina, Is.EqualTo(100f));
            Assert.That(Strategy.ChargeRatio, Is.EqualTo(0f));
        }

        [Test]
        public void Melee_ChargeMoveSpeedScale_ComesFromConfig()
        {
            MeleeWeaponStrategy Slow = new MeleeWeaponStrategy(new FMeleeWeaponConfig { ChargeMoveSpeedScale = 0.4f });
            MeleeWeaponStrategy Rooted = new MeleeWeaponStrategy(new FMeleeWeaponConfig { ChargeMoveSpeedScale = 0f });

            Assert.That(Slow.bCanMoveWhileCharging, Is.True);
            Assert.That(Slow.ChargeMoveSpeedScale, Is.EqualTo(0.4f));
            Assert.That(Rooted.bCanMoveWhileCharging, Is.False);
        }

        [Test]
        public void Melee_RepressWithinGrace_AdvancesCombo_AndAfterGraceResets()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FWeaponRequest First = Tap(Strategy, 0f);
            Assert.That(First.Action.ComboIndex, Is.EqualTo(1));
            Strategy.OnActionFinished(1f, in First.Action);

            FWeaponRequest Second = Tap(Strategy, 1f + Config.LightComboGrace * 0.5f);
            Assert.That(Second.Action.ComboIndex, Is.EqualTo(2));
            Strategy.OnActionFinished(2f, in Second.Action);

            FWeaponRequest Third = Tap(Strategy, 2f + Config.LightComboGrace + 0.1f);
            Assert.That(Third.Action.ComboIndex, Is.EqualTo(1), "유예가 지나면 1타로 돌아온다");
        }

        [Test]
        public void Melee_ThirdHit_IsFinalWithMarkCondition_AndNoGraceAfter()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FWeaponRequest First = Tap(Strategy, 0f);
            Strategy.OnActionFinished(1f, in First.Action);
            FWeaponRequest Second = Tap(Strategy, 1.1f);
            Strategy.OnActionFinished(2f, in Second.Action);
            FWeaponRequest Third = Tap(Strategy, 2.1f);

            Assert.That(Third.Action.ComboIndex, Is.EqualTo(3));
            Assert.That(Third.Action.bMarkCondition, Is.True);
            Assert.That(Third.Action.Recovery, Is.EqualTo(Config.LightFinalRecovery));

            Strategy.OnActionFinished(3f, in Third.Action);
            FWeaponRequest Fourth = Tap(Strategy, 3.1f);
            Assert.That(Fourth.Action.ComboIndex, Is.EqualTo(1), "3타 뒤에는 유예 없이 1타");
        }

        [Test]
        public void Melee_InsufficientStamina_NoRequest()
        {
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(new FMeleeWeaponConfig());
            Strategy.OnEquip(Host);
            Host.Stamina = 5f;

            FWeaponRequest Request = Tap(Strategy, 0f);
            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.None));
        }

        [Test]
        public void Melee_CancelPending_DropsPressAndCharge()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            Strategy.TickIdle(0f, in In0);
            Assert.That(Strategy.bHasPendingInput, Is.True);
            Strategy.CancelPending();
            Assert.That(Strategy.bHasPendingInput, Is.False);

            FCombatInput In1 = Release();
            Assert.That(Strategy.TickIdle(0.1f, in In1).Kind, Is.EqualTo(EWeaponRequestKind.None));
        }

        [Test]
        public void Melee_Policy_AllowsLockOnAndDodgeAttack()
        {
            IWeaponStrategy Strategy = new MeleeWeaponStrategy(new FMeleeWeaponConfig());
            Assert.That(Strategy.Type, Is.EqualTo(EWeaponType.Melee));
            Assert.That(Strategy.bAllowsLockOn, Is.True);
            Assert.That(Strategy.bAllowsDodgeAttack, Is.True);
            Assert.That(Strategy.bCanMoveWhileCharging, Is.True);
        }

        [Test]
        public void Ranged_Press_RequestsChargeAndSpendsStaminaUpFront()
        {
            FRangedWeaponConfig Config = new FRangedWeaponConfig();
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(Config, null);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            FWeaponRequest Request = Strategy.TickIdle(0f, in In0);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.BeginCharge));
            Assert.That(Host.Stamina, Is.EqualTo(100f - Config.StaminaCost));
        }

        [Test]
        public void Ranged_ImmediateRelease_UsesMinimumChargeRatio()
        {
            FRangedWeaponConfig Config = new FRangedWeaponConfig();
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(Config, null);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            In0.AimDirection = Vector3.forward;
            Strategy.TickIdle(0f, in In0);
            FCombatInput In1 = Release();
            In1.AimDirection = Vector3.forward;
            FWeaponRequest Request = Strategy.TickCharge(0.01f, in In1);

            Assert.That(Request.Kind, Is.EqualTo(EWeaponRequestKind.BeginAction));
            Assert.That(Request.Action.Skill, Is.EqualTo(EPlayerSkill.Ranged));
            Assert.That(Request.Action.bUsesWeaponTrace, Is.False);
            Assert.That(Host.LaunchCount, Is.EqualTo(1));
            Assert.That(Host.LastChargePercent, Is.EqualTo(Mathf.RoundToInt(Config.MinChargeRatio * 100f)));
            float ExpectedSpeed = Mathf.Lerp(Config.MinSpeed, Config.MaxSpeed, Config.MinChargeRatio);
            Assert.That(Host.LastVelocity.magnitude, Is.EqualTo(ExpectedSpeed).Within(0.001f));
        }

        [Test]
        public void Ranged_FullHold_UsesMaxSpeedAndHundredPercent()
        {
            FRangedWeaponConfig Config = new FRangedWeaponConfig();
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(Config, null);
            Strategy.OnEquip(Host);

            FCombatInput In0 = Press();
            In0.AimDirection = Vector3.forward;
            Strategy.TickIdle(0f, in In0);
            FCombatInput Held = Hold();
            Held.AimDirection = Vector3.forward;
            Strategy.TickCharge(Config.FullChargeTime, in Held);
            Assert.That(Strategy.ChargeRatio, Is.EqualTo(1f));

            FCombatInput In1 = Release();
            In1.AimDirection = Vector3.forward;
            FWeaponRequest Request = Strategy.TickCharge(Config.FullChargeTime + 0.5f, in In1);

            Assert.That(Request.Action.ChargePercent, Is.EqualTo(100));
            Assert.That(Host.LastVelocity.magnitude, Is.EqualTo(Config.MaxSpeed).Within(0.001f));
            Assert.That(Strategy.ChargeRatio, Is.EqualTo(0f), "발사 후에는 충전 비율 0");
        }

        [Test]
        public void Ranged_ReleaseWithAimPoint_FiresFromOriginTowardAimPoint()
        {
            FRangedWeaponConfig Config = new FRangedWeaponConfig();
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(Config, null);
            Strategy.OnEquip(Host);
            Vector3 AimPoint = new Vector3(3f, 2f, 12f);

            FCombatInput In0 = Press();
            In0.AimDirection = Vector3.forward;
            Strategy.TickIdle(0f, in In0);
            FCombatInput In1 = Release();
            In1.AimDirection = Vector3.forward;
            In1.bHasAimPoint = true;
            In1.AimPoint = AimPoint;
            Strategy.TickCharge(0.5f, in In1);

            Vector3 Origin = RootObject.transform.position + Vector3.up * Config.LaunchHeight;
            Vector3 Expected = (AimPoint - Origin).normalized;
            Assert.That(Vector3.Angle(Host.LastVelocity, Expected), Is.LessThan(0.01f));
        }

        [Test]
        public void Ranged_AimSway_NoneUntilFullPlusDelay_ThenRampsToAmplitude()
        {
            FRangedWeaponConfig Config = new FRangedWeaponConfig();
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(Config, null);
            Strategy.OnEquip(Host);
            FCombatInput In0 = Press();
            Strategy.TickIdle(0f, in In0);

            float SwayStart = Config.FullChargeTime + Config.AimSwayDelayAfterFull;
            Assert.That(Strategy.TryGetAimSway(Config.FullChargeTime, out float _, out float _), Is.False, "완충 순간에는 흔들리지 않는다");
            Assert.That(Strategy.TryGetAimSway(SwayStart - 0.01f, out float _, out float _), Is.False, "완충 후 지연 전에는 흔들리지 않는다");
            Assert.That(Strategy.TryGetAimSway(SwayStart + Config.AimSwayRampTime * 0.5f, out float Half, out float Freq), Is.True);
            Assert.That(Half, Is.EqualTo(Config.AimSwayAmplitudeDegrees * 0.5f).Within(0.001f));
            Assert.That(Freq, Is.EqualTo(Config.AimSwayFrequency));
            Strategy.TryGetAimSway(SwayStart + Config.AimSwayRampTime * 3f, out float Full, out float _);
            Assert.That(Full, Is.EqualTo(Config.AimSwayAmplitudeDegrees).Within(0.001f));
        }

        [Test]
        public void ChargeDefense_RangedAllowsParryDodge_MeleeDoesNot()
        {
            RangedWeaponStrategy Ranged = new RangedWeaponStrategy(new FRangedWeaponConfig(), null);
            MeleeWeaponStrategy Melee = new MeleeWeaponStrategy(new FMeleeWeaponConfig());
            Assert.That(Ranged.bCanParryWhileCharging && Ranged.bCanDodgeWhileCharging, Is.True);
            Assert.That(Melee.bCanParryWhileCharging || Melee.bCanDodgeWhileCharging, Is.False);
            Assert.That(Ranged.ChargeCue, Is.EqualTo(EFeedbackCue.BowDraw));
        }

        [Test]
        public void Melee_ChainCancel_OnlyNonFinalLightHits_UseDataDelay()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig { LightComboCancelDelay = 0.12f };
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FActionSpec First = Tap(Strategy, 0f).Action;
            Assert.That(First.bCanChainCancel, Is.True);
            Assert.That(First.ChainCancelDelay, Is.EqualTo(0.12f));
            Strategy.OnActionFinished(1f, in First);
            FActionSpec Second = Tap(Strategy, 1.1f).Action;
            Assert.That(Second.ComboIndex, Is.EqualTo(2));
            Assert.That(Second.bCanChainCancel, Is.True);
            Strategy.OnActionFinished(2f, in Second);
            FActionSpec Third = Tap(Strategy, 2.1f).Action;
            Assert.That(Third.ComboIndex, Is.EqualTo(3));
            Assert.That(Third.bCanChainCancel, Is.False, "마지막 타는 후딜 캔슬로 1타에 이어지지 않는다");
        }

        [Test]
        public void Melee_ChainCancel_NegativeDelay_Disabled()
        {
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(new FMeleeWeaponConfig { LightComboCancelDelay = -1f });
            Strategy.OnEquip(Host);
            Assert.That(Tap(Strategy, 0f).Action.bCanChainCancel, Is.False);
        }

        [Test]
        public void Melee_ChainCancel_FinishMidRecoveryThenTap_AdvancesCombo()
        {
            FMeleeWeaponConfig Config = new FMeleeWeaponConfig();
            MeleeWeaponStrategy Strategy = new MeleeWeaponStrategy(Config);
            Strategy.OnEquip(Host);

            FActionSpec First = Tap(Strategy, 0f).Action;
            float CancelTime = First.Windup + First.Active + First.ChainCancelDelay;
            Assert.That(CancelTime, Is.LessThan(First.TotalDuration), "캔슬 시점이 후딜 끝보다 앞서야 빨라진다");
            Strategy.OnActionFinished(CancelTime, in First);
            Assert.That(Tap(Strategy, CancelTime).Action.ComboIndex, Is.EqualTo(2));
        }

        [Test]
        public void ParryCancel_Defaults_RecoveryOn_DuringAttackOff()
        {
            RangedWeaponStrategy Ranged = new RangedWeaponStrategy(new FRangedWeaponConfig(), null);
            MeleeWeaponStrategy Melee = new MeleeWeaponStrategy(new FMeleeWeaponConfig());
            Assert.That(Melee.bCanParryCancelInRecovery && Ranged.bCanParryCancelInRecovery, Is.True);
            Assert.That(Melee.bCanParryCancelDuringAttack || Ranged.bCanParryCancelDuringAttack, Is.False);
        }

        [Test]
        public void ParryCancel_FlagsComeFromWeaponData()
        {
            FMeleeWeaponConfig MeleeConfig = new FMeleeWeaponConfig { bCanParryCancelInRecovery = false, bCanParryCancelDuringAttack = true };
            MeleeWeaponStrategy Melee = new MeleeWeaponStrategy(MeleeConfig);
            Assert.That(Melee.bCanParryCancelInRecovery, Is.False);
            Assert.That(Melee.bCanParryCancelDuringAttack, Is.True);
        }

        [Test]
        public void CounterMultiplier_BowAnswersWeakerValue_MeleeDefersToPlayerConfig()
        {
            GameObject BowObject = new GameObject("Bow");
            GameObject SwordObject = new GameObject("Sword");
            try
            {
                RangedWeaponDefinition Bow = BowObject.AddComponent<RangedWeaponDefinition>();
                RangedWeaponData BowData = ScriptableObject.CreateInstance<RangedWeaponData>();
                SerializedObject BowSo = new SerializedObject(Bow);
                BowSo.FindProperty("Data").objectReferenceValue = BowData;
                BowSo.ApplyModifiedPropertiesWithoutUndo();

                MeleeWeaponDefinition Sword = SwordObject.AddComponent<MeleeWeaponDefinition>();
                MeleeWeaponData SwordData = ScriptableObject.CreateInstance<MeleeWeaponData>();
                SerializedObject SwordSo = new SerializedObject(Sword);
                SwordSo.FindProperty("Data").objectReferenceValue = SwordData;
                SwordSo.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(Bow.TryResolveMotionMultiplier(EPlayerSkill.Counter, 0, true, 0, out float BowCounter), Is.True);
                Assert.That(BowCounter, Is.EqualTo(BowData.Config.CounterMultiplier));
                Assert.That(BowCounter, Is.LessThan(new FPlayerCombatConfig().CounterMultiplier), "활 반격은 검(플레이어 기본) 반격보다 약하다");
                Assert.That(Sword.TryResolveMotionMultiplier(EPlayerSkill.Counter, 0, true, 0, out float _), Is.False, "검은 플레이어 설정 반격 배율을 그대로 쓴다");
                Object.DestroyImmediate(BowData);
                Object.DestroyImmediate(SwordData);
            }
            finally
            {
                Object.DestroyImmediate(BowObject);
                Object.DestroyImmediate(SwordObject);
            }
        }

        [Test]
        public void Ranged_Policy_DisallowsLockOn_AllowsDodgeAttackAndMoveWhileCharging()
        {
            IWeaponStrategy Strategy = new RangedWeaponStrategy(new FRangedWeaponConfig(), null);
            Assert.That(Strategy.Type, Is.EqualTo(EWeaponType.Ranged));
            Assert.That(Strategy.bAllowsLockOn, Is.False);
            Assert.That(Strategy.bAllowsDodgeAttack, Is.True);
            Assert.That(Strategy.bCanMoveWhileCharging, Is.True);
            Assert.That(Strategy.bFacesAimWhileCharging, Is.True);
        }

        [Test]
        public void Ranged_InsufficientStamina_NoCharge()
        {
            RangedWeaponStrategy Strategy = new RangedWeaponStrategy(new FRangedWeaponConfig(), null);
            Strategy.OnEquip(Host);
            Host.Stamina = 1f;

            FCombatInput In0 = Press();
            Assert.That(Strategy.TickIdle(0f, in In0).Kind, Is.EqualTo(EWeaponRequestKind.None));
            Assert.That(Host.LaunchCount, Is.EqualTo(0));
        }

        private static FWeaponRequest Tap(MeleeWeaponStrategy Strategy, float Time)
        {
            FCombatInput In0 = Press();
            Strategy.TickIdle(Time, in In0);
            FCombatInput In1 = Release();
            return Strategy.TickIdle(Time + 0.05f, in In1);
        }
    }
}
