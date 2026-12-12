using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [System.Serializable]
    public struct FChainBodyFollowConfig
    {
        [Tooltip("끈이 수평으로 뻗었을 때 고개를 끈 쪽으로 기울이는 각(도).")]
        public float HeadTilt;
        [Tooltip("끈이 오른쪽 끝에 있을 때 고개를 오른쪽으로 돌리는 각(도). 왼쪽이면 반대.")]
        public float HeadTurn;
        [Tooltip("고개가 끈보다 앞서는 각(도, + = 끈이 도는 시계 방향). 머리가 끈을 끌고 가는 것처럼 보인다.")]
        public float HeadLead;
        [Tooltip("상체를 끈 쪽으로 기울이는 각(도).")]
        public float SpineLean;
        [Tooltip("끈이 바닥 쪽으로 내려갈수록 더 기울이는 각(도, 끈이 수직 아래일 때 전부 더해진다).")]
        public float SpineLeanLow;
        [Tooltip("상체가 끈보다 앞서는 각(도). 180이면 끈 반대쪽으로 기울어 버티는 자세.")]
        public float SpineLead;
    }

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

        [Tooltip("끈 위치(0 = 뿌리, 1 = 끝) → 지연이 그 위치까지 쌓인 비율(0~1). 직선이면 본마다 고르게 쌓인다. 앞쪽에서 빨리 쌓고 끝에서 평평하게 두면 뿌리~중간이 휘고 끝은 말리지 않는다.")]
        public AnimationCurve LagProfile = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("물결 — WaveAmplitude가 0이면 없음")]
        [Tooltip("물결이 구간 방향을 흔드는 최대각(도).")]
        [Min(0f)] public float WaveAmplitude;
        [Tooltip("물결 하나의 길이(구간 수).")]
        [Min(0.1f)] public float WaveLength = 4f;
        [Tooltip("물결이 뿌리에서 끝으로 흐르는 빠르기(초당 물결 수).")]
        public float WaveSpeed = 2f;
        [Tooltip("끈 위치(0 = 뿌리, 1 = 끝) → 물결 세기(0~1). 뿌리는 0이어야 몸 따라가기와 어긋나지 않는다.")]
        public AnimationCurve WaveShape = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.55f, 1f), new Keyframe(1f, 0.4f));

        [Header("느릴 때 처짐 — 0이면 끈은 곡선 방향 그대로 뻗는다")]
        [Tooltip("끈이 멈춰 있을 때 본 하나마다 수직 아래 쪽으로 더 꺾이는 각(도). 끝으로 갈수록 쌓여 늘어진다.")]
        [Min(0f)] public float SlackDroop;
        [Tooltip("끈 방향이 이 빠르기(도/초) 이상으로 바뀌면 처짐 없이 팽팽하다. 그보다 느릴수록 SlackDroop에 가까워진다.")]
        [Min(0f)] public float TautSpeed;
        [Tooltip("처져도 끈 끝이 땅에서 이만큼(m)은 떠 있게 처짐을 멈춘다. 곡선 자체가 더 낮게 내려가는 것은 막지 않는다.")]
        [Min(0f)] public float SlackClearance = 0.3f;

        [Header("몸 따라가기 (BoneChainBodyFollow) — 0이면 몸은 클립 그대로")]
        public FChainBodyFollowConfig Follow;

        public FChainBodyFollow BodyFollow => new FChainBodyFollow
        {
            HeadTilt = Follow.HeadTilt,
            HeadTurn = Follow.HeadTurn,
            HeadLead = Follow.HeadLead,
            SpineLean = Follow.SpineLean,
            SpineLeanLow = Follow.SpineLeanLow,
            SpineLead = Follow.SpineLead,
        };

        // 빠르기를 재는 구간(초). 너무 짧으면 곡선 키 사이에서 처짐이 튄다.
        private const float SpeedWindow = 0.1f;

        public float SagFloor(float RootHeight, float ChainLength)
        {
            return ChainLength > 0f ? Mathf.Clamp(-(RootHeight - SlackClearance) / ChainLength, -1f, 1f) : -1f;
        }

        // LastBone = 끈의 마지막 구간 번호. 0이면 끈 길이를 모르는 호출이라 지연은 본마다 고르게 쌓고 물결은 얹지 않는다.
        public void Evaluate(float Time, int Bone, out float X, out float Y, out float Z, float SagFloorY = -1f, int LastBone = 0)
        {
            float Along = LastBone > 0 ? Mathf.Clamp01((float)Bone / LastBone) : 0f;
            // 지연도 시간만으로 정해져 피어마다 같은 자세가 유지된다 (판정 위치 동일)
            float Lag = TimeLag.Evaluate(BoneChainMotionRules.WrapTime(Time, Duration, bLoop)) * (LastBone > 0 ? LagProfile.Evaluate(Along) * LastBone : Bone);
            float T = BoneChainMotionRules.WrapTime(Time - Lag, Duration, bLoop);
            BoneChainMotionRules.SegmentDirection(Angle.Evaluate(T), Bank.Evaluate(T), Lift.Evaluate(T), AngleLag.Evaluate(T), Droop.Evaluate(T), Bone, out X, out Y, out Z);
            if (WaveAmplitude > 0f && LastBone > 0)
            {
                // 물결은 멈춘 끝 자세에서도 계속 흘러야 해서 되감지 않은 시간을 쓴다
                BoneChainMotionRules.WaveAngles(Mathf.Max(0f, Time), Bone, WaveAmplitude * WaveShape.Evaluate(Along), WaveLength, WaveSpeed, out float Side, out float Up);
                BoneChainMotionRules.AddWave(ref X, ref Y, ref Z, Side, Up);
            }

            if (SlackDroop <= 0f || TautSpeed <= 0f)
            {
                return;
            }

            // 처짐도 시간값만으로 정한다 — 뿌리 방향이 SpeedWindow 동안 돈 각으로 빠르기를 잰다
            float Earlier = BoneChainMotionRules.WrapTime(Time - Lag - SpeedWindow, Duration, bLoop);
            BoneChainMotionRules.SegmentDirection(Angle.Evaluate(T), Bank.Evaluate(T), Lift.Evaluate(T), 0f, 0f, 0, out float NX, out float NY, out float NZ);
            BoneChainMotionRules.SegmentDirection(Angle.Evaluate(Earlier), Bank.Evaluate(Earlier), Lift.Evaluate(Earlier), 0f, 0f, 0, out float EX, out float EY, out float EZ);
            float Speed = BoneChainMotionRules.AngleBetween(NX, NY, NZ, EX, EY, EZ) / SpeedWindow;
            BoneChainMotionRules.SagTowardDown(ref X, ref Y, ref Z, SlackDroop * (Bone + 1) * BoneChainMotionRules.SlackFactor(Speed, TautSpeed), SagFloorY);
        }
    }
}
