using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FCameraProfile
    {
        [Tooltip("피벗에서 카메라까지 거리(m).")]
        public float Distance = 5f;
        [Tooltip("캐릭터 발에서 피벗까지 높이(m).")]
        public float PivotHeight = 1.6f;
        [Tooltip("피벗을 카메라 오른쪽으로 미는 거리(m). 어깨 너머 시점은 양수.")]
        public float ShoulderOffset = 0f;
        public float FieldOfView = 60f;
        [Tooltip("마우스 감도 배율. 조준 중에는 낮춰 세밀하게 겨눈다.")]
        public float SensitivityScale = 1f;
    }

    [Serializable]
    public sealed class FCameraOcclusionFadeConfig
    {
        public bool bEnabled = true;
        [Tooltip("가리는 벽에 끼울 구멍 셰이더 (SH_LitOcclusionHole, URP Lit 복사본).")]
        public Shader HoleShader;
        [Tooltip("캐릭터 주변에 뚫는 구멍의 반지름(m, 캐릭터 깊이 기준). 캐릭터보다 카메라 쪽에 있는 벽만 뚫린다.")]
        public float HoleRadius = 4.5f;
        [Tooltip("구멍 가장자리를 디더링으로 흐리는 폭(m).")]
        public float HoleEdge = 0.8f;
        [Tooltip("구멍 자리에 다시 그리는 벽의 불투명도 (0 = 완전히 뚫림, 0.1 = 90% 투명). 렌더러의 Render Objects(ExoHoleGhost)가 그린다.")]
        [Range(0f, 1f)] public float HoleOpacity = 0.1f;
        [Tooltip("초당 구멍 세기 변화량 (0 = 없음, 1 = 다 뚫림). 클수록 빨리 열리고 빨리 닫힌다.")]
        public float FadeSpeed = 4f;
        [Tooltip("캐릭터 머리 → 카메라 사이를 훑는 구의 반지름(m).")]
        public float ProbeRadius = 0.25f;
        [Tooltip("맞은 면의 법선 y가 이 값보다 크면 바닥으로 보고 투명하게 하지 않는다.")]
        [Range(-1f, 1f)] public float MaxUpNormal = 0.7f;
    }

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
        [Tooltip("일반 ↔ 조준 시점이 섞이는 빠르기. 클수록 빨리 바뀐다.")]
        public float AimBlendSharpness = 12f;
        public float AimMinPitch = -60f;
        public float AimMaxPitch = 60f;
        [Tooltip("조준선 레이 최대 거리(m). 아무것도 안 맞으면 이 거리 앞 지점을 겨눈다.")]
        public float AimMaxDistance = 80f;

        [Header("관전 (UI 명세서 12-5)")]
        [Tooltip("관전 카메라가 동료가 보는 쪽(등 뒤)으로 돌아가는 빠르기. 클수록 바로 따라간다.")]
        [Min(0f)] public float SpectateYawSharpness = 4f;

        [Header("벽 투명화")]
        public FCameraOcclusionFadeConfig OcclusionFade = new FCameraOcclusionFadeConfig();
    }

    [CreateAssetMenu(fileName = "DA_PlayerCamera", menuName = "ProjectEXO/Camera/Player Camera Data")]
    public sealed class PlayerCameraData : ScriptableObject
    {
        [SerializeField] private FPlayerCameraConfig Values = new FPlayerCameraConfig();
        // 빌드가 구멍 셰이더 변형을 지우지 않게 붙잡아 두는 머티리얼 (실행 중에 쓰지 않음). CameraOcclusionFadeTests가 빠진 조합을 잡는다
        [SerializeField] private Material[] FadeVariantKeepers = Array.Empty<Material>();

        public FPlayerCameraConfig Config => Values;
        public Material[] VariantKeepers => FadeVariantKeepers;
    }
}
