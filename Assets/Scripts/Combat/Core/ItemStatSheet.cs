using System.Collections.Generic;

namespace ProjectEXO.Combat.Core
{
    public sealed class ItemStatSheet
    {
        public const int FieldCount = 25;

        private readonly float[] AlwaysValues = new float[FieldCount];
        private readonly float[] OwnMarkValues = new float[FieldCount];
        private readonly float[] OwnGroggyValues = new float[FieldCount];
        private readonly List<FNoPrimaryEntry> NoPrimaryEntries = new List<FNoPrimaryEntry>(4);
        private readonly List<float> ItemRates = new List<float>(8);
        private readonly List<bool> ItemActive = new List<bool>(8);
        private FFiveElementValues Qi;

        public static readonly ItemStatSheet Empty = new ItemStatSheet();

        public int ItemCount => ItemRates.Count;
        public FFiveElementValues QiLetters => Qi;

        public float Get(EItemStatField Field) => AlwaysValues[(int)Field];
        public float GetOwnMark(EItemStatField Field) => OwnMarkValues[(int)Field];
        public float GetOwnGroggy(EItemStatField Field) => OwnGroggyValues[(int)Field];
        public float GetItemRate(int Index) => Index >= 0 && Index < ItemRates.Count ? ItemRates[Index] : 0f;
        public bool IsItemActive(int Index) => Index >= 0 && Index < ItemActive.Count && ItemActive[Index];

        public void CollectNoPrimary(EPlayerSkill Skill, List<float> Into)
        {
            for (int I = 0; I < NoPrimaryEntries.Count; I++)
            {
                if (NoPrimaryEntries[I].Skill == Skill)
                {
                    Into.Add(NoPrimaryEntries[I].Value);
                }
            }
        }

        public void Clear()
        {
            System.Array.Clear(AlwaysValues, 0, FieldCount);
            System.Array.Clear(OwnMarkValues, 0, FieldCount);
            System.Array.Clear(OwnGroggyValues, 0, FieldCount);
            NoPrimaryEntries.Clear();
            ItemRates.Clear();
            ItemActive.Clear();
            Qi = default;
        }

        internal void AddItem(float Rate, bool bActive)
        {
            ItemRates.Add(Rate);
            ItemActive.Add(bActive);
        }

        internal void Accumulate(in FItemModifier Modifier, float Rate, EFiveElement Element)
        {
            float Value = Modifier.Value * Rate;
            if (Modifier.Field == EItemStatField.SajuQi)
            {
                Qi.Add(Element, Value);
                return;
            }

            switch (Modifier.Condition)
            {
                case EItemCondition.OwnMark:
                    OwnMarkValues[(int)Modifier.Field] += Value;
                    break;
                case EItemCondition.OwnGroggy:
                    OwnGroggyValues[(int)Modifier.Field] += Value;
                    break;
                case EItemCondition.NoPrimaryLink:
                    NoPrimaryEntries.Add(new FNoPrimaryEntry(Modifier.ConditionSkill, Modifier.Value));
                    break;
                default:
                    AlwaysValues[(int)Modifier.Field] += Value;
                    break;
            }
        }
    }
}
