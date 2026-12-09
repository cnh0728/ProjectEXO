using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FRopeSagConfig
    {
        [Tooltip("밟는 캐릭터의 발 뼈에서 발바닥까지 내려가는 거리(m).")]
        [Min(0f)] public float SoleOffset = 0.22f;
        [Tooltip("발이 줄에서 옆으로 이 거리(m) 안에 있어야 줄을 누른다.")]
        [Min(0f)] public float SideRadius = 0.6f;
        [Tooltip("발이 줄을 누를 수 있는 최대 깊이(m). 뛰어내리는 발이 줄을 땅까지 끌고 가지 않게 한다.")]
        [Min(0f)] public float MaxDepth = 0.6f;
        [Tooltip("발이 떠난 뒤 줄이 되돌아오는 세기. 클수록 빨리 튄다.")]
        [Min(0f)] public float Stiffness = 160f;
        [Tooltip("출렁임이 잦아드는 빠르기. 작을수록 오래 출렁인다.")]
        [Min(0f)] public float Damping = 5f;
        [Tooltip("컷씬이 끝난 뒤 처짐·속도가 이 값(m)보다 작아지면 계산을 멈춘다.")]
        [Min(0.0001f)] public float RestEpsilon = 0.002f;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Environment/Rope Sag", fileName = "DA_RopeSag_")]
    public sealed class RopeSagData : ScriptableObject
    {
        public FRopeSagConfig Settings = new FRopeSagConfig();
    }
}
