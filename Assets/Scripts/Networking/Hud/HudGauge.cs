using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-02 추가] 게이지 1개: 배경 + 채움 + (선택) 왼쪽 캡션·오른쪽 "현재 / 최대" 라벨.
    /// 채움은 Image.fillAmount 대신 채움 Rect의 anchorMax.x로 한다 (스프라이트 없이 동작, 스프라이트가 없으면 fillAmount는 무시됨).
    /// 값이 바뀐 프레임에만 Rect·텍스트를 갱신해 매 프레임 문자열 할당과 캔버스 리빌드를 피한다.
    /// 게임 로직은 없다. 값은 호출자가 넘긴다.
    /// </summary>
    internal sealed class HudGauge
    {
        public readonly RectTransform Root;
        private readonly RectTransform Fill;
        private readonly Image FillImage;
        private readonly TextMeshProUGUI ValueLabel;
        private readonly Color FillColor;
        private readonly Color DeadColor;

        private float LastValue = float.NaN;
        private float LastMax = float.NaN;
        private bool bLastDead;

        /// <param name="Caption">왼쪽 짧은 캡션 (영문·숫자만. 기본 TMP 폰트에는 한글 글리프가 없다). null이면 없음.</param>
        public HudGauge(Transform Parent, string Name, Vector2 AnchoredPosition, Vector2 Size,
            Color InFillColor, Color BackgroundColor, Color InDeadColor, Color TextColor, float FontSize, string Caption)
        {
            FillColor = InFillColor;
            DeadColor = InDeadColor;

            // 좌상단 앵커·피벗: 해상도가 바뀌어도 왼쪽 위 여백이 유지된다
            Root = HudWidgets.CreateRect(Parent, Name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), AnchoredPosition, Size);
            HudWidgets.AddImage(Root, BackgroundColor);

            Fill = HudWidgets.CreateRect(Root, "Fill", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Fill.offsetMin = Vector2.zero;
            Fill.offsetMax = Vector2.zero;
            FillImage = HudWidgets.AddImage(Fill, FillColor);

            if (!string.IsNullOrEmpty(Caption))
            {
                TextMeshProUGUI CaptionLabel = HudWidgets.CreateLabel(Root, "Caption", FontSize, TextColor, TextAlignmentOptions.MidlineLeft, 6f);
                if (CaptionLabel != null)
                {
                    CaptionLabel.text = Caption;
                }
            }

            ValueLabel = HudWidgets.CreateLabel(Root, "Value", FontSize, TextColor, TextAlignmentOptions.MidlineRight, 6f);
        }

        public void SetActive(bool bActive)
        {
            if (Root.gameObject.activeSelf != bActive)
            {
                Root.gameObject.SetActive(bActive);
            }
        }

        /// <summary>현재/최대 값을 반영한다. bDead면 채움을 회색으로 바꾸고 라벨에 DEAD를 쓴다.</summary>
        public void Set(float Value, float Max, bool bDead = false)
        {
            if (Value == LastValue && Max == LastMax && bDead == bLastDead)
            {
                return;
            }

            LastValue = Value;
            LastMax = Max;
            bLastDead = bDead;

            float Ratio = Max > 0f ? Mathf.Clamp01(Value / Max) : 0f;
            Fill.anchorMax = new Vector2(Ratio, 1f);
            FillImage.color = bDead ? DeadColor : FillColor;

            if (ValueLabel != null)
            {
                if (bDead)
                {
                    ValueLabel.SetText("DEAD");
                }
                else
                {
                    // 정수로 표시: 현재는 올림(살아 있는데 0으로 보이지 않게), 최대는 반올림. SetText(float) 오버로드는 문자열 할당이 없다.
                    ValueLabel.SetText("{0} / {1}", Mathf.Ceil(Value), Mathf.Round(Max));
                }
            }
        }
    }
}
