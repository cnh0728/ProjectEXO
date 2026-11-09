using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-04 추가] 로컬 플레이어의 UI 열림 상태 (인벤토리). 네트워크로 동기화하지 않는다 — 한 플레이어가 인벤토리를 열어도
    /// 다른 플레이어에게는 아무 영향이 없고, Time.timeScale도 건드리지 않는다 (DESIGN-GAMEPLAY-INV-001 §9).
    /// 효과: (1) 열린 동안 소유자의 전투·이동·줍기·무기 전환 입력 읽기를 막는다 (NetworkPlayer.Update의 bCanAct).
    /// (2) 커서를 풀고 닫을 때 열기 직전 상태로 되돌린다 — 그 전에 잠겨 있었으면 다시 잠그고, 이미 풀려 있었으면 그대로 둔다.
    /// 입력(I / Esc)은 PlayerInputReader가 읽고 NetworkPlayer가 이 클래스를 호출한다. 키를 여러 곳에서 읽지 않는다.
    /// </summary>
    public static class LocalUiFocus
    {
        private static CursorLockMode PreviousLockState = CursorLockMode.None;
        private static bool bPreviousCursorVisible = true;

        public static bool bInventoryOpen { get; private set; }

        /// <summary>인벤토리가 닫힌 프레임. 같은 프레임의 Esc를 다른 스크립트(부트스트랩의 커서 해제)가 또 처리하지 않게 한다.</summary>
        public static int InventoryClosedFrame { get; private set; } = -1;

        public static bool bInventoryClosedThisFrame => InventoryClosedFrame == Time.frameCount;

        /// <summary>열림/닫힘이 바뀔 때 (true = 열림). InventoryView가 패널을 켜고 끈다.</summary>
        public static event Action<bool> InventoryOpenChanged;

        // [2026-11-09 추가] 인벤토리 아이템 드래그 중 표시. 드래그 중 Esc는 인벤토리를 닫지 않고 드래그만 취소한다 (InventoryView가 설정, NetworkPlayer가 Esc 처리에서 읽는다).
        public static bool bItemDragging { get; private set; }

        /// <summary>Esc로 드래그 취소가 요청됐다. InventoryView가 듣고 고스트를 치운다.</summary>
        public static event Action ItemDragCancelRequested;

        public static void SetItemDragging(bool bDragging)
        {
            bItemDragging = bDragging;
        }

        public static void RequestCancelItemDrag()
        {
            ItemDragCancelRequested?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            bItemDragging = false;
            ItemDragCancelRequested = null;
            // 도메인 리로드를 끈 에디터 설정에서도 이전 플레이의 열림 상태가 남지 않게 한다
            bInventoryOpen = false;
            InventoryClosedFrame = -1;
            InventoryOpenChanged = null;
        }

        public static void ToggleInventory()
        {
            SetInventoryOpen(!bInventoryOpen);
        }

        public static void SetInventoryOpen(bool bOpen)
        {
            if (bInventoryOpen == bOpen)
            {
                return;
            }

            bInventoryOpen = bOpen;
            if (bOpen)
            {
                PreviousLockState = Cursor.lockState;
                bPreviousCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                InventoryClosedFrame = Time.frameCount;
                // 열기 전에 잠겨 있었을 때만 다시 잠근다. 이미 풀려 있었다면(Esc로 풀어 둔 상태 등) 그 정책을 덮어쓰지 않는다
                if (PreviousLockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = bPreviousCursorVisible;
                }
            }

            InventoryOpenChanged?.Invoke(bOpen);
        }
    }
}
