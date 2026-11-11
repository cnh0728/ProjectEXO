using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-07 추가] 명식이 정하는 스탯 종류 (DEC-050). 새 스탯이 명식 영향을 받게 되면 값을 추가하고 DA_SajuStat에 채널을 넣는다.
    /// 값은 에셋에 저장되므로 기존 값의 순서·숫자를 바꾸지 않는다.
    /// </summary>
    public enum ESajuStatKind : byte
    {
        /// <summary>스킬 5종의 피해 배율 = HP 피해 공식의 "스킬 피해 보정" (기획안 5장).</summary>
        SkillDamageMultiplier = 0
    }

    /// <summary>[2026-11-07 추가] 오행 → 스킬 대응 (기획안 5-1). 일간 오행 → 주스킬 규칙(<see cref="SajuRules.GetPrimarySkill"/>)과 같아야 한다 (EditMode 테스트가 검사).</summary>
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

        /// <summary>이 스킬에 대응하는 오행 (없으면 None).</summary>
        public EFiveElement FindElement(EPlayerSkill Skill)
        {
            for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
            {
                if (Skill != EPlayerSkill.None && Get((EFiveElement)E) == Skill) return (EFiveElement)E;
            }

            return EFiveElement.None;
        }
    }

    /// <summary>[2026-11-07 추가] 산출 채널 하나 = 대상 스탯 종류 + 계수 + 오행 → 대상 대응 (기획안 11-1 확장 대비).</summary>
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

    /// <summary>
    /// [2026-11-07 추가] 사주 스탯 기여 수치 ScriptableObject (DA_SajuStat, DEC-050, 기획안 "사주 스탯 기여 기획안" 2026-11-05 초안).
    /// 기획자가 위치 가중치(7-2)와 채널별 계수(7-1)를 인스펙터에서 기입한다. 계산은 <see cref="SajuStatCalculator"/>.
    /// [2026-11-11 변경] 전투에 연결됨: PF_Player의 NetworkPlayer가 이 에셋을 참조하고, 호스트가 HP 피해 공식의 "스킬 피해 보정"으로 읽는다 (DEC-059 ⑦).
    /// </summary>
    [CreateAssetMenu(fileName = "DA_SajuStat", menuName = "ProjectEXO/Combat/Saju Stat Data")]
    public sealed class SajuStatData : ScriptableObject
    {
        [Tooltip("궁위 거리 위치 가중치 (기획안 7-2). 모든 채널이 같이 쓴다. 일간은 없음.")]
        [SerializeField] private FSajuPositionWeights PositionWeights = FSajuPositionWeights.Default;

        [Tooltip("명식이 정하는 스탯 목록. 지금은 스킬 피해 배율 하나.")]
        [SerializeField] private FSajuStatChannel[] Channels = { new FSajuStatChannel() };

        public FSajuPositionWeights Weights => PositionWeights;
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

        /// <summary>명식 → 채널의 오행별 값.</summary>
        public FFiveElementValues Compute(ESajuStatKind Kind, in FSajuChart Chart)
        {
            if (!TryGetChannel(Kind, out FSajuStatChannel Channel))
            {
                Debug.LogError($"[SajuStatData] {name}: {Kind} 채널이 없습니다.", this);
                return default;
            }

            return SajuStatCalculator.Compute(Chart, PositionWeights, Channel.Coefficients);
        }

        /// <summary>명식 → 스킬 피해 배율 (기획안 5장). 대응 오행이 없는 스킬은 1.</summary>
        public float GetSkillDamageMultiplier(in FSajuChart Chart, EPlayerSkill Skill)
        {
            if (!TryGetChannel(ESajuStatKind.SkillDamageMultiplier, out FSajuStatChannel Channel))
            {
                Debug.LogError($"[SajuStatData] {name}: SkillDamageMultiplier 채널이 없습니다.", this);
                return 1f;
            }

            EFiveElement Element = Channel.ElementToSkill.FindElement(Skill);
            if (Element == EFiveElement.None) return 1f;
            return SajuStatCalculator.Compute(Chart, PositionWeights, Channel.Coefficients).Get(Element);
        }
    }
}
