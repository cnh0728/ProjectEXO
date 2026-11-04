using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>[2026-11-04 추가] 카메라 시점 하나 (일반 / 조준). 두 시점 사이를 섞어서 쓴다 (DEC-032).</summary>
    [Serializable]
    public sealed class FCameraProfile
    {
        /// <summary>피벗에서 카메라까지 거리(m).</summary>
        public float Distance = 5f;
        /// <summary>캐릭터 발에서 피벗까지 높이(m).</summary>
        public float PivotHeight = 1.6f;
        /// <summary>피벗을 카메라 오른쪽으로 미는 거리(m). 어깨 너머 시점은 양수.</summary>
        public float ShoulderOffset = 0f;
        public float FieldOfView = 60f;
        /// <summary>마우스 감도 배율. 조준 중에는 낮춰 세밀하게 겨눈다.</summary>
        public float SensitivityScale = 1f;
    }

    /// <summary>
    /// [2026-11-04 추가] 플레이어 3인칭 카메라 수치 [임시] (DEC-032). 이전 ThirdPersonFollowCamera의 인라인 필드(값 동일)를 옮기고 조준 시점을 더했다 (DEC-027).
    /// </summary>
    [Serializable]
    public sealed class FPlayerCameraConfig
    {
        [Header("시점")]
        public FCameraProfile Normal = new FCameraProfile();
        public FCameraProfile Aim = new FCameraProfile { Distance = 1.8f, PivotHeight = 1.55f, ShoulderOffset = 0.55f, FieldOfView = 40f, SensitivityScale = 0.6f };

        [Header("조작")]
        public float LookSensitivityDegreesPerUnit = 0.15f;
        public float MinPitch = -30f;
        public float MaxPitch = 60f;
        public float FollowSharpness = 14f;

        [Header("조준 (활 당기는 동안)")]
        /// <summary>일반 ↔ 조준 시점이 섞이는 빠르기. 클수록 빨리 바뀐다.</summary>
        public float AimBlendSharpness = 12f;
        public float AimMinPitch = -60f;
        public float AimMaxPitch = 60f;
        /// <summary>조준선 레이 최대 거리(m). 아무것도 안 맞으면 이 거리 앞 지점을 겨눈다.</summary>
        public float AimMaxDistance = 80f;
    }

    /// <summary>[2026-11-04 추가] 플레이어 카메라 수치 ScriptableObject (DA_PlayerCamera). 씬의 ThirdPersonFollowCamera가 참조한다.</summary>
    [CreateAssetMenu(fileName = "DA_PlayerCamera", menuName = "ProjectEXO/Camera/Player Camera Data")]
    public sealed class PlayerCameraData : ScriptableObject
    {
        [SerializeField] private FPlayerCameraConfig Values = new FPlayerCameraConfig();

        public FPlayerCameraConfig Config => Values;
    }
}
