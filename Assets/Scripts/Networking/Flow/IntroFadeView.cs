using ProjectEXO.Networking.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // 인트로 C09 끝의 하얀 번짐 (인트로 기획안 7-4). 다이얼로그보다 위에 화면 전체를 덮는다.
    public sealed class IntroFadeView
    {
        private readonly GameObject Root;
        private readonly Image Cover;
        private float FromAlpha;
        private float ToAlpha;
        private float StartedAt;
        private float Seconds;

        public IntroFadeView(Transform Parent, int SortingOrder)
        {
            RectTransform Rect = HudWidgets.CreateStretchRect(Parent, "IntroFade");
            Root = Rect.gameObject;
            Canvas Own = Root.AddComponent<Canvas>();
            Own.overrideSorting = true;
            Own.sortingOrder = SortingOrder;
            Cover = HudWidgets.AddImage(Rect, Color.clear);
            Cover.raycastTarget = false;
            Root.SetActive(false);
        }

        public void FadeTo(Color Color, float Alpha, float InSeconds, float Now)
        {
            FromAlpha = Root.activeSelf ? Cover.color.a : 0f;
            ToAlpha = Mathf.Clamp01(Alpha);
            StartedAt = Now;
            Seconds = InSeconds;
            Color.a = FromAlpha;
            Cover.color = Color;
            Root.SetActive(true);
            Tick(Now);
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        public void Tick(float Now)
        {
            if (!Root.activeSelf) return;
            float T = Seconds > 0f ? Mathf.Clamp01((Now - StartedAt) / Seconds) : 1f;
            Color C = Cover.color;
            C.a = Mathf.Lerp(FromAlpha, ToAlpha, T);
            Cover.color = C;
            if (T >= 1f && ToAlpha <= 0f) Root.SetActive(false);
        }
    }
}
