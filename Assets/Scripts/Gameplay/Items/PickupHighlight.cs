using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class PickupHighlight : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<MeshRenderer> Shells = new List<MeshRenderer>(4);
        private MaterialPropertyBlock Block;
        private FPickupHighlightConfig Config;
        private bool bBuilt;
        private bool bOn;
        private bool bIdle;
        private float Phase;
        private bool bHasTint;
        private bool bSuperior;
        private Color ItemTint;
        private Transform Beacon;
        private Renderer[] BeaconRenderers;
        private MaterialPropertyBlock BeaconBlock;
        private float BeaconGroundY;
        private float BeaconPhase;

        public bool bIsOn => bOn;
        public bool bIsIdleShown => bIdle && !bOn && Shells.Count > 0;
        public bool bIdleRequested { get; private set; }

        public void SetIdle(PickupHighlightData Data)
        {
            bIdleRequested = true;
            EnsureBuilt(Data);
            bIdle = Config != null && Config.IdleAlpha > 0f;
            Apply();
        }

        public void SetOn(bool bInOn, PickupHighlightData Data)
        {
            if (bInOn) EnsureBuilt(Data);
            bOn = bInOn && Shells.Count > 0;
            if (bOn) Phase = 0f;
            Apply();
        }

        private void EnsureBuilt(PickupHighlightData Data)
        {
            if (bBuilt)
            {
                return;
            }

            bBuilt = true;
            bHasTint = TryGetComponent(out WorldItem World) && World.Item != null && World.Item.bAccessory;
            bSuperior = bHasTint && World.Item.Tier == EItemTier.Superior;
            ItemTint = bHasTint ? World.Item.TintColor : Color.white;
            Build(Data);
            BuildBeacon();
        }

        private void BuildBeacon()
        {
            if (!bSuperior || Config == null || Config.SuperiorBeaconPrefab == null)
            {
                return;
            }

            Beacon = Instantiate(Config.SuperiorBeaconPrefab, transform).transform;
            BeaconRenderers = Beacon.GetComponentsInChildren<Renderer>(true);
            BeaconBlock = new MaterialPropertyBlock();
            Vector3 Start = transform.position;
            BeaconGroundY = Physics.Raycast(Start, Vector3.down, out RaycastHit Hit, Config.SuperiorBeaconGroundProbe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? Hit.point.y
                : Start.y;
            SetBeaconTint(1f);
        }

        private void SetBeaconTint(float Strength)
        {
            float Intensity = Config.SuperiorBeaconIntensity * Strength;
            BeaconBlock.SetColor(BaseColorId, new Color(ItemTint.r * Intensity, ItemTint.g * Intensity, ItemTint.b * Intensity, Config.SuperiorBeaconAlpha));
            for (int I = 0; I < BeaconRenderers.Length; I++)
            {
                if (BeaconRenderers[I] != null) BeaconRenderers[I].SetPropertyBlock(BeaconBlock);
            }
        }

        // 아이템 루트는 위아래로 떠다니고 돌기 때문에 기둥은 바닥에 똑바로 고정한다.
        private void LateUpdate()
        {
            if (Beacon == null)
            {
                return;
            }

            Vector3 Position = transform.position;
            Beacon.SetPositionAndRotation(new Vector3(Position.x, BeaconGroundY, Position.z), Quaternion.identity);
            if (Config.SuperiorBeaconPulseFrequency > 0f)
            {
                BeaconPhase += Time.deltaTime * Config.SuperiorBeaconPulseFrequency * Mathf.PI * 2f;
                SetBeaconTint(Mathf.Lerp(Config.SuperiorBeaconPulseMin, 1f, 0.5f + 0.5f * Mathf.Sin(BeaconPhase)));
            }
        }

        private void Build(PickupHighlightData Data)
        {
            Config = Data != null ? Data.Config : null;
            if (Config == null || Config.OutlineMaterial == null)
            {
                return;
            }

            Block = new MaterialPropertyBlock();
            MeshFilter[] Filters = GetComponentsInChildren<MeshFilter>(true);
            for (int I = 0; I < Filters.Length; I++)
            {
                MeshFilter Source = Filters[I];
                if (Source.sharedMesh == null || Source.GetComponent<MeshRenderer>() == null)
                {
                    continue;
                }

                GameObject Shell = new GameObject(Source.name + "_Highlight");
                Shell.transform.SetParent(Source.transform, false);
                Shell.AddComponent<MeshFilter>().sharedMesh = Source.sharedMesh;
                MeshRenderer Renderer = Shell.AddComponent<MeshRenderer>();
                Renderer.sharedMaterial = Config.OutlineMaterial;
                Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Renderer.receiveShadows = false;
                Renderer.enabled = false;
                Shells.Add(Renderer);
            }
        }

        private void Apply()
        {
            bool bVisible = bOn || (bIdle && Shells.Count > 0);
            float Scale = Config == null ? 1f : bOn ? (bSuperior ? Config.SuperiorOutlineScale : Config.OutlineScale) : Config.IdleOutlineScale;
            for (int I = 0; I < Shells.Count; I++)
            {
                if (Shells[I] == null) continue;
                Shells[I].enabled = bVisible;
                Shells[I].transform.localScale = Vector3.one * Scale;
            }

            if (bVisible && !bOn) SetTint(Config.IdleAlpha);
        }

        private void Update()
        {
            if (!bOn || Config == null)
            {
                return;
            }

            Phase += Time.deltaTime * (bSuperior ? Config.SuperiorPulseFrequency : Config.PulseFrequency) * Mathf.PI * 2f;
            float Wave = 0.5f + 0.5f * Mathf.Sin(Phase);
            SetTint(bSuperior ? Mathf.Lerp(Config.SuperiorAlphaMin, Config.SuperiorAlphaMax, Wave) : Mathf.Lerp(Config.AlphaMin, Config.AlphaMax, Wave));
        }

        private void SetTint(float Alpha)
        {
            Color Source = bHasTint ? ItemTint : Config.Color;
            float Brightness = bSuperior ? Config.SuperiorBrightness : 1f;
            Block.SetColor(BaseColorId, new Color(Source.r * Brightness, Source.g * Brightness, Source.b * Brightness, Alpha));
            for (int I = 0; I < Shells.Count; I++)
            {
                if (Shells[I] != null) Shells[I].SetPropertyBlock(Block);
            }
        }
    }
}
