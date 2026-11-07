---
id: DESIGN-GAMEPLAY-SAJU-001
area: gameplay
type: feature
status: implemented (데이터·규칙 코어, EditMode PASS), 전투·네트워크·저장 미연결
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/EEarthlyBranch.cs
  - Assets/Scripts/Combat/Core/FSajuChart.cs
  - Assets/Scripts/Combat/Core/SajuChartRules.cs
  - Assets/Scripts/Combat/Core/SajuStatCalculator.cs
  - Assets/Scripts/Combat/Data/SajuStatData.cs
  - Assets/Data/Combat/DA_SajuStat.asset
  - Assets/Tests/EditMode/SajuStatRulesTests.cs
related_decisions: [DEC-003, DEC-004, DEC-013, DEC-027, DEC-050]
last_verified: 2026-11-07
read_when:
  - "사주 스탯(스킬별 피해 배율) 수치를 바꾸거나 명식이 정하는 새 스탯을 추가할 때"
  - "명식 생성·배율을 전투·네트워크·저장에 연결할 때"
---

# 사주 스탯 기여 (명식 → 스킬 5종 피해 배율)

## 1. 목적
기획안 "사주 스탯 기여 기획안"(조윤빈, 2026-11-05 초안, Notion)을 데이터·규칙으로 옮긴다. 개발자 지시(2026-11-07): **ScriptableObject로 사주 스탯을 기입할 수 있게** 한다. 범위는 개발자 선택으로 "SO + 계산 규칙 + 테스트"까지이며 전투 연결은 하지 않았다 (DEC-050).

## 2. 기존 동작과의 관계 (중요)
| | 현재 전투가 쓰는 것 (변경 없음) | 이번에 추가한 것 (미연결) |
|---|---|---|
| 일간 | 생년월일 → `(JDN+9) mod 10` 임시식 (`SajuRules.ComputeDayStem`, DEC-003·013) | 실제 사주 규칙으로 8글자 무작위 생성 (`SajuChartRules.Generate`) |
| 피해 보정 | 주스킬만 +20% (`FCoopRuleConfig.PrimarySkillDamageBonus`, `NetworkEnemy`) | 스킬 5종 배율 (`SajuStatData.GetSkillDamageMultiplier`) |
| 동기화·저장 | 오행 1바이트 (`NetworkPlayer.ElementValue`, `FCheckpointSnapshot.Element`) | 명식 8바이트(`FSajuChart`)를 쓰면 됨 (기획안 11-2), 아직 없음 |

연결하려면 DEC-003·013(생년월일 입력)을 대체하는 결정과 네트워크·저장 형식 변경 승인이 필요하다 (§7).

## 3. 구조
```
Combat.Core (순수 C#)                                   Combat.Data (Unity)
 EEarthlyBranch (지지 12, 값 = 60갑자 번호 mod 12)        SajuStatData (DA_SajuStat)
 FSajuChart (8글자, ESajuPosition 8자리)                  ├ PositionWeights : FSajuPositionWeights (7-2)
 SajuChartRules  STEP 1: 60갑자·월간·시간 규칙·생성·검증   └ Channels[] : FSajuStatChannel
 SajuStatCalculator STEP 2: ①궁위 ②신강 ③상극/결핍 → 오행별 값     ├ Kind : ESajuStatKind (지금 SkillDamageMultiplier)
   FSajuPositionWeights / FSajuChannelCoefficients / FFiveElementValues   ├ Coefficients : FSajuChannelCoefficients (7-1)
                                                                           └ ElementToSkill : FFiveElementSkills (5-1)
```
- **STEP 1** (기획안 4장): 연주·일주 = 60갑자 번호(천간 i mod 10, 지지 i mod 12 → 음양 짝 자동), 월지·시지 = 12지지 균등. 월간 = `(2·(연간 mod 5) + 2 + (월지 − 寅)) mod 10`, 시간 = `(2·(일간 mod 5) + 시지) mod 10`. 두 표는 고정 사주 규칙이라 식으로 두고 테스트가 기획안 표 전체(5행 × 12열 × 2)와 대조한다. 난수는 호출자가 `System.Random`으로 넘긴다(판정 주체 미정).
- **STEP 2** (기획안 5장): 일간을 뺀 7글자마다 ① 자기 오행 += 단위값 × 가중치, ② 돕는 글자(같은 오행·일간을 생하는 오행)면 가중치 합에 더함, ③ 자기가 누르는 오행 감점 += 상극 계수 × 가중치. 일간 오행 = 기본 + ① + (신강 기본 + 신강 계수 × 합), 나머지 = 기본 + ① − 상극 − (글자 0개면 결핍). 마지막에 하한(·상한). 합(合) 제외.
- **결과는 오행별 값**이고, 오행 → 대상 스탯 대응은 채널 데이터가 정한다. 스킬 배율 채널의 `ElementToSkill`은 주스킬 규칙(`SajuRules.GetPrimarySkill`)과 같아야 하며 EditMode 테스트가 검사한다 (DEC-027).
- **확장 (기획안 11-1):** 최대 체력 등 새 스탯 = `ESajuStatKind`에 값 추가 + DA_SajuStat에 채널 추가 + 그 스탯을 쓰는 쪽 코드. 계산 코드는 바꾸지 않는다. 위치 가중치는 기획안대로 채널 공통.

