using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // 엔딩 장면 B~D의 전체 화면 그림 (엔딩 기획안 5~7장). 다이얼로그 아래에 깔리고 천천히 커진다
    public sealed class EndingImageView
    {
        private readonly GameObject Root;
        private readonly Image Back;
        private readonly Image Front;
        private FEndingImage Current;
        private FEndingImage Previous;
        private float StartedAt;
        private float PreviousStartedAt;
        private float FadeSeconds;

        public EndingImageView(Transform Parent, int SortingOrder)
        {
            RectTransform Rect = HudWidgets.CreateStretchRect(Parent, "EndingImages");
            Root = Rect.gameObject;
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = SortingOrder;
            HudWidgets.AddImage(HudWidgets.CreateStretchRect(Rect, "Backing"), Color.black).raycastTarget = false;
            Back = AddLayer(Rect, "Back");
            Front = AddLayer(Rect, "Front");
            Root.SetActive(false);
        }

        public void Show(in FEndingImage Value, float CrossFadeSeconds, float Now)
        {
            Previous = Current;
            PreviousStartedAt = StartedAt;
            Current = Value;
            StartedAt = Now;
            FadeSeconds = Root.activeSelf ? CrossFadeSeconds : 0f;
            Back.sprite = Previous.Image;
            Back.enabled = FadeSeconds > 0f;
            Front.sprite = Current.Image;
            Root.SetActive(true);
            Tick(Now);
        }

        public void Hide()
        {
            Root.SetActive(false);
            Back.sprite = null;
            Front.sprite = null;
            Current = default;
            Previous = default;
        }

        public void Tick(float Now)
        {
            if (!Root.activeSelf) return;
            float Fade = FadeSeconds > 0f ? Mathf.Clamp01((Now - StartedAt) / FadeSeconds) : 1f;
            Front.color = new Color(1f, 1f, 1f, Fade);
            if (Back.enabled)
            {
                Place(Back.rectTransform, Previous, Now - PreviousStartedAt);
                Back.enabled = Fade < 1f;
            }

            Place(Front.rectTransform, Current, Now - StartedAt);
        }

        // Pivot = 확대 중심이라 커져도 화면 밖으로 비는 곳이 없다
        private static void Place(RectTransform Rect, in FEndingImage Value, float Elapsed)
        {
            float T = Value.ZoomSeconds > 0f ? Mathf.Clamp01(Elapsed / Value.ZoomSeconds) : 1f;
            float Scale = Mathf.Lerp(1f, Value.EndScale, T);
            Rect.pivot = new Vector2(Value.bPanRight ? T : Value.Focus.x, Value.Focus.y);
            Rect.anchoredPosition = Vector2.Scale(Rect.pivot - new Vector2(0.5f, 0.5f), Rect.sizeDelta);
            Rect.localScale = new Vector3(Scale, Scale, 1f);
        }

        private static Image AddLayer(RectTransform Parent, string Name)
        {
            RectTransform Rect = HudWidgets.CreateStretchRect(Parent, Name);
            Image Layer = HudWidgets.AddImage(Rect, Color.white);
            Layer.raycastTarget = false;
            AspectRatioFitter Fitter = Rect.gameObject.AddComponent<AspectRatioFitter>();
            Fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            Fitter.aspectRatio = 16f / 9f;
            return Layer;
        }
    }
}
