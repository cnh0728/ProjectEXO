using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FWeakPointConfig
    {
        [Tooltip("원거리 표식 조건이 되는 약점 후보 본. 전투 중(평상시 상태) 이 중 하나가 무작위로 켜지고, 원거리로 맞히면 다른 본으로 바뀐다. 비우면 약점 없음 = 원거리로는 표식을 새길 수 없다.")]
        public HumanBodyBones[] Bones = Array.Empty<HumanBodyBones>();
        [Tooltip("약점 판정 반지름(m). 본에서 다음 본까지의 선분(끝 본은 점)으로부터 이 거리 안이 약점이다. 투사체가 맞는 피격 영역 크기이기도 하다.")]
        [Min(0.01f)] public float HitRadius = 0.3f;
        [Tooltip("호스트가 적중 지점을 다시 확인할 때 더 주는 여유(m). 클라이언트와 호스트의 애니메이션 차이만큼.")]
        [Min(0f)] public float HostTolerance = 0.25f;
        [Tooltip("빛나는 영역 반지름(m). 선분으로부터 이 거리까지 몸 표면이 빛난다.")]
        [Min(0.01f)] public float GlowRadius = 0.3f;
        [Tooltip("약점 주기(초). 이 시간마다 한 번 ActiveSeconds 동안 켜진다 (꺼짐 → 켜짐 순서). 활을 든 살아 있는 플레이어가 있을 때만 시간이 흐른다.")]
        [Min(0f)] public float CycleSeconds = 30f;
        [Tooltip("한 주기에서 약점이 켜져 있는 시간(초). 0이거나 주기 이상이면 활을 든 동안 항상 켜짐.")]
        [Min(0f)] public float ActiveSeconds = 10f;
        [Tooltip("약점 적중 시 HP 피해 배수.")]
        [Min(0f)] public float DamageMultiplier = 1.5f;

        public bool bEnabled => Bones != null && Bones.Length > 0;
    }
}
