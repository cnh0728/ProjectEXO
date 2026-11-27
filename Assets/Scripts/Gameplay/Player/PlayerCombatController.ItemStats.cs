using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class PlayerCombatController
    {
        private FPlayerCombatConfig ItemConfig;
        private ItemStatSheet ItemSheet = ItemStatSheet.Empty;

        public ItemStatSheet ItemStats => ItemSheet;
        ItemStatSheet IWeaponHost.ItemStats => ItemSheet;

        public void ApplyItemStats(ItemStatSheet Sheet, ItemProgressionData Rules)
        {
            ItemSheet = Sheet ?? ItemStatSheet.Empty;
            if (Data == null)
            {
                ItemConfig = null;
                return;
            }

            ItemConfig = Data.Config.Clone();
            ItemStatApplier.ApplyToPlayer(Data.Config, ItemSheet, Rules, ItemConfig);
            if (Stamina > ItemConfig.MaxStamina)
            {
                Stamina = ItemConfig.MaxStamina;
            }

            if (Health > ItemConfig.MaxHealth)
            {
                Health = ItemConfig.MaxHealth;
            }
        }
    }
}
