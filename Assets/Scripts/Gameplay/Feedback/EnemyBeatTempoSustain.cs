using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 격앙 유지 연출 줄에 걸어 두면 페이즈 2 동안 장단이 빨라진다 — 유지 연출은 피어마다 같은 조건으로 켜지므로 따로 동기화하지 않는다.
    // 피드백 데이터의 앵커는 따라가기(bFollow)로 둬야 적 아래에 붙어 EnemyBeatBounce를 찾는다.
    public sealed class EnemyBeatTempoSustain : MonoBehaviour, ISustainedCueVisual
    {
        private EnemyBeatBounce Bounce;

        public void BeginSustain()
        {
            Bounce = GetComponentInParent<EnemyBeatBounce>();
            if (Bounce != null)
            {
                Bounce.SetEnraged(true);
            }
        }

        public void EndSustain()
        {
            if (Bounce != null)
            {
                Bounce.SetEnraged(false);
            }

            gameObject.SetActive(false);
        }
    }
}
