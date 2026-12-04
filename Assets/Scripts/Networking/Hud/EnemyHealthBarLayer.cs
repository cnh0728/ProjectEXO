using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    internal sealed class EnemyHealthBarLayer
    {
        private sealed class FBar
        {
            public NetworkEnemy Enemy;
            public RectTransform Root;
            public RectTransform Fill;
            public float LastRatio = -1f;
            public bool bVisible = true;
            public bool bHasScreenBossBar;
        }

        private readonly RectTransform CanvasRect;
        private readonly Vector2 BarSize;
        private readonly Color FillColor;
        private readonly Color BackgroundColor;
        private readonly Stack<FBar> Pool = new Stack<FBar>(8);
        private readonly List<FBar> Active = new List<FBar>(8);
        private readonly Dictionary<NetworkEnemy, FBar> Bound = new Dictionary<NetworkEnemy, FBar>(8);
        private readonly Transform Layer;

        public EnemyHealthBarLayer(RectTransform InCanvasRect, Vector2 InBarSize, Color InFillColor, Color InBackgroundColor, int InitialPool)
        {
            CanvasRect = InCanvasRect;
            BarSize = InBarSize;
            FillColor = InFillColor;
            BackgroundColor = InBackgroundColor;
            Layer = HudWidgets.CreateStretchRect(InCanvasRect, "EnemyBars");

            for (int I = 0; I < InitialPool; I++)
            {
                Pool.Push(CreateBar());
            }
        }

        public void Tick(Camera ViewCamera, float HeadOffset, float MaxDistance)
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
            float MaxSqr = MaxDistance * MaxDistance;

            for (int I = 0; I < Active.Count; I++)
            {
                FBar Bar = Active[I];
                NetworkEnemy Enemy = Bar.Enemy;

                EEnemyState EnemyState = Enemy.State;
                bool bShow = !Bar.bHasScreenBossBar && Enemy.Config != null && EnemyState != EEnemyState.Dead && EnemyState != EEnemyState.Patrol && EnemyState != EEnemyState.Bowing
                    && EnemyState != EEnemyState.Investigate
                    && EnemyState != EEnemyState.PreFight
                    && EnemyState != EEnemyState.Intro;
                Vector3 World = Enemy.transform.position + Vector3.up * HeadOffset;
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

                SetVisible(Bar, bShow);
                if (!bShow)
                {
                    continue;
                }

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
                {
                    Bar.Root.anchoredPosition = LocalPoint;
                }

                float Ratio = Mathf.Clamp01(Enemy.Health.Value / Enemy.Config.MaxHealth);
                if (Ratio != Bar.LastRatio)
                {
                    Bar.LastRatio = Ratio;
                    Bar.Fill.anchorMax = new Vector2(Ratio, 1f);
                }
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
            RectTransform Root = HudWidgets.CreateRect(Layer, "EnemyBar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, BarSize);
            HudWidgets.AddImage(Root, BackgroundColor);

            RectTransform Fill = HudWidgets.CreateRect(Root, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Fill.offsetMin = Vector2.zero;
            Fill.offsetMax = Vector2.zero;
            HudWidgets.AddImage(Fill, FillColor);

            FBar Bar = new FBar { Root = Root, Fill = Fill };
            SetVisible(Bar, false);
            return Bar;
        }

        private void Acquire(NetworkEnemy Enemy)
        {
            FBar Bar = Pool.Count > 0 ? Pool.Pop() : CreateBar();
            Bar.Enemy = Enemy;
            Bar.LastRatio = -1f;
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
            Bar.Root.gameObject.SetActive(bVisible);
        }
    }
}
