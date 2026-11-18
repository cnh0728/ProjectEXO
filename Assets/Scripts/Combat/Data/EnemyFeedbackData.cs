using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-18 추가] DEC-070: 연출을 어디에 붙일지. 뼈는 이름이 아니라 Humanoid 뼈 종류로 고른다 (DEC-027).</summary>
    [Serializable]
    public struct FEnemyCueAnchor
    {
        [Tooltip("켜면 아래 Humanoid 뼈 위치를 기준으로 한다. 끄면 적 루트 기준.")]
        public bool bUseBone;
        public HumanBodyBones Bone;
        [Tooltip("기준 위치에서의 오프셋(m). 방향은 뼈가 아니라 적 루트 기준이다 (z = 적 정면).")]
        public Vector3 Offset;
        [Tooltip("켜면 기준(뼈 또는 루트)에 붙어 따라다닌다. 끄면 생성된 자리에 남는다.")]
        public bool bFollow;
    }

    /// <summary>[2026-11-18 추가] DEC-070: 한 번 터지는 연출의 내용. 소리는 여러 개면 무작위, 이펙트는 프리팹 1개.</summary>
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

        public bool bHasSound => Clips != null && Clips.Length > 0;
        public bool bHasVfx => VfxPrefab != null;
        public bool bHasContent => bHasSound || bHasVfx;
    }

    /// <summary>[2026-11-18 추가] DEC-070: 시점 하나에 연출 하나. 같은 시점을 여러 줄 적으면 전부 재생한다.</summary>
    [Serializable]
    public sealed class FEnemyOneShotCue
    {
        public EEnemyCue Cue;
        public FEnemyCueEntry Entry = new FEnemyCueEntry();
    }

    /// <summary>
    /// [2026-11-18 추가] DEC-070: 조건이 유지되는 동안 켜 두는 오브젝트. 같은 조건을 여러 줄 적으면 전부 켠다 (가면 + 조명 등).
    /// 프리팹에 ISustainedCueVisual 컴포넌트가 있으면 끌 때 바로 숨기지 않고 그 컴포넌트가 스스로 사라진다 (서서히 꺼지는 연출).
    /// </summary>
    [Serializable]
    public sealed class FEnemySustainCue
    {
        public EEnemySustain Sustain;
        public GameObject Prefab;
        public FEnemyCueAnchor Anchor;

        // [2026-11-18 추가] DEC-074: 컷씬 중 가면 벗기 — 조건이 남아 있어도 특정 순간에 끄고, 꺼지는 순간 연출(떨어지는 가면)을 낸다
        [Tooltip("이 연출 큐가 나면 조건이 남아 있어도 이 줄을 끈다. 리셋되거나 전투 전 대기로 돌아가면 다시 켜진다. None = 쓰지 않음.")]
        public EEnemyCue EndOnCue = EEnemyCue.None;
        [Tooltip("이 줄이 켜져 있다가 꺼지는 순간(조건 끝 또는 EndOnCue) 한 번 내는 연출. 디스폰·비활성화 때는 내지 않는다.")]
        public FEnemyCueEntry EndEntry = new FEnemyCueEntry();
    }

    /// <summary>[2026-11-18 추가] DEC-070: 공격 하나의 시점별 연출. 비워 둔 칸은 공통 연출(OneShots)을 쓴다.</summary>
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

    /// <summary>
    /// [2026-11-18 추가] DEC-070: 적 한 종류의 연출 테이블 (ScriptableObject). 에셋: Assets/Data/Feedback/DA_EnemyFeedback_*.asset.
    /// 재생은 Gameplay의 EnemyFeedbackPlayer. 정식 에셋이 오면 이 에셋의 참조만 바꾼다 — 코드 변경 없음.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Enemy Feedback", fileName = "DA_EnemyFeedback_")]
    public sealed class EnemyFeedbackData : ScriptableObject
    {
        [Header("한 번 터지는 연출")]
        public FEnemyOneShotCue[] OneShots = Array.Empty<FEnemyOneShotCue>();

        [Header("유지되는 연출")]
        public FEnemySustainCue[] Sustains = Array.Empty<FEnemySustainCue>();

        [Header("공격별 연출 — 순서 = 전투 데이터(DA_Enemy_*)의 공격 순서. 비우면 전부 공통 연출")]
        public FEnemyAttackCueSet[] AttackCues = Array.Empty<FEnemyAttackCueSet>();

        [Header("사운드 재생 설정")]
        [Range(1, 8)] public int AudioVoices = 3;
        [Range(0f, 1f)] public float SpatialBlend = 1f;
        public float MinDistance = 3f;
        public float MaxDistance = 40f;

        /// <summary>공격별 칸에 내용이 있으면 그것을, 없으면 null (호출자가 공통 연출을 쓴다).</summary>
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
