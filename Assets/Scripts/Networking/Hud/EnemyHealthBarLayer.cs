using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-02 추가] 일반 적 머리 위 HP 바 (DEC-021 ④: 스크린 캔버스 1개 + 월드→스크린 투영 + 풀링).
    /// 적 프리팹은 바꾸지 않는다. <see cref="NetworkEnemy.Registry"/>를 매 프레임 순회해 바를 붙이고,
    /// 디스폰·사망·카메라 뒤·거리 밖이면 숨긴다. 스크린 공간이라 카메라 방향과 무관하게 항상 정면으로 읽힌다.
    /// HP 값은 <see cref="NetworkEnemy.Health"/>(호스트 쓰기 NetworkVariable)를 읽기만 한다.
    /// </summary>
    internal sealed class EnemyHealthBarLayer
    {
        private sealed class FBar
        {
            public NetworkEnemy Enemy;
            public RectTransform Root;
            public RectTransform Fill;
            public float LastRatio = -1f;
            public bool bVisible = true;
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

        /// <summary>매 프레임: 사라진 적의 바 반납 → 새 적에 바 배정 → 위치·채움 갱신.</summary>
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

                // 사망·제거된 적은 바를 숨긴다 (리셋되면 Normal로 돌아와 다시 보인다)
                // [2026-11-14 변경] DEC-064 3단계: 일반몹은 전투 중에만 표시 — 정찰·절 중에는 숨긴다 (기획안 3-5). 보스(Normal·Groggy)는 이전과 같다
                // [2026-11-18 변경] 개발자 지시 "멀리서도 보스 체력 바가 보이는 게 별로다, 가면이 벗겨진 다음에 표시": 보스 전투 전 대기(PreFight) 중에도 숨긴다.
                // 전투가 시작되면(가면·달빛이 꺼지는 순간, DEC-070) 상태가 Normal로 바뀌어 보인다. 재도전으로 대기에 돌아가면 다시 숨는다
                EEnemyState EnemyState = Enemy.State;
                bool bShow = Enemy.Config != null && EnemyState != EEnemyState.Dead && EnemyState != EEnemyState.Patrol && EnemyState != EEnemyState.Bowing
                    && EnemyState != EEnemyState.PreFight
                    && EnemyState != EEnemyState.Intro; // [2026-11-18 추가] DEC-071: 진입 컷씬 중에도 숨긴다 — 컷씬이 끝나 전투가 시작될 때 나타난다
                Vector3 World = Enemy.transform.position + Vector3.up * HeadOffset;
                if (bShow)
                {
                    bShow = (World - CameraPosition).sqrMagnitude <= MaxSqr;
                }

                Vector3 ScreenPoint = default;
                if (bShow)
                {
                    ScreenPoint = ViewCamera.WorldToScreenPoint(World);
                    bShow = ScreenPoint.z > 0f; // 카메라 뒤면 숨김
                }

                SetVisible(Bar, bShow);
                if (!bShow)
                {
                    continue;
                }

                // Screen Space Overlay: 카메라 인자는 null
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
            // 캔버스 중앙 앵커 + 아래 중앙 피벗: anchoredPosition이 곧 스크린 투영점이고, 바는 그 점 위에 놓인다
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
                // 파괴된 적(유니티 null)은 Dictionary 키로 남아 있으므로 참조 동일성으로 찾아 지운다
                RemoveDestroyedKey(Bar);
            }

            Bar.Enemy = null;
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
