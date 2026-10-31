using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// 애니메이터 트리거를 보내는 출구. 기본 구현은 Animator에 직접 보내고,
    /// Networking 계층은 NetworkAnimator.SetTrigger로 보내는 구현을 끼운다 (NGO는 트리거를 그 경로로만 동기화한다).
    /// Gameplay가 NGO를 모르게 하기 위한 작은 인터페이스다.
    /// </summary>
    public interface IAnimatorTriggerSink
    {
        void SetTrigger(int Hash);
        void ResetTrigger(int Hash);
    }

    public sealed class DirectAnimatorTriggerSink : IAnimatorTriggerSink
    {
        private readonly Animator Target;

        public DirectAnimatorTriggerSink(Animator InTarget)
        {
            Target = InTarget;
        }

        public void SetTrigger(int Hash)
        {
            if (Target != null)
            {
                Target.SetTrigger(Hash);
            }
        }

        public void ResetTrigger(int Hash)
        {
            if (Target != null)
            {
                Target.ResetTrigger(Hash);
            }
        }
    }
}
