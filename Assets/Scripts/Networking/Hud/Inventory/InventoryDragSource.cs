using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectEXO.Networking
{
    /// <summary>
    /// [2026-11-09 추가] 인벤토리 슬롯·카드 한 칸을 드래그할 수 있게 하는 얇은 어댑터 (아이템 드롭).
    /// InventoryView가 칸(위젯)을 만들 때 코드로 붙인다 — 프리팹을 고치지 않고, 위젯(InventorySlotWidget·InventoryItemCardWidget)은 표시·클릭만 유지한다.
    /// 좌클릭 드래그만 받고, 어떤 아이템인지·드래그를 시작할 수 있는지(빈 칸·드롭 불가)는 InventoryView가 판단한다.
    /// 드래그 중 비활성화되면(인벤토리 닫힘·목록 재구성) OnEndDrag가 오지 않을 수 있으므로 OnDisable에서 취소한다.
    /// </summary>
    public sealed class InventoryDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private InventoryView Owner;
        private Func<int> GetItemId;
        private Action<bool> ApplyDim;
        private bool bDragging;

        public void Init(InventoryView InOwner, Func<int> InGetItemId, Action<bool> InApplyDim)
        {
            Owner = InOwner;
            GetItemId = InGetItemId;
            ApplyDim = InApplyDim;
        }

        /// <summary>원래 칸을 반투명하게 (드래그 중) / 되돌리기.</summary>
        public void SetDim(bool bDim)
        {
            ApplyDim?.Invoke(bDim);
        }

        public void OnBeginDrag(PointerEventData EventData)
        {
            if (Owner == null || GetItemId == null || EventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            // 빈 칸(0)이거나 드롭할 수 없는 아이템이면 InventoryView가 거부한다
            bDragging = Owner.BeginItemDrag(this, GetItemId(), EventData);
        }

        public void OnDrag(PointerEventData EventData)
        {
            if (bDragging)
            {
                Owner.UpdateItemDrag(EventData);
            }
        }

        public void OnEndDrag(PointerEventData EventData)
        {
            if (!bDragging)
            {
                return;
            }

            bDragging = false;
            Owner.EndItemDrag(EventData);
        }

        private void OnDisable()
        {
            if (bDragging)
            {
                bDragging = false;
                if (Owner != null)
                {
                    Owner.CancelItemDrag();
                }
            }
        }
    }
}
