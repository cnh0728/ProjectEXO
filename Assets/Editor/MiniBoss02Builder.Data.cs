using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    // 미니보스 2 데이터: 기획 6-3·6-4 값 + 2026-12-01 개발자 승인 임시값 (Design/Gameplay/MiniBoss02/04_Stage4_Data_Prefab.md 임시값 표).
    public static partial class MiniBoss02Builder
    {
        public const int P01 = 0, P02 = 1, P03 = 2, P04 = 3, P05 = 4, P06 = 5, P07 = 6, M01 = 7, ChaseMid = 8, ChaseFar = 9;
        private const float AttackPower = 30f;
        private const float P03HitDamage = 16f;

        private static BoneChainMotionData EnsureMotion(string Path, System.Action<BoneChainMotionData> Fill)
        {
            BoneChainMotionData Data = AssetDatabase.LoadAssetAtPath<BoneChainMotionData>(Path);
            if (Data != null)
            {
                return Data;
            }

            Data = ScriptableObject.CreateInstance<BoneChainMotionData>();
            Fill(Data);
            AssetDatabase.CreateAsset(Data, Path);
            return Data;
        }

        public static AnimationCurve Keys(params float[] TimeValue)
        {
            Keyframe[] Frames = new Keyframe[TimeValue.Length / 2];
            for (int I = 0; I < Frames.Length; I++)
            {
                Frames[I] = new Keyframe(TimeValue[I * 2], TimeValue[I * 2 + 1]);
            }

            AnimationCurve Curve = new AnimationCurve(Frames);
            for (int I = 0; I < Frames.Length; I++)
            {
                AnimationUtility.SetKeyLeftTangentMode(Curve, I, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(Curve, I, AnimationUtility.TangentMode.Linear);
            }

            return Curve;
        }

        private static FChainBodyFollowConfig Follow(float HeadTilt, float HeadTurn, float HeadLead, float SpineLean, float SpineLeanLow, float SpineLead)
        {
            return new FChainBodyFollowConfig { HeadTilt = HeadTilt, HeadTurn = HeadTurn, HeadLead = HeadLead, SpineLean = SpineLean, SpineLeanLow = SpineLeanLow, SpineLead = SpineLead };
        }

        // 시각용 임시값 (기획에 없음, 2026-12-12 개발자 승인)
        public const float AttackWaveAmplitude = 8f;
        public const float AttackWaveSpeed = 2.5f;

        // 공격 움직임 공통값. 채찍 느낌: 본당 시간 지연(TimeLag)으로 뿌리의 꺾임이 끝으로 전해지고, 처짐은 작게 (2026-12-01 개발자 승인).
        private static void ResetAttackMotion(BoneChainMotionData D, float Duration)
        {
            D.Duration = Duration;
            D.bLoop = false;
            D.BlendSeconds = 0.15f;
            D.Bank = AnimationCurve.Constant(0f, Duration, 0f);
            D.Lift = AnimationCurve.Constant(0f, Duration, 10f);
            D.AngleLag = AnimationCurve.Constant(0f, Duration, 0f);
            D.Droop = AnimationCurve.Constant(0f, Duration, 0.5f);
            D.TimeLag = AnimationCurve.Constant(0f, Duration, 0.025f);
        }

        // 회전각 180 = 등 뒤로 늘어뜨림. 공격 곡선의 시간은 공격 시작부터 (예고 → 판정 → 빈틈 순서와 맞춤).
        // 빠르게 돈 뒤 살짝 넘쳤다 돌아오는 키(오버슈트)가 끝까지 물결로 전해져 채찍처럼 보인다.
        // 지연은 빠른 회전 구간에서 줄인다 — 회전 속도 × 지연만큼 말리기 때문 (뿌리~끝 45~55° 목표). 말림은 LagProfile로 뿌리~중간에 몰아 끝이 갈고리가 되지 않게 한다.
        public static void FillWalk(BoneChainMotionData D)
        {
            D.Duration = 1.2f;
            D.bLoop = true;
            D.BlendSeconds = 0.15f;
            D.Angle = Keys(0f, 168f, 0.6f, 192f, 1.2f, 168f);
            D.Bank = AnimationCurve.Constant(0f, 1.2f, 0f);
            D.Lift = AnimationCurve.Constant(0f, 1.2f, -40f);
            D.AngleLag = AnimationCurve.Constant(0f, 1.2f, 0f);
            D.Droop = AnimationCurve.Constant(0f, 1.2f, 3f);
            D.SlackDroop = 6f;
            D.TautSpeed = 200f;
            D.TimeLag = AnimationCurve.Constant(0f, 1.2f, 0.06f);
            SangmoRopeBuilder.ApplyArcWave(D, SangmoRopeBuilder.CalmWaveAmplitude, SangmoRopeBuilder.CalmWaveSpeed);
        }

        public static void FillSide(BoneChainMotionData D)
        {
            ResetAttackMotion(D, 3.8f);
            D.Angle = Keys(0f, 180f, 0.35f, 80f, 0.6f, 90f, 3.0f, 1170f, 3.8f, 1260f);
            D.Bank = Keys(0f, 0f, 0.6f, 35f, 1.35f, 35f, 1.45f, -35f, 2.15f, -35f, 2.25f, 35f, 3.0f, 35f, 3.8f, 0f);
            // 기운 원의 낮은 쪽만 사람 높이로 내려온다 — 더 내리면 낮은 쪽 끝이 지면을 뚫는다 (DEC-143)
            D.Lift = Keys(0f, 10f, 0.6f, -12f, 3.0f, -12f, 3.8f, 10f);
            D.TimeLag = Keys(0f, 0.03f, 0.6f, 0.03f, 0.8f, 0.014f, 3.0f, 0.014f, 3.2f, 0.03f, 3.8f, 0.03f);
            D.Follow = Follow(20f, 20f, 35f, 12f, 15f, 20f);
            D.SlackDroop = 9f;
            D.TautSpeed = 240f;
            SangmoRopeBuilder.ApplyArcWave(D, AttackWaveAmplitude, AttackWaveSpeed);
        }

        public static void FillLow(BoneChainMotionData D)
        {
            ResetAttackMotion(D, 3.1f);
            D.Angle = Keys(0f, 180f, 0.6f, 180f, 2.2f, 900f, 3.1f, 900f);
            // 끈이 4.5m라 앉은 자세(앵커 1.3m)에서 −15°면 끝이 지면에 닿는다 (DEC-143)
            D.Lift = Keys(0f, 10f, 0.4f, -14f, 0.6f, -10f, 2.2f, -10f, 2.6f, 15f, 3.1f, 10f);
            D.Droop = AnimationCurve.Constant(0f, 3.1f, 0.3f);
            D.TimeLag = Keys(0f, 0.03f, 0.6f, 0.03f, 0.8f, 0.014f, 2.2f, 0.014f, 2.4f, 0.035f, 3.1f, 0.035f);
            // 앉은 자세는 앵커가 1.3m라 상체까지 기울이면 끈이 지면을 뚫는다
            D.Follow = Follow(12f, 15f, 35f, 3f, 0f, 20f);
            D.SlackDroop = 9f;
            D.TautSpeed = 240f;
            SangmoRopeBuilder.ApplyArcWave(D, AttackWaveAmplitude, AttackWaveSpeed);
        }

        public static void FillSpin(BoneChainMotionData D)
        {
            ResetAttackMotion(D, 3.5f);
            D.Angle = Keys(0f, 180f, 0.4f, 180f, 2.65f, 1800f, 2.85f, 1830f, 3.15f, 1795f, 3.5f, 1800f);
            // 판정 창 동안 앵커가 2.2~3.0m라 이 각이어야 끝이 사람 높이에 들고 지면 위에 남는다 (DEC-143)
            D.Lift = Keys(0f, 10f, 0.4f, -42f, 2.65f, -42f, 3.05f, 10f);
            D.TimeLag = Keys(0f, 0.03f, 0.4f, 0.03f, 0.6f, 0.01f, 2.65f, 0.01f, 2.8f, 0.035f, 3.5f, 0.035f);
            D.Follow = Follow(14f, 0f, 30f, 10f, 8f, 20f);
            D.SlackDroop = 9f;
            D.TautSpeed = 240f;
            SangmoRopeBuilder.ApplyArcWave(D, AttackWaveAmplitude, AttackWaveSpeed);
        }

        public static void FillJump(BoneChainMotionData D)
        {
            ResetAttackMotion(D, 2.6f);
            // 판정은 착지 순간(기획 "착지 순간 회피")이라 착지까지 계속 돌고, 착지 앵커(3.4~4.8m)에서 끈이 사람 높이로 내려온다 (DEC-144)
            D.Angle = Keys(0f, 180f, 0.6f, 180f, 2.35f, 1440f, 2.45f, 1465f, 2.6f, 1440f);
            D.Bank = Keys(0f, 0f, 0.6f, 0f, 1.1f, 60f, 1.6f, 0f);
            D.Lift = Keys(0f, 20f, 1.6f, 20f, 1.95f, -32f, 2.35f, -32f, 2.6f, 10f);
            D.TimeLag = Keys(0f, 0.03f, 0.6f, 0.03f, 0.75f, 0.01f, 2.35f, 0.01f, 2.5f, 0.035f, 2.6f, 0.035f);
            D.Follow = Follow(16f, 0f, 30f, 8f, 10f, 20f);
            D.SlackDroop = 9f;
            D.TautSpeed = 240f;
            SangmoRopeBuilder.ApplyArcWave(D, AttackWaveAmplitude, AttackWaveSpeed);
        }

        private static void EnsureMotions(out BoneChainMotionData Walk, out BoneChainMotionData Side, out BoneChainMotionData Low, out BoneChainMotionData Spin, out BoneChainMotionData Jump)
        {
            Walk = EnsureMotion(WalkMotionPath, FillWalk);
            Side = EnsureMotion(SideMotionPath, FillSide);
            Low = EnsureMotion(LowMotionPath, FillLow);
            Spin = EnsureMotion(SpinMotionPath, FillSpin);
            Jump = EnsureMotion(JumpMotionPath, FillJump);
        }

        private static FEnemyAttackDefinition Attack(string Name, string Trigger, string ClipName, float Windup, float Active, float Recovery, float DamageRatio)
        {
            return new FEnemyAttackDefinition
            {
                Name = Name,
                AnimatorTrigger = Trigger,
                Clip = LoadClip(ClipName),
                Windup = Windup,
                Active = Active,
                Recovery = Recovery,
                Damage = AttackPower * DamageRatio,
                Weight = 0f,
                HitInterval = 0f,
            };
        }

        private static FBossBandWeight[] Bands(params float[] MinMaxWeight)
        {
            FBossBandWeight[] Result = new FBossBandWeight[MinMaxWeight.Length / 3];
            for (int I = 0; I < Result.Length; I++)
            {
                Result[I] = new FBossBandWeight(MinMaxWeight[I * 3], MinMaxWeight[I * 3 + 1], MinMaxWeight[I * 3 + 2]);
            }

            return Result;
        }

        private static void MakeSangmo(FEnemyAttackDefinition A, BoneChainMotionData Motion, params FEnemyChainPart[] Parts)
        {
            A.HitShape = EEnemyHitShape.Chain;
            A.ChainParts = Parts;
            A.ContactCooldown = 1f;
            A.bParryable = false;
            A.bGuardable = false;
            A.bGuardBlocksFirstContact = true;
            A.ChainMotion = Motion;
        }

        private static FEnemyAttackDefinition[] BuildAttacks(BoneChainMotionData Side, BoneChainMotionData Low, BoneChainMotionData Spin, BoneChainMotionData Jump)
        {
            FEnemyAttackDefinition[] A = new FEnemyAttackDefinition[10];

            A[P01] = Attack("MB2_P01 좌우 상모돌리기", "MB2_SideSangmo", "A_Hero_DualBlade_Idle", 0.6f, 0.8f, 0.8f, 0.6f);
            MakeSangmo(A[P01], Side, new FEnemyChainPart { Chain = 0, Damage = AttackPower * 0.6f });
            A[P01].HitCount = 3;
            A[P01].HitParryable = new[] { false, false, true };
            A[P01].BandWeights = Bands(0f, 2.5f, 20f);
            A[P01].Range = 2.5f;

            A[P02] = Attack("MB2_P02 앉아 상모돌리기", "MB2_LowSangmo", "A_Hero_DualBlade_Avoid_Down", 0.6f, 1.6f, 0.9f, 0.7f);
            MakeSangmo(A[P02], Low, new FEnemyChainPart { Chain = 0, Damage = AttackPower * 0.7f });
            A[P02].BandWeights = Bands(0f, 2.5f, 15f);
            A[P02].Range = 2.5f;

            // 끈이 같은 자리를 약 0.5초마다 지나가 1초 쿨타임이면 한 번 걸러 안 맞는다. 피해를 나눠 최대 피해 48은 기획과 같게 둔다 (DEC-145)
            A[P03] = Attack("MB2_P03 돌며 상모돌리기", "MB2_SpinSangmo", "A_MB2_SpinSangmo", 0.4f, 2.25f, 0.85f, P03HitDamage / AttackPower);
            MakeSangmo(A[P03], Spin, new FEnemyChainPart { Chain = 0, Damage = P03HitDamage });
            A[P03].ContactCooldown = 0.45f;
            A[P03].Knockback = 1f;
            A[P03].BandWeights = Bands(0f, 2.5f, 15f, 2.5f, 6f, 35f);
            A[P03].Range = 6f;
            A[P03].MoveCurve = Keys(0.4f, 0f, 2.65f, 1f);
            A[P03].bMoveToTarget = true;
            A[P03].MoveTargetGap = 1f;
            A[P03].MoveDistance = 3f;

            // 판정 창 = 임시 점프 클립의 착지~웅크림. 전체 2.6초는 그대로라 클립 속도가 같다 (DEC-144)
            A[P04] = Attack("MB2_P04 점프 상모돌리기", "MB2_JumpSangmo", "A_Hero_DualBlade_Jump", 1.95f, 0.4f, 0.25f, 1.2f);
            MakeSangmo(A[P04], Jump,
                new FEnemyChainPart { Chain = 0, Damage = AttackPower * 1.2f },
                new FEnemyChainPart { Chain = 1, Damage = AttackPower * 1.5f },
                new FEnemyChainPart { Chain = 2, Damage = AttackPower * 1.5f });
            A[P04].Knockback = 2f;
            A[P04].MinPhase = 1;
            A[P04].MinRange = 2.5f;
            A[P04].Range = 6f;
            A[P04].BandWeights = Bands(2.5f, 6f, 15f);
            A[P04].MoveCurve = Keys(0.6f, 0f, 1.6f, 1f);
            A[P04].bMoveToTarget = true;
            A[P04].MoveTargetGap = 1f;
            A[P04].MoveDistance = 5f;

            A[P05] = Attack("MB2_P05 소고 내려치기", "MB2_SogoSlam", "A_MB2_SogoSlam", 0.9f, 0.2f, 1.0f, 1.5f);
            A[P05].Knockback = 1f;
            A[P05].BandWeights = Bands(0f, 2.5f, 20f);
            A[P05].Range = 2.5f;

            A[P06] = Attack("MB2_P06 소고 2연타", "MB2_SogoDouble", "A_Hero_DualBlade_Combo_03", 0.6f, 0.2f, 0.8f, 0.8f);
            A[P06].HitCount = 2;
            A[P06].HitInterval = 0.4f;
            A[P06].BandWeights = Bands(0f, 2.5f, 15f);
            A[P06].Range = 2.5f;

            A[P07] = Attack("MB2_P07 점프 후 소고 휘두르기", "MB2_JumpSogo", "A_MB2_JumpSogo", 0.7f, 0.25f, 1.0f, 1.3f);
            A[P07].Knockback = 1f;
            A[P07].BandWeights = Bands(2.5f, 6f, 35f);
            A[P07].MinRange = 2.5f;
            A[P07].Range = 6f;
            A[P07].MoveCurve = Keys(0.1f, 0f, 0.7f, 1f);
            A[P07].bMoveToTarget = true;
            A[P07].MoveTargetGap = 1.5f;
            A[P07].MoveDistance = 5f;

            A[M01] = Attack("MB2_M01 물러나기", "MB2_Retreat", "A_Hero_DualBlade_Step_Back2", 0.15f, 0.5f, 0.2f, 0f);
            A[M01].Kind = EBossActionKind.Retreat;
            A[M01].LungeDistance = 3f;
            A[M01].BandWeights = Bands(0f, 2.5f, 15f);
            A[M01].Range = 999f;

            A[ChaseMid] = new FEnemyAttackDefinition { Name = "MB2_추적 (중거리)", AnimatorTrigger = "", Kind = EBossActionKind.Approach, ApproachRange = 2.5f, ApproachTimeout = 3f, BandWeights = Bands(2.5f, 6f, 15f), Weight = 0f, Damage = 0f, Windup = 0f, Active = 0f, Recovery = 0f, Range = 999f };
            A[ChaseFar] = new FEnemyAttackDefinition { Name = "MB2_추적 (원거리)", AnimatorTrigger = "", Kind = EBossActionKind.Approach, ApproachRange = 6f, ApproachTimeout = 6f, BandWeights = Bands(6f, 999f, 100f), Weight = 0f, Damage = 0f, Windup = 0f, Active = 0f, Recovery = 0f, Range = 999f };

            // 같은 행동 두 번 금지 + 점프 상모 직후 점프 소고 금지 (기획 6-3)
            for (int I = 0; I <= P07; I++)
            {
                A[I].BlocksNext = I == P04 ? new[] { P04, P07 } : new[] { I };
            }

            return A;
        }

        private static EnemyCombatData EnsureCombatData(BoneChainMotionData Idle, BoneChainMotionData Walk, BoneChainMotionData[] AttackMotions)
        {
            EnemyCombatData Existing = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath);
            if (Existing != null)
            {
                return Existing;
            }

            // 미니보스 1 데이터 복사: 태세 표·그로기·가드 불가 예고 이미지·약점 표시 값을 그대로 쓴다
            AssetDatabase.CopyAsset(MiniBoss01DataPath, DataPath);
            EnemyCombatData Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(DataPath);
            FEnemyCombatConfig C = Data.Config;

            C.MaxHealth = 12000f;
            C.MaxPosture = 100f;
            C.MoveSpeed = 4.5f;
            C.StopDistance = 1.5f;
            C.BodyHeight = 4.5f;
            C.bKnockbackImmune = true;
            C.ParriedStaggerDuration = 0f;
            C.bHiddenBeforeFight = false;
            C.UnparryableWarningHeight = 2.9f;
            C.WeakPoint.Bones = new[] { HumanBodyBones.Neck };
            C.BossHitReaction.bEnabled = false;
            C.Spirit = new FEnemySpiritConfig();
            C.ChainMotionPreFight = Idle;
            C.ChainMotionDefault = Walk;

            FBossRuleConfig B = C.Boss;
            B.AttackIntervalMin = 0.7f;
            B.AttackIntervalMax = 1.2f;
            B.RepeatWeightScale = 0.5f;
            B.BackHitArcDegrees = 120f;
            B.WalkWithinRange = 6f;
            B.WalkSpeed = 2f;
            B.EntryLungeChance = 0f;
            B.bWaitsForEngage = true;
            B.EngageRadius = 0f;
            B.bEngageRequiresAllPlayers = true;
            B.bLocksPlayersInArena = true;
            B.bNoRespawnAfterKill = true;
            B.EndingDelaySeconds = 0f;
            B.Phases = new[]
            {
                new FBossPhaseConfig { HealthRatioThreshold = 0.6f, TransitionDuration = 2f, AttackPowerMultiplier = 1.3f, FirstAttackIndex = P04, FirstAttackMaxWait = 3f, AttackIntervalMin = 0.4f, AttackIntervalMax = 0.8f },
            };
            B.Summon = new FBossSummonConfig();
            B.RuleSet = EBossRuleSet.MiniBoss02;

            C.Attacks = BuildAttacks(AttackMotions[0], AttackMotions[1], AttackMotions[2], AttackMotions[3]);
            EditorUtility.SetDirty(Data);
            return Data;
        }

        private static readonly string[] ClipFolders = { "Assets/Art/Animation/MiniBoss_02/Clips", "Assets/Art/Animation/Hero" };

        private static AnimationClip LoadClip(string Name)
        {
            foreach (string Guid in AssetDatabase.FindAssets(Name, ClipFolders))
            {
                string Path = AssetDatabase.GUIDToAssetPath(Guid);
                if (System.IO.Path.GetFileNameWithoutExtension(Path) != Name)
                {
                    continue;
                }

                foreach (Object Item in AssetDatabase.LoadAllAssetsAtPath(Path))
                {
                    if (Item is AnimationClip Clip && !Clip.name.StartsWith("__preview__"))
                    {
                        return Clip;
                    }
                }
            }

            Debug.LogError($"[{nameof(MiniBoss02Builder)}] 클립을 찾지 못했습니다: {Name}");
            return null;
        }
    }
}
