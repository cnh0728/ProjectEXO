using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FCharacterReadLightConfig
    {
        [Tooltip("플레이어 조명이 비추는 렌더링 레이어 번호(1~31). 플레이어 렌더러에만 더한다. 0(Default)은 배경까지 비추므로 쓰지 않는다.")]
        [FormerlySerializedAs("RenderingLayer")]
        [Range(1, 31)] public int PlayerRenderingLayer = 1;
        [Tooltip("보스 조명이 비추는 렌더링 레이어 번호(1~31). 보스 렌더러에만 더한다. 플레이어 레이어와 달라야 보스 조명이 플레이어를 비추지 않는다.")]
        [Range(1, 31)] public int BossRenderingLayer = 2;

        [Header("조명")]
        [FormerlySerializedAs("LightColor")]
        public Color PlayerColor = new Color(0.55f, 0.7f, 0.95f);
        public Color BossColor = new Color(0.55f, 0.7f, 0.95f);
        [Min(0f)] public float PlayerIntensity = 3f;
        [Min(0f)] public float BossIntensity = 6f;
        [FormerlySerializedAs("Range")]
        [Min(0.1f)] public float PlayerRange = 3f;
        [Min(0.1f)] public float BossRange = 3f;

        [Header("위치 (대상 발밑 기준)")]
        [Tooltip("플레이어 조명 높이(m).")]
        [Min(0f)] public float PlayerHeight = 1.3f;
        [Tooltip("보스 조명 높이(m). 보스 키에 맞춘다.")]
        [Min(0f)] public float BossHeight = 2.4f;
        [Tooltip("플레이어에서 카메라 쪽으로 떨어뜨리는 수평 거리(m). 멀수록 위아래가 고르게 밝다.")]
        [FormerlySerializedAs("TowardCamera")]
        [Min(0f)] public float PlayerTowardCamera = 1f;
        [Tooltip("보스에서 카메라 쪽으로 떨어뜨리는 수평 거리(m). 멀수록 위아래가 고르게 밝다.")]
        [Min(0f)] public float BossTowardCamera = 1f;

        [Tooltip("플레이어 목록·렌더러를 다시 찾는 간격(초). 무기 교체·재접속을 반영한다.")]
        [Min(0.2f)] public float RescanSeconds = 2f;
    }

    [CreateAssetMenu(fileName = "DA_CharacterReadLight", menuName = "ProjectEXO/Feedback/Character Read Light")]
    public sealed class CharacterReadLightData : ScriptableObject
    {
        public FCharacterReadLightConfig Config = new FCharacterReadLightConfig();
    }
}
