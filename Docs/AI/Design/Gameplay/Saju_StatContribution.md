---
id: DESIGN-GAMEPLAY-SAJU-001
area: gameplay
type: feature
status: implemented (규칙·동기화·저장·전투 배율 연결, EditMode 307/307 PASS), Play NOT RUN, 입력·결과 UI 미구현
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

## 8. 명식 출처 절충안: 본명 일주 + 무작위 운 (DEC-059, 2026-11-11)
개발자 지시. 기획안(생년월일 입력 없음)과 작업 요청(생년월일로 만세력 계산)의 절충.

| 기둥 | 구분 (UI 표기) | 출처 | 코드 |
|---|---|---|---|
| 일주 | 본명 | 플레이어가 입력한 **양력** 생년월일. 1900-01-01 = 甲戌, 경과일 mod 60 | `SajuChartRules.ComputeDaySexagenaryIndex` = (JDN + 49) mod 60 |
| 연주·월지·시지 | 이번 생의 운 | 무작위 (§3 STEP 1 그대로) | `SajuChartRules.GenerateWithDayPillar(Random, 일주 번호)` |
| 월간·시간 | 이번 생의 운 | 연간·일간 기준 공식으로 자동 | `GetMonthStem`·`GetHourStem` (변경 없음) |

- 생년월일 미입력 → 일주까지 전부 무작위 (`Generate`, 기존 동작).
- 날짜 검증: `IsValidSolarDate`·`GetDaysInSolarMonth` (2/30·평년 2/29 차단). 입력 가능한 연도 범위(요청안 1900~2100)는 UI 정책이라 규칙 코드에 넣지 않았다.
- 절기 테이블·음력 변환은 v1에서 쓰지 않는다 (연주·월주를 생년월일로 계산하지 않으므로 필요 없음). 날짜 경계는 자정이고 시각은 입력받지 않는다.
- 일간은 기존 임시식 `SajuRules.ComputeDayStem`((JDN+9) mod 10)과 항상 같다 — 이미 생년월일로 정해지던 오행·주스킬은 바뀌지 않는다.
- **성질 변화:** 일주가 정해지면 가능한 명식은 60 × 12 × 12 = 8,640가지. 주스킬은 생년월일이 정하므로 다시 뽑아도 바뀌지 않고, 나머지 4개 배율과 주스킬 배율의 크기만 바뀐다. §5의 5-7 전수 통계(518,400개)는 일주가 고르게 분포한다는 전제라 전체 플레이어 기준으로는 그대로지만, 한 플레이어가 보는 분포는 자기 일주의 8,640개로 좁아진다.

### 8.1 검증 (2026-11-11)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| EditMode 전체 | PASS 303/303 | 신규 4개 포함, 건너뜀 0 |
| 기준일 1900-01-01 = 甲戌, 2000-01-01 = 戊午 | PASS | `DayPillar_ReferenceDates_MatchKnownPillars` |
| 1900-01-01 ~ 2100-12-31 (73,414일) 하루에 1씩 순환, 일간 = 임시식 | PASS | `DayPillar_ConsecutiveDays_AdvanceByOne_AndStemMatchesLegacyRule` |
| 없는 날짜 거부 (윤년 규칙 포함) | PASS | `SolarDate_NonexistentDates_AreRejected` |
| 일주 고정 생성 60 × 50회: 일주 유지·항상 유효·나머지는 무작위 | PASS | `GenerateWithDayPillar_ManySeeds_KeepsDayPillar_AndAlwaysValid` |
| Play | NOT RUN | 런타임 연결 없음 |

### 8.2 확정·동기화·저장 (2026-11-11 2차 지시, 구현됨)
기획안이 기준이다. 명식은 **게임 시작 시 1회 확정**하고 사망·재도전·재접속에도 유지한다. 입력은 양력 연/월/일뿐이고 **생년월일은 저장·전송하지 않는다.**

```
[명식 입력·결과 창 — 미구현]                      [NetworkPlayer, 소유자]                    [호스트]
 생년월일 → ComputeDaySexagenaryIndex              OnNetworkSpawn                             SubmitSajuChartRpc
 → GenerateWithDayPillar (미입력: Generate)   →   ResolveLocalSajuChart()               →    보낸 사람 = 소유자? 이미 확정? → 무시
 → Pack(명식, 본명?) → LocalPlayerProfile          확정 명식 있으면 그것,                      TryUnpack 실패 → 경고 + 호스트가 Generate
     .ConfirmedSajuChart                           없으면(개발 씬) 인스펙터 날짜 일주 + 무작위   SajuChartValue(8바이트, 호스트 쓰기) → 모든 피어
```

