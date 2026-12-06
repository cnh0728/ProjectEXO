using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    // 조명마다 전용 렌더링 레이어만 비추고 그 레이어를 해당 대상 렌더러에만 더해, 배경과 다른 대상은 밝아지지 않는다
    public sealed class CharacterReadLights : MonoBehaviour
    {
        [SerializeField] private CharacterReadLightData Data;

        private readonly List<Transform> Targets = new List<Transform>();
        private readonly List<Light> Lamps = new List<Light>();
        private readonly List<Renderer> Tagged = new List<Renderer>();
        private readonly List<uint> TaggedBits = new List<uint>();
        private readonly List<Renderer> RendererScratch = new List<Renderer>();
        private Transform BossRoot;
        private Transform View;
        private float NextScanAt;
        private uint PlayerBit;
        private uint BossBit;
        private bool bReportedNoBoss;

        public CharacterReadLightData LightData => Data;
        public int TargetCount => Targets.Count;

        public static void SetLightLayer(Light Lamp, uint Bit)
        {
            Lamp.renderingLayerMask = (int)Bit;
            // URP는 Light.renderingLayerMask가 아니라 추가 조명 데이터의 레이어로 비출 대상을 고른다
            Lamp.GetUniversalAdditionalLightData().renderingLayers = Bit;
        }

        public static Vector3 ComputeLightPosition(Vector3 Feet, float Height, Vector3 CameraPosition, float TowardCamera)
        {
            Vector3 Flat = CameraPosition - Feet;
            Flat.y = 0f;
            float Length = Flat.magnitude;
            Vector3 Offset = Length > 0.001f ? Flat * (TowardCamera / Length) : Vector3.zero;
            return Feet + Offset + Vector3.up * Height;
        }

        private void OnEnable()
        {
            if (Data == null)
            {
                Debug.LogError($"[{nameof(CharacterReadLights)}] {name}: 데이터가 비었습니다.", this);
                enabled = false;
                return;
            }

            // 보스는 첫 LateUpdate에서 찾는다 — 연출 재생기가 보스 아래에 붙이기 전에 OnEnable이 먼저 불린다
            BossRoot = null;
            bReportedNoBoss = false;
            PlayerBit = 1u << Data.Config.PlayerRenderingLayer;
            BossBit = 1u << Data.Config.BossRenderingLayer;
            View = null;
        }

        private bool TryResolveBoss()
        {
            EnemyAnimatorDriver Driver = GetComponentInParent<EnemyAnimatorDriver>();
            if (Driver == null)
            {
                if (!bReportedNoBoss)
                {
                    bReportedNoBoss = true;
                    Debug.LogError($"[{nameof(CharacterReadLights)}] {name}: 적 아래에 붙지 않았습니다 (유지 줄의 bFollow를 켠다).", this);
                }

                return false;
            }

            BossRoot = Driver.transform;
            Rescan();
            return true;
        }

        private void OnDisable()
        {
            for (int I = 0; I < Tagged.Count; I++)
            {
                if (Tagged[I] != null) Tagged[I].renderingLayerMask &= ~TaggedBits[I];
            }

            Tagged.Clear();
            TaggedBits.Clear();
            Targets.Clear();
            BossRoot = null;
            for (int I = 0; I < Lamps.Count; I++)
            {
                if (Lamps[I] != null) Lamps[I].enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (BossRoot == null && !TryResolveBoss()) return;
            if (Time.time >= NextScanAt) Rescan();

            if (View == null)
            {
                Camera Main = Camera.main;
                if (Main == null) return;
                View = Main.transform;
            }

            FCharacterReadLightConfig Cfg = Data.Config;
            Vector3 CameraPosition = View.position;
            for (int I = 0; I < Targets.Count; I++)
            {
                Light Lamp = Lamps[I];
                Transform Target = Targets[I];
                if (Target == null)
                {
                    Lamp.enabled = false;
                    continue;
                }

                bool bBoss = Target == BossRoot;
                Lamp.transform.position = bBoss
                    ? ComputeLightPosition(Target.position, Cfg.BossHeight, CameraPosition, Cfg.BossTowardCamera)
                    : ComputeLightPosition(Target.position, Cfg.PlayerHeight, CameraPosition, Cfg.PlayerTowardCamera);
                Lamp.enabled = true;
            }
        }

        // shortcut: 주기마다 FindObjectsByType·GetComponentsInChildren로 작은 할당이 생긴다, 플레이어 등록 목록이 생기면 그것으로 바꾼다
        private void Rescan()
        {
            FCharacterReadLightConfig Cfg = Data.Config;
            NextScanAt = Time.time + Cfg.RescanSeconds;

            Targets.Clear();
            Targets.Add(BossRoot);
            PlayerCombatController[] Players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
            for (int I = 0; I < Players.Length; I++) Targets.Add(Players[I].transform);

            for (int I = 0; I < Targets.Count; I++) TagRenderers(Targets[I], I == 0 ? BossBit : PlayerBit);

            while (Lamps.Count < Targets.Count) Lamps.Add(CreateLamp());
            for (int I = 0; I < Lamps.Count; I++)
            {
                ApplyStyle(Lamps[I], Cfg, I == 0);
                if (I >= Targets.Count) Lamps[I].enabled = false;
            }
        }

        private void TagRenderers(Transform Root, uint Bit)
        {
            Root.GetComponentsInChildren(true, RendererScratch);
            for (int I = 0; I < RendererScratch.Count; I++)
            {
                Renderer Item = RendererScratch[I];
                if ((Item.renderingLayerMask & Bit) != 0) continue;
                Item.renderingLayerMask |= Bit;
                Tagged.Add(Item);
                TaggedBits.Add(Bit);
            }
        }

        private Light CreateLamp()
        {
            GameObject Go = new GameObject("ReadLight");
            Go.transform.SetParent(transform, false);
            Light Lamp = Go.AddComponent<Light>();
            Lamp.type = LightType.Point;
            Lamp.shadows = LightShadows.None;
            Lamp.enabled = false;
            return Lamp;
        }

        private void ApplyStyle(Light Lamp, FCharacterReadLightConfig Cfg, bool bBoss)
        {
            Lamp.color = bBoss ? Cfg.BossColor : Cfg.PlayerColor;
            Lamp.intensity = bBoss ? Cfg.BossIntensity : Cfg.PlayerIntensity;
            Lamp.range = bBoss ? Cfg.BossRange : Cfg.PlayerRange;
            SetLightLayer(Lamp, bBoss ? BossBit : PlayerBit);
        }
    }
}
