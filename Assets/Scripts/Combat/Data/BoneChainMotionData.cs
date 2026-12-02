using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(menuName = "ProjectEXO/Enemy/Bone Chain Motion", fileName = "DA_ChainMotion_")]
    public sealed class BoneChainMotionData : ScriptableObject
    {
        [Tooltip("곡선 길이(초). 공격에 쓰면 공격 시작부터 경과 시간으로 읽는다.")]
        public float Duration = 1f;
        [Tooltip("켜면 Duration마다 처음부터 반복 (대기·걷기). 끄면 끝 자세에서 멈춘다 (공격).")]
        public bool bLoop = true;
        [Tooltip("이 움직임으로 바뀔 때 이전 자세에서 넘어오는 시간(초). 판정 구간과 겹치면 피어마다 자세가 달라지므로 공격 예고 시간보다 짧게.")]
        public float BlendSeconds = 0.15f;

        [Tooltip("시간(초) → 원을 도는 각(도). 0 = 정면, + = 위에서 보아 시계 방향. 계속 늘리면 계속 돈다.")]
        public AnimationCurve Angle = AnimationCurve.Linear(0f, 0f, 1f, 360f);
        [Tooltip("시간(초) → 원을 정면 축으로 기울인 각(도). + = 오른쪽이 아래 (좌우 상모는 +/− 번갈아).")]
        public AnimationCurve Bank = AnimationCurve.Constant(0f, 1f, 0f);
        [Tooltip("시간(초) → 끈을 위로 든 각(도). 음수면 아래로 (앉아 상모의 낮은 원).")]
        public AnimationCurve Lift = AnimationCurve.Constant(0f, 1f, 0f);
        [Tooltip("시간(초) → 본 하나마다 원을 도는 방향 반대로 뒤처지는 각(도). 띠가 휘어 보인다.")]
        public AnimationCurve AngleLag = AnimationCurve.Constant(0f, 1f, 6f);
        [Tooltip("시간(초) → 본 하나마다 아래로 처지는 각(도).")]
        public AnimationCurve Droop = AnimationCurve.Constant(0f, 1f, 0f);
        [Tooltip("시간(초) → 본 하나마다 늦게 따라오는 시간(초). 뿌리의 꺾임이 끝으로 물결처럼 전해져 채찍처럼 보인다. 0이면 끈 전체가 같은 시각 자세.")]
        public AnimationCurve TimeLag = AnimationCurve.Constant(0f, 1f, 0f);

        public void Evaluate(float Time, int Bone, out float X, out float Y, out float Z)
        {
            // 지연도 시간만으로 정해져 피어마다 같은 자세가 유지된다 (판정 위치 동일)
            float Lag = TimeLag.Evaluate(BoneChainMotionRules.WrapTime(Time, Duration, bLoop)) * Bone;
            float T = BoneChainMotionRules.WrapTime(Time - Lag, Duration, bLoop);
            BoneChainMotionRules.SegmentDirection(Angle.Evaluate(T), Bank.Evaluate(T), Lift.Evaluate(T), AngleLag.Evaluate(T), Droop.Evaluate(T), Bone, out X, out Y, out Z);
        }
    }
}