| 항목 | 내용 | 코드 |
|---|---|---|
| 형식 | `ulong` 8바이트. 글자 4비트 × 8자리(`ESajuPosition` 순서) = 비트 0~31, 비트 32 = 일주가 생년월일에서 왔는가("본명"), 나머지 0. **0 = 명식 없음.** 저장 파일에 들어가므로 비트 배치를 바꾸지 않는다 | `SajuChartRules.Pack` / `TryUnpack` |
| 동기화 | `NetworkPlayer.SajuChartValue`(호스트 쓰기)가 오행 1바이트 `ElementValue`(소유자 쓰기)를 **대체**. `Element`·`PrimarySkill`은 명식에서 계산(API 유지 — 전투·HUD·인벤토리 호출부 변경 없음). 배율은 보내지 않는다 | `NetworkPlayer.TryGetSajuChart` |
| 호스트 검증 | 유효한 60갑자(음양 짝)·월간 = 4-4·시간 = 4-5·모르는 비트 없음. 실패하면 호스트가 무작위 명식으로 대체. "본명" 비트는 호스트가 확인할 수 없는 표시용 값이다(생년월일을 받지 않으므로) | `SubmitSajuChartRpc` |
| 저장 | `FPlayerSnapshot.SajuChart`(long, 같은 형식). `Element`는 일간 오행을 같이 적을 뿐 읽지 않는다. Version 2 그대로(필드 추가) | `CheckpointSaveService` 수집, `NetworkPlayer.ServerApplySnapshot` |
| 옛 스냅샷 | 명식 필드가 없으면 0 → 호스트가 건너뛰고, 그 플레이어가 이번에 확정한 명식(없으면 새 무작위)을 쓴다. 옛 `Element` 값으로 일간을 맞추지는 않는다 | 〃 |
| 이어하기 | 스냅샷 명식이 있으면 소유자 요청보다 우선(호스트가 직접 씀, 나중에 적용돼도 덮어씀) | 〃 |
| 개발 씬 | 메인 화면을 거치지 않으면 확정 명식이 없으므로 `PF_Player` 인스펙터 날짜(2000-01-01, 클라이언트마다 +2일)로 일주만 정하고 나머지는 무작위. 일간이 예전과 같아 `/combat-smoke` 오행 기대값(호스트 토·게스트 금)이 유지된다 | `ResolveLocalSajuChart` |

검증 (2026-11-11): 컴파일 PASS(콘솔 Error 0), EditMode **306/306 PASS** — 신규 `Pack_AllGeneratedCharts_RoundTripWithBirthFlag`, `TryUnpack_EmptyBrokenOrUnknownBits_AreRejected`, `SnapshotSerializerTests.RoundTrip_SajuChart_IsPreserved_AndOldFilesReadAsNoChart`. **Play(1인·2인 명식 복제, 이어하기 복원, 잘못된 명식 대체) NOT RUN.**

### 8.3 전투 연결 — 조사 결과, 개발자 확인 대기
- 기존 +20%(`FCoopRuleConfig.PrimarySkillDamageBonus`)는 **HP 피해 공식의 "스킬 피해 보정" 자리의 임시값**이다: `NetworkEnemy.ServerApplyMeleeHit`이 `SajuRules.GetSkillDamageBonus` 결과를 `DamageFormula.ComputeHpDamage(공격력, 동작 배율, 보정 합, 상태 배율)`의 세 번째 인자로 넣고, 공식은 `(1 + 보정 합)`을 곱한다. `Combat_Player.md` §9도 "사주 — 주스킬 피해 보정 +20% [임시]".
- 시작자/완성자 주스킬 보너스는 **별개 값**이다: `FCoopRuleConfig.PrimarySkillPostureBonus`(+0.25) → `PostureFormula.ComputePostureDamage`(태세 감소량, §7.2). HP 피해에는 들어가지 않는다.
- 따라서 지시 조건상 **+20%를 5종 배율로 교체**하는 쪽이다. 교체하면 `(1 + 0.2)` 자리에 배율(0.95~2.x)이 그대로 곱해진다(전투 기획 공식 "× 해당 스킬 피해 보정"). 원거리 불씨 틱(`EmberTracker.RegisterRangedHit`)도 같은 보정 값을 받는다.
- 영향: 비주스킬 피해가 ×1.0 → ×0.5~1.3대, 주스킬이 ×1.2 → ×1.45~2.47로 바뀐다. `/combat-smoke`의 피해 기대값과 `DamageFormulaTests`·`SajuRulesTests`의 +20% 단정을 함께 고쳐야 한다.

