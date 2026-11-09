using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-09 추가] 인벤토리 아이템 드롭 수치 (DEC-017 패턴: F*Config + *Data, DEC-027 하드코딩 금지).
    /// 드롭 위치(플레이어 앞 거리·랜덤 오프셋·지면 높이·겹침 간격)와 자동 획득 쿨다운. 호스트만 읽는다.
    /// </summary>
    [Serializable]
    public sealed class FItemDropConfig
    {
        [Header("위치")]
        [Tooltip("플레이어 앞쪽 최소 거리 (m).")]
        public float ForwardMin = 1.0f;
        [Tooltip("플레이어 앞쪽 최대 거리 (m).")]
        public float ForwardMax = 1.5f;
        [Tooltip("앞쪽 기준점에서 좌우·앞뒤로 흩뜨리는 반지름 (m).")]
        public float RandomRadius = 0.3f;
        [Tooltip("지면에서 띄울 높이 (m). 월드 아이템이 위아래로 흔들리므로 씬 배치(≈0.7)와 맞춘다.")]
        public float HeightAboveGround = 0.7f;

        [Header("지면·벽 검사")]
        [Tooltip("지면 레이캐스트에 맞는 레이어.")]
        public LayerMask GroundMask = ~0;
        [Tooltip("플레이어에서 드롭 지점까지 벽을 검사하는 레이어. 막히면 벽 앞에 놓는다.")]
        public LayerMask ObstacleMask = ~0;
        [Tooltip("지면 검사 시작 높이 (후보 위치 위, m).")]
        public float GroundProbeUp = 2.0f;
        [Tooltip("지면 검사 최대 하강 거리 (m). 이 안에 지면이 없으면(허공) 플레이어 발밑에 놓는다.")]
        public float GroundProbeDown = 6.0f;
        [Tooltip("벽 검사 레이의 높이 (플레이어 발 기준, m).")]
        public float ObstacleRayHeight = 0.9f;
        [Tooltip("벽 앞에서 물러나는 거리 (m).")]
        public float WallBackoff = 0.3f;

        [Header("겹침 방지")]
        [Tooltip("이미 놓인 월드 아이템과 이 거리 안이면 겹친 것으로 본다 (m).")]
        public float OverlapRadius = 0.5f;
        [Tooltip("겹치면 후보를 바깥으로 벌리는 간격 (m).")]
        public float SpreadStep = 0.4f;
        [Tooltip("겹침을 피하려고 다시 찾는 최대 횟수.")]
        public int MaxSpreadTries = 8;

        [Header("줍기")]
        [Tooltip("드롭 직후 이 시간(초) 동안은 줍기·자동 획득을 막는다.")]
        public float PickupDelaySeconds = 1.5f;
    }
}
