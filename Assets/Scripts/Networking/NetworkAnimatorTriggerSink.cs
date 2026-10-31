using ProjectEXO.Gameplay;
using Unity.Netcode.Components;

namespace ProjectEXO.Networking
{
    /// <summary>Gameplay의 트리거 요청을 NetworkAnimator로 보낸다. NGO는 트리거를 이 경로로만 동기화한다.</summary>
    public sealed class NetworkAnimatorTriggerSink : IAnimatorTriggerSink
    {
        private readonly NetworkAnimator Target;

        public NetworkAnimatorTriggerSink(NetworkAnimator InTarget)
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
