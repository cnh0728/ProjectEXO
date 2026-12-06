using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 8-4 일반몹 HP [HUD_E08]: 머리 위 280×16, 전투 상태일 때만, 게이지 공통 규칙. 보스는 화면 보스 바가 맡는다.
    internal sealed class EnemyHealthBarLayer
    {
        private sealed class FBar
        {
            public NetworkEnemy Enemy;
            public UiGauge Gauge;
            public bool bVisible = true;
            public bool bHasScreenBossBar;
        }

        private readonly RectTransform CanvasRect;
        private readonly HudData Data;
        private readonly Stack<FBar> Pool = new Stack<FBar>(8);
        private readonly List<FBar> Active = new List<FBar>(8);
        private readonly Dictionary<NetworkEnemy, FBar> Bound = new Dictionary<NetworkEnemy, FBar>(8);
        private readonly Transform Layer;

        public EnemyHealthBarLayer(RectTransform InCanvasRect, HudData InData)
        {
            CanvasRect = InCanvasRect;
            Data = InData;
            Layer = HudWidgets.CreateStretchRect(InCanvasRect, "EnemyBars");

            for (int I = 0; I < Data.MobBarInitialPool; I++)
            {
                Pool.Push(CreateBar());
            }
        }

        public void Tick(Camera ViewCamera, float Now)
        {
            for (int I = Active.Count - 1; I >= 0; I--)
            {
                FBar Bar = Active[I];
                if (Bar.Enemy == null || !Bar.Enemy.IsSpawned)
                {
                    Release(I);
                }
            }

            List<NetworkEnemy> Registry = NetworkEnemy.Registry;
            for (int I = 0; I < Registry.Count; I++)
            {
                NetworkEnemy Enemy = Registry[I];
                if (Enemy != null && Enemy.IsSpawned && !Bound.ContainsKey(Enemy))
                {
                    Acquire(Enemy);
                }
            }

            if (ViewCamera == null)
            {
                HideAll();
                return;
            }

            Vector3 CameraPosition = ViewCamera.transform.position;
            float MaxSqr = Data.MobMaxDistance * Data.MobMaxDistance;

            for (int I = 0; I < Active.Count; I++)
            {
                FBar Bar = Active[I];
                NetworkEnemy Enemy = Bar.Enemy;

                bool bShow = !Bar.bHasScreenBossBar && Enemy.Config != null && HudVisibilityRules.IsMobBarVisible(Enemy.State);
                Vector3 World = Enemy.transform.position + Vector3.up * Data.MobHeadOffset;
                if (bShow)
                {
                    bShow = (World - CameraPosition).sqrMagnitude <= MaxSqr;
                }

                Vector3 ScreenPoint = default;
                if (bShow)
                {
                    ScreenPoint = ViewCamera.WorldToScreenPoint(World);
                    bShow = ScreenPoint.z > 0f;
                }

                float Ratio = Enemy.Config != null && Enemy.Config.MaxHealth > 0f ? Mathf.Clamp01(Enemy.Health.Value / Enemy.Config.MaxHealth) : 0f;
                if (!bShow)
                {
                    // Reappearing bars start from the current value instead of replaying an old loss.
                    if (Bar.bVisible) SetVisible(Bar, false);
                    Bar.Gauge.ResetRatio(Ratio);
                    continue;
                }

                SetVisible(Bar, true);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
                {
                    Bar.Gauge.Root.anchoredPosition = LocalPoint;
                }

                Bar.Gauge.SetRatio(Ratio, Now);
                Bar.Gauge.Tick(Now);
            }
        }

        public void HideAll()
        {
            for (int I = 0; I < Active.Count; I++)
            {
                SetVisible(Active[I], false);
            }
        }

        private FBar CreateBar()
        {
            Vector2 Center = new Vector2(0.5f, 0.5f);
            UiGauge Gauge = new UiGauge(Layer, "EnemyBar", Center, new Vector2(0.5f, 0f), Vector2.zero, Data.MobBarSize, Data.HealthColor, Data, false);
            FBar Bar = new FBar { Gauge = Gauge };
            SetVisible(Bar, false);
            return Bar;
        }

        private void Acquire(NetworkEnemy Enemy)
        {
            FBar Bar = Pool.Count > 0 ? Pool.Pop() : CreateBar();
            Bar.Enemy = Enemy;
            Bar.Gauge.ResetRatio(1f);
            Bar.bHasScreenBossBar = Enemy.TryGetComponent(out BossHealthBarSource _);
            Active.Add(Bar);
            Bound.Add(Enemy, Bar);
        }

        private void Release(int ActiveIndex)
        {
            FBar Bar = Active[ActiveIndex];
            if (Bar.Enemy != null)
            {
                Bound.Remove(Bar.Enemy);
            }
            else
            {
                RemoveDestroyedKey(Bar);
            }

            Bar.Enemy = null;
            Bar.bHasScreenBossBar = false;
            SetVisible(Bar, false);
            Active.RemoveAt(ActiveIndex);
            Pool.Push(Bar);
        }

        private void RemoveDestroyedKey(FBar Bar)
        {
            NetworkEnemy DestroyedKey = null;
            foreach (KeyValuePair<NetworkEnemy, FBar> Pair in Bound)
            {
                if (ReferenceEquals(Pair.Value, Bar))
                {
                    DestroyedKey = Pair.Key;
                    break;
                }
            }

            if (!ReferenceEquals(DestroyedKey, null))
            {
                Bound.Remove(DestroyedKey);
            }
        }

        private static void SetVisible(FBar Bar, bool bVisible)
        {
            if (Bar.bVisible == bVisible)
            {
                return;
            }

            Bar.bVisible = bVisible;
            Bar.Gauge.SetActive(bVisible);
        }
    }
}
