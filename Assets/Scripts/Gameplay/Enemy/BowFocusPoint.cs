using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-14 추가] DEC-064 3단계: 동시 절의 방향 기준점 (근정전). 레벨 씬에 하나 둔다 — 절하는 일반몹이 이 위치를 향해 돌아선다 (기획안 4-3 동시 절 규칙).
    /// 씬에 없으면 몹은 보던 방향 그대로 절한다.
    /// </summary>
    public sealed class BowFocusPoint : MonoBehaviour
    {
        public static BowFocusPoint Current { get; private set; }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }
    }
}
