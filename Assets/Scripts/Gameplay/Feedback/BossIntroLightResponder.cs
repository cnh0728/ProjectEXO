using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-074: 연출 조명이 진입 컷씬 구간별 조명(<see cref="BossIntroLightDirector"/>)을 따르게 한다 — 달빛 프리팹의 조명에 붙인다.
    /// 켜진 뒤 첫 Update에서 가장 가까운 보스의 조명 계산기를 한 번만 찾는다 (연출 재생기가 프리팹을 원점에서 만든 뒤 자리로 옮기므로 OnEnable에서는 찾지 않는다).
    /// 밝기: 같은 오브젝트에 <see cref="LightIntensityDrift"/>가 있으면 그 Scale에 넣고(드리프트가 덮어쓰지 않게), 없으면 켜질 때 밝기에 곱한다.
    /// 색: 켜질 때 색 → 식은 색. 값이 바뀔 때만 조명에 쓴다. 꺼지면 원래 밝기·색으로 돌린다. 각 피어가 자기 화면에서 계산한다.
    /// </summary>
    [RequireComponent(typeof(Light))]
    [DefaultExecutionOrder(-10)] // LightIntensityDrift(0)의 Update보다 먼저 Scale을 넣는다
    public sealed class BossIntroLightResponder : MonoBehaviour
    {
        private const float Epsilon = 0.0005f;

        [Tooltip("달빛 밝기 배율(단계별로 어두워짐)을 따른다.")]
        [SerializeField] private bool bApplyScale = true;
        [Tooltip("달빛 색 식힘을 따른다.")]
        [SerializeField] private bool bApplyCool = true;
        [Tooltip("키라이트 깜빡임을 따른다.")]
        [SerializeField] private bool bApplyFlicker;
        [Tooltip("이 거리(m) 안의 보스만 따른다.")]
        [Min(1f)] [SerializeField] private float SearchRadius = 60f;

        private Light Target;
        private LightIntensityDrift Drift;
        private BossIntroLightDirector Director;
        private Color BaseColor;
        private float BaseIntensity;
        private bool bSearched;
        private bool bCaptured;
        private float AppliedScale = 1f;
        private float AppliedCool;
        private float AppliedReveal; // [2026-11-18 추가] DEC-075

        public bool bFollowsFlicker => bApplyFlicker;
        public bool bFollowsScale => bApplyScale;
        public bool bFollowsCool => bApplyCool;

        private void OnEnable()
        {
            Target = GetComponent<Light>();
            Drift = GetComponent<LightIntensityDrift>();
            BaseColor = Target.color;
            BaseIntensity = Target.intensity;
            bCaptured = true;
            bSearched = false;
            Director = null;
            AppliedScale = 1f;
            AppliedCool = 0f;
            AppliedReveal = 0f;
        }

        private void OnDisable()
        {
            if (bCaptured && Target != null)
            {
                Target.color = BaseColor;
                if (Drift != null) Drift.Scale = 1f;
                else Target.intensity = BaseIntensity;
            }

            bCaptured = false;
        }

        private void Update()
        {
            if (!bSearched)
            {
                bSearched = true;
                Director = FindNearestDirector();
            }

            float Scale = 1f, Cool = 0f, Reveal = 0f, Flicker = 1f;
            if (Director != null && Director.isActiveAndEnabled)
            {
                Director.Evaluate(out Scale, out Cool, out Reveal, out Flicker);
            }

            float NewScale = (bApplyScale ? Scale : 1f) * (bApplyFlicker ? Flicker : 1f);
            float NewCool = bApplyCool ? Cool : 0f;
            float NewReveal = bApplyCool ? Reveal : 0f; // [2026-11-18 추가] DEC-075: 색을 따르는 조명은 붉은 달빛도 따른다
            if (Mathf.Abs(NewScale - AppliedScale) > Epsilon)
            {
                AppliedScale = NewScale;
                if (Drift != null) Drift.Scale = NewScale;
                else Target.intensity = BaseIntensity * NewScale;
            }

            if (Mathf.Abs(NewCool - AppliedCool) > Epsilon || Mathf.Abs(NewReveal - AppliedReveal) > Epsilon)
            {
                AppliedCool = NewCool;
                AppliedReveal = NewReveal;
                Color Cooled = Color.Lerp(BaseColor, Director != null ? Director.CoolColor : BaseColor, NewCool);
                Target.color = Color.Lerp(Cooled, Director != null ? Director.RevealColor : Cooled, NewReveal);
            }
        }

        private BossIntroLightDirector FindNearestDirector()
        {
            BossIntroLightDirector[] All = FindObjectsByType<BossIntroLightDirector>(FindObjectsSortMode.None);
            BossIntroLightDirector Best = null;
            float BestSqr = SearchRadius * SearchRadius;
            for (int I = 0; I < All.Length; I++)
            {
                float Sqr = (All[I].transform.position - transform.position).sqrMagnitude;
                if (Sqr <= BestSqr)
                {
                    BestSqr = Sqr;
                    Best = All[I];
                }
            }

            return Best;
        }
    }
}
