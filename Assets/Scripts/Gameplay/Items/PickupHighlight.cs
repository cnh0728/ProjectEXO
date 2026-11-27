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
        private bool bOn;
        private float Phase;
        private bool bHasTint;
        private bool bSuperior;
        private Color ItemTint;

        public bool bIsOn => bOn;

        public void SetOn(bool bInOn, PickupHighlightData Data)
        {
            if (bInOn && Shells.Count == 0)
            {
                bHasTint = TryGetComponent(out WorldItem World) && World.Item != null && World.Item.bAccessory;
                bSuperior = bHasTint && World.Item.Tier == EItemTier.Superior;
                ItemTint = bHasTint ? World.Item.TintColor : Color.white;
                Build(Data);
            }

            bOn = bInOn && Shells.Count > 0;
            for (int I = 0; I < Shells.Count; I++)
            {
                if (Shells[I] != null) Shells[I].enabled = bOn;
            }

            if (bOn) Phase = 0f;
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
                Shell.transform.localScale = Vector3.one * (bSuperior ? Config.SuperiorOutlineScale : Config.OutlineScale);
                Shell.AddComponent<MeshFilter>().sharedMesh = Source.sharedMesh;
                MeshRenderer Renderer = Shell.AddComponent<MeshRenderer>();
                Renderer.sharedMaterial = Config.OutlineMaterial;
                Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Renderer.receiveShadows = false;
                Renderer.enabled = false;
                Shells.Add(Renderer);
            }
        }

        private void Update()
        {
            if (!bOn || Config == null)
            {
                return;
            }

            Phase += Time.deltaTime * (bSuperior ? Config.SuperiorPulseFrequency : Config.PulseFrequency) * Mathf.PI * 2f;
            float Wave = 0.5f + 0.5f * Mathf.Sin(Phase);
            float Alpha = bSuperior ? Mathf.Lerp(Config.SuperiorAlphaMin, Config.SuperiorAlphaMax, Wave) : Mathf.Lerp(Config.AlphaMin, Config.AlphaMax, Wave);
            Color Source = bHasTint ? ItemTint : Config.Color;
            float Brightness = bSuperior ? Config.SuperiorBrightness : 1f;
            Color Tint = new Color(Source.r * Brightness, Source.g * Brightness, Source.b * Brightness, Alpha);
            Block.SetColor(BaseColorId, Tint);
            for (int I = 0; I < Shells.Count; I++)
            {
                if (Shells[I] != null) Shells[I].SetPropertyBlock(Block);
            }
        }
    }
}
