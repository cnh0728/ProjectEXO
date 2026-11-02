using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-02 추가] 애니메이션 이벤트(anim notify) 수신기. Animator가 있는 오브젝트(모델 루트)에 붙인다 — Unity 애니메이션 이벤트는
    /// Animator와 같은 GameObject의 컴포넌트만 호출한다. 클립의 원하는 프레임에 이벤트를 찍고 함수 PlayCue, 문자열에 큐 이름
    /// ("Jump", "ParrySuccess", "PerfectDodge", "AttackHit", "ItemUse")을 넣는다. 정수 파라미터로 EFeedbackCue 값을 넣어도 된다.
    /// NetworkAnimator가 같은 클립을 모든 피어에서 재생하므로 여기서는 전파하지 않고(PlayReplicated) 각 피어가 스스로 재생한다.
    /// 코드 훅(적중·패링 등)과 같은 큐가 겹치면 FFeedbackCueEntry.MinInterval이 한 번만 남긴다.
    /// </summary>
    public sealed class FeedbackAnimEventReceiver : MonoBehaviour
    {
        [SerializeField] private PlayerFeedbackPlayer Target;

        private void Awake()
        {
            if (Target == null)
            {
                Target = GetComponentInParent<PlayerFeedbackPlayer>();
            }

            if (Target == null)
            {
                Debug.LogWarning("[FeedbackAnimEventReceiver] 부모에 PlayerFeedbackPlayer가 없습니다. 애니메이션 이벤트가 무시됩니다.", this);
            }
        }

        /// <summary>애니메이션 이벤트 (문자열 파라미터 = 큐 이름).</summary>
        public void PlayCue(string CueName)
        {
            if (Target == null || string.IsNullOrEmpty(CueName))
            {
                return;
            }

            if (Enum.TryParse(CueName, true, out EFeedbackCue Cue))
            {
                Target.PlayReplicated(Cue);
            }
            else
            {
                Debug.LogWarning($"[FeedbackAnimEventReceiver] 알 수 없는 큐 이름 '{CueName}'", this);
            }
        }

        /// <summary>애니메이션 이벤트 (정수 파라미터 = EFeedbackCue 값).</summary>
        public void PlayCueById(int CueId)
        {
            if (Target != null && CueId > 0)
            {
                Target.PlayReplicated((EFeedbackCue)CueId);
            }
        }

        /// <summary>애니메이션 이벤트 (AnimationEvent 객체). 문자열이 있으면 이름, 없으면 정수.</summary>
        public void PlayCueEvent(AnimationEvent Event)
        {
            if (Event == null) return;
            if (!string.IsNullOrEmpty(Event.stringParameter)) PlayCue(Event.stringParameter);
            else PlayCueById(Event.intParameter);
        }
    }
}
