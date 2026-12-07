using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // INV_E08 weapon/potion cells, INV_E09 storage (left click equip/unequip, right click drop), INV_E04 accessory slots (left click unequip).
    public sealed partial class InventoryView
    {
        private readonly List<FInventorySlotInfo> EquipInfos = new List<FInventorySlotInfo>(4);
        private readonly List<FInventorySlotInfo> PotionInfos = new List<FInventorySlotInfo>(2);
        private readonly List<ItemData> LootKinds = new List<ItemData>(20);
        private readonly List<FStorageKind> StorageKinds = new List<FStorageKind>(20);
        private readonly List<FStorageCell> StorageCells = new List<FStorageCell>(20);
        private FCellView[] WeaponCells;
        private int[] WeaponCellItemIds;
        private FCellView[] StorageViews;
        private int HoveredStorage = -1;

        private void BuildWeaponCells()
        {
            int Count = Mathf.Max(1, Data.WeaponCellCount);
            WeaponCells = new FCellView[Count];
            WeaponCellItemIds = new int[Count];
            for (int I = 0; I < Count; I++)
            {
                Vector2 Position = Data.WeaponCellsPosition + new Vector2(I * (Data.WeaponCellSize + Data.WeaponCellGap), 0f);
                WeaponCells[I] = CreateCell(CenterBlock, "WeaponCell" + I, Position, Data.WeaponCellSize, I, false);
                UiPointerTarget Pointer = WeaponCells[I].Root.GetComponent<UiPointerTarget>();
                Pointer.Hovered = OnWeaponHovered;
                Pointer.LeftClicked = OnWeaponClicked;
            }
        }

        private void BuildStorage()
        {
            int Count = Mathf.Max(1, Data.StorageCellCount);
            int Columns = Mathf.Max(1, Data.StorageColumns);
            float Step = Data.StorageCellSize + Data.StorageCellGap;
            StorageViews = new FCellView[Count];
            for (int I = 0; I < Count; I++)
            {
                Vector2 Position = Data.StoragePosition + new Vector2(I % Columns * Step, I / Columns * Step);
                StorageViews[I] = CreateCell(CenterBlock, "StorageCell" + I, Position, Data.StorageCellSize, I, true);
                UiPointerTarget Pointer = StorageViews[I].Root.GetComponent<UiPointerTarget>();
                Pointer.Hovered = OnStorageHovered;
                Pointer.LeftClicked = OnStorageLeftClicked;
                Pointer.RightClicked = OnStorageRightClicked;
            }
        }

        private void BindSummaryPointers()
        {
            BindSummaryPointer(Summary.WeaponRect, -1);
            for (int I = 0; I < Summary.AccessoryCellCount; I++) BindSummaryPointer(Summary.GetAccessoryRect(I), I);
        }

        private void BindSummaryPointer(RectTransform Root, int Index)
        {
            if (Root == null) return;
            UnityEngine.UI.Image Back = Root.GetComponent<UnityEngine.UI.Image>();
            if (Back != null) Back.raycastTarget = true;
            UiPointerTarget Pointer = Root.gameObject.AddComponent<UiPointerTarget>();
            Pointer.Index = Index;
            Pointer.Hovered = OnSummaryHovered;
            Pointer.LeftClicked = OnAccessorySlotClicked;
        }

        private void RefreshStatusTexts(NetworkPlayer Local)
        {
            if (Local.CombatController != null)
            {
                float Max = Local.CombatController.CombatConfig.MaxHealth;
                SetText(HealthValue, string.Format(Data.HealthValueFormat, Mathf.CeilToInt(Mathf.Max(0f, Local.Health.Value)), Mathf.RoundToInt(Max)));
            }

            EFiveElement Primary = Summary.PrimaryElement;
            if (PrimaryValue != null && SajuUi != null && Primary != ShownPrimary)
            {
                ShownPrimary = Primary;
                SetText(PrimaryValue, SajuUi.GetSkillName(Primary));
                PrimaryValue.color = SajuUi.GetGlyphColor(Primary);
            }
        }

        private void RefreshWeaponCells()
        {
            Access.BuildSection(EInventorySection.Equipment, EquipInfos);
            Access.BuildSection(EInventorySection.Potion, PotionInfos);
            for (int I = 0; I < WeaponCells.Length; I++)
            {
                FInventorySlotInfo Info = default;
                bool bHas = I < EquipInfos.Count;
                if (bHas) Info = EquipInfos[I];
                else if (I - EquipInfos.Count < PotionInfos.Count) Info = PotionInfos[I - EquipInfos.Count];
                WeaponCellItemIds[I] = Info.Item != null ? Info.Item.Id : 0;

                FCellView Cell = WeaponCells[I];
                bool bPotion = Info.Item != null && Info.Item.Kind == EItemKind.Consumable;
                SetIcon(Cell, Info.Item, Info.bOwned ? 1f : Data.UnownedAlpha);
                SetText(Cell.Count, bPotion ? string.Format(Data.PotionCountFormat, Info.Count) : string.Empty);
                Cell.Frame.color = Info.bEquippedByLocal ? Data.SelectedFrameColor : Data.StatusStyle.CellFrameColor;
            }
        }

        private void RefreshStorage(NetworkPlayer Local)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            StorageKinds.Clear();
            if (Inventory != null)
            {
                Inventory.CollectLootKinds(Local.InventorySlot, LootKinds);
                for (int I = 0; I < LootKinds.Count; I++)
                {
                    ItemData Item = LootKinds[I];
                    int Owned = Inventory.GetCount(Local.InventorySlot, Item.Id);
                    StorageKinds.Add(new FStorageKind { ItemId = Item.Id, Count = Owned, EquippedCount = Item.bAccessory ? Local.CountEquippedAccessory(Item.Id) : 0 });
                }
            }

            InventoryStorageRules.ExpandCells(StorageKinds, StorageCells);
            for (int I = 0; I < StorageViews.Length; I++)
            {
                FCellView Cell = StorageViews[I];
                bool bUsed = I < StorageCells.Count;
                ItemData Item = null;
                if (bUsed && Inventory != null) Inventory.TryGetItem(StorageCells[I].ItemId, out Item);
                SetIcon(Cell, Item, 1f);
                SetText(Cell.Count, Item != null && Item.Icon == null ? Item.DisplayName : string.Empty);
                bool bEquipped = bUsed && StorageCells[I].bEquipped;
                if (Cell.Mark.activeSelf != bEquipped) Cell.Mark.SetActive(bEquipped);
                Cell.Frame.color = I == HoveredStorage && bUsed ? Data.HoverFrameColor : Data.StatusStyle.CellFrameColor;
            }
        }

        private static void SetIcon(in FCellView Cell, ItemData Item, float Alpha)
        {
            bool bShow = Item != null && Item.Icon != null;
            Cell.Icon.enabled = bShow;
            Cell.Icon.sprite = bShow ? Item.Icon : null;
            Cell.Icon.color = new Color(1f, 1f, 1f, Alpha);
        }

        private bool TryGetStorageCell(int Index, out FStorageCell Cell)
        {
            Cell = default;
            if (Index < 0 || Index >= StorageCells.Count || Index >= StorageViews.Length) return false;
            Cell = StorageCells[Index];
            return true;
        }

        private void OnWeaponClicked(int Index)
        {
            if (bReadOnly || Index < 0 || Index >= WeaponCellItemIds.Length) return;
            int ItemId = WeaponCellItemIds[Index];
            FInventorySlotInfo Info = Access.GetSlotInfo(FindItem(ItemId));
            if (Info.Item == null) return;
            if (Info.bCanEquip) Access.RequestEquip(ItemId);
            else if (Info.bCanUse) Access.RequestUse(ItemId);
            MarkDirty();
        }

        private void OnStorageLeftClicked(int Index)
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            if (bReadOnly || Local == null || !TryGetStorageCell(Index, out FStorageCell Cell)) return;
            ItemData Item = FindItem(Cell.ItemId);
            if (Item == null || !Item.bAccessory || !Local.bCanChangeAccessories) return;

            if (Cell.bEquipped) Local.RequestUnequipAccessoryItem(Cell.ItemId);
            else if (Local.CanEquipAccessory(Cell.ItemId)) Local.RequestEquipAccessory(Cell.ItemId);
            else if (Local.AccessoryCount >= Local.AccessorySlotCount) ShowNotice(Data.SlotsFullText);
            MarkDirty();
        }

        private void OnStorageRightClicked(int Index)
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            if (bReadOnly || Local == null || !TryGetStorageCell(Index, out FStorageCell Cell)) return;
            int ItemId = Cell.ItemId;
            if (!Cell.bEquipped)
            {
                Access.DropItem(ItemId, 1);
                MarkDirty();
                return;
            }

            if (!Local.bCanChangeAccessories) return;
            DropPopup.Open(Data.DropEquippedConfirmText, () =>
            {
                NetworkPlayer Owner = NetworkPlayer.Local;
                if (Owner != null) Owner.RequestDropEquippedAccessory(ItemId);
                MarkDirty();
            });
        }

        private void OnAccessorySlotClicked(int Index)
        {
            NetworkPlayer Local = NetworkPlayer.Local;
            if (bReadOnly || Local == null || Index < 0 || !Local.bCanChangeAccessories) return;
            if (Local.GetAccessoryAt(Index) > 0) Local.RequestUnequipAccessory(Index);
            MarkDirty();
        }

        private static ItemData FindItem(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            return ItemId > 0 && Inventory != null && Inventory.TryGetItem(ItemId, out ItemData Item) ? Item : null;
        }
    }
}
