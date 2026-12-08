using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Save;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        private EPlayerSkill ResolvedPrimarySkill;

        public EPlayerSkill DayStemSkill => SajuRules.GetPrimarySkill(Element);

        public bool IsPrimarySkill(EPlayerSkill Skill) => Skill != EPlayerSkill.None && Skill == ResolvedPrimarySkill;

        public EPlayerSkill ResolvePrimarySkillWith(in FFiveElementValues QiLetters)
        {
            if (!TryGetSajuChart(out FSajuChart Chart, out _))
            {
                return EPlayerSkill.None;
            }

            return SajuStat != null ? SajuStat.ResolvePrimarySkill(Chart, QiLetters) : SajuRules.GetPrimarySkill(Chart.DayMasterElement);
        }

        public bool TryGetSkillMultipliersWith(in FFiveElementValues QiLetters, out FFiveElementValues Multipliers)
        {
            Multipliers = default;
            return TryGetSajuChart(out FSajuChart Chart, out _) && SajuStat != null && SajuStat.TryComputeSkillMultipliers(Chart, QiLetters, out Multipliers);
        }

        private void RebuildPrimarySkill()
        {
            ResolvedPrimarySkill = ResolvePrimarySkillWith(Combat.ItemStats.QiLetters);
        }

        private void OnSajuChartChanged(ulong Previous, ulong Current)
        {
            RebuildPrimarySkill();
            ApplyElementTint();
            if (IsOwner)
            {
                LocalStateChanged?.Invoke();
            }
        }

        public bool TryGetSajuChart(out FSajuChart Chart, out bool bBirthDayPillar)
        {
            return SajuChartRules.TryUnpack(SajuChartValue.Value, out Chart, out bBirthDayPillar);
        }

        public float GetSkillDamageMultiplier(EPlayerSkill Skill)
        {
            return GetSkillDamageMultiplierWith(Skill, Combat.ItemStats.QiLetters);
        }

        public float GetSkillDamageMultiplierWith(EPlayerSkill Skill, in FFiveElementValues QiLetters)
        {
            if (!TryGetSajuChart(out FSajuChart Chart, out _))
            {
                return 1f;
            }

            if (SajuStat == null)
            {
                if (!bLoggedMissingSajuStat)
                {
                    bLoggedMissingSajuStat = true;
                    Debug.LogError($"{nameof(NetworkPlayer)}: {nameof(SajuStat)}(DA_SajuStat) is not assigned; skill damage multipliers fall back to 1.", this);
                }

                return 1f;
            }

            return SajuStat.GetSkillDamageMultiplier(Chart, Skill, QiLetters);
        }

        private ulong ResolveLocalSajuChart()
        {
            ulong Confirmed = LocalPlayerProfile.ConfirmedSajuChart;
            if (SajuChartRules.TryUnpack(Confirmed, out _, out _))
            {
                return Confirmed;
            }

            System.Random Random = new System.Random(System.Guid.NewGuid().GetHashCode());
            if (!SajuChartRules.IsValidSolarDate(BirthYear, BirthMonth, BirthDay))
            {
                return SajuChartRules.Pack(SajuChartRules.Generate(Random), false);
            }

            int DayOffset = bDebugVaryBirthDayByClient ? (int)(OwnerClientId * 2) : 0;
            int DayPillar = SajuChartRules.ComputeDaySexagenaryIndex(BirthYear, BirthMonth, BirthDay) + DayOffset;
            return SajuChartRules.Pack(SajuChartRules.GenerateWithDayPillar(new System.Random(DayPillar), DayPillar), true);
        }

        [Rpc(SendTo.Server)]
        private void SubmitSajuChartRpc(ulong Packed, RpcParams Params = default)
        {
            if (Params.Receive.SenderClientId != OwnerClientId || SajuChartRules.TryUnpack(SajuChartValue.Value, out _, out _))
            {
                return;
            }

            if (!SajuChartRules.TryUnpack(Packed, out _, out _))
            {
                Debug.LogWarning($"{nameof(NetworkPlayer)}: client {OwnerClientId} sent an invalid saju chart (0x{Packed:X}); host generated a random one instead.", this);
                ServerSajuRandom ??= new System.Random(System.Guid.NewGuid().GetHashCode());
                Packed = SajuChartRules.Pack(SajuChartRules.Generate(ServerSajuRandom), false);
            }

            SajuChartValue.Value = Packed;
        }
    }
}
