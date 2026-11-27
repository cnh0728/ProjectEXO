using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public enum ESajuStatKind : byte
    {
        SkillDamageMultiplier = 0
    }

    [Serializable]
    public struct FFiveElementSkills
    {
        public EPlayerSkill Wood;
        public EPlayerSkill Fire;
        public EPlayerSkill Earth;
        public EPlayerSkill Metal;
        public EPlayerSkill Water;

        public static FFiveElementSkills Default => new FFiveElementSkills
        {
            Wood = EPlayerSkill.LightAttack, Fire = EPlayerSkill.HeavyAttack, Earth = EPlayerSkill.Ranged,
            Metal = EPlayerSkill.Counter, Water = EPlayerSkill.DodgeAttack
        };

        public EPlayerSkill Get(EFiveElement Element)
        {
            switch (Element)
            {
                case EFiveElement.Wood: return Wood;
                case EFiveElement.Fire: return Fire;
                case EFiveElement.Earth: return Earth;
                case EFiveElement.Metal: return Metal;
                case EFiveElement.Water: return Water;
                default: return EPlayerSkill.None;
            }
        }

        public EFiveElement FindElement(EPlayerSkill Skill)
        {
            for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
            {
                if (Skill != EPlayerSkill.None && Get((EFiveElement)E) == Skill) return (EFiveElement)E;
            }

            return EFiveElement.None;
        }
    }

    [Serializable]
    public sealed class FSajuStatChannel
    {
        [Tooltip("이 채널이 정하는 스탯. 종류마다 채널은 하나만 둔다.")]
        public ESajuStatKind Kind = ESajuStatKind.SkillDamageMultiplier;

        [Tooltip("기획안 7-1 계산 수치. 기본 배율·글자 기여 단위값·신강 기본 보너스·신강 계수·상극 감점 계수·결핍 감점·하한(·상한).")]
        public FSajuChannelCoefficients Coefficients = FSajuChannelCoefficients.SkillDamageDefault;

        [Tooltip("오행별 결과가 어느 스킬에 들어가는지 (기획안 5-1). 스킬 대상 채널에서만 쓴다.")]
        public FFiveElementSkills ElementToSkill = FFiveElementSkills.Default;
    }

    [CreateAssetMenu(fileName = "DA_SajuStat", menuName = "ProjectEXO/Combat/Saju Stat Data")]
    public sealed class SajuStatData : ScriptableObject
    {
        [Tooltip("궁위 거리 위치 가중치 (기획안 7-2). 모든 채널이 같이 쓴다. 일간은 없음.")]
        [SerializeField] private FSajuPositionWeights PositionWeights = FSajuPositionWeights.Default;

        [Tooltip("명식이 정하는 스탯 목록. 지금은 스킬 피해 배율 하나.")]
        [SerializeField] private FSajuStatChannel[] Channels = { new FSajuStatChannel() };

        [Tooltip("주스킬 판정: 일간 스킬 배율이 최고 배율보다 이만큼 이내로 낮으면 동점으로 보고 일간 스킬을 주스킬로 둔다 (부동소수 오차 흡수).")]
        [SerializeField, Min(0f)] private float PrimarySkillTieTolerance = 0.0001f;

        public FSajuPositionWeights Weights => PositionWeights;
        public float PrimaryTieTolerance => PrimarySkillTieTolerance;
        public int ChannelCount => Channels != null ? Channels.Length : 0;
        public FSajuStatChannel GetChannelAt(int Index) => Channels[Index];

        public bool TryGetChannel(ESajuStatKind Kind, out FSajuStatChannel Channel)
        {
            if (Channels != null)
            {
                for (int I = 0; I < Channels.Length; I++)
                {
                    if (Channels[I] != null && Channels[I].Kind == Kind)
                    {
                        Channel = Channels[I];
                        return true;
                    }
                }
            }

            Channel = null;
            return false;
        }

        public FFiveElementValues Compute(ESajuStatKind Kind, in FSajuChart Chart)
        {
            if (!TryGetChannel(Kind, out FSajuStatChannel Channel))
            {
                Debug.LogError($"[SajuStatData] {name}: {Kind} 채널이 없습니다.", this);
                return default;
            }

            return SajuStatCalculator.Compute(Chart, PositionWeights, Channel.Coefficients);
        }

        public bool TryComputeSkillMultipliers(in FSajuChart Chart, in FFiveElementValues QiLetters, out FFiveElementValues Multipliers)
        {
            if (!TryGetChannel(ESajuStatKind.SkillDamageMultiplier, out FSajuStatChannel Channel))
            {
                Multipliers = default;
                return false;
            }

            Multipliers = SajuStatCalculator.Compute(Chart, PositionWeights, Channel.Coefficients, QiLetters);
            return true;
        }

        public EPlayerSkill ResolvePrimarySkill(in FSajuChart Chart, in FFiveElementValues QiLetters)
        {
            return TryComputeSkillMultipliers(Chart, QiLetters, out FFiveElementValues Multipliers)
                ? SajuRules.ResolvePrimarySkill(Multipliers, Chart.DayMasterElement, PrimarySkillTieTolerance)
                : SajuRules.GetPrimarySkill(Chart.DayMasterElement);
        }

        public float GetSkillDamageMultiplier(in FSajuChart Chart, EPlayerSkill Skill)
        {
            return GetSkillDamageMultiplier(Chart, Skill, default);
        }

        public float GetSkillDamageMultiplier(in FSajuChart Chart, EPlayerSkill Skill, in FFiveElementValues QiLetters)
        {
            if (!TryGetChannel(ESajuStatKind.SkillDamageMultiplier, out FSajuStatChannel Channel))
            {
                Debug.LogError($"[SajuStatData] {name}: SkillDamageMultiplier 채널이 없습니다.", this);
                return 1f;
            }

            EFiveElement Element = Channel.ElementToSkill.FindElement(Skill);
            if (Element == EFiveElement.None) return 1f;
            return SajuStatCalculator.Compute(Chart, PositionWeights, Channel.Coefficients, QiLetters).Get(Element);
        }
    }
}
