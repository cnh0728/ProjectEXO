using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    // 쓰러진 플레이어 발밑의 부활 범위 원(데칼)과 부활 중·완료 연출. 상태는 Networking 쪽이 Present로 넘긴다.
    [DisallowMultipleComponent]
    public sealed class ReviveZoneVisual : MonoBehaviour
    {
        [SerializeField] private ReviveVisualData Data;

        private Transform Root;
        private DecalProjector Ring;
        private DecalProjector Fill;
        private ParticleSystem Channel;
        private bool bShown;
        private float LastProgress;

        public bool bIsShown => bShown;
        public float RingFade => Ring != null ? Ring.fadeFactor : 0f;
        public float FillDiameter => Fill != null && Fill.enabled ? Fill.size.x : 0f;

        private void Awake()
        {
            if (Data == null)
            {
                Debug.LogError("[ReviveZoneVisual] ReviveVisualData(DA_ReviveVisual)가 비어 있어 부활 범위를 그리지 않습니다.", this);
            }
        }

        private void OnDisable()
        {
            SetShown(false);
        }

        private void OnDestroy()
        {
            if (Root != null) Destroy(Root.gameObject);
        }

        public void Present(bool bShow, float Radius, float Progress, float Time)
        {
            if (Data == null || !bShow || Radius <= 0f)
            {
                SetShown(false);
                return;
            }

            EnsureBuilt();
            SetShown(true);
            FReviveVisualConfig Cfg = Data.Config;
            Progress = Mathf.Clamp01(Progress);
            LastProgress = Progress;
            Root.SetPositionAndRotation(transform.position, Quaternion.identity);

            float Diameter = Radius * 2f;
            bool bReviving = Progress > 0f;
            if (Ring != null)
            {
                Ring.size = new Vector3(Diameter, Diameter, Cfg.ProjectionDepth);
                float Wave = 0.5f + 0.5f * Mathf.Sin(Time * Cfg.IdlePulseHz * Mathf.PI * 2f);
                Ring.fadeFactor = bReviving ? 1f : Mathf.Lerp(Cfg.IdleFadeMin, Cfg.IdleFadeMax, Wave);
            }

            if (Fill != null)
            {
                Fill.enabled = bReviving;
                Fill.size = new Vector3(Diameter * Progress, Diameter * Progress, Cfg.ProjectionDepth);
            }

            if (Channel != null)
            {
                ParticleSystem.EmissionModule Emission = Channel.emission;
                Emission.rateOverTimeMultiplier = bReviving ? Mathf.Lerp(Cfg.ChannelMinRate, Cfg.ChannelMaxRate, Progress) : 0f;
            }
        }

        // 그 자리에서 일어났을 때만 터뜨린다 — 체크포인트 복귀는 진행도가 0인 채로 살아난다.
        public void NotifyRevived()
        {
            if (Data == null || Root == null || LastProgress < Data.Config.CompleteMinProgress)
            {
                LastProgress = 0f;
                return;
            }

            LastProgress = 0f;
            FReviveVisualConfig Cfg = Data.Config;
            if (Cfg.CompleteVfxPrefab != null)
            {
                GameObject Burst = Instantiate(Cfg.CompleteVfxPrefab, Root.position, Quaternion.identity);
                Destroy(Burst, Cfg.CompleteVfxLifetime);
            }
        }

        private void EnsureBuilt()
        {
            if (Root != null)
            {
                return;
            }

            FReviveVisualConfig Cfg = Data.Config;
            Root = new GameObject(name + "_ReviveZone").transform;
            Transform Down = new GameObject("Decals").transform;
            Down.SetParent(Root, false);
            Down.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Ring = CreateDecal(Down, "Ring", Cfg.RingMaterial, Cfg);
            Fill = CreateDecal(Down, "Fill", Cfg.FillMaterial, Cfg);

            if (Cfg.ChannelVfxPrefab != null)
            {
                Channel = Instantiate(Cfg.ChannelVfxPrefab, Root, false).GetComponent<ParticleSystem>();
            }
        }

        private static DecalProjector CreateDecal(Transform Parent, string DecalName, Material DecalMaterial, FReviveVisualConfig Cfg)
        {
            if (DecalMaterial == null)
            {
                return null;
            }

            GameObject Go = new GameObject(DecalName);
            Go.transform.SetParent(Parent, false);
            DecalProjector Projector = Go.AddComponent<DecalProjector>();
            Projector.material = DecalMaterial;
            Projector.pivot = Vector3.zero;
            Projector.startAngleFade = Cfg.AngleFadeStart;
            Projector.endAngleFade = Cfg.AngleFadeEnd;
            return Projector;
        }

        private void SetShown(bool bShow)
        {
            if (bShown == bShow)
            {
                return;
            }

            bShown = bShow;
            if (Root != null) Root.gameObject.SetActive(bShow);
            if (bShow && Channel != null) Channel.Play(true);
        }
    }
}
