using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Camera Shake", fileName = "DA_CameraShake_")]
    public sealed class CameraShakeData : ScriptableObject
    {
        [Tooltip("흔들림 세기. 플레이어 피격 흔들림과 같은 단위다 (DA_HitFeedback의 ShakeMinStrength~ShakeStackCap).")]
        [Min(0f)] public float Strength = 0.5f;
        [Tooltip("흔들림이 사라질 때까지 걸리는 시간(초).")]
        [Min(0.01f)] public float Seconds = 0.35f;
        [Tooltip("연출이 켜진 뒤 흔들림이 시작될 때까지의 지연(초). 이펙트 프리팹의 파티클 시작 지연과 같게 둔다.")]
        [Min(0f)] public float Delay;
        [Tooltip("카메라가 이 거리(m) 안이면 세기 전부.")]
        [Min(0f)] public float FullDistance = 6f;
        [Tooltip("카메라가 이 거리(m) 밖이면 흔들리지 않는다. 그 사이는 고르게 줄어든다.")]
        [Min(0f)] public float ZeroDistance = 18f;

        public float StrengthAt(float Distance)
        {
            if (ZeroDistance <= FullDistance)
            {
                return Distance <= FullDistance ? Strength : 0f;
            }

            return Strength * Mathf.Clamp01((ZeroDistance - Distance) / (ZeroDistance - FullDistance));
        }
    }
}
