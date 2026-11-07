using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-07 추가] 사주 스탯 기여 기획안(2026-11-05 초안) 검증 (DEC-050).
    /// 규칙 테스트는 기획안 1차 값(<see cref="FSajuPositionWeights.Default"/>, <see cref="FSajuChannelCoefficients.SkillDamageDefault"/>)으로 돌린다.
    /// DA_SajuStat 에셋의 수치는 밸런스 조정으로 바뀌므로 에셋 테스트는 구조(채널·스킬 대응)만 본다.
    /// </summary>
    public sealed class SajuStatRulesTests
    {
        private const string StemHanja = "甲乙丙丁戊己庚辛壬癸";
        private const string BranchHanja = "子丑寅卯辰巳午未申酉戌亥";
        private const float Tolerance = 1e-4f;

        private static EHeavenlyStem Stem(char Hanja) => (EHeavenlyStem)StemHanja.IndexOf(Hanja);
        private static EEarthlyBranch Branch(char Hanja) => (EEarthlyBranch)BranchHanja.IndexOf(Hanja);

        private static int FindSexagenary(EHeavenlyStem S, EEarthlyBranch B)
        {
            for (int I = 0; I < SajuChartRules.SexagenaryCount; I++)
            {
                if (I % 10 == (int)S && I % 12 == (int)B) return I;
            }

            return -1;
        }

        private static FFiveElementValues ComputeDefault(in FSajuChart Chart)
        {
            return SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, FSajuChannelCoefficients.SkillDamageDefault);
        }

        // ---------- STEP 1 팔자 생성 (기획안 4장) ----------

        [Test]
        public void BranchElement_MatchesPlanTable()
        {
            // 4-2 지지 표: 子 수, 丑 토, 寅 목, 卯 목, 辰 토, 巳 화, 午 화, 未 토, 申 금, 酉 금, 戌 토, 亥 수
            EFiveElement[] Expected =
            {
                EFiveElement.Water, EFiveElement.Earth, EFiveElement.Wood, EFiveElement.Wood, EFiveElement.Earth, EFiveElement.Fire,
                EFiveElement.Fire, EFiveElement.Earth, EFiveElement.Metal, EFiveElement.Metal, EFiveElement.Earth, EFiveElement.Water
            };
            for (int I = 0; I < 12; I++)
            {
                Assert.That(SajuChartRules.GetElement((EEarthlyBranch)I), Is.EqualTo(Expected[I]), BranchHanja[I].ToString());
            }
        }

        [Test]
        public void Sexagenary_AllSixtyPillars_AreUniqueAndSameYinYang()
        {
            var Seen = new HashSet<int>();
            for (int I = 0; I < SajuChartRules.SexagenaryCount; I++)
            {
                SajuChartRules.GetPillar(I, out EHeavenlyStem S, out EEarthlyBranch B);
                Assert.That(SajuChartRules.IsYang(S), Is.EqualTo(SajuChartRules.IsYang(B)), $"{I}: {S}{B}");
                Assert.That(Seen.Add((int)S * 12 + (int)B), Is.True, $"{I}: {S}{B} 중복");
            }

            Assert.That(Seen.Count, Is.EqualTo(60));
        }

        [Test]
        public void MonthStem_MatchesPlanTable44()
        {
            // 4-4 표: 행 = 연간(甲己, 乙庚, 丙辛, 丁壬, 戊癸), 열 = 월지 寅 … 丑 순
            const string Columns = "寅卯辰巳午未申酉戌亥子丑";
            string[] Rows = { "丙丁戊己庚辛壬癸甲乙丙丁", "戊己庚辛壬癸甲乙丙丁戊己", "庚辛壬癸甲乙丙丁戊己庚辛", "壬癸甲乙丙丁戊己庚辛壬癸", "甲乙丙丁戊己庚辛壬癸甲乙" };
            for (int R = 0; R < 5; R++)
            {
                for (int YearOffset = 0; YearOffset <= 5; YearOffset += 5) // 甲/己처럼 두 연간이 같은 행
                {
                    EHeavenlyStem YearStem = (EHeavenlyStem)(R + YearOffset);
                    for (int C = 0; C < 12; C++)
                    {
                        Assert.That(SajuChartRules.GetMonthStem(YearStem, Branch(Columns[C])), Is.EqualTo(Stem(Rows[R][C])), $"{YearStem} 연간, {Columns[C]}월");
                    }
                }
            }
        }

        [Test]
        public void HourStem_MatchesPlanTable45()
        {
            // 4-5 표: 행 = 일간(甲己, 乙庚, 丙辛, 丁壬, 戊癸), 열 = 시지 子 … 亥 순
            string[] Rows = { "甲乙丙丁戊己庚辛壬癸甲乙", "丙丁戊己庚辛壬癸甲乙丙丁", "戊己庚辛壬癸甲乙丙丁戊己", "庚辛壬癸甲乙丙丁戊己庚辛", "壬癸甲乙丙丁戊己庚辛壬癸" };
            for (int R = 0; R < 5; R++)
            {
                for (int DayOffset = 0; DayOffset <= 5; DayOffset += 5)
                {
                    EHeavenlyStem DayStem = (EHeavenlyStem)(R + DayOffset);
                    for (int C = 0; C < 12; C++)
                    {
                        Assert.That(SajuChartRules.GetHourStem(DayStem, (EEarthlyBranch)C), Is.EqualTo(Stem(Rows[R][C])), $"{DayStem} 일간, {BranchHanja[C]}시");
                    }
                }
            }
        }

        [Test]
        public void Build_PlanExample47_GivesGimyoEulsaByeongsinSinsa()
        {
            // 4-7: 연주 辛巳, 월지 申, 일주 乙巳, 시지 卯 → 己卯 / 乙巳 / 丙申 / 辛巳, 일간 乙(목) → 주스킬 일반공격
            FSajuChart Chart = SajuChartRules.Build(FindSexagenary(Stem('辛'), Branch('巳')), Branch('申'), FindSexagenary(Stem('乙'), Branch('巳')), Branch('卯'));
            Assert.That(Chart.HourStem, Is.EqualTo(Stem('己')));
            Assert.That(Chart.HourBranch, Is.EqualTo(Branch('卯')));
            Assert.That(Chart.DayStem, Is.EqualTo(Stem('乙')));
            Assert.That(Chart.DayBranch, Is.EqualTo(Branch('巳')));
            Assert.That(Chart.MonthStem, Is.EqualTo(Stem('丙')));
            Assert.That(Chart.MonthBranch, Is.EqualTo(Branch('申')));
            Assert.That(Chart.YearStem, Is.EqualTo(Stem('辛')));
            Assert.That(Chart.YearBranch, Is.EqualTo(Branch('巳')));
            Assert.That(SajuRules.GetPrimarySkill(Chart.DayMasterElement), Is.EqualTo(EPlayerSkill.LightAttack));
        }

        [Test]
        public void Generate_ManySeeds_AlwaysValid_AndIsValidRejectsBrokenChart()
        {
            var Random = new System.Random(20261107);
            for (int I = 0; I < 2000; I++)
            {
                FSajuChart Chart = SajuChartRules.Generate(Random);
                Assert.That(SajuChartRules.IsValid(Chart), Is.True, Chart.ToString());
            }

            FSajuChart Broken = SajuChartRules.Build(0, EEarthlyBranch.In, 0, EEarthlyBranch.Ja);
            Broken.MonthStem = (EHeavenlyStem)(((int)Broken.MonthStem + 1) % 10);
            Assert.That(SajuChartRules.IsValid(Broken), Is.False, "월간 규칙 위반");
            Broken = SajuChartRules.Build(0, EEarthlyBranch.In, 0, EEarthlyBranch.Ja);
            Broken.DayBranch = EEarthlyBranch.Chuk; // 甲(양) + 丑(음)
            Assert.That(SajuChartRules.IsValid(Broken), Is.False, "음양 짝 위반");
        }

        // ---------- STEP 2 배율 산출 (기획안 5장) ----------

        [Test]
        public void Cycles_GenerateAndOvercome_MatchPlan()
        {
            // 상생 목→화→토→금→수→목 / 상극 목→토→수→화→금→목
            Assert.That(SajuStatCalculator.GetGenerated(EFiveElement.Wood), Is.EqualTo(EFiveElement.Fire));
            Assert.That(SajuStatCalculator.GetGenerated(EFiveElement.Water), Is.EqualTo(EFiveElement.Wood));
            Assert.That(SajuStatCalculator.GetOvercome(EFiveElement.Wood), Is.EqualTo(EFiveElement.Earth));
            Assert.That(SajuStatCalculator.GetOvercome(EFiveElement.Earth), Is.EqualTo(EFiveElement.Water));
            Assert.That(SajuStatCalculator.GetOvercome(EFiveElement.Water), Is.EqualTo(EFiveElement.Fire));
            Assert.That(SajuStatCalculator.GetOvercome(EFiveElement.Fire), Is.EqualTo(EFiveElement.Metal));
            Assert.That(SajuStatCalculator.GetOvercome(EFiveElement.Metal), Is.EqualTo(EFiveElement.Wood));
        }

        [Test]
        public void Compute_PlanExample56_GivesPlanMultipliers()
        {
            // 5-6: 己卯 / 乙巳 / 丙申 / 辛巳 → 일반 1.57, 강 1.33(1.327), 원거리 1.02(1.016), 반격 0.99(0.991), 회피 0.82
            FSajuChart Chart = SajuChartRules.Build(FindSexagenary(Stem('辛'), Branch('巳')), Branch('申'), FindSexagenary(Stem('乙'), Branch('巳')), Branch('卯'));
            FFiveElementValues V = ComputeDefault(Chart);
            Assert.That(V.Wood, Is.EqualTo(1.570f).Within(Tolerance));
            Assert.That(V.Fire, Is.EqualTo(1.327f).Within(Tolerance));
            Assert.That(V.Earth, Is.EqualTo(1.016f).Within(Tolerance));
            Assert.That(V.Metal, Is.EqualTo(0.991f).Within(Tolerance));
            Assert.That(V.Water, Is.EqualTo(0.820f).Within(Tolerance));
        }

        [Test]
        public void Compute_PlanExample54_StrengthBonusUsesSupportWeights()
        {
            // 5-4: 일간 甲(목), 일지 寅(목, 1.3), 연간 壬(수, 0.6) → 돕는 글자 합 1.9, ② = +0.538, 일반공격 = 0.95 + 0.169 + 0.538 = 1.657
            // 나머지 자리는 목·수가 아닌 글자로 채운다 (돕지 않고 목 ①에도 더하지 않음).
            FSajuChart Chart = new FSajuChart
            {
                YearStem = Stem('壬'), YearBranch = Branch('午'), MonthStem = Stem('丙'), MonthBranch = Branch('午'),
                DayStem = Stem('甲'), DayBranch = Branch('寅'), HourStem = Stem('庚'), HourBranch = Branch('申')
            };
            Assert.That(SajuStatCalculator.ComputeSupportWeightSum(Chart, FSajuPositionWeights.Default), Is.EqualTo(1.9f).Within(Tolerance));
            Assert.That(ComputeDefault(Chart).Wood, Is.EqualTo(1.657f).Within(Tolerance));
        }

        [Test]
        public void Compute_MinValue_ClampsLowResults()
        {
            FSajuChannelCoefficients Harsh = FSajuChannelCoefficients.SkillDamageDefault;
            Harsh.OvercomePenalty = 5f;
            FSajuChart Chart = SajuChartRules.Build(FindSexagenary(Stem('辛'), Branch('巳')), Branch('申'), FindSexagenary(Stem('乙'), Branch('巳')), Branch('卯'));
            FFiveElementValues V = SajuStatCalculator.Compute(Chart, FSajuPositionWeights.Default, Harsh);
            Assert.That(V.Metal, Is.EqualTo(Harsh.MinValue).Within(Tolerance), "하한 0.1");
        }

        [Test]
        public void Compute_AllCharts_MatchPlanStatistics57()
        {
            // 5-7: 518,400가지 전수. 주스킬 1위 약 97% / 최고 배율 1.5~2.0 약 81% / 최저 배율 0.5~1.0 약 98%
            // 주스킬 범위 1.45 ~ 2.47 (5-4), 이론상 최저 0.36 (5-7)
            int Total = 0, PrimaryIsMax = 0, TopInRange = 0, BottomInRange = 0;
            float PrimaryMin = float.MaxValue, PrimaryMax = float.MinValue, GlobalMin = float.MaxValue;
            FSajuPositionWeights W = FSajuPositionWeights.Default;
            FSajuChannelCoefficients C = FSajuChannelCoefficients.SkillDamageDefault;
            for (int Y = 0; Y < 60; Y++)
            for (int M = 0; M < 12; M++)
            for (int D = 0; D < 60; D++)
            for (int H = 0; H < 12; H++)
            {
                FSajuChart Chart = SajuChartRules.Build(Y, (EEarthlyBranch)M, D, (EEarthlyBranch)H);
                FFiveElementValues V = SajuStatCalculator.Compute(Chart, W, C);
                float Max = System.Math.Max(System.Math.Max(System.Math.Max(V.Wood, V.Fire), System.Math.Max(V.Earth, V.Metal)), V.Water);
                float Min = System.Math.Min(System.Math.Min(System.Math.Min(V.Wood, V.Fire), System.Math.Min(V.Earth, V.Metal)), V.Water);
                float Primary = V.Get(Chart.DayMasterElement);
                Total++;
                if (Primary >= Max - 1e-6f) PrimaryIsMax++;
                if (Max >= 1.5f && Max <= 2.0f) TopInRange++;
                if (Min >= 0.5f && Min <= 1.0f) BottomInRange++;
                PrimaryMin = System.Math.Min(PrimaryMin, Primary);
                PrimaryMax = System.Math.Max(PrimaryMax, Primary);
                GlobalMin = System.Math.Min(GlobalMin, Min);
            }

            Assert.That(Total, Is.EqualTo(518400));
            Assert.That(100.0 * PrimaryIsMax / Total, Is.EqualTo(97.0).Within(1.0), "주스킬 1위율");
            Assert.That(100.0 * TopInRange / Total, Is.EqualTo(81.0).Within(1.0), "최고 배율 1.5~2.0");
            Assert.That(100.0 * BottomInRange / Total, Is.EqualTo(98.0).Within(1.0), "최저 배율 0.5~1.0");
            Assert.That(PrimaryMin, Is.EqualTo(1.45f).Within(Tolerance));
            Assert.That(PrimaryMax, Is.EqualTo(2.47f).Within(Tolerance));
            Assert.That(GlobalMin, Is.EqualTo(0.356f).Within(Tolerance), "이론상 최저 0.36");
        }

        // ---------- 데이터 에셋 (DEC-027: 데이터 ↔ 규칙 어긋남 방지) ----------

        [Test]
        public void SajuStatAsset_HasSkillDamageChannel_AndSkillMappingMatchesPrimarySkillRule()
        {
            var Asset = AssetDatabase.LoadAssetAtPath<SajuStatData>("Assets/Data/Combat/DA_SajuStat.asset");
            Assert.That(Asset, Is.Not.Null, "DA_SajuStat 에셋이 없다");

            var Kinds = new HashSet<ESajuStatKind>();
            for (int I = 0; I < Asset.ChannelCount; I++)
            {
                FSajuStatChannel Channel = Asset.GetChannelAt(I);
                Assert.That(Channel, Is.Not.Null, $"채널 {I}이 비어 있다");
                Assert.That(Kinds.Add(Channel.Kind), Is.True, $"{Channel.Kind} 채널이 중복된다");
                if (Channel.Coefficients.bHasMaxValue)
                {
                    Assert.That(Channel.Coefficients.MaxValue, Is.GreaterThan(Channel.Coefficients.MinValue), $"{Channel.Kind}: 상한 ≤ 하한");
                }
            }

            Assert.That(Asset.TryGetChannel(ESajuStatKind.SkillDamageMultiplier, out FSajuStatChannel Skill), Is.True, "스킬 피해 배율 채널이 없다");
            for (int E = (int)EFiveElement.Wood; E <= (int)EFiveElement.Water; E++)
            {
                Assert.That(Skill.ElementToSkill.Get((EFiveElement)E), Is.EqualTo(SajuRules.GetPrimarySkill((EFiveElement)E)),
                    $"{(EFiveElement)E}: 오행→스킬 대응이 주스킬 규칙(SajuRules)과 다르다");
            }

            FSajuPositionWeights W = Asset.Weights;
            float[] Weights = { W.YearStem, W.YearBranch, W.MonthStem, W.MonthBranch, W.DayBranch, W.HourStem, W.HourBranch };
            foreach (float Weight in Weights)
            {
                Assert.That(Weight, Is.GreaterThanOrEqualTo(0f), "위치 가중치는 음수가 될 수 없다");
            }
        }
    }
}
