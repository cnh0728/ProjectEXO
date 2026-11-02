using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-02 추가] 1차 전투 HUD용 런타임 uGUI 생성 도우미 (DEC-021 ②: 프리팹 대신 코드로 Canvas 계층을 만든다).
    /// HUD는 입력을 받지 않으므로 GraphicRaycaster·EventSystem을 두지 않고 모든 Graphic은 raycastTarget=false다.
    /// TMP 텍스트는 TMP Essential Resources(`TMP Settings`)가 있을 때만 만든다. 없으면 <see cref="TMP_Settings.defaultFontAsset"/>가 NRE를 내므로 게이지만 그린다.
    /// </summary>
    internal static class HudWidgets
    {
        private static bool bTmpChecked;
        private static bool bTmpAvailable;

        /// <summary>
        /// TMP Essential Resources가 임포트돼 있는가 (Window > TextMeshPro > Import TMP Essential Resources).
        /// [2026-11-02 변경] <see cref="TMP_Settings.instance"/> 대신 Resources.Load로 확인한다 — instance 접근은 에디터(MPPM 클론 포함)에서 임포터 창을 띄우기 때문 (DEC-022 ⑥).
        /// 결과는 도메인 수명 동안 캐시한다.
        /// </summary>
        public static bool bHasTmpResources
        {
            get
            {
                if (!bTmpChecked)
                {
                    bTmpChecked = true;
                    bTmpAvailable = Resources.Load<TMP_Settings>("TMP Settings") != null;
                }

                return bTmpAvailable;
            }
        }

        public static Canvas CreateOverlayCanvas(Transform Parent, string Name, Vector2 ReferenceResolution, int SortingOrder)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Go.transform.SetParent(Parent, false);

            Canvas Result = Go.GetComponent<Canvas>();
            Result.renderMode = RenderMode.ScreenSpaceOverlay;
            Result.sortingOrder = SortingOrder;

            // 해상도 대응: 1920×1080 기준으로 폭·높이를 반반 맞춘다. 앵커는 각 위젯이 정한다.
            CanvasScaler Scaler = Go.GetComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = ReferenceResolution;
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            Scaler.matchWidthOrHeight = 0.5f;
            return Result;
        }

        public static RectTransform CreateRect(Transform Parent, string Name, Vector2 AnchorMin, Vector2 AnchorMax, Vector2 Pivot, Vector2 AnchoredPosition, Vector2 Size)
        {
            GameObject Go = new GameObject(Name, typeof(RectTransform));
            Go.transform.SetParent(Parent, false);
            RectTransform Rect = (RectTransform)Go.transform;
            Rect.anchorMin = AnchorMin;
            Rect.anchorMax = AnchorMax;
            Rect.pivot = Pivot;
            Rect.anchoredPosition = AnchoredPosition;
            Rect.sizeDelta = Size;
            return Rect;
        }

        /// <summary>좌상단 앵커·피벗 Rect (해상도가 바뀌어도 왼쪽 위 여백 유지).</summary>
        public static RectTransform CreateTopLeftRect(Transform Parent, string Name, Vector2 AnchoredPosition, Vector2 Size)
        {
            return CreateRect(Parent, Name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), AnchoredPosition, Size);
        }

        /// <summary>부모를 꽉 채우는 RectTransform (앵커 0~1, 오프셋 0).</summary>
        public static RectTransform CreateStretchRect(Transform Parent, string Name)
        {
            RectTransform Rect = CreateRect(Parent, Name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Rect.offsetMin = Vector2.zero;
            Rect.offsetMax = Vector2.zero;
            return Rect;
        }

        public static Image AddImage(RectTransform Rect, Color Color)
        {
            Image Result = Rect.gameObject.AddComponent<Image>();
            Result.color = Color;
            Result.raycastTarget = false;
            return Result;
        }

        /// <summary>이미 있는 Rect에 TMP 텍스트를 붙인다. TMP 리소스가 없으면 null (호출자가 null 허용).</summary>
        public static TextMeshProUGUI AddText(RectTransform Rect, float FontSize, Color Color, TextAlignmentOptions Alignment, float HorizontalMargin)
        {
            if (!bHasTmpResources)
            {
                return null;
            }

            TextMeshProUGUI Result = Rect.gameObject.AddComponent<TextMeshProUGUI>();
            Result.fontSize = FontSize;
            Result.color = Color;
            Result.alignment = Alignment;
            Result.textWrappingMode = TextWrappingModes.NoWrap;
            Result.overflowMode = TextOverflowModes.Overflow;
            Result.margin = new Vector4(HorizontalMargin, 0f, HorizontalMargin, 0f);
            Result.raycastTarget = false;
            return Result;
        }

        /// <summary>부모를 채우는 TMP 라벨. TMP 리소스가 없으면 null을 돌려준다 (호출자가 null 허용).</summary>
        public static TextMeshProUGUI CreateLabel(Transform Parent, string Name, float FontSize, Color Color, TextAlignmentOptions Alignment, float HorizontalMargin)
        {
            if (!bHasTmpResources)
            {
                return null;
            }

            RectTransform Rect = CreateStretchRect(Parent, Name);
            return AddText(Rect, FontSize, Color, Alignment, HorizontalMargin);
        }

        /// <summary>[2026-11-02 추가] 좌상단 고정 위치의 단독 TMP 라벨 (닉네임용). TMP 리소스가 없으면 null.</summary>
        public static TextMeshProUGUI CreateTopLeftLabel(Transform Parent, string Name, Vector2 AnchoredPosition, Vector2 Size, float FontSize, Color Color)
        {
            if (!bHasTmpResources)
            {
                return null;
            }

            RectTransform Rect = CreateTopLeftRect(Parent, Name, AnchoredPosition, Size);
            return AddText(Rect, FontSize, Color, TextAlignmentOptions.MidlineLeft, 2f);
        }
    }
}
