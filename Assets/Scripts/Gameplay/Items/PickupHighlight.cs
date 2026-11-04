using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-04 추가] 줍기 가능 아이템 테두리 강조 [임시] (DEC-034). 로컬 플레이어가 E로 주울 수 있는 가장 가까운 아이템에만 켠다.
    /// 아이템의 MeshFilter마다 같은 메시를 조금 키운 껍데기(뒷면만 그리는 반투명 재질)를 만들어 테두리처럼 보이게 하고, 투명도를 은은하게 깜빡인다.
    /// 로컬 화면 전용 연출이라 동기화하지 않는다. 처음 켤 때 껍데기를 만들어 두고 이후에는 켜고 끄기만 한다.
    /// 정식 이펙트가 오면 <see cref="PickupHighlightData"/>의 재질·수치를 바꾸거나 이 컴포넌트를 교체한다.
    /// </summary>
    public sealed class PickupHighlight : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<MeshRenderer> Shells = new List<MeshRenderer>(4);
        private MaterialPropertyBlock Block;
        private FPickupHighlightConfig Config;
        private bool bOn;
        private float Phase;

        public bool bIsOn => bOn;

        /// <summary>강조를 켜거나 끈다. 처음 켤 때 껍데기를 만든다. 재질이 없으면 아무것도 하지 않는다.</summary>
        public void SetOn(bool bInOn, PickupHighlightData Data)
        {
            if (bInOn && Shells.Count == 0)
            {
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
                Shell.transform.localScale = Vector3.one * Config.OutlineScale;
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

            Phase += Time.deltaTime * Config.PulseFrequency * Mathf.PI * 2f;
            float Alpha = Mathf.Lerp(Config.AlphaMin, Config.AlphaMax, 0.5f + 0.5f * Mathf.Sin(Phase));
            Color Tint = new Color(Config.Color.r, Config.Color.g, Config.Color.b, Alpha);
            Block.SetColor(BaseColorId, Tint);
            for (int I = 0; I < Shells.Count; I++)
            {
                if (Shells[I] != null) Shells[I].SetPropertyBlock(Block);
            }
        }
    }
}
