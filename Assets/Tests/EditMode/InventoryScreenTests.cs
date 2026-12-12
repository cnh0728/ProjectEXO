using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class InventoryScreenTests
    {
        private const string DataPath = "Assets/Data/UI/DA_InventoryUi.asset";
        private const string PrefabPath = "Assets/Prefabs/UI/PF_InventoryCanvas.prefab";
        private static readonly string[] LevelScenes = { "Assets/Scenes/LV_Game_Gyeongbokgung.unity", "Assets/Scenes/LV_NetSpike.unity" };

        [Test]
        public void Storage_CountsItemsNotKinds()
        {
            Assert.IsTrue(InventoryStorageRules.CanAddItems(19, 1, 20));
            Assert.IsFalse(InventoryStorageRules.CanAddItems(20, 1, 20));
            Assert.IsFalse(InventoryStorageRules.CanAddItems(19, 2, 20));
            Assert.IsTrue(InventoryStorageRules.CanAddItems(500, 1, 0), "용량 0 = 무제한");
            Assert.IsFalse(InventoryStorageRules.CanAddItems(0, 0, 20));
        }

        [Test]
        public void Storage_ExpandsOneCellPerItemWithEquippedFirst()
        {
            List<FStorageCell> Cells = new List<FStorageCell>();
            InventoryStorageRules.ExpandCells(new[]
            {
                new FStorageKind { ItemId = 7, Count = 3, EquippedCount = 1 },
                new FStorageKind { ItemId = 9, Count = 1, EquippedCount = 5 },
            }, Cells);
            Assert.AreEqual(4, Cells.Count);
            Assert.IsTrue(Cells[0].bEquipped);
            Assert.IsFalse(Cells[1].bEquipped);
            Assert.IsFalse(Cells[2].bEquipped);
            Assert.AreEqual(9, Cells[3].ItemId);
            Assert.IsTrue(Cells[3].bEquipped, "장착 수는 보유 수로 자른다");
        }

        [Test]
        public void Storage_DropEquippedNeedsAnEquippedCopy()
        {
            Assert.IsTrue(InventoryStorageRules.CanDropEquippedCopy(2, 1));
            Assert.IsFalse(InventoryStorageRules.CanDropEquippedCopy(2, 0));
            Assert.IsFalse(InventoryStorageRules.CanDropEquippedCopy(1, 2));
        }

        [Test]
        public void KeyRouting_DownedOpensInventoryOnlyAndEscDoesNothing()
        {
            FUiFocusState Downed = new FUiFocusState { bDowned = true };
            Assert.AreEqual(EUiKeyAction.None, UiKeyRouting.ResolveEsc(Downed), "쓰러진 동안 ESC 메뉴 없음");
            Assert.AreEqual(EUiKeyAction.OpenInventory, UiKeyRouting.ResolveTab(Downed), "쓰러진 동안 Tab = 확인 전용 인벤토리");
            Assert.AreEqual(EUiKeyAction.CloseInventory, UiKeyRouting.ResolveEsc(new FUiFocusState { bDowned = true, bInventoryOpen = true }));
        }

        [Test]
        public void KeyRouting_StatusEscClosesToHud()
        {
            Assert.AreEqual(EUiKeyAction.CloseStatus, UiKeyRouting.ResolveEsc(new FUiFocusState { bMenuOpen = true, bStatusOpen = true }));
        }

        [Test]
        public void Data_MatchesInventorySpec()
        {
            InventoryUiData Data = AssetDatabase.LoadAssetAtPath<InventoryUiData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.AreEqual(20, Data.StorageCellCount);
            Assert.AreEqual(5, Data.StorageColumns);
            Assert.AreEqual(3, Data.WeaponCellCount);
            Assert.AreEqual(new Vector2(736f, 412f), Data.StoragePosition);
            Assert.AreEqual(0.4f, Data.CombatAlpha, 1e-4f);
            Assert.AreEqual(3f, Data.NoticeSeconds, 1e-4f);
            Assert.AreEqual(3, Data.StatusLayout.AccessoryCount);
            Assert.IsNotNull(Data.StatusStyle.CellSprite, "칸 테두리 스프라이트");
            Assert.IsNotNull(Data.StatusStyle.LockSprite, "자물쇠 스프라이트");
            foreach (UnityEngine.Sprite Brush in new[] { Data.StatusStyle.Brush.FillSprite, Data.StatusStyle.Brush.DrySprite, Data.StatusStyle.Brush.FrameSprite })
            {
                Assert.IsNotNull(Brush, "붓획 막대 스프라이트");
                Assert.Greater(Brush.border.x, 0f, Brush.name + " 왼쪽 9분할");
                Assert.Greater(Brush.border.z, 0f, Brush.name + " 오른쪽 9분할");
            }
            Assert.IsNotNull(Data.BackgroundSprite, "바탕 그림");
            Assert.IsNotNull(Data.PrimaryTagSprite, "주스킬 둥근 테두리");
        }

        [Test]
        public void Prefab_ViewIsWired()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            InventoryView View = Prefab.GetComponent<InventoryView>();
            Assert.IsNotNull(View);
            SerializedObject Fields = new SerializedObject(View);
            foreach (string Name in new[] { "Data", "SajuUi", "UiCommon", "Font", "TitleFont" })
            {
                Assert.IsNotNull(Fields.FindProperty(Name).objectReferenceValue, $"InventoryView.{Name}");
            }

            Assert.AreEqual(0, Prefab.transform.childCount, "옛 자식 계층은 비워 둔다 (화면은 코드가 만든다)");
        }

        // The storage grid draws StorageCellCount cells; the host's capacity lives on the scene's PartyInventory.
        [Test]
        public void Scenes_LootCapacityMatchesStorageCells()
        {
            InventoryUiData Data = AssetDatabase.LoadAssetAtPath<InventoryUiData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            foreach (string Path in LevelScenes)
            {
                string Text = File.ReadAllText(Path);
                StringAssert.Contains("LootSlots: " + Data.StorageCellCount + "\n", Text.Replace("\r\n", "\n"), Path);
            }
        }
    }
}
