using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070: "화면은 흑백, 이 오브젝트 위의 세로 기둥 안만 컬러" 화면 효과 (달빛 아래 춤추는 보스).
    /// 전체 화면 패스(PC_Renderer의 ColorZone 패스 + SH_FX_ScreenColorZone)에 중심·반지름·세기를 전역 셰이더 값으로 넘긴다.
    /// 세기가 0이면 패스 자체를 꺼서 평소 프레임 비용이 없다. 각 피어가 자기 카메라로 계산하고 동기화하지 않는다.
    /// 유지 연출(<see cref="ISustainedCueVisual"/>)로 쓰면 꺼질 때 서서히 풀린 뒤 스스로 비활성화된다. 수치는 <see cref="ColorZoneData"/>.
    /// 한 번에 하나만 켜는 것을 전제로 한다 (전역 값 한 벌).
    /// </summary>
    public sealed class ScreenColorZone : MonoBehaviour, ISustainedCueVisual
    {
        public static readonly int CenterId = Shader.PropertyToID("_ExoColorZoneCenter"); // xyz 중심, w 컬러 반지름
        public static readonly int ParamsId = Shader.PropertyToID("_ExoColorZoneParams"); // x 경계 폭, y 세기
        public static readonly int TintId = Shader.PropertyToID("_ExoColorZoneTint"); // [2026-11-19 추가] rgb 구역 안 색, w 사용 여부

        private const float MinStrength = 0.001f;

        [SerializeField] private ColorZoneData Data;
        [Tooltip("PC_Renderer에 추가한 전체 화면 패스 (평소 꺼져 있고 이 컴포넌트가 켠다).")]
        [SerializeField] private ScriptableRendererFeature Feature;

        private bool bHeld;
        private float Blend;
        private Vector3 Center;
        private Camera ViewCamera;

        public ColorZoneData ZoneData => Data;
        public ScriptableRendererFeature RendererFeature => Feature;

        /// <summary>
        /// 화면에 적용할 흑백 세기(0~1). 켜짐 정도 × 카메라 거리 계수 × 데이터의 흑백 세기.
        /// 카메라가 FadeStart보다 멀면 0, FadeFull 안이면 최대, 그 사이는 선형.
        /// </summary>
        public static float ComputeStrength(float InBlend, float CameraDistance, float FadeStartDistance, float FadeFullDistance, float Desaturation)
        {
            float DistanceFactor = FadeStartDistance > FadeFullDistance
                ? 1f - Mathf.InverseLerp(FadeFullDistance, FadeStartDistance, CameraDistance)
                : CameraDistance <= FadeFullDistance ? 1f : 0f;
            return Mathf.Clamp01(InBlend) * DistanceFactor * Mathf.Clamp01(Desaturation);
        }

        private void OnEnable()
        {
            bHeld = true; // 유지 연출 없이 씬에 직접 놓아도 켜진다
            Center = transform.position;
            if (Data == null || Feature == null)
            {
                Debug.LogError("[ScreenColorZone] ColorZoneData 또는 전체 화면 패스(Feature)가 비어 있습니다. 효과가 나오지 않습니다.", this);
            }
        }

        private void OnDisable()
        {
            Blend = 0f;
            Apply(0f);
        }

        public void BeginSustain()
        {
            bHeld = true;
        }

        public void EndSustain()
        {
            bHeld = false; // 중심은 마지막 위치에 두고 서서히 푼다 (보스가 움직이기 시작해도 기둥은 따라가지 않는다)
        }

        private void LateUpdate()
        {
            if (Data == null || Feature == null)
            {
                return;
            }

            if (bHeld)
            {
                Center = transform.position;
            }

            float Duration = bHeld ? Data.FadeInSeconds : Data.FadeOutSeconds;
            Blend = Mathf.MoveTowards(Blend, bHeld ? 1f : 0f, Duration > 0f ? Time.deltaTime / Duration : 1f);

            if (ViewCamera == null || !ViewCamera.isActiveAndEnabled)
            {
                ViewCamera = Camera.main;
            }

            float CameraDistance = 0f;
            if (ViewCamera != null)
            {
                Vector3 ToCamera = ViewCamera.transform.position - Center;
                ToCamera.y = 0f;
                CameraDistance = ToCamera.magnitude;
            }

            Apply(ComputeStrength(Blend, CameraDistance, Data.FadeStartDistance, Data.FadeFullDistance, Data.Desaturation));

            if (!bHeld && Blend <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        private void Apply(float Strength)
        {
            bool bOn = Strength > MinStrength && Data != null;
            if (bOn)
            {
                Shader.SetGlobalVector(CenterId, new Vector4(Center.x, Center.y, Center.z, Mathf.Max(0f, Data.ColorRadius)));
                Shader.SetGlobalVector(ParamsId, new Vector4(Mathf.Max(0.01f, Data.EdgeSoftness), Strength, 0f, 0f));
                // [2026-11-19 추가] 구역 안 색 (w = 1: 셰이더가 적용. 값이 한 번도 안 들어간 전역(0)이면 적용하지 않는다)
                Shader.SetGlobalVector(TintId, new Vector4(Data.ZoneTint.r, Data.ZoneTint.g, Data.ZoneTint.b, 1f));
            }
            else
            {
                Shader.SetGlobalVector(ParamsId, Vector4.zero);
            }

            if (Feature != null && Feature.isActive != bOn)
            {
                Feature.SetActive(bOn);
            }
        }
    }
}
