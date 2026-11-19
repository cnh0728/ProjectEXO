using UnityEngine;

// [2026-11-20 변경] 개발자 결정 "_Test 폴더를 없애고 이펙트를 아트 폴더로" — `_Test/Scripts`에서 원래 자리(Gameplay/Feedback)로 되돌렸다(GUID 유지).
// 어셈블리 ProjectEXO.Gameplay 규칙에 맞춰 네임스페이스를 ProjectEXO.VfxTest → ProjectEXO.Gameplay로 바꿨다. 프리팹은 스크립트 GUID로 참조하므로 영향 없음.
namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-19 추가] 무기 궤적(트레일)을 공격 판정 창 동안(+ 연장 시간) 켠다. `Docs/AI/Design/Gameplay/Combat_VFX_Test.md`.
    /// 트레일 이펙트 프리팹(`Assets/Art/VFX/Combat/FX_Trail_*`) 루트에 붙고, 모양·색·폭은 이펙트 프리팹의 TrailRenderer·머티리얼 값에 있다.
    /// 무기 프리팹·`DA_PlayerFeedbackCues`와의 연결은 아직 없다(개발 담당).
    /// 판정 창은 상위의 <see cref="WeaponTrace"/>가 연다 — 소유자에서만 열리므로 원격 피어에는 보이지 않는다 (2인 확장은 미결).
    /// </summary>
    public sealed class WeaponTrailEmitter : MonoBehaviour
    {
        // [2026-11-19 추가] 개발자 요청 "반경이 작다, 시원한 느낌" (B안): 판정 창이 닫힌 뒤에도 이 시간(초)만큼 더 그려 호를 길게 남긴다. 테스트 값.
        [SerializeField, Min(0f)] private float LingerSeconds = 0.12f;

        private TrailRenderer[] Trails;
        private ParticleSystem[] Particles;
        private WeaponTrace Trace;
        private bool bEmitting;
        private float LingerUntil = -1f;
        private bool bWasOpen;
        // [2026-11-19 추가] 휘두름 방향 맞춤: TransformZ 리본은 휘두르는 방향에 따라 텍스처 V(손잡이↔칼끝)가 뒤집힌다.
        // 창이 열린 뒤 처음 움직인 프레임에서 한 번 판정해, 텍스처 V=1(밝은 가장자리)이 항상 칼끝(+Y) 쪽에 오게 Y축으로 180° 돌린다.
        private bool bOrientationPending;
        private Vector3 LastPosition;

        public bool bIsEmitting => bEmitting;

        public float Linger
        {
            get => LingerSeconds;
            set => LingerSeconds = Mathf.Max(0f, value);
        }

        private void Awake()
        {
            Trails = GetComponentsInChildren<TrailRenderer>(true);
            Particles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            Trace = GetComponentInParent<WeaponTrace>();
            SetEmitting(false);
        }

        // 장비가 무기를 Instantiate한 뒤 손 소켓으로 옮기는 경우 OnEnable 때는 아직 부모가 없다.
        private void OnTransformParentChanged()
        {
            Trace = GetComponentInParent<WeaponTrace>();
        }

        private void LateUpdate()
        {
            bool bOpen = Trace != null && Trace.bIsWindowOpen;
            float Now = Time.time;

            // [2026-11-19 변경] 창이 열려 있으면 연장 시각을 계속 밀어 두고, 닫힌 뒤에는 연장 시각까지 그린다.
            if (bOpen) LingerUntil = Now + LingerSeconds;
            bool bWant = bOpen || (bEmitting && Now < LingerUntil);

            if (bWant != bEmitting)
            {
                SetEmitting(bWant);
            }
            else if (bOpen && !bWasOpen)
            {
                // 연장 중에 다음 타(콤보)의 창이 열림: 휘두름 방향이 바뀌었을 수 있어 방향만 다시 판정한다.
                bOrientationPending = true;
            }

            bWasOpen = bOpen;

            // 휘두름 방향 맞춤 (판정은 켜질 때마다 1회)
            if (bEmitting && bOrientationPending)
            {
                Vector3 Delta = transform.position - LastPosition;
                if (Delta.sqrMagnitude > 1e-8f)
                {
                    bOrientationPending = false;
                    if (Vector3.Dot(Vector3.Cross(Delta, transform.forward), transform.up) < 0f)
                    {
                        transform.Rotate(0f, 180f, 0f, Space.Self);
                        for (int I = 0; I < Trails.Length; I++) Trails[I].Clear();
                    }
                }
            }

            LastPosition = transform.position;
        }

        private void SetEmitting(bool bOn)
        {
            bEmitting = bOn;
            bOrientationPending = bOn;
            LastPosition = transform.position;
            for (int I = 0; I < Trails.Length; I++)
            {
                // 새 휘두름이 이전 휘두름의 마지막 점과 이어지지 않게 시작할 때 비운다.
                if (bOn) Trails[I].Clear();
                Trails[I].emitting = bOn;
            }

            for (int I = 0; I < Particles.Length; I++)
            {
                if (bOn) Particles[I].Play(false);
                else Particles[I].Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
