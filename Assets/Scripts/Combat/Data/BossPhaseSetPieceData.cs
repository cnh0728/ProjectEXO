using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public enum EBossSetPieceAnchor
    {
        Boss = 0,
        LeavingArena = 1,
        EnteringArena = 2,
    }

    [Serializable]
    public sealed class FBossSetPieceEvent
    {
        public string Note;
        [Tooltip("페이즈 전환이 시작된 뒤 켜는 시각(초). 재도전 전환(RetryTransitionDuration)보다 늦어야 재도전에서 나오지 않는다.")]
        [Min(0f)] public float StartSeconds;
        [Tooltip("켤 연출 프리팹. 켤 때마다 다시 재생된다(파티클은 Play On Awake). 비우면 소리만 낸다.")]
        public GameObject Prefab;
        [Tooltip("보스 = 전환이 시작된 순간의 보스 발밑·정면 기준. 떠나는/들어갈 구역 = 그 구역(BossArena)의 중심·로컬 축 기준.")]
        public EBossSetPieceAnchor Anchor;
        [Tooltip("기준에서 옮기는 값(m, 기준의 오른쪽·위·앞).")]
        public Vector3 Offset;
        [Tooltip("기준 방향에서 더 돌리는 각(도).")]
        public float YawDegrees;

        [Header("소리 (비우면 없음)")]
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Tooltip("0 = 화면 소리(거리 무관), 1 = 놓인 자리에서 나는 소리.")]
        [Range(0f, 1f)] public float SpatialBlend;
        [Min(1f)] public float MaxDistance = 80f;
    }

    [Serializable]
    public sealed class FBossSetPieceScreenWash
    {
        [Tooltip("화면을 덮기 시작하는 시각(초). 음수면 쓰지 않는다.")]
        public float StartSeconds = -1f;
        [Min(0f)] public float InSeconds = 0.5f;
        [Min(0f)] public float HoldSeconds = 0.2f;
        [Min(0f)] public float OutSeconds = 0.5f;
        public Color Color = Color.white;

        public float EndSeconds => StartSeconds + InSeconds + HoldSeconds + OutSeconds;

        public float GetAlpha(float Elapsed)
        {
            if (StartSeconds < 0f || Elapsed < StartSeconds) return 0f;
            float T = Elapsed - StartSeconds;
            if (T < InSeconds) return Color.a * Mathf.SmoothStep(0f, 1f, T / InSeconds);
            T -= InSeconds;
            if (T <= HoldSeconds) return Color.a;
            T -= HoldSeconds;
            if (T < OutSeconds) return Color.a * Mathf.SmoothStep(1f, 0f, T / OutSeconds);
            return 0f;
        }
    }

    [Serializable]
    public sealed class FBossSetPieceConfig
    {
        [Tooltip("시각 순서대로 둔다.")]
        public FBossSetPieceEvent[] Events = Array.Empty<FBossSetPieceEvent>();
        public FBossSetPieceScreenWash Wash = new FBossSetPieceScreenWash();
        [Tooltip("동시에 나는 소리 수 상한. 넘으면 가장 오래된 소리를 끊는다.")]
        [Min(1)] public int MaxVoices = 4;
    }

    // 페이즈 전환 중 각 피어 화면에서만 도는 무대 연출(무너짐 등). 에셋: Assets/Data/Combat/DA_BossPhaseSetPiece_*.asset
    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Phase Set Piece", fileName = "DA_BossPhaseSetPiece_")]
    public sealed class BossPhaseSetPieceData : ScriptableObject
    {
        public FBossSetPieceConfig Config = new FBossSetPieceConfig();
    }
}
