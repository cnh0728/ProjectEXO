using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 켜질 때마다 열린 각도에서 원래(닫힌) 회전으로 돌아간다. 문짝의 경첩 오브젝트에 붙인다
    [DisallowMultipleComponent]
    public sealed class SwingCloseOnEnable : MonoBehaviour
    {
        [Tooltip("켜진 순간의 각도 — 닫힌 회전에 더하는 로컬 오일러 각(도).")]
        [SerializeField] private Vector3 OpenEuler = new Vector3(0f, 90f, 0f);
        [Tooltip("닫히는 데 걸리는 시간(초).")]
        [SerializeField, Min(0.01f)] private float CloseSeconds = 1.2f;

        private Quaternion ClosedRotation;
        private bool bCaptured;
        private bool bClosed;
        private float StartTime;

        public float Progress => Mathf.Clamp01((Time.time - StartTime) / CloseSeconds);

        private void Awake()
        {
            Capture();
        }

        private void OnEnable()
        {
            Capture();
            StartTime = Time.time;
            bClosed = false;
            transform.localRotation = ClosedRotation * Quaternion.Euler(OpenEuler);
        }

        private void Update()
        {
            if (bClosed) return;
            float T = Progress;
            // 끝에서 빨라지며 쾅 닫히는 느낌 (가속)
            transform.localRotation = Quaternion.Slerp(ClosedRotation * Quaternion.Euler(OpenEuler), ClosedRotation, T * T);
            bClosed = T >= 1f;
        }

        private void Capture()
        {
            if (bCaptured) return;
            bCaptured = true;
            ClosedRotation = transform.localRotation;
        }
    }
}
