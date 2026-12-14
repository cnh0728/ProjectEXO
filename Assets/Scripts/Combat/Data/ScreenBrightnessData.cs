using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_ScreenBrightness", menuName = "ProjectEXO/UI/Screen Brightness")]
    public sealed class ScreenBrightnessData : ScriptableObject
    {
        [Tooltip("설정 슬라이더를 맨 왼쪽에 뒀을 때의 감마 보정. 0 = 아트 원본 밝기.")]
        [Range(-1f, 1f)] public float MinGamma = -0.1f;
        [Tooltip("설정 슬라이더를 맨 오른쪽에 뒀을 때의 감마 보정.")]
        [Range(-1f, 1f)] public float MaxGamma = 0.35f;
        [Tooltip("설정을 바꾼 적 없는 플레이어의 슬라이더 위치 (0~1).")]
        [Range(0f, 1f)] public float DefaultValue = 0.5f;
        [Tooltip("구역·연출·피격 Volume보다 높아야 항상 적용된다.")]
        public float VolumePriority = 1000f;

        public float ResolveGamma(float Value) => Mathf.Lerp(MinGamma, MaxGamma, Value);
    }
}