## 4. 데이터 (`Assets/Data/Combat/DA_SajuStat.asset`, 기획안 7장 1차 값)
| 항목 | 값 | 필드 |
|---|---|---|
| 위치 가중치 연간/연지/월간/월지/일지/시간/시지 | 0.6 / 0.6 / 1.0 / 1.5 / 1.3 / 1.0 / 0.8 | `PositionWeights.*` |
| 기본 배율 | 0.95 | `Channels[0].Coefficients.BaseValue` |
| 글자 기여 단위값 | 0.13 | `ContributionUnit` |
| 신강 기본 보너스 / 신강 계수 | 0.50 / 0.02 | `StrengthBaseBonus` / `StrengthCoefficient` |
| 상극 감점 계수 / 결핍 감점 | 0.08 / 0.05 | `OvercomePenalty` / `AbsencePenalty` |
| 하한 / 상한 | 0.1 / 없음 | `MinValue` / `bHasMaxValue=false` |
| 오행 → 스킬 | 목 일반공격, 화 강공격, 토 원거리, 금 반격, 수 회피공격 | `ElementToSkill` |

인스펙터: `Create → ProjectEXO → Combat → Saju Stat Data`로 새로 만들 수 있다. 기획자는 DA_SajuStat의 값만 고치면 된다.

## 5. 검증 (2026-11-07)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| EditMode 전체 | PASS 211/211 | 신규 `SajuStatRulesTests` 12개 포함, 건너뜀 0 |
| 지지 오행표·60갑자 음양 짝·월간 표(4-4)·시간 표(4-5) | PASS | 기획안 표를 한자 문자열로 옮겨 전체 대조 |
| 4-7 생성 예시 | PASS | 辛巳 + 申 + 乙巳 + 卯 → 己卯 / 乙巳 / 丙申 / 辛巳, 주스킬 일반공격 |
| 5-6 산출 예시 | PASS | 1.570 / 1.327 / 1.016 / 0.991 / 0.820 (기획안 표기 1.57 / 1.33 / 1.02 / 0.99 / 0.82) |
| 5-4 신강 예시 | PASS | 돕는 글자 합 1.9, 일반공격 1.657 (기획안 1.66) |
| 5-7 전수 통계 (518,400개, 에디터 160 ms) | PASS | 주스킬 1위 97.45%(기획 97%), 최고 1.5~2.0 81.20%(81%), 최저 0.5~1.0 98.11%(98%), 최고 분위 1.462 / 1.662 / 2.04, 최저 분위 0.548 / 0.78 / 0.976, 주스킬 1.45~2.47, 이론상 최저 0.356 — 기획안 수치와 모두 일치 |
| 무작위 생성 2000회 유효성, 규칙 위반 명식 거부 | PASS | `SajuChartRules.IsValid` |
| DA_SajuStat 구조 (채널 중복 없음·스킬 대응 = 주스킬 규칙·가중치 ≥ 0) | PASS | 수치 자체는 밸런스 조정 대상이라 검사하지 않음 |
| Play | NOT RUN | 런타임 연결 없음 |

## 6. 위험
- 전투는 여전히 +20% 규칙이다. 기획자가 DA_SajuStat를 고쳐도 **게임 안 피해는 바뀌지 않는다** (연결 전).
- `ESajuStatKind`·`EEarthlyBranch` 값은 에셋·향후 저장에 들어가므로 순서를 바꾸지 않는다.

## 7. 연결 시 정할 것 (미결정)
1. 명식 생성 주체·시점: 호스트가 두 명 모두 생성 vs 각 소유자가 생성 (기획안 11-2 개발 재량). 게임 시작 1회, 사망·재접속에도 유지.
2. 동기화: `NetworkPlayer`에 `FSajuChart` 8바이트 NetworkVariable(INetworkSerializable), 수신 값은 `IsValid`로 검사. 기존 `ElementValue`는 `DayMasterElement`로 대체 또는 유지.
3. 저장: `FCheckpointSnapshot`에 명식 추가, 기존 `Element`만 있는 세이브의 호환 처리.
4. 피해 공식: `NetworkEnemy`의 `GetSkillDamageBonus`(+20%)를 `GetSkillDamageMultiplier`로 교체 — "스킬 피해 보정"을 배율로 곱할지(기획안 0.95~2.x) 증가율 합산 규칙(Combat_Player §7.1)과 어떻게 합칠지 기획 확인 필요.
5. 생년월일 입력 경로(DEC-003·013) 제거 여부.
6. UI(기획안 9장): 사주 화면·동료 탭.

## 변경 이력
- 2026-11-07: 초기 작성 (DEC-050). Core 4파일·Data 1파일·DA_SajuStat·EditMode 12개. 전투 미연결.