**[2026-11-11 구현] 개발자 "교체 진행" 승인.**
- `PF_Player`의 `NetworkPlayer.SajuStat`가 `DA_SajuStat`를 참조하고, `NetworkPlayer.GetSkillDamageMultiplier(스킬)`이 명식에서 배율을 계산한다(동기화 없음, 모든 피어 같은 값). 명식이 아직 없으면 1, 에셋 참조가 빠지면 Error 로그 후 1.
- `NetworkEnemy.ServerApplyMeleeHit`은 `배율 − 1`을 보정 합으로 넣어 `(1 + 합) = 배율`이 되게 한다 — `DamageFormula`·`EmberTracker` 시그니처는 그대로. 불씨 틱도 발화자의 원거리 배율을 쓴다.
- 제거: `FCoopRuleConfig.PrimarySkillDamageBonus`, `SajuRules.GetSkillDamageBonus`. `DA_Enemy_TrainingBoss.asset`에 남은 `PrimarySkillDamageBonus: 0.2` 줄은 읽히지 않으며 에셋을 다시 저장하면 사라진다(에셋은 건드리지 않음).
- 개발 씬(확정 명식 없음)은 일주 번호를 시드로 써서 **항상 같은 명식**이 나온다: 호스트 戊午/戊午/癸未/庚申(시/일/월/연) 일반 0.804·강 1.143·원거리 1.867·반격 0.938·회피 0.880, 게스트 丙戌/庚申/壬寅/壬戌 1.041·0.952·1.012·1.673·1.046. `/combat-smoke` 피해 기대값을 이 배율로 다시 계산해 SKILL.md에 적었다(스모크 재실행은 NOT RUN).
- `CombatDebugHud`에 명식·배율 5종 표시(개발용).
- 검증: 컴파일 PASS, EditMode **307/307 PASS** — `SajuRulesTests.SkillDamageMultiplier_EntersHpFormulaAsSkillCorrection`(옛 +20% 테스트를 새 규칙으로 교체), `PlayerPrefab_NetworkPlayer_ReferencesSajuStatAsset`. Play NOT RUN.
- 밸런스 주의: 개발 씬 호스트는 검 일반공격이 ×0.804라 기본 적(HP 300)이 3타로 죽지 않는다(예전 300 → 0, 지금 58.8 남음).

### 8.5 Play 검증 — 1인 호스트 (2026-11-11, `LV_NetSpike`, 개발자 "AI가 실행" 승인 1회)
콘솔 Error 0, 종료 뒤 씬 더티 없음, 코드 변경 없음.

| 항목 | 기대 | 실제 | 판정 |
|---|---|---|---|
| 호스트 명식·"본명"·전송값 | 戊午/戊午/癸未/庚申, 본명, 토·원거리 | `MuO / MuO / GyeMi / GyeongSin birth=True`, `0x164647986`, Earth·Ranged | PASS |
| 배율 5종 | 0.804 / 1.143 / 1.867 / 0.938 / 0.880 | 동일 | PASS |
| 검 3연타 (시나리오 10) | 300 → 235.7 → 163.3 → 58.8 | 300 → 235.68 → 163.32 → 58.8 | PASS |
| 완충 강공격 (시나리오 11) | 285.8 | 300 → 14.25 (285.75) | PASS |
| 반격·회피공격·일반 (호스트 수신 경로 `ServerApplyMeleeHit` 직접 호출) | 120×0.938 = 112.56 / 70×0.880 = 61.6 / 64.32 | 112.56 / 61.60 / 64.32 | PASS |
| 원거리 (같은 방식, 검 장착 상태라 동작 배율 1.0) | 100 × 1.867 = 186.7 | 186.70 ×3, 3발째 발화 | PASS |
| 불씨 틱 | 20 × 1.867 = 37.34 × 5 | 발화자 보정 0.867, 10초 뒤 HP −186.70(= 37.34 × 5), 발화 종료 | PASS |
| 스냅샷 저장 | `SajuChart` = 전송값 | `slot0.json`: `"Element": 3, "SajuChart": 5979273606`(= 0x164647986) | PASS |
| 시나리오 10의 3타 이후 구간(4번째 클릭·강공격·락온·회피공격) | — | 적이 살아남으면서 넉백(DEC-051)으로 밀려나 헛침, 락온 `False` | 판정 안 함 — 예전에는 3타에 적이 죽어 원래 검증되지 않던 구간. 스크립트 갱신 필요 |
| 활 장착 구간(시나리오 11·20) | — | 활 미보유라 호스트가 장착을 되돌림(DEC-054) → 전략이 검 그대로 | 판정 안 함 — 스크립트가 인벤토리 변경 이전 기준. 원거리는 위 직접 호출로 대체 |
| 시나리오 20(표식·그로기)·40(연출), 이어하기 복원, 옛 스냅샷, 2인(명식 복제·잘못된 명식 대체) | — | — | NOT RUN |

