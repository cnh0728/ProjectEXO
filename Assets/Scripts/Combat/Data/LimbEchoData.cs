using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FLimbEchoChain
    {
        [Tooltip("편집용 메모 (동작에 쓰지 않는다).")]
        public string Note;
        [Tooltip("따라 할 팔의 위팔 부위. 본 이름이 아니라 Humanoid 부위로 찾는다.")]
        public HumanBodyBones SourceUpper = HumanBodyBones.LeftUpperArm;
        [Tooltip("따라 할 팔의 아래팔 부위.")]
        public HumanBodyBones SourceLower = HumanBodyBones.LeftLowerArm;
        [Tooltip("따라 하는 세기. 0 = 가만히, 1 = 같은 만큼.")]
        [Range(0f, 1.5f)] public float Weight = 0.5f;
        [Tooltip("이만큼(초) 늦게 따라 한다.")]
        [Min(0f)] public float DelaySeconds = 0.12f;
        [Tooltip("따라 할 움직임이 없어도 흔들리는 각(도).")]
        public float SwayDegrees = 4f;
        [Tooltip("흔들림 한 번에 걸리는 시간(초).")]
        [Min(0.1f)] public float SwayPeriod = 2.4f;
        [Tooltip("흔들림 시작 위치 (0~1, 팔마다 다르게 주면 따로 논다).")]
        [Range(0f, 1f)] public float SwayPhase;
        [Tooltip("쉬는 자세를 흔드는 축 둘레로 이만큼(도) 돌려 둔다. 팔을 몸에서 떼어 놓아 옷을 뚫지 않게 하는 용도.")]
        public float LiftDegrees;
        [Tooltip("흔드는 축 (팔이 붙은 척추 본 기준).")]
        public Vector3 SwayAxis = Vector3.forward;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Enemy/Limb Echo", fileName = "DA_LimbEcho_")]
    public sealed class LimbEchoData : ScriptableObject
    {
        [Tooltip("팔 하나당 한 줄. 컴포넌트의 팔 목록과 같은 순서.")]
        public FLimbEchoChain[] Chains = Array.Empty<FLimbEchoChain>();
    }
}
