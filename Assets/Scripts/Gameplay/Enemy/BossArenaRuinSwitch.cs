using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 페이즈 전환 뒤 전장을 무너진 모습으로 바꾼다. 원래 건물은 아트 씬에 있으므로 씬을 고치지 않고 실행 중에만 렌더러·조명을 끄고 되돌린다(DEC-072와 같은 방식).
    public sealed class BossArenaRuinSwitch : MonoBehaviour
    {
        [SerializeField] private EnemyBrain Boss;
        [SerializeField] private BossArenaRuinData Data;
        [Tooltip("무너진 모습(PF_ENV_*Ruin). 평소에는 꺼 둔다.")]
        [SerializeField] private GameObject RuinRoot;

        private readonly List<Renderer> HiddenRenderers = new List<Renderer>();
        private readonly List<Light> HiddenLights = new List<Light>();
        private EnemyFeedbackPlayer Presented;
        private EEnemyState LastState = EEnemyState.Normal;
        private float PhaseChangeBeganAt;
        private bool bSeenRuin;
        private bool bRuined;

        public bool bIsRuined => bRuined;
        public int HiddenRendererCount => HiddenRenderers.Count;
        public int HiddenLightCount => HiddenLights.Count;

        private void Awake()
        {
            if (Boss == null || Data == null || RuinRoot == null)
            {
                Debug.LogError($"[{nameof(BossArenaRuinSwitch)}] {name}: 보스·무너짐 데이터·무너진 모습 참조가 비었습니다.", this);
                enabled = false;
                return;
            }

            // EnemyBrain.State는 호스트에서만 돈다. 모든 피어에서 동기화된 상태는 연출 쪽이 받는다
            Presented = Boss.GetComponentInChildren<EnemyFeedbackPlayer>(true);
            if (Presented == null)
            {
                Debug.LogError($"[{nameof(BossArenaRuinSwitch)}] {name}: 보스에 EnemyFeedbackPlayer가 없어 상태를 알 수 없습니다.", this);
                enabled = false;
                return;
            }

            RuinRoot.SetActive(false);
        }

        private void OnDisable()
        {
            Apply(false);
        }

        private void Update()
        {
            EEnemyState State = Presented.PresentedState;
            if (State == EEnemyState.PhaseChange && LastState != EEnemyState.PhaseChange)
            {
                PhaseChangeBeganAt = Time.time;
            }

            LastState = State;
            FBossArenaRuinConfig Cfg = Data.Config;
            bool bWant = BossArenaRuinRules.IsRuined(Boss.BossPhaseCutStage, Cfg.RuinStage, State == EEnemyState.PhaseChange,
                Time.time - PhaseChangeBeganAt, GetSwapSeconds(Cfg.RuinStage), bSeenRuin);
            if (bWant) bSeenRuin = true;
            if (bWant != bRuined) Apply(bWant);
        }

        private float GetSwapSeconds(int Stage)
        {
            FBossRuleConfig Rules = Boss.CombatConfig != null ? Boss.CombatConfig.Boss : null;
            int Index = Stage - 1;
            return Rules != null && Rules.Phases != null && Index >= 0 && Index < Rules.Phases.Length ? Rules.Phases[Index].RelocateSeconds : -1f;
        }

        private void Apply(bool bRuin)
        {
            bRuined = bRuin;
            if (RuinRoot != null) RuinRoot.SetActive(bRuin);
            if (bRuin)
            {
                HideOriginal();
                return;
            }

            for (int I = 0; I < HiddenRenderers.Count; I++)
            {
                if (HiddenRenderers[I] != null) HiddenRenderers[I].enabled = true;
            }

            for (int I = 0; I < HiddenLights.Count; I++)
            {
                if (HiddenLights[I] != null) HiddenLights[I].enabled = true;
            }

            HiddenRenderers.Clear();
            HiddenLights.Clear();
        }

        // 아트 씬은 따로 불러오므로 참조를 들고 있지 않고 바꿀 때마다 찾는다 (페이즈 전환에 한 번)
        private void HideOriginal()
        {
            FBossArenaRuinConfig Cfg = Data.Config;
            Bounds Area = Cfg.Area;
            foreach (MeshRenderer Renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!Renderer.enabled || Renderer.transform.IsChildOf(RuinRoot.transform) || !IsTarget(Renderer, Cfg, Area)) continue;
                Renderer.enabled = false;
                HiddenRenderers.Add(Renderer);
            }

            foreach (Light Lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!Lamp.enabled || !IsBuildingLight(Lamp, gameObject.scene, Area, Cfg.LightMinHeight)) continue;
                Lamp.enabled = false;
                HiddenLights.Add(Lamp);
            }
        }

        // 보스·연출(게임 씬)과 플레이어에 붙은 조명은 건물 조명이 아니다 — 끄면 얼굴·캐릭터 조명이 페이즈 2 내내 꺼진다
        public static bool IsBuildingLight(Light Lamp, UnityEngine.SceneManagement.Scene GameplayScene, Bounds Area, float MinHeight)
        {
            if (Lamp.type == LightType.Directional || Lamp.gameObject.scene == GameplayScene) return false;
            if (Lamp.GetComponentInParent<PlayerCombatController>(true) != null) return false;
            Vector3 At = Lamp.transform.position;
            return At.y >= MinHeight && Area.Contains(At);
        }

        public static bool IsTarget(MeshRenderer Renderer, FBossArenaRuinConfig Cfg, Bounds Area)
        {
            MeshFilter Filter = Renderer.GetComponent<MeshFilter>();
            Mesh Shared = Filter != null ? Filter.sharedMesh : null;
            if (Shared != null && System.Array.IndexOf(Cfg.HideMeshes, Shared) >= 0) return true;
            return System.Array.IndexOf(Cfg.HideMaterials, Renderer.sharedMaterial) >= 0 && Area.Contains(Renderer.bounds.center);
        }
    }
}