### 8.6 Play 검증 — 2인 MPPM (2026-11-11, `LV_NetSpike`, 개발자 승인 1회)
메인 에디터(호스트) + MPPM Player 2(게스트, 새로 실행해 최신 코드). 콘솔 Error 0, 종료 뒤 씬 더티 없음, Player 2 비활성화, 코드 변경 없음. 값은 모두 **호스트 인스턴스에서 읽었다** — 클론은 MCP에 연결되지 않아 게스트 화면은 볼 수 없었다.

| 항목 | 기대 | 실제 (호스트에서) | 판정 |
|---|---|---|---|
| 2인 연결 | 게이트 시작, 플레이어 2 | `gateStarted=True`, owner 0·1 | PASS |
| 게스트 명식이 호스트에 도착 (소유자 요청 → 호스트 검증 → 기록) | 丙戌/庚申/壬寅/壬戌, 본명, 금·반격 | `ByeongSul / GyeongSin / ImIn / ImSul birth=True`, `0x1A28628A8`, Metal·Counter | PASS |
| 게스트 배율 | 1.041 / 0.952 / 1.012 / 1.673 / 1.046 | 동일 | PASS |
| 호스트 명식·배율 (2인에서도 동일) | §8.5와 같음 | `0x164647986`, 0.804 / 1.143 / 1.867 / 0.938 / 0.880 | PASS |
| 게스트 적중 피해 (호스트 수신 경로 직접 호출) | 반격 120×1.673 = 200.76, 일반 80×1.041 = 83.28, 회피 70×1.046 = 73.22 | 200.76 / 83.28 / 73.22 | PASS |
| 공격자별 배율 구분 | 호스트 반격 112.56, 일반 64.32 | 112.56 / 64.32 | PASS |
| 확정 뒤 다시 제출 | 무시 | 값 변화 없음 | PASS (호스트 로컬 호출) |
| 잘못된 명식 제출 (값을 비운 뒤 `0xFFFFFFFF`) | 호스트가 무작위 유효 명식으로 대체, 본명 표시 없음 | `GyeongO / GapSin / EulHae / GiSa birth=False` → 원래 값으로 복구 | PASS (호스트 로컬 호출 — 실제 변조 클라이언트 경로는 아님) |
| 게스트 화면에서 보이는 두 명식·배율 | 호스트와 같은 값 | — | NOT RUN (클론 미연결) |
| 이어하기 복원, 옛 스냅샷, 재접속 뒤 명식 유지 | — | — | NOT RUN |

### 8.7 명식 입력·결과 창 (2026-11-11 구현)
메인 화면 "게임 시작"과 로비 사이의 입력·결과 창, 로비의 내 일주 표시. 구조·검증은 `Design/UI/Game_Flow.md` §2.1. 확정 명식은 `LocalPlayerProfile.ConfirmedSajuChart` + PlayerPrefs(8글자 값만)에 두고, `NetworkPlayer.ResolveLocalSajuChart`가 스폰 때 그 값을 호스트에 보낸다. 컴파일·EditMode 310/310 PASS, 편집 모드 렌더 확인, Play NOT RUN.

### 8.4 남은 것
1. Play 검증 나머지: 게스트 화면 직접 확인, 이어하기 복원·재접속 유지, `/combat-smoke` 스크립트 갱신(활 보유 지급, 3타 뒤 적 위치) 후 20·40 재실행.
2. 명식 입력·결과 창과 사주 화면(기획안 9장) — 씬 재생성 조건 확인 필요.
3. 확정 명식의 로컬 보관(다음 실행에서 결과 창을 바로 보여 줄지): 지금은 실행 중 메모리(`LocalPlayerProfile`)와 스냅샷에만 있다.

## 변경 이력
- 2026-11-11 (4차): §8.5·8.6 Play 검증(1인·2인), §8.7 명식 입력·결과 창. EditMode 310/310.
- 2026-11-11 (3차): §8.3 전투 연결 — 주스킬 +20% → 스킬 5종 배율. PF_Player에 DA_SajuStat 참조. EditMode 307/307. Play NOT RUN.
- 2026-11-11 (2차): §8.2 명식 8바이트 동기화(호스트 검증)·스냅샷 저장, §8.3 +20% 조사. `ElementValue` → `SajuChartValue`. EditMode 306/306. 전투 배율·UI 미연결.
- 2026-11-11: §8 명식 출처 절충안 (DEC-059). `SajuChartRules`에 일주 계산·날짜 검증·일주 고정 생성 추가, EditMode 4개. 전투·UI 미연결.
- 2026-11-07: 초기 작성 (DEC-050). Core 4파일·Data 1파일·DA_SajuStat·EditMode 12개. 전투 미연결.
