using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FEnemyAttackDefinition : IBossAttackOption, IBossComboOption
    {
        [Tooltip("연속 행동 단계 (Boss.Combo). 미니보스 1: 0 = 연격, 1 = 근거리, 2 = 돌진. -1 = 연속 행동에 쓰지 않음.")]
        public int ComboStage = -1;
        int IBossComboOption.ComboStage => ComboStage;
        [Tooltip("예비 동작(첫 판정 전) 동안 타겟 쪽으로 돈다(RotationSpeedDegrees). 판정·빈틈 동안은 방향 고정 (미니보스 1 근거리).")]
        public bool bTurnsDuringWindup = false;

        [Tooltip("전투 첫 공격 후보에서 뺀다 (미니보스 1 돌진 계열).")]
        public bool bExcludedFromFirstAttack = false;
        [Tooltip("이 페이즈부터 후보가 된다. 0 = 처음부터, 1 = 두 번째 페이즈부터.")]
        public int MinPhase = 0;
        bool IBossAttackOption.bExcludedFromFirstAttack => bExcludedFromFirstAttack;
        int IBossAttackOption.MinPhase => MinPhase;

        [Tooltip("이 거리보다 가까우면 후보에서 뺀다(m). 돌진 계열 4.")]
        public float MinRange = 0f;
        [Tooltip("일반몹 공격 선택 가중치. 0이면 후보에서 뺀다.")]
        public float Weight = 1f;
        float IMobAttackOption.MinRange => MinRange;
        float IMobAttackOption.MaxRange => Range;
        float IMobAttackOption.Weight => Weight;

        [Tooltip("보스 행동 종류. 물러나기 = 판정 없이 정해진 방향으로 LungeDistance만큼 이동, 다가가기 = 재생 없이 ApproachRange 안까지 이동 후 다시 고름.")]
        public EBossActionKind Kind = EBossActionKind.Attack;
        [Tooltip("이 행동이 끝나면 배열의 다음 항목을 간격 없이 같은 타겟에게 이어서 쓴다 (연격 4·5타 변형, 돌진 뒤 휘두르기). 다음 항목은 가중치 0으로 둔다.")]
        public bool bChainsToNext = false;
        [Tooltip("다가가기: 타겟이 이 거리(m) 안에 들어오면 다시 고른다.")]
        public float ApproachRange = 0f;
        [Tooltip("다가가기: 이 시간(초) 안에 ApproachRange에 못 들어오면 포기하고 지금 거리에서 다시 고른다. 0 = 제한 없음.")]
        public float ApproachTimeout = 0f;
        [Tooltip("보스: 거리 구간별 가중치. 비어 있으면 MinRange~Range·Weight를 쓴다. 첫 번째로 맞는 구간의 가중치를 쓴다.")]
        public FBossBandWeight[] BandWeights = Array.Empty<FBossBandWeight>();
        EBossActionKind IBossAttackOption.Kind => Kind;
        bool IBossAttackOption.bChainsToNext => bChainsToNext;
        float IBossAttackOption.ApproachRange => ApproachRange;
        float IBossAttackOption.ApproachTimeout => ApproachTimeout;
        System.Collections.Generic.IReadOnlyList<FBossBandWeight> IBossAttackOption.BandWeights => BandWeights;
        public bool bDealsDamage => Kind == EBossActionKind.Attack;

        [Tooltip("근접 판정 모양. Weapon = 무기 궤적(기존). Circle = 적 중심 원(반지름을 크게 하면 경기장 전체), Cone = 정면 부채꼴, Box = 정면 직사각형. 판정 구간(Active) 동안 매 프레임 검사하고 타마다 한 번만 맞는다.")]
        public EEnemyHitShape HitShape = EEnemyHitShape.Weapon;
        [Tooltip("Circle·Cone 반지름(m).")]
        public float ShapeRadius = 0f;
        [Tooltip("Cone 전체 각도(도).")]
        public float ShapeAngle = 90f;
        [Tooltip("Box 정면 길이(m).")]
        public float ShapeLength = 0f;
        [Tooltip("Box 폭(m).")]
        public float ShapeWidth = 0f;
        [Tooltip("투사체가 플레이어를 꿰뚫고 계속 날아간다 (경로 위 모두 맞음). 벽·기둥에는 막힌다.")]
        public bool bPierce = false;
        [Tooltip("공격 중에도 타겟 쪽으로 돈다. 정면으로 쏘는 다단 투사체가 발마다 그 순간 타겟을 노리게 할 때 (원거리 2 세 갈래).")]
        public bool bTurnsToTarget = false;
        [Tooltip("페이즈 공격력 배율을 받지 않는다 (꽃비: 공격력 ×1.3은 꽃비가 끝난 뒤부터).")]
        public bool bIgnoresPhasePower = false;
        public bool bUsesAreaShape => HitShape != EEnemyHitShape.Weapon && HitShape != EEnemyHitShape.Chain;

        [Header("본 체인 판정 (HitShape = Chain)")]
        [Tooltip("판정 부위. 비어 있으면 체인 판정을 하지 않는다. 피해는 Damage 대신 부위별 값.")]
        public FEnemyChainPart[] ChainParts = Array.Empty<FEnemyChainPart>();
        [Tooltip("같은 플레이어를 다시 맞히기까지(초). 부위끼리 공유하고 다른 행동으로도 이어진다. 0 = 타마다 한 번.")]
        public float ContactCooldown = 0f;
        [Tooltip("타마다 패링 가능 여부. 비어 있으면 모든 타가 bParryable을 따른다. 채우면 길이 = 타수 (좌우 상모: 마지막 타만 true).")]
        public bool[] HitParryable = Array.Empty<bool>();
        [Tooltip("가드 불가(bGuardable 꺼짐)여도 가드 중 첫 접촉 1회는 막고(피해 0) 가드를 푼다. 같은 행동의 이후 접촉은 정상 피해.")]
        public bool bGuardBlocksFirstContact = false;
        [Tooltip("이 행동 바로 다음에 고르지 않는 행동 = Attacks 배열 번호 (자기 번호를 넣으면 같은 행동 연속 금지).")]
        public int[] BlocksNext = Array.Empty<int>();
        System.Collections.Generic.IReadOnlyList<int> IBossAttackOption.BlocksNext => BlocksNext;
        [Tooltip("이 행동 동안 본 체인(상모 끈)의 움직임. 공격 시작부터 경과 시간으로 읽는다. 비어 있으면 평소 움직임(ChainMotionDefault).")]
        public BoneChainMotionData ChainMotion;

        public bool bUsesChain => HitShape == EEnemyHitShape.Chain && ChainParts != null && ChainParts.Length > 0;
        public int ChainPartCount => bUsesChain ? ChainParts.Length : 1;
        public int ContactSlots => bUsesChain ? ChainContactRules.ContactSlots(Active, ContactCooldown) : 1;
        public int InstanceCount => ChainContactRules.InstanceCount(Hits, ContactSlots, ChainPartCount);

        public bool IsHitParryable(int Hit)
        {
            return HitParryable != null && HitParryable.Length == Hits ? HitParryable[Mathf.Clamp(Hit, 0, Hits - 1)] : bParryable;
        }

        public void DecodeInstance(int Offset, out int Hit, out int Part)
        {
            ChainContactRules.DecodeOffset(Offset, ContactSlots, ChainPartCount, out Hit, out _, out Part);
            Hit = Mathf.Clamp(Hit, 0, Hits - 1);
        }

        public float GetPartDamage(int Part)
        {
            return bUsesChain ? ChainParts[Mathf.Clamp(Part, 0, ChainParts.Length - 1)].Damage : Damage;
        }

        public string Name = "Slash";
        public string AnimatorTrigger = "Attack0";
        public AnimationClip Clip;
        public string ClipName = "";
        public bool bParryable = true;
        public float Windup = 0.8f;
        public float Active = 0.25f;
        public float Recovery = 0.8f;
        [Tooltip("클립 앞부분 중 느리게 재생할 준비동작 길이(클립 기준 초, 30fps 10프레임 = 0.333). 0 = 클립 전체를 같은 배속으로. 늘어난 시간(이 값 ÷ LeadSpeed − 이 값)만큼 Windup도 늘려야 타격 시점이 클립과 맞는다.")]
        [Min(0f)] public float LeadClipSeconds = 0f;
        [Tooltip("준비동작 배속. 0.5 = 절반 속도. 준비동작이 끝나면 남은 클립을 남은 시간에 맞춰 재생한다.")]
        [Min(0.05f)] public float LeadSpeed = 0.5f;
        [Tooltip("느리게 재생할 중간 구간의 시작(클립 기준 초). 준비동작 뒤여야 한다. 타 사이 간격이 너무 짧을 때 그 사이 프레임을 늘린다.")]
        [Min(0f)] public float SlowClipStart = 0f;
        [Tooltip("중간 느린 구간 길이(클립 기준 초). 0 = 없음. 늘어난 시간(이 값 ÷ SlowSpeed − 이 값)만큼 이후 HitStartTimes를 뒤로 옮겨야 타격 시점이 클립과 맞는다.")]
        [Min(0f)] public float SlowClipSeconds = 0f;
        [Tooltip("중간 느린 구간 배속. 0.5 = 절반 속도.")]
        [Min(0.05f)] public float SlowSpeed = 0.5f;
        public float Damage = 20f;
        public float Range = 2.2f;
        [Tooltip("맞은 플레이어가 공격자 반대 방향으로 밀려나는 수평 거리(m). 밀려나는 시간은 플레이어 수치(KnockbackDuration). 패링·회피로 막으면 적용하지 않는다.")]
        public float Knockback = 0f;

        [Tooltip("Projectile 컴포넌트가 있는 프리팹 (예: 활 화살 프리팹). 비우면 근접 공격.")]
        public GameObject ProjectilePrefab;
        [Tooltip("적 루트 기준 발사 위치(로컬, m). 정면(+Z)으로 쏜다.")]
        public Vector3 ProjectileSpawnOffset = new Vector3(0f, 1.4f, 0.6f);
        [Tooltip("이 뼈(휴머노이드) 위치에서 쏜다. LastBone이면 위의 고정 위치를 쓴다. 방향은 그대로 적 정면.")]
        public HumanBodyBones ProjectileSpawnBone = HumanBodyBones.LastBone;
        public float ProjectileSpeed = 20f;
        public float ProjectileGravity = 0f;
        public float ProjectileRadius = 0.1f;
        public float ProjectileLifetime = 3f;

        [Tooltip("가드로 막을 수 있는지. 패링 가능 여부(bParryable)와 별개.")]
        public bool bGuardable = true;
        [Tooltip("가드로 막았을 때 깎이는 기력. 0이면 기존 식(막은 피해 × 플레이어 GuardStaminaPerDamage).")]
        public float StaminaDamage = 0f;
        [Tooltip("0보다 크면 가드로 받았을 때 HP 피해·기력 소모 없이 가드가 뚫리고 이 시간(초)만큼 고정 경직. 0 = 기존 가드 규칙. 패링은 그대로 (미니보스 1 근거리 공격 0.8).")]
        public float GuardBreakStun = 0f;
        [Tooltip("이 공격에 맞은 플레이어의 피격 경직(초). 0 = 플레이어 기본값(DA_PlayerCombat.HitStunDuration). 연타 공격이 첫 타 뒤 나머지를 확정으로 맞히지 않게 짧게 둔다 (미니보스 1 연격).")]
        public float HitStunOverride = 0f;
        [Tooltip("타수. 타마다 판정 창(Active)을 따로 열고 따로 패링·가드한다. 피해·기력 피해는 타당 값, 넉백은 마지막 타만.")]
        public int HitCount = 1;
        [Tooltip("다단 공격에서 한 타의 판정이 끝나고 다음 타 판정이 시작될 때까지(초).")]
        public float HitInterval = 0.4f;
        [Tooltip("타마다 판정이 시작되는 시각(초, 공격 시작 기준). 비우면 Windup + 같은 간격(Active + HitInterval)으로 계산한다. 채우면 길이 = 타수, 오름차순, 판정 창이 겹치지 않아야 하고 첫 값이 예고 끝이 된다 (Windup은 쓰지 않음).")]
        public float[] HitStartTimes = Array.Empty<float>();
        [Tooltip("판정 구간(Active × 타수 + 간격) 동안 정면으로 달려드는 최대 거리(m). 타겟 앞·벽에서 멈춘다. 0 = 제자리.")]
        public float LungeDistance = 0f;
        [Tooltip("공격 시작부터 경과 시간(초) → 돌진 진행도(0~1). 키가 있으면 예비 동작·빈틈까지 이 곡선대로 LungeDistance만큼 나간다 (클립 몸 이동에 맞춤). 비우면 판정 구간 동안 같은 속도.")]
        public AnimationCurve LungeCurve = new AnimationCurve();
        [Tooltip("이 공격의 근접 판정 길이(m). 판정 기준점에서 정면으로 잰다. 0 = 프리팹 WeaponTrace의 BladeLength. 칼끝 마커가 있는 무기에는 쓰이지 않는다.")]
        public float TraceLength = 0f;

        [Header("이동 행동 (물러나기·도약)")]
        [Tooltip("판정 없는 이동 행동. 판정 창을 열지 않고 피해를 주지 않는다. 이동은 호스트가 MoveCurve·MoveDistance로 한다.")]
        public bool bIsMove = false;
        [Tooltip("이 행동을 시작한 뒤 다시 후보가 되기까지(초). 0 = 없음.")]
        public float Cooldown = 0f;
        [Tooltip("후보로 뽑혔을 때 실제로 실행할 확률(0~1). 실패하면 Cooldown 동안 후보에서 빠지고 평소대로 다가간다. 1 = 항상.")]
        public float Chance = 1f;
        [Tooltip("행동 시작부터 경과 시간(초) → 이동 진행도(0~1). 키가 없으면 이동하지 않는다. 판정이 있는 공격도 키가 있으면 이 곡선으로 이동한다 (bIsMove 꺼짐 = 판정은 그대로).")]
        public AnimationCurve MoveCurve = new AnimationCurve();
        [Tooltip("이동 거리(m). bMoveToTarget이면 상한(0 = 상한 없음).")]
        public float MoveDistance = 0f;
        [Tooltip("켜면 행동을 시작한 순간 타겟까지 거리 − MoveTargetGap만큼 타겟 쪽으로 이동한다 (도약).")]
        public bool bMoveToTarget = false;
        [Tooltip("bMoveToTarget일 때 타겟 앞에 남길 거리(m, 중심 사이).")]
        public float MoveTargetGap = 1f;
        [Tooltip("켜면 타겟 반대쪽으로 이동한다 (물러나기). 몸은 타겟을 본다.")]
        public bool bMoveAway = false;
        [Tooltip("행동 시작 뒤 이 시각(초)까지 타겟을 계속 겨눈다 (bMoveToTarget 전용, 최종보스 돌진). 이후 방향·거리가 고정된다. 0 = 시작 순간에 고정.")]
        public float MoveAimUntil = 0f;
        [Tooltip("켜면 판정 창 동안 플레이어 몸을 통과하고, 매 틱 지나온 길 전체를 판정한다 (Box 전용). 빠르게 지나가며 베는 공격용.")]
        public bool bSweepsPath = false;
        float IBossAttackOption.Cooldown => Cooldown;
        float IBossAttackOption.Chance => Chance;

        // 판정이 있는 공격도 곡선에 키가 있으면 이동한다 (돌며 상모·점프 공격).
        public bool bHasMoveCurve => MoveCurve != null && MoveCurve.length > 0;

        public float GetMoveProgress(float Elapsed)
        {
            return MoveCurve != null && MoveCurve.length > 0 ? Mathf.Clamp01(MoveCurve.Evaluate(Elapsed)) : 0f;
        }

        public bool bHasLungeCurve => LungeCurve != null && LungeCurve.length > 0;

        public float GetLungeStep(float Elapsed, float DeltaTime)
        {
            if (!bHasLungeCurve || LungeDistance <= 0f)
            {
                return 0f;
            }

            float Now = Mathf.Clamp01(LungeCurve.Evaluate(Elapsed));
            float Before = Mathf.Clamp01(LungeCurve.Evaluate(Mathf.Max(0f, Elapsed - DeltaTime)));
            return LungeDistance * Mathf.Max(0f, Now - Before);
        }

        public float ResolveMoveDistance(float TargetDistance)
        {
            if (!bMoveToTarget)
            {
                return Mathf.Max(0f, MoveDistance);
            }

            float ToTarget = Mathf.Max(0f, TargetDistance - MoveTargetGap);
            return MoveDistance > 0f ? Mathf.Min(ToTarget, MoveDistance) : ToTarget;
        }

        public bool bIsRanged => ProjectilePrefab != null;
        public int Hits => HitCount < 1 ? 1 : HitCount;
        public bool bUsesHitStartTimes => HitStartTimes != null && HitStartTimes.Length == Hits;
        public float StrikeStart => bUsesHitStartTimes ? HitStartTimes[0] : Windup;
        public float StrikeDuration => GetHitStart(Hits - 1) + Active - StrikeStart;
        public float TotalDuration => StrikeStart + StrikeDuration + Recovery;
        public bool bHasLead => LeadClipSeconds > 0f && LeadSpeed > 0f;
        public float LeadDuration => bHasLead ? LeadClipSeconds / LeadSpeed : 0f;
        public bool bHasSlow => SlowClipSeconds > 0f && SlowSpeed > 0f;
        public float SlowDuration => bHasSlow ? SlowClipSeconds / SlowSpeed : 0f;

        public float GetHitStart(int Hit)
        {
            if (bUsesHitStartTimes)
            {
                return HitStartTimes[Mathf.Clamp(Hit, 0, Hits - 1)];
            }

            return Windup + Mathf.Clamp(Hit, 0, Hits - 1) * (Active + HitInterval);
        }

        public int GetHitAt(float Elapsed)
        {
            int Hit = 0;
            for (int I = 1; I < Hits; I++)
            {
                if (Elapsed >= GetHitStart(I))
                {
                    Hit = I;
                }
            }

            return Hit;
        }
    }

    [Serializable]
    public sealed class FEnemySpiritConfig
    {
        [Tooltip("넋이 반투명하게 나타나는 시간(초). 이 동안 대상이 쓰러지거나 끊기면 판정 없이 흩어진다.")]
        public float AppearSeconds = 0.8f;
        [Tooltip("대상 플레이어 정면으로 이 거리(m)에 나타난다.")]
        public float SpawnDistance = 2f;
        [Tooltip("켜면 나타나는 동안 대상에게서 SpawnDistance를 유지하며 대상을 바라본다. 다 나타난 뒤에는 그 자리에 고정되어 회피로 피할 수 있다.")]
        public bool bFollowWhileAppearing = true;
        [Tooltip("넋 종류. 종류를 고른 뒤(균등) 그 종류의 공격 중 하나를 고른다(균등). 재인 등은 여기에 항목을 더한다.")]
        public FEnemySpiritDefinition[] Kinds = Array.Empty<FEnemySpiritDefinition>();

        public bool bEnabled => Kinds != null && Kinds.Length > 0;
    }

    [Serializable]
    public sealed class FEnemySpiritDefinition
    {
        public string Name = "Spirit";
        [Tooltip("로컬로 띄우는 소환체 프리팹 (BossSpirit 컴포넌트 필수, NetworkObject 없음).")]
        public GameObject Prefab;
        [Tooltip("이 넋이 쓰는 공격 = 이 적 Attacks 배열의 번호. 그 항목은 Weight 0으로 두어 보스가 직접 고르지 않게 한다.")]
        public int[] AttackIndices = Array.Empty<int>();
    }

    [Serializable]
    public sealed class FEnemyCombatConfig
    {
        [Header("표시")]
        [Tooltip("사망 화면 \"[적 이름]에게 정신이 잠식당했습니다.\"에 쓰는 이름. 보스는 보스 체력바 DisplayName과 같게 둔다 (EditMode 테스트가 확인).")]
        public string DisplayName = "";

        [Header("게이지 [임시]")]
        public float MaxHealth = 300f;
        public float MaxPosture = 100f;
        public bool bUsesPosture = true;

        [Header("협동 표식·태세·그로기·발화 [임시] — Phase B 규칙 코어 (Combat.Core)")]
        public FCoopRuleConfig Rules = new FCoopRuleConfig();

        [Header("일반몹 행동 — Combat.Core MobRules")]
        public bool bUsesMobRules = false;
        public FMobRuleConfig Mob = new FMobRuleConfig();
        [Tooltip("감지 가림 검사에서 시야를 막는 레이어. 눈높이끼리 직선을 그어 이 레이어에 먼저 닿으면 못 본 것으로 한다.")]
        public LayerMask SightBlockerMask = ~0;
        [Tooltip("가림 검사에 쓰는 눈높이(m, 몹·플레이어 공통).")]
        public float EyeHeight = 1.6f;
        [Tooltip("NavMesh 경로를 다시 구하는 주기(초). NavMesh가 없으면 직선 이동.")]
        public float PathRefreshSeconds = 0.3f;

        [Header("보스 행동 — Combat.Core BossRules")]
        public bool bUsesBossRules = false;
        public FBossRuleConfig Boss = new FBossRuleConfig();
        [Tooltip("전투 전 대기 동안 모습·락온·피격 판정을 끈다 (최종보스: 어좌 앞에 아무도 없다가 전투 시작과 함께 나타남).")]
        public bool bHiddenBeforeFight = false;
        [Tooltip("물러나기 방향이 막혔는지 볼 때 부딪히는 레이어(벽·기둥). 자기 몸은 무시한다.")]
        public LayerMask RetreatBlockerMask = ~0;
        [Tooltip("넋 소환(Boss.Summon 규칙)이 부르는 소환체. 비어 있으면 소환하지 않는다.")]
        public FEnemySpiritConfig Spirit = new FEnemySpiritConfig();
        public FBossHitReactionConfig BossHitReaction = new FBossHitReactionConfig();

        [Header("본 체인 움직임 (상모 끈) — 프리팹 BoneChainMotion")]
        [Tooltip("전투 전 대기 동안의 움직임 (미니보스 2: 느린 좌우 상모, 판정 없음).")]
        public BoneChainMotionData ChainMotionPreFight;
        [Tooltip("공격하지 않을 때의 움직임 (걷기·추적·그로기 등). 공격 데이터에 ChainMotion이 없을 때도 쓴다.")]
        public BoneChainMotionData ChainMotionDefault;

        [Header("이동 [임시]")]
        [Tooltip("기본 이동 속도(m/s). 보스 규칙을 쓰는 적은 추적 속도 — 타겟이 Boss.WalkWithinRange 안이면 Boss.WalkSpeed로 걷는다.")]
        public float MoveSpeed = 2.5f;
        public float RotationSpeedDegrees = 360f;
        public float AggroRange = 15f;
        public float StopDistance = 1.8f;

        [Header("몸 크기")]
        [Tooltip("모델 키(m). 0 = 프리팹 값을 그대로 쓴다. 바꾼 뒤 메뉴 ProjectEXO/Enemy/몸 크기 맞추기로 모델 배율·충돌·피격 캡슐·락온·경고·연출 위치·걷기 재생 속도를 비율대로 다시 맞춘다. 실행 중에는 읽지 않는다.")]
        public float BodyHeight = 0f;

        [Header("피격 넉백 [임시] — DEC-051")]
        [Tooltip("플레이어 공격에 맞아 밀려나는 데 걸리는 시간(초). 거리는 공격 쪽 데이터가 정한다. 그로기 중에도 밀린다.")]
        public float KnockbackDuration = 0.2f;
        [Tooltip("켜면 플레이어 공격에 밀려나지 않는다.")]
        public bool bKnockbackImmune = false;

        [Header("공격 [임시]")]
        public float AttackCooldown = 2.0f;
        [Tooltip("근접 공격을 패링당했을 때 공격이 끊기고 멈추는 시간(초). 0 = 경직 없음(막힌 타만 무효, 공격 계속).")]
        public float ParriedStaggerDuration = 0f;
        [Header("가드 불가 예고 [임시] — 빌보드 이미지")]
        [Tooltip("패링·가드 불가 공격 준비 동안 적 머리 위에 띄울 이미지. 비우면 표시하지 않는다.")]
        public Sprite UnparryableWarningSprite;
        [Tooltip("적 루트 기준 표시 높이(m).")]
        public float UnparryableWarningHeight = 2.4f;
        [Tooltip("표시 크기(m, 이미지 긴 변 기준).")]
        public float UnparryableWarningSize = 0.7f;
        public float BladeLength = 1.1f;
        public float BladeRadius = 0.18f;

        [Header("약점 부위 — 원거리 표식 조건")]
        public FWeakPointConfig WeakPoint = new FWeakPointConfig();

        public FEnemyAttackDefinition[] Attacks =
        {
            new FEnemyAttackDefinition { Name = "Slash", AnimatorTrigger = "Attack0", bParryable = true, Windup = 0.8f, Active = 0.25f, Recovery = 0.8f, Damage = 20f, Range = 2.2f },
            new FEnemyAttackDefinition { Name = "Grab", AnimatorTrigger = "Attack1", bParryable = false, bGuardable = false, Windup = 1.1f, Active = 0.3f, Recovery = 1.0f, Damage = 35f, Range = 2.0f },
        };

        public bool IsSpiritAttack(int Index)
        {
            FEnemySpiritDefinition[] Kinds = Spirit != null ? Spirit.Kinds : null;
            for (int I = 0; Kinds != null && I < Kinds.Length; I++)
            {
                if (Kinds[I] != null && Kinds[I].AttackIndices != null && Array.IndexOf(Kinds[I].AttackIndices, Index) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public FEnemyAttackDefinition GetAttack(int Index)
        {
            if (Attacks == null || Attacks.Length == 0)
            {
                return null;
            }

            return Attacks[Mathf.Clamp(Index, 0, Attacks.Length - 1)];
        }
    }
}
