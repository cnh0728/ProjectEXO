using System;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    // UI 명세서 3-4 확인 팝업: dims and blocks everything behind it, Cancel is selected first, Esc (routed by the owner) closes only the popup.
    public sealed class UiConfirmPopup : MonoBehaviour
    {
        private UiCommonData Data;
        private CanvasGroup Group;
        private TMP_Text Message;
        private Button ConfirmButton;
        private Button CancelButton;
        private Action PendingConfirm;
        private float TargetAlpha;

        // Most recently opened popup, so key routing can close it without knowing which screen owns it.
        public static UiConfirmPopup Current { get; private set; }
        public bool bIsOpen { get; private set; }

        public static UiConfirmPopup Create(Transform Parent, UiCommonData Data, TMP_FontAsset Font)
        {
            RectTransform Root = HudWidgets.CreateStretchRect(Parent, "ConfirmPopup");
            Canvas PopupCanvas = Root.gameObject.AddComponent<Canvas>();
            PopupCanvas.overrideSorting = true;
            PopupCanvas.sortingOrder = Data.PopupSortingOrder;
            Root.gameObject.AddComponent<GraphicRaycaster>();
            UiConfirmPopup Result = Root.gameObject.AddComponent<UiConfirmPopup>();
            Result.Data = Data;
            Result.Group = Root.gameObject.AddComponent<CanvasGroup>();

            Image Dim = HudWidgets.AddImage(HudWidgets.CreateStretchRect(Root, "Dim"), Data.PopupDimColor);
            Dim.raycastTarget = true;

            RectTransform Frame = HudWidgets.CreateRect(Root, "Frame", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Data.PopupSize);
            Image FrameImage = HudWidgets.AddImage(Frame, Color.white);
            FrameImage.sprite = Data.PopupSprite;
            FrameImage.type = Data.PopupSprite != null && Data.PopupSprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            FrameImage.raycastTarget = true;

            RectTransform MessageRect = HudWidgets.CreateRect(Frame, "Message", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Data.PopupMessageTop), new Vector2(-80f, Data.PopupFontSize * 2f));
            Result.Message = HudWidgets.AddText(MessageRect, Data.PopupFontSize, Data.PopupTextColor, TextAlignmentOptions.Center, 0f);
            if (Result.Message != null && Font != null) Result.Message.font = Font;

            float ButtonY = Data.PopupButtonBottom + Data.PopupButtonSize.y * 0.5f - Data.PopupSize.y * 0.5f;
            float ButtonX = (Data.PopupButtonSize.x + Data.PopupButtonGap) * 0.5f;
            Result.ConfirmButton = Result.CreatePopupButton(Frame, "Confirm", Data.ConfirmLabel, new Vector2(-ButtonX, ButtonY), Font);
            Result.CancelButton = Result.CreatePopupButton(Frame, "Cancel", Data.CancelLabel, new Vector2(ButtonX, ButtonY), Font);
            Result.ConfirmButton.onClick.AddListener(() => Result.Close(true));
            Result.CancelButton.onClick.AddListener(() => Result.Close(false));

            Navigation Nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = Result.CancelButton, selectOnLeft = Result.CancelButton };
            Result.ConfirmButton.navigation = Nav;
            Nav.selectOnRight = Result.ConfirmButton;
            Nav.selectOnLeft = Result.ConfirmButton;
            Result.CancelButton.navigation = Nav;

            Result.Group.alpha = 0f;
            Root.gameObject.SetActive(false);
            return Result;
        }

        private Button CreatePopupButton(RectTransform Frame, string Name, string Label, Vector2 Position, TMP_FontAsset Font)
        {
            Button Result = UiWidgets.CreateButton01(Frame, Name, Label, Data, Font);
            RectTransform Rect = (RectTransform)Result.transform;
            Rect.sizeDelta = Data.PopupButtonSize;
            Rect.anchoredPosition = Position;
            return Result;
        }

        private void OnEnable()
        {
            LocalUiFocus.CloseAllRequested += Cancel;
        }

        private void OnDisable()
        {
            LocalUiFocus.CloseAllRequested -= Cancel;
            if (bIsOpen) CloseNow();
        }

        // A second click while already open is ignored, so rapid clicks on the opening button act once.
        public void Open(string Text, Action OnConfirm)
        {
            if (bIsOpen) return;
            bIsOpen = true;
            PendingConfirm = OnConfirm;
            if (Message != null) Message.text = Text;
            gameObject.SetActive(true);
            Group.interactable = true;
            Group.blocksRaycasts = true;
            TargetAlpha = 1f;
            Current = this;
            LocalUiFocus.SetPopupOpen(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(CancelButton.gameObject);
        }

        public void Cancel()
        {
            Close(false);
        }

        private void Close(bool bConfirmed)
        {
            if (!bIsOpen) return;
            Action Confirm = PendingConfirm;
            CloseNow();
            TargetAlpha = 0f;
            if (Data.WindowFadeSeconds <= 0f || !isActiveAndEnabled) gameObject.SetActive(false);
            if (bConfirmed) Confirm?.Invoke();
        }

        private void CloseNow()
        {
            bIsOpen = false;
            PendingConfirm = null;
            Group.interactable = false;
            Group.blocksRaycasts = false;
            if (Current == this) Current = null;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            LocalUiFocus.SetPopupOpen(false);
        }

        private void Update()
        {
            float Step = Data.WindowFadeSeconds > 0f ? Time.unscaledDeltaTime / Data.WindowFadeSeconds : 1f;
            Group.alpha = Mathf.MoveTowards(Group.alpha, TargetAlpha, Step);
            if (!bIsOpen && Group.alpha <= 0f) gameObject.SetActive(false);
        }
    }
}
