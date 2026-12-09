using System;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [Serializable]
    public struct FLimbEchoBones
    {
        public Transform Upper;
        public Transform Lower;
    }

    // 실행 순서: 애니메이터와 끈 몸 따라가기(척추)가 끝난 뒤의 팔 자세를 읽어야 한다
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class LimbEcho : MonoBehaviour
    {
        private const int HistorySize = 64;

        [SerializeField] private LimbEchoData Data;
        [Tooltip("따라 할 팔을 찾을 Humanoid Animator. 비우면 자식에서 찾는다.")]
        [SerializeField] private Animator BodyAnimator;
        [Tooltip("Humanoid 밖의 팔 본. 데이터의 줄과 같은 순서.")]
        [SerializeField] private FLimbEchoBones[] Limbs = new FLimbEchoBones[0];

        private struct FChainState
        {
            public Transform SourceUpper;
            public Transform SourceLower;
            public Quaternion SourceUpperRest;
            public Quaternion SourceLowerRest;
            public Quaternion UpperRest;
            public Quaternion LowerRest;
            public bool bValid;
        }

        private FChainState[] States = new FChainState[0];
        private float[] HistoryTimes = new float[HistorySize];
        private Quaternion[] HistoryUpper = new Quaternion[0];
        private Quaternion[] HistoryLower = new Quaternion[0];
        private int HistoryHead = -1;
        private int HistoryCount;

        public LimbEchoData EchoData => Data;
        public int LimbCount => Limbs != null ? Limbs.Length : 0;

        public FLimbEchoBones GetLimb(int Index)
        {
            return Limbs[Index];
        }

        private void Awake()
        {
            if (BodyAnimator == null)
            {
                Animator[] Animators = GetComponentsInChildren<Animator>(true);
                for (int I = 0; I < Animators.Length && BodyAnimator == null; I++)
                {
                    if (Animators[I].isHuman) BodyAnimator = Animators[I];
                }
            }

            Bind();
        }

        private void Bind()
        {
            int Count = Data != null && BodyAnimator != null ? Mathf.Min(Data.Chains.Length, LimbCount) : 0;
            States = new FChainState[Count];
            HistoryUpper = new Quaternion[Count * HistorySize];
            HistoryLower = new Quaternion[Count * HistorySize];
            for (int I = 0; I < Count; I++)
            {
                FLimbEchoChain Chain = Data.Chains[I];
                FLimbEchoBones Limb = Limbs[I];
                Transform SourceUpper = BodyAnimator.GetBoneTransform(Chain.SourceUpper);
                Transform SourceLower = BodyAnimator.GetBoneTransform(Chain.SourceLower);
                if (Limb.Upper == null || Limb.Lower == null || Limb.Upper.parent == null || SourceUpper == null || SourceLower == null)
                {
                    continue;
                }

                Quaternion ToAnchor = Quaternion.Inverse(Limb.Upper.parent.rotation);
                States[I] = new FChainState
                {
                    SourceUpper = SourceUpper,
                    SourceLower = SourceLower,
                    SourceUpperRest = ToAnchor * SourceUpper.rotation,
                    SourceLowerRest = ToAnchor * SourceLower.rotation,
                    UpperRest = ToAnchor * Limb.Upper.rotation,
                    LowerRest = ToAnchor * Limb.Lower.rotation,
                    bValid = true,
                };
            }
        }

        private void LateUpdate()
        {
            Apply(Time.time);
        }

        public void Apply(float Now)
        {
            int Count = States.Length;
            if (Count == 0)
            {
                return;
            }

            HistoryHead = (HistoryHead + 1) % HistorySize;
            HistoryCount = Mathf.Min(HistoryCount + 1, HistorySize);
            HistoryTimes[HistoryHead] = Now;
            for (int I = 0; I < Count; I++)
            {
                if (!States[I].bValid) continue;
                Quaternion ToAnchor = Quaternion.Inverse(Limbs[I].Upper.parent.rotation);
                HistoryUpper[I * HistorySize + HistoryHead] = Delta(ToAnchor * States[I].SourceUpper.rotation, States[I].SourceUpperRest);
                HistoryLower[I * HistorySize + HistoryHead] = Delta(ToAnchor * States[I].SourceLower.rotation, States[I].SourceLowerRest);
            }

            for (int I = 0; I < Count; I++)
            {
                if (!States[I].bValid) continue;
                FLimbEchoChain Chain = Data.Chains[I];
                int Slot = FindSlot(Now - Chain.DelaySeconds);
                Quaternion Anchor = Limbs[I].Upper.parent.rotation;
                Quaternion Sway = ComputeSway(Chain, Now);
                Limbs[I].Upper.rotation = Anchor * Echo(HistoryUpper[I * HistorySize + Slot], States[I].UpperRest, Chain.Weight, Sway);
                Limbs[I].Lower.rotation = Anchor * Echo(HistoryLower[I * HistorySize + Slot], States[I].LowerRest, Chain.Weight, Sway);
            }
        }

        // 기록 중 그 시각 이전의 가장 최근 것 — 기록이 모자라면 가장 오래된 것
        private int FindSlot(float Time)
        {
            int Slot = HistoryHead;
            for (int K = 0; K < HistoryCount; K++)
            {
                Slot = (HistoryHead - K + HistorySize) % HistorySize;
                if (HistoryTimes[Slot] <= Time) break;
            }

            return Slot;
        }

        public static Quaternion Delta(Quaternion SourceNow, Quaternion SourceRest)
        {
            return SourceNow * Quaternion.Inverse(SourceRest);
        }

        public static Quaternion ComputeSway(FLimbEchoChain Chain, float Now)
        {
            float Degrees = Chain.LiftDegrees + Chain.SwayDegrees * Mathf.Sin((Now / Mathf.Max(0.1f, Chain.SwayPeriod) + Chain.SwayPhase) * Mathf.PI * 2f);
            return Quaternion.AngleAxis(Degrees, Chain.SwayAxis.sqrMagnitude > 1e-6f ? Chain.SwayAxis.normalized : Vector3.forward);
        }

        public static Quaternion Echo(Quaternion SourceDelta, Quaternion Rest, float Weight, Quaternion Sway)
        {
            return Sway * Quaternion.SlerpUnclamped(Quaternion.identity, SourceDelta, Weight) * Rest;
        }
    }
}
