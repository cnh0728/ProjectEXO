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
        private void RefreshDetail()
        {
            RefreshSajuPreview();
            if (SelectedItemId <= 0 || !TryFindInfo(SelectedItemId, out FInventorySlotInfo Info) || Info.Item == null)
            {
                SetText(ItemNameText, Strings.NoSelection);
                SetText(ItemKindText, string.Empty);
                SetText(ItemDescriptionText, string.Empty);
                SetIcon(null);
                if (ItemEffectRoot != null) ItemEffectRoot.SetActive(false);
                SetAction(Strings.ActionUnavailable, false);
                return;
            }

            ItemData Item = Info.Item;
            SetText(ItemNameText, Item.DisplayName);
            SetText(ItemKindText, Strings.KindName(Item.Kind));
            SetText(ItemDescriptionText, Info.bOwned || Item.Kind == EItemKind.Consumable ? Item.Description : $"{Strings.NotOwned}\n{Item.Description}");
            SetIcon(Item.Icon);

            bool bHeal = Item.Kind == EItemKind.Consumable && Item.HealAmount > 0f;
            bool bEquipInfo = Item.bEquippable && Info.bOwned;
            if (Item.bAccessory)
            {
                RefreshAccessoryDetail(Info);
                return;
            }
            if (ItemEffectRoot != null) ItemEffectRoot.SetActive(bHeal || bEquipInfo);
            if (ItemEffectIcon != null) ItemEffectIcon.SetActive(bHeal);
            if (bHeal) SetText(ItemEffectText, string.Format(Strings.EffectHealFormat, Mathf.RoundToInt(Item.HealAmount), Info.Count, Item.MaxStack));
            else if (bEquipInfo) SetText(ItemEffectText, string.Format(Strings.EffectEquipFormat, Info.Count, Info.HolderCount));

            if (Item.Kind == EItemKind.Consumable)
            {
                SetAction(Strings.ActionUse, Info.bCanUse);
            }
            else if (Item.Kind == EItemKind.Equipment)
            {
                string Label = Info.bEquippedByLocal ? Strings.ActionEquipped : Info.bLockedByPartner ? Strings.ActionLockedByPartner : Strings.ActionEquip;
                SetAction(Label, Info.bCanEquip);
            }
            else
            {
                SetAction(Strings.ActionUnavailable, false);
            }
        }

        private void RefreshDetailTabs()
        {
            bool bSaju = DetailTab == EDetailTab.Saju && bSajuTabEnabled;
            if (ItemInfoPage != null && ItemInfoPage.activeSelf == bSaju) ItemInfoPage.SetActive(!bSaju);
            if (SajuPage != null && SajuPage.activeSelf != bSaju) SajuPage.SetActive(bSaju);
            TintTab(ItemTabButton, ItemTabLabel, !bSaju);
            TintTab(SajuTabButton, SajuTabLabel, bSaju);
            RefreshSajuPreview();

            if (!bSaju)
            {
                return;
            }

            FillMember(LocalMember, Access.GetLocalMember(), Strings.MemberLocalFormat);
            FillMember(PartnerMember, Access.GetPartnerMember(), Strings.MemberPartnerFormat);
        }

        private void FillMember(FSajuMemberTexts Texts, FPartyMemberInfo Member, string TitleFormat)
        {
            if (Texts == null)
            {
                return;
            }

            SetText(Texts.Title, Member.bPresent ? string.Format(TitleFormat, Member.Slot) : (Member.bIsLocal ? Strings.Unknown : Strings.MemberPartnerAbsent));
            SetText(Texts.Nickname, string.Format(Strings.SajuLineFormat, Strings.SajuNicknameLabel, Member.bPresent && !string.IsNullOrEmpty(Member.Nickname) ? Member.Nickname : Strings.Unknown));
            SetText(Texts.Element, string.Format(Strings.SajuLineFormat, Strings.SajuElementLabel, Member.bPresent ? Strings.ElementName(Member.Element) : Strings.Unknown));
            SetText(Texts.Skill, string.Format(Strings.SajuLineFormat, Strings.SajuSkillLabel, Member.bPresent ? Strings.SkillName(Member.PrimarySkill) : Strings.Unknown));
        }

        private void RefreshAccessoryDetail(FInventorySlotInfo Info)
        {
            NetworkPlayer Player = NetworkPlayer.Local;
            if (ItemEffectRoot != null) ItemEffectRoot.SetActive(true);
            if (ItemEffectIcon != null) ItemEffectIcon.SetActive(false);
            string Owned = string.Format(Strings.AccessoryOwnedFormat, Info.Count, Info.EquippedAccessoryCount);
            SetText(ItemEffectText, Owned + System.Environment.NewLine + AccessoryEffectText.Describe(Info.Item, Player, Strings));

            string Label = Strings.ActionEquipAccessory;
            if (!Info.bCanEquipAccessory && Player != null && Info.bOwned)
            {
                Label = Player.InCombat.Value || Player.bIsDead ? Strings.ActionAccessoryInCombat
                    : Player.AccessoryCount >= Player.AccessorySlotCount ? Strings.ActionAccessoryNoSlot : Strings.ActionUnavailable;
            }

            SetAction(Label, Info.bCanEquipAccessory);
        }

        private void SetIcon(Sprite Icon)
        {
            if (ItemIconImage != null)
            {
                ItemIconImage.sprite = Icon;
                ItemIconImage.enabled = Icon != null;
            }
        }

        private void SetAction(string Label, bool bInteractable)
        {
            SetText(ActionLabel, Label);
            if (ActionButton != null)
            {
                ActionButton.interactable = bInteractable;
            }
        }

        private void TintTab(Button Target, TMP_Text Label, bool bActive)
        {
            if (Target != null && Target.targetGraphic is Image TabImage)
            {
                Sprite Wanted = bActive ? TabActiveSprite : TabIdleSprite;
                if (Wanted != null && TabImage.sprite != Wanted)
                {
                    TabImage.sprite = Wanted;
                }
            }

            if (Label != null)
            {
                Label.color = bActive ? Theme.TabTextActive : Theme.TabTextIdle;
            }
        }
    }
}
