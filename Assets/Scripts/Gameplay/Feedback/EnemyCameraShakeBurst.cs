using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnemyCameraShakeBurst : MonoBehaviour
    {
        [SerializeField] private CameraShakeData Data;

        private static HitFeedback LocalFeedback;
        private float FireTime;
        private bool bPending;

        public CameraShakeData ShakeData => Data;

        private void OnEnable()
        {
            if (Data == null)
            {
                Debug.LogError($"[EnemyCameraShakeBurst] {name}: CameraShakeData가 비어 있어 흔들리지 않습니다.", this);
                return;
            }

            FireTime = Time.time + Data.Delay;
            bPending = true;
        }

        private void OnDisable()
        {
            bPending = false;
        }

        private void Update()
        {
            if (!bPending || Time.time < FireTime)
            {
                return;
            }

            bPending = false;
            // 화면마다 자기 카메라만 흔든다 — 공격 타임라인이 이미 동기화돼 있어 따로 보낼 것이 없다
            if (LocalFeedback == null) LocalFeedback = FindFirstObjectByType<HitFeedback>();
            if (LocalFeedback == null)
            {
                return;
            }

            float Distance = Vector3.Distance(LocalFeedback.transform.position, transform.position);
            LocalFeedback.PlayShake(Data.StrengthAt(Distance), Data.Seconds);
        }
    }
}
