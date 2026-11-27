using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    public sealed partial class InventoryView
    {
        private InventoryDragSource ActiveDragSource;
        private int DragItemId;
        private RectTransform GhostRect;
        private Canvas GhostCanvas;

        private static void AttachDragSource(GameObject Target, Func<int> GetItemId, Action<bool> ApplyDim, InventoryView Owner)
        {
            InventoryDragSource Source = Target.GetComponent<InventoryDragSource>();
            if (Source == null)
            {
                Source = Target.AddComponent<InventoryDragSource>();
            }

            Source.Init(Owner, GetItemId, ApplyDim);
        }

        private void AttachDragSource(GameObject Target, Func<int> GetItemId, Action<bool> ApplyDim)
        {
            AttachDragSource(Target, GetItemId, ApplyDim, this);
        }

        private RectTransform Boundary => DropBoundary;

        public bool BeginItemDrag(InventoryDragSource Source, int ItemId, PointerEventData EventData)
        {
            if (Access == null || DragItemId > 0 || ItemId <= 0 || !TryFindInfo(ItemId, out FInventorySlotInfo Info) || Info.Item == null || !Info.bCanDrop)
            {
                return false;
            }

            Canvas OwnCanvas = GetComponentInParent<Canvas>();
            GhostCanvas = OwnCanvas != null ? OwnCanvas.rootCanvas : null;
            if (GhostCanvas == null)
            {
                return false;
            }

            DragItemId = ItemId;
            ActiveDragSource = Source;
            Source.SetDim(true);
            CreateGhost(Info.Item);
            MoveGhost(EventData);
            LocalUiFocus.SetItemDragging(true);
            return true;
        }

        public void UpdateItemDrag(PointerEventData EventData)
        {
            if (DragItemId > 0)
            {
                MoveGhost(EventData);
            }
        }

        public void EndItemDrag(PointerEventData EventData)
        {
            if (DragItemId <= 0)
            {
                return;
            }

            int ItemId = DragItemId;
            Camera EventCamera = GhostCanvas != null && GhostCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? GhostCanvas.worldCamera : null;
            RectTransform Area = Boundary;
            bool bInsideScreen = EventData.position.x >= 0f && EventData.position.y >= 0f && EventData.position.x <= Screen.width && EventData.position.y <= Screen.height;
            bool bOutside = bInsideScreen && Area != null && !RectTransformUtility.RectangleContainsScreenPoint(Area, EventData.position, EventCamera);
            ClearItemDrag();
            if (bOutside && Access != null)
            {
                Access.DropItem(ItemId, DropAmountPerDrag);
            }
        }

        public void CancelItemDrag()
        {
            if (DragItemId > 0)
            {
                ClearItemDrag();
            }
        }

        private void ClearItemDrag()
        {
            DragItemId = 0;
            if (ActiveDragSource != null)
            {
                ActiveDragSource.SetDim(false);
            }

            ActiveDragSource = null;
            if (GhostRect != null)
            {
                Destroy(GhostRect.gameObject);
                GhostRect = null;
            }

            LocalUiFocus.SetItemDragging(false);
        }

        private void CreateGhost(ItemData Item)
        {
            GameObject GhostObject = new GameObject("InventoryDragGhost", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            GhostRect = (RectTransform)GhostObject.transform;
            GhostRect.SetParent(GhostCanvas.transform, false);
            GhostRect.SetAsLastSibling();
            GhostRect.sizeDelta = new Vector2(GhostSize, GhostSize);
            CanvasGroup Group = GhostObject.GetComponent<CanvasGroup>();
            Group.alpha = 0.85f;
            Group.blocksRaycasts = false;
            Group.interactable = false;
            Image Picture = GhostObject.GetComponent<Image>();
            Picture.raycastTarget = false;
            Picture.preserveAspect = true;
            if (Item.Icon != null)
            {
                Picture.sprite = Item.Icon;
                return;
            }

            Picture.color = Theme.Selected;
            GameObject LabelObject = new GameObject("Initial", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform LabelRect = (RectTransform)LabelObject.transform;
            LabelRect.SetParent(GhostRect, false);
            LabelRect.anchorMin = Vector2.zero;
            LabelRect.anchorMax = Vector2.one;
            LabelRect.offsetMin = Vector2.zero;
            LabelRect.offsetMax = Vector2.zero;
            TextMeshProUGUI Label = LabelObject.GetComponent<TextMeshProUGUI>();
            Label.raycastTarget = false;
            if (ItemNameText != null)
            {
                Label.font = ItemNameText.font;
            }

            Label.alignment = TextAlignmentOptions.Center;
            Label.fontSize = GhostSize * 0.5f;
            Label.color = Theme.Text;
            Label.text = string.IsNullOrEmpty(Item.DisplayName) ? "?" : Item.DisplayName.Substring(0, 1);
        }

        private void MoveGhost(PointerEventData EventData)
        {
            if (GhostRect == null || GhostCanvas == null)
            {
                return;
            }

            Camera EventCamera = GhostCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? GhostCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)GhostCanvas.transform, EventData.position, EventCamera, out Vector3 World))
            {
                GhostRect.position = World;
            }
        }
    }
}
