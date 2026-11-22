using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FSpringCollisionCapsule
    {
        public string Note;
        public HumanBodyBones StartBone = HumanBodyBones.Spine;
        public bool bHasEnd = true;
        public HumanBodyBones EndBone = HumanBodyBones.Chest;
        public float Extend;
        public float RadiusStartRatio = 0.2f;
        public float RadiusEndRatio = 0.2f;
    }

    [Serializable]
    public sealed class FSpringChainConfig
    {
        [Range(0f, 1f)] public float Stiffness = 0.05f;
        [Range(0f, 1f)] public float Damping = 0.12f;
        public Vector3 Gravity = new Vector3(0f, -9.8f, 0f);
        [Min(1)] public int Substeps = 4;
        [Min(1)] public int ConstraintIterations = 2;
        [Min(0.001f)] public float MaxFrameSeconds = 0.05f;
        [Range(0f, 1f)] public float RingLinkStiffness;
        public bool bRingLinkOpen;
        public bool bHasFloor;
        public float FloorHeight = 0.02f;
        [Min(0f)] public float FloorClearance;
        public Vector3 FloorWidthAxis = Vector3.up;
        public bool bCollideSegments;
        [Min(0f)] public float MaxParticleSpeed;
        [Min(0f)] public float FlutterAccel;
        [Min(0f)] public float FlutterFrequency = 1.2f;
        [Min(0f)] public float FlutterWaves = 1f;

        [Range(0f, 1f)] public float BendStiffness;
        public bool bTransportTwist;
        [Range(0f, 1f)] public float NormalDamping;
        [Min(0f)] public float TipDampingScale = 1f;
        [Tooltip("끝 질점 강성 배율 (1 = 끔). 질점 강성 = Stiffness × 이 값^(한 가닥에서의 위치 0~1). 0.01이면 가운데가 뿌리의 1/10, 끝이 1/100 — 뿌리는 모양을 지키고 끝으로 갈수록 중력·관성에 맡긴다.")]
        [Range(0f, 1f)] public float TipStiffnessScale = 1f;
        [Tooltip("관성 무시 비율 (0 = 끔). 첫 체인 뿌리가 한 프레임에 움직인 거리의 이 비율만큼 모든 질점을 속도 없이 함께 옮긴다. 몸이 빠르게 움직일 때(쓰러짐) 머리카락이 뒤에 남아 들리는 것을 막는다.")]
        [Range(0f, 1f)] public float RootFollow;
        [Min(0f)] public float DampingReferenceSeconds;
        public FSpringCollisionCapsule[] Capsules = Array.Empty<FSpringCollisionCapsule>();
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Spring Chain", fileName = "DA_Spring_")]
    public sealed class SpringChainData : ScriptableObject
    {
        public FSpringChainConfig Config = new FSpringChainConfig();
    }
}
