using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public struct FEnemyCueAnchor
    {
        [Tooltip("켜면 아래 Humanoid 뼈 위치를 기준으로 한다. 끄면 적 루트 기준.")]
        public bool bUseBone;
        public HumanBodyBones Bone;
        [Tooltip("기준 위치에서의 오프셋(m). 방향은 적 루트 기준이다 (z = 적 정면). 뼈 기준이면 '기본 자세에서 루트 기준으로 잰' 값이고, 재생할 때 지금 뼈 자세만큼 돌려서 붙인다 — 붙이는 순간의 동작과 상관없이 같은 자리에 온다.")]
        public Vector3 Offset;
        [Tooltip("켜면 기준(뼈 또는 루트)에 붙어 따라다닌다. 끄면 생성된 자리에 남는다.")]
        public bool bFollow;
        [Tooltip("켜면 몸 크기(FEnemyCombatConfig.BodyHeight)를 바꿀 때 메뉴 ProjectEXO/Enemy/몸 크기 맞추기가 이 오프셋을 키 비율대로 늘린다. 몸에 붙는 연출(머리 위·가슴 높이)만 켠다. 바닥·무대 분위기 연출은 끈다. 실행 중에는 읽지 않는다.")]
        public bool bScaleWithBody;
        [Tooltip("켜면 적이 처음 놓인 자리·방향(전투 전 대기 자리)을 기준으로 한다. 뼈·따라가기는 무시한다. 전투 전과 같은 자리에 다시 놓아야 하는 무대 분위기 연출(물안개 등)에 쓴다.")]
        public bool bAtHome;
    }

    [Serializable]
    public sealed class FEnemyCueEntry
    {
        [Header("사운드")]
        public AudioClip[] Clips = Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float Volume = 1f;
        public float PitchMin = 0.95f;
        public float PitchMax = 1.05f;

        [Header("이펙트")]
        public GameObject VfxPrefab;
        [Tooltip("생성 뒤 이 시간(초)이 지나면 풀로 돌려보낸다.")]
        public float VfxLifetime = 1.5f;
        public FEnemyCueAnchor Anchor;

        [Header("제한")]
        [Tooltip("같은 큐가 이 간격(초) 안에 다시 오면 무시한다.")]
        public float MinInterval = 0.05f;
        [Tooltip("켜면 이 칸의 소리·이펙트를 내지 않는다. 연결은 그대로 두고 잠시 끌 때 쓴다. 공격별 칸에서 켜도 공통 연출로 넘어가지 않는다.")]
        public bool bMuted;

        public bool bHasSound => Clips != null && Clips.Length > 0;
        public bool bHasVfx => VfxPrefab != null;
        public bool bHasContent => bHasSound || bHasVfx;
    }

    [Serializable]
    public sealed class FEnemyOneShotCue
    {
        public EEnemyCue Cue;
        public FEnemyCueEntry Entry = new FEnemyCueEntry();
    }

    [Serializable]
    public sealed class FEnemySustainCue
    {
        public EEnemySustain Sustain;
        public GameObject Prefab;
        public FEnemyCueAnchor Anchor;
        [Tooltip("켜면 이 줄을 켜지 않는다. 연결은 그대로 두고 잠시 끌 때 쓴다.")]
        public bool bMuted;

        [Tooltip("이 연출 큐가 나면 조건이 남아 있어도 이 줄을 끈다. 리셋되거나 전투 전 대기로 돌아가면 다시 켜진다. None = 쓰지 않음.")]
        public EEnemyCue EndOnCue = EEnemyCue.None;
        [Tooltip("이 줄이 켜져 있다가 꺼지는 순간(조건 끝 또는 EndOnCue) 한 번 내는 연출. 디스폰·비활성화 때는 내지 않는다.")]
        public FEnemyCueEntry EndEntry = new FEnemyCueEntry();
    }

    [Serializable]
    public sealed class FEnemyAttackCueSet
    {
        [Tooltip("어느 공격의 칸인지 알아보기 위한 메모 (동작에는 쓰지 않는다).")]
        public string Note;
        public FEnemyCueEntry Windup = new FEnemyCueEntry();
        public FEnemyCueEntry Active = new FEnemyCueEntry();
        public FEnemyCueEntry Recovery = new FEnemyCueEntry();

        public FEnemyCueEntry Get(EEnemyCue Cue)
        {
            switch (Cue)
            {
                case EEnemyCue.AttackWindup: return Windup;
                case EEnemyCue.AttackActive: return Active;
                case EEnemyCue.AttackRecovery: return Recovery;
                default: return null;
            }
        }
    }

    [Serializable]
    public sealed class FEnemyChainTrailCue
    {
        [Tooltip("본 체인 끝(프리팹 EnemyChainTrail의 Tip)에 붙일 트레일 프리팹. TrailRenderer만 두고 충돌체·AudioSource는 두지 않는다. 비우면 쓰지 않는다.")]
        public GameObject Prefab;
        [Tooltip("체인 움직임(ChainMotion)이 있는 공격에서만, 아래에서 켠 공격 단계 동안 그린다.")]
        public bool bDuringWindup;
        public bool bDuringActive = true;
        public bool bDuringRecovery;
        [Tooltip("켜는 단계가 끝난 뒤 이 시간(초)만큼 더 그린다.")]
        [Min(0f)] public float LingerSeconds = 0.15f;

        [Tooltip("켜져 있는 동안 끈 띠(EnemyChainTrail의 Ribbon) 위에 겹쳐 그릴 빛 머티리얼. _Intensity를 코드가 0~1로 조절한다. 비우면 쓰지 않는다.")]
        public Material GlowMaterial;
        [Tooltip("빛이 0에서 최대까지 밝아지는 시간(초).")]
        [Min(0.01f)] public float GlowFadeIn = 0.08f;
        [Tooltip("빛이 최대에서 0까지 어두워지는 시간(초).")]
        [Min(0.01f)] public float GlowFadeOut = 0.25f;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Enemy Feedback", fileName = "DA_EnemyFeedback_")]
    public sealed class EnemyFeedbackData : ScriptableObject
    {
        [Header("한 번 터지는 연출")]
        public FEnemyOneShotCue[] OneShots = Array.Empty<FEnemyOneShotCue>();

        [Header("유지되는 연출")]
        public FEnemySustainCue[] Sustains = Array.Empty<FEnemySustainCue>();

        [Header("공격별 연출 — 순서 = 전투 데이터(DA_Enemy_*)의 공격 순서. 비우면 전부 공통 연출")]
        public FEnemyAttackCueSet[] AttackCues = Array.Empty<FEnemyAttackCueSet>();

        [Header("본 체인 궤적 (상모 끈) — 프리팹의 EnemyChainTrail이 읽는다")]
        public FEnemyChainTrailCue ChainTrail = new FEnemyChainTrailCue();

        [Header("확정 타격 지점 연출 (PlayerHit·CoopHit 큐)")]
        [Tooltip("호스트가 인정한 타격의 지점이 적 루트에서 수평으로 이 거리(m) 안일 때만 그 지점에 연출을 낸다.")]
        public float PlayerHitMaxDistance = 2.5f;
        [Tooltip("켜면 원거리(화살) 적중에도 타격 지점 연출을 낸다. 끄면 근접 타격에만 낸다.")]
        public bool bRangedHitsPlayHitPoint;

        [Header("사운드 재생 설정")]
        [Range(1, 8)] public int AudioVoices = 3;
        [Range(0f, 1f)] public float SpatialBlend = 1f;
        public float MinDistance = 3f;
        public float MaxDistance = 40f;

        public FEnemyCueEntry GetAttackOverride(int AttackIndex, EEnemyCue Cue)
        {
            if (AttackCues == null || AttackIndex < 0 || AttackIndex >= AttackCues.Length || AttackCues[AttackIndex] == null)
            {
                return null;
            }

            FEnemyCueEntry Entry = AttackCues[AttackIndex].Get(Cue);
            return Entry != null && Entry.bHasContent ? Entry : null;
        }
    }
}
