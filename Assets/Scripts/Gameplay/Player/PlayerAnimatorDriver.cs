using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>플레이어 애니메이터의 일회성 동작. 트리거 이름은 AC_Player와 같다.</summary>
    public enum EPlayerAnimAction : byte
    {
        None = 0,
        Attack1 = 1,
        Attack2 = 2,
        Attack3 = 3,
        Heavy = 4,
        Dodge = 5,
        Parry = 6,
        Hit = 7,
        Death = 8
    }

    /// <summary>
    /// 전투 상태를 Animator 파라미터로 옮긴다. 소유자만 호출하고, 원격에서는 NetworkAnimator가 파라미터·트리거를 받아 재생한다.
    /// 동작 클립의 길이는 제각각이고 전투 타이밍은 설정값(초)이므로, 클립 길이 ÷ 원하는 길이를 ActionSpeed 파라미터(상태 속도 배수)로 넣어 맞춘다.
    /// 트리거는 <see cref="IAnimatorTriggerSink"/>를 통해 보낸다 (네트워크에서는 NetworkAnimator.SetTrigger).
    /// </summary>
    public sealed class PlayerAnimatorDriver : MonoBehaviour
    {
        public const string SpeedParameter = "Speed";
        public const string GroundedParameter = "bIsGrounded";
        public const string ActionSpeedParameter = "ActionSpeed";

        [Serializable]
        public struct FActionClip
        {
            public EPlayerAnimAction Action;
            public string TriggerName;
            public string ClipName;
        }

        private static readonly int SpeedHash = Animator.StringToHash(SpeedParameter);
        private static readonly int GroundedHash = Animator.StringToHash(GroundedParameter);
        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);

        [SerializeField] private Animator TargetAnimator;
        [SerializeField] private float SpeedDampTime = 0.08f;
        [SerializeField] private float MinActionSpeed = 0.2f;
        [SerializeField] private float MaxActionSpeed = 12f;
        [SerializeField] private FActionClip[] ActionClips =
        {
            new FActionClip { Action = EPlayerAnimAction.Attack1, TriggerName = "Attack1", ClipName = "A_Hero_SwordSlash" },
            new FActionClip { Action = EPlayerAnimAction.Attack2, TriggerName = "Attack2", ClipName = "A_Hero_DoubleSlash" },
            new FActionClip { Action = EPlayerAnimAction.Attack3, TriggerName = "Attack3", ClipName = "A_Hero_SwordSlash" },
            new FActionClip { Action = EPlayerAnimAction.Heavy, TriggerName = "Heavy", ClipName = "A_Hero_TwoHandAttack" },
            new FActionClip { Action = EPlayerAnimAction.Dodge, TriggerName = "Dodge", ClipName = "A_Hero_Roll" },
            new FActionClip { Action = EPlayerAnimAction.Parry, TriggerName = "Parry", ClipName = "A_Hero_CrossBlock" },
            new FActionClip { Action = EPlayerAnimAction.Hit, TriggerName = "Hit", ClipName = "A_Hero_LightHit" },
            new FActionClip { Action = EPlayerAnimAction.Death, TriggerName = "Death", ClipName = "A_Hero_Death" },
        };

        private int[] TriggerHashes;
        private float[] ClipLengths;
        private IAnimatorTriggerSink TriggerSink;

        public Animator Animator => TargetAnimator;

        private void Awake()
        {
            TriggerSink = new DirectAnimatorTriggerSink(TargetAnimator);
            CacheClips();
        }

        /// <summary>Networking 계층이 NetworkAnimator 경유 구현으로 바꾼다. null이면 Animator 직접 호출로 돌아간다.</summary>
        public void SetTriggerSink(IAnimatorTriggerSink InSink)
        {
            TriggerSink = InSink ?? new DirectAnimatorTriggerSink(TargetAnimator);
        }

        public void SetLocomotion(float NormalizedSpeed, bool bGrounded, float DeltaTime)
        {
            if (TargetAnimator == null)
            {
                return;
            }

            TargetAnimator.SetFloat(SpeedHash, NormalizedSpeed, SpeedDampTime, DeltaTime);
            TargetAnimator.SetBool(GroundedHash, bGrounded);
        }

        /// <summary>동작을 재생하고 클립이 <paramref name="DurationSeconds"/>에 끝나도록 속도 배수를 맞춘다. 0 이하면 원래 속도.</summary>
        public void PlayAction(EPlayerAnimAction Action, float DurationSeconds)
        {
            if (TargetAnimator == null || Action == EPlayerAnimAction.None)
            {
                return;
            }

            int Index = FindIndex(Action);
            if (Index < 0)
            {
                return;
            }

            float Speed = 1f;
            float ClipLength = ClipLengths[Index];
            if (DurationSeconds > 0f && ClipLength > 0f)
            {
                Speed = Mathf.Clamp(ClipLength / DurationSeconds, MinActionSpeed, MaxActionSpeed);
            }

            TargetAnimator.SetFloat(ActionSpeedHash, Speed);
            TriggerSink.SetTrigger(TriggerHashes[Index]);
        }

        public void ResetAction(EPlayerAnimAction Action)
        {
            int Index = FindIndex(Action);
            if (Index >= 0)
            {
                TriggerSink.ResetTrigger(TriggerHashes[Index]);
            }
        }

        private int FindIndex(EPlayerAnimAction Action)
        {
            for (int I = 0; I < ActionClips.Length; I++)
            {
                if (ActionClips[I].Action == Action)
                {
                    return I;
                }
            }

            return -1;
        }

        private void CacheClips()
        {
            TriggerHashes = new int[ActionClips.Length];
            ClipLengths = new float[ActionClips.Length];
            AnimationClip[] Clips = TargetAnimator != null && TargetAnimator.runtimeAnimatorController != null
                ? TargetAnimator.runtimeAnimatorController.animationClips
                : Array.Empty<AnimationClip>();

            for (int I = 0; I < ActionClips.Length; I++)
            {
                TriggerHashes[I] = Animator.StringToHash(ActionClips[I].TriggerName);
                ClipLengths[I] = 0f;
                for (int C = 0; C < Clips.Length; C++)
                {
                    if (Clips[C] != null && Clips[C].name == ActionClips[I].ClipName)
                    {
                        ClipLengths[I] = Clips[C].length;
                        break;
                    }
                }
            }
        }
    }
}
