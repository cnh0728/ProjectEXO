using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    public struct FDeathScreenFrame
    {
        public EDeathScreen Screen;
        public float OverlayAlpha;
        public bool bButtonVisible;
        public bool bMineReady;
        public bool bPartnerReady;
        public float DefeatAlpha;
        public float LoadingAlpha;
        public byte RevivePercent;
        public bool bReviver;
    }

    // UI 명세서 12 사망 · 13 전멸 · 14 보스 격파 화면. 값이 바뀔 때만 UI를 건드려 캔버스 재빌드를 줄인다.
    public sealed class DeathScreenView
    {
        private readonly DeathScreenData Data;
        private readonly UiCommonData Common;
        private readonly Canvas Canvas;
        private readonly Image Overlay;
        private readonly CanvasGroup Content;
        private readonly TextMeshProUGUI Title;
        private readonly RectTransform TitleRect;
        private readonly TextMeshProUGUI Killer;
        private readonly Button Action;
        private readonly TextMeshProUGUI PartnerReady;
        private readonly TextMeshProUGUI SpectateLabel;
        private readonly Image DefeatOverlay;
        private readonly CanvasGroup DefeatGroup;
        private readonly Image LoadingCover;
        private readonly TextMeshProUGUI ReviveText;

        private EDeathScreen LastScreen = (EDeathScreen)255;
        private float LastOverlay = -1f;
        private float LastDefeat = -1f;
        private float LastLoading = -1f;
        private int LastButtonState = -1;
        private bool bLastPartnerReady;
        private bool bCanvasOn = true;
        private int LastRevive = -1;

        public bool bIsValid => Canvas != null;

        public DeathScreenView(Transform Parent, Vector2 ReferenceResolution, DeathScreenData InData, UiCommonData InCommon, TMP_FontAsset TitleFont, TMP_FontAsset TextFont, Action OnAction)
        {
            Data = InData;
            Common = InCommon;
            Canvas = HudWidgets.CreateOverlayCanvas(Parent, "DeathScreenCanvas", ReferenceResolution, Data.SortingOrder);
            Canvas.gameObject.AddComponent<GraphicRaycaster>();
            RectTransform Root = (RectTransform)Canvas.transform;
            TMP_FontAsset BigFont = TitleFont != null ? TitleFont : TextFont;

            Overlay = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Overlay"), Data.OverlayColor);

            RectTransform ContentRect = HudWidgets.CreateStretchRect(Root, "Content");
            Content = ContentRect.gameObject.AddComponent<CanvasGroup>();
            TitleRect = HudWidgets.CreateTopLeftRect(ContentRect, "Title", Figma(Data.DeathTitlePosition), Data.TitleSize);
            Title = CreateText(TitleRect, BigFont, Data.TitleFontSize, Data.TitleColor, true);
            Killer = CreateText(HudWidgets.CreateTopLeftRect(ContentRect, "Killer", Figma(Data.KillerPosition), Data.KillerSize), TextFont, Data.KillerFontSize, Data.TitleColor, true);
            PartnerReady = CreateText(HudWidgets.CreateTopLeftRect(ContentRect, "PartnerReady", Figma(Data.PartnerReadyPosition), Data.PartnerReadySize), TextFont, Data.PartnerReadyFontSize, Data.PartnerReadyColor, false);
            if (PartnerReady != null)
            {
                PartnerReady.text = Data.PartnerReadyText;
                PartnerReady.gameObject.SetActive(false);
            }

            Action = UiWidgets.CreateButton01(ContentRect, "Action", Data.SpectateLabel, Common, TextFont);
            RectTransform ButtonRect = (RectTransform)Action.transform;
            ButtonRect.anchorMin = ButtonRect.anchorMax = ButtonRect.pivot = new Vector2(0f, 1f);
            ButtonRect.anchoredPosition = Figma(Data.ButtonPosition);
            Action.onClick.AddListener(() => OnAction?.Invoke());

            SpectateLabel = CreateText(HudWidgets.CreateTopLeftRect(Root, "Spectate", Figma(Data.SpectatePosition), Data.SpectateSize), TextFont, Data.SpectateFontSize, Data.SpectateColor, false);
            if (SpectateLabel != null) SpectateLabel.text = Data.SpectateText;

            DefeatOverlay = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "DefeatOverlay"), Data.OverlayColor);
            RectTransform DefeatRect = HudWidgets.CreateStretchRect(Root, "Defeat");
            DefeatGroup = DefeatRect.gameObject.AddComponent<CanvasGroup>();
            DefeatGroup.blocksRaycasts = false;
            TextMeshProUGUI DefeatText = CreateText(HudWidgets.CreateTopLeftRect(DefeatRect, "Text", Figma(Data.DefeatPosition), Data.DefeatSize), BigFont, Data.DefeatFontSize, Data.DefeatColor, true);
            if (DefeatText != null) DefeatText.text = Data.DefeatText;

            ReviveText = CreateText(HudWidgets.CreateTopLeftRect(Root, "Revive", Figma(Data.RevivePosition), Data.ReviveSize), TextFont, Data.ReviveFontSize, Data.ReviveColor, false);
            if (ReviveText != null) ReviveText.gameObject.SetActive(false);

            LoadingCover = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Loading"), Data.LoadingColor);

            Apply(default);
        }

        private static Vector2 Figma(Vector2 Position)
        {
            return new Vector2(Position.x, -Position.y);
        }

        private static TextMeshProUGUI CreateText(RectTransform Rect, TMP_FontAsset Font, float Size, Color Color, bool bAutoSize)
        {
            TextMeshProUGUI Text = HudWidgets.AddText(Rect, Size, Color, TextAlignmentOptions.Center, 0f);
            if (Text == null) return null;
            if (Font != null) Text.font = Font;
            if (bAutoSize)
            {
                // 명세 상자 크기를 넘지 않게 줄인다 (긴 적 이름 포함).
                Text.enableAutoSizing = true;
                Text.fontSizeMax = Size;
                Text.fontSizeMin = Mathf.Min(Size, 16f);
            }

            return Text;
        }

        public void SetKillerName(string Name)
        {
            if (Killer != null) Killer.text = string.Format(Data.KillerFormat, Name);
        }

        public void Apply(in FDeathScreenFrame Frame)
        {
            if (Frame.Screen != LastScreen)
            {
                LastScreen = Frame.Screen;
                bool bWipe = Frame.Screen == EDeathScreen.Wipe;
                bool bContent = Frame.Screen == EDeathScreen.Death || bWipe;
                Content.gameObject.SetActive(bContent);
                if (Title != null)
                {
                    Title.text = bWipe ? Data.WipeTitle : Data.DeathTitle;
                    TitleRect.anchoredPosition = Figma(bWipe ? Data.WipeTitlePosition : Data.DeathTitlePosition);
                }

                if (Killer != null) Killer.gameObject.SetActive(Frame.Screen == EDeathScreen.Death);
                if (SpectateLabel != null) SpectateLabel.gameObject.SetActive(Frame.Screen == EDeathScreen.Spectate);
                LastButtonState = -1;
            }

            bool bAnyVisible = Frame.Screen != EDeathScreen.None || Frame.OverlayAlpha > 0f || Frame.DefeatAlpha > 0f || Frame.LoadingAlpha > 0f || Frame.RevivePercent > 0;
            if (bAnyVisible != bCanvasOn)
            {
                bCanvasOn = bAnyVisible;
                Canvas.enabled = bAnyVisible;
            }

            ApplyRevive(in Frame);
            if (!bAnyVisible) return;

            if (Frame.OverlayAlpha != LastOverlay)
            {
                LastOverlay = Frame.OverlayAlpha;
                SetAlpha(Overlay, Data.OverlayColor, Frame.OverlayAlpha);
                Content.alpha = Frame.OverlayAlpha;
            }

            ApplyButton(in Frame);

            if (Frame.DefeatAlpha != LastDefeat)
            {
                LastDefeat = Frame.DefeatAlpha;
                SetAlpha(DefeatOverlay, Data.OverlayColor, Frame.DefeatAlpha);
                DefeatGroup.alpha = Frame.DefeatAlpha;
            }

            if (Frame.LoadingAlpha != LastLoading)
            {
                LastLoading = Frame.LoadingAlpha;
                SetAlpha(LoadingCover, Data.LoadingColor, Frame.LoadingAlpha);
            }
        }

        private void ApplyButton(in FDeathScreenFrame Frame)
        {
            bool bWipe = Frame.Screen == EDeathScreen.Wipe;
            // 0 숨김, 1 사망(동료 시점), 2 전멸 기본, 3 전멸 동료 대기
            int State = !Frame.bButtonVisible || (Frame.Screen != EDeathScreen.Death && !bWipe) ? 0 : (!bWipe ? 1 : (Frame.bMineReady ? 3 : 2));
            if (State != LastButtonState)
            {
                LastButtonState = State;
                Action.gameObject.SetActive(State != 0);
                if (State != 0)
                {
                    UiWidgets.SetButtonLabel(Action, State == 1 ? Data.SpectateLabel : (State == 2 ? Data.ReviveLabel : Data.WaitingLabel));
                    SetWaiting(State == 3);
                }
            }

            bool bPartnerReady = bWipe && Frame.bButtonVisible && Frame.bPartnerReady && !Frame.bMineReady;
            if (PartnerReady != null && bPartnerReady != bLastPartnerReady)
            {
                bLastPartnerReady = bPartnerReady;
                PartnerReady.gameObject.SetActive(bPartnerReady);
            }
        }

        // 퍼센트가 바뀔 때만 문자열을 만든다.
        private void ApplyRevive(in FDeathScreenFrame Frame)
        {
            int Key = Frame.RevivePercent == 0 ? 0 : (Frame.bReviver ? 1000 : 0) + Frame.RevivePercent;
            if (ReviveText == null || Key == LastRevive) return;
            LastRevive = Key;
            ReviveText.gameObject.SetActive(Key != 0);
            if (Key != 0) ReviveText.text = string.Format(Frame.bReviver ? Data.ReviverFormat : Data.RevivedFormat, Frame.RevivePercent);
        }

        // 13-4 동료 대기: 눌린 모습으로 멈추고 더 누를 수 없다.
        private void SetWaiting(bool bWaiting)
        {
            ColorBlock Colors = Action.colors;
            Colors.disabledColor = bWaiting ? Common.ButtonPressedColor : Common.ButtonDisabledColor;
            Action.colors = Colors;
            Action.interactable = !bWaiting;
            TMP_Text Label = Action.GetComponentInChildren<TMP_Text>(true);
            if (Label != null) Label.color = Common.ButtonTextColor;
        }

        private static void SetAlpha(Graphic Target, Color Base, float Alpha)
        {
            Base.a *= Alpha;
            Target.color = Base;
            bool bOn = Base.a > 0f;
            if (Target.enabled != bOn) Target.enabled = bOn;
        }

        public void Hide()
        {
            Apply(default);
        }
    }
}
