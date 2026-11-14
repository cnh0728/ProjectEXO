using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-14 추가] DEC-064 ⑤ (개발자 지시 "백어택 즉사 — 연출 넣을 수 있도록 인터페이스 구성").
    /// 적 프리팹에 이 인터페이스를 구현한 컴포넌트를 붙이면, 백어택으로 처치된 순간 모든 피어에서 호출된다 (코드 수정 없이 프리팹에 추가).
    /// 지금은 구현체가 없다 — 피해는 배율로 처리하고 연출만 나중에 끼운다.
    /// </summary>
    public interface IBackAttackKillPresenter
    {
        /// <param name="Enemy">처치된 적 루트.</param>
        /// <param name="Attacker">백어택한 플레이어 루트. 이미 사라졌으면 null.</param>
        void PlayBackAttackKill(Transform Enemy, Transform Attacker);
    }
}
