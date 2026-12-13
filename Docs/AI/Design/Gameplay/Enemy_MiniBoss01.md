# 미니보스 1 — 꽃자리 여령 (MiniBoss01)

상태: **1~4단계·5-A·5-B·6-A·6-B단계 implemented** (규칙 코어 + 적 동작 연결: 공격 선택·타겟·이동 속도·페이즈 전환(무적·공격력 배율)·진입 돌진·전투 전 대기·전투 구역·플레이어 벽·꽃자리·처치 후 리스폰 없음, `DA_Enemy_MiniBoss01`·`PF_Enemy_MiniBoss01`, `LV_Game` 배치, EditMode 481/481 PASS). 근거리 가드 풀림(5-C)·처치 체크포인트(6-C)·보스 게이지(7)는 아직이다. 6-B의 Play는 NOT RUN. 결정: DEC-066·067. **[2026-11-18 추가] 연출 1단계 implemented (§5.10, DEC-078): 적 연출 큐 구조 + 임시 연출(전투 전 달빛 춤·가면·흑백 화면, 전투 시작 즉시 전환, 그로기·페이즈·사망 표시), EditMode 498/498 PASS, 1인 Play PASS 9항목 + 수정 3건 재확인 PASS(2026-11-18), 2인 NOT RUN.**
기획 출처: "몬스터 기획안" 3장(공통 규칙)·5장(미니보스 1), 최종 수정 2026-11-13, 11/16 개발 피드백 반영본 (2026-11-16 개발자 전달). 우선순위: 개발자 지시 > 기획 문서 > 기존 구현.

## 1. 목적
미니보스 1을 기획안의 Behavior Tree(5-3 N00~N13)대로 동작시킨다. 보스 공통 규칙(3장)은 미니보스 1 전용 코드가 아니라 모든 보스가 공유하는 규칙 코어·데이터에 두어, 미니보스 2·최종보스가 코드 수정 없이 데이터 추가로 붙게 한다 (DEC-027).

## 2. 기존 동작
- 보스(`bUsesMobRules = false`)는 `EnemyBrain.Tick`의 단순 분기: 가장 가까운 생존 플레이어 추적 → 공격 배열을 순서대로 순환 → `AttackCooldown`. 거리 구간·가중치·페이즈·전투 전 대기·타겟 규칙이 없다.
- 재사용하는 것: 다단 공격·돌진(`HitCount`·`LungeDistance`), 패링/가드 가능 분리, 패링 경직 0초, 그로기 시간·배율(`FCoopRuleConfig`), 표식·태세 규칙(`CoopMarkRules`), 체크포인트 리셋.

## 3. 진행 방식 (개발자 지시, 2026-11-16)
한 번에 처리하지 않고 단계마다 보고·승인 후 다음으로 넘어간다.

| # | 단계 | 구분 | 상태 |
|---|---|---|---|
| 0 | 공통 규칙 점검 (읽기 전용) | 공통 | 완료 (§4) |
| 1 | 공격 선택 규칙 (거리 구간·가중치·간격·첫 공격) | 공통 | **implemented** (§5) |
| 2 | 타겟 규칙: 주기 전환(공통) + 꽃자리·등 뒤(MB1) | 공통 + MB1 | **implemented** (§5.1) |
| 3 | 태세 감소 표, DEC-051 충돌 정리 | 공통 | **implemented** (§5.2) |
| 4 | 페이즈 전환 | 공통 | **implemented** (§5.3) |
| 5-A | 두뇌 연결(`EnemyBrain`·`NetworkEnemy`): 공격 선택·타겟·걷기/추적 속도, 넉백 끄기, `DA_Enemy_MiniBoss01`, 임시 프리팹 | 공통 + MB1 | **implemented** (§5.4) |
| 5-B | 페이즈 연결(무적·공격력 배율·`EEnemyState` 값 8), 전환 후 첫 공격 거리 맞추기, 5m 진입 돌진(N12) | 공통 + MB1 | **implemented** (§5.5) |
| 5-C | 근거리 공격(P05·P06·P08)의 가드 풀림 — [2026-11-22 변경] 개발자 정의: "패링은 되고, 가드하면 가드 브레이크가 날 정도의 기력 피해". 코드 변경 없이 `StaminaDamage` 101(최대 기력 100 초과) | MB1 | **implemented** (DEC-084, 데이터만), Play NOT RUN |
| 6-A | 전투 전 대기·전투 시작(구역 진입)·보스 구역 제한·재도전 시 배치 위치 복귀 | 공통 + MB1 | **implemented** (§5.7), `LV_Game`에 전투 구역 배치·보스 켬 |
| 6-B | 플레이어를 가두는 벽(들어오기만 가능), 꽃자리 영역, 처치 후 리스폰 없음 | 공통 + MB1 | **implemented** (§5.8), Play 1인 PASS(1건 수정 후 재확인), 2인 NOT RUN |
| 6-C | 처치 체크포인트(CP02) 연결 — [2026-11-22 변경] 개발자 결정 "미니보스는 처치 후 리스폰하지 않으니 옮길 필요 없음, 그대로 씀" | MB1 + 레벨 | **닫음** (DEC-084, 변경 없음) |
| 7 | 보스 게이지 UI — [2026-11-22] **팀원 담당**, 인수인계 문서 [`Design/UI/Boss_Gauge_Handoff.md`](../UI/Boss_Gauge_Handoff.md) | 공통 | 대기 (팀원) |
| 8 | 경회루 배치, 약점 부위, 연출 — [2026-11-22] 약점 부위는 전 보스 공통으로 구현(무작위 본 + 벚꽃빛 셰이더, DEC-083, `Design/Gameplay/Combat_Player.md` §4.2) | MB1 | 약점 부위 implemented, 나머지 대기 |
| 연출 1 | [2026-11-18 추가] 적 연출 큐 구조(공통) + 임시 연출: 전투 전 달빛 춤·가면·흑백 화면, 전투 시작 즉시 전환, 그로기·페이즈·사망 표시 | 공통 + MB1 | **implemented** (§5.10, DEC-078), Play NOT RUN |
| 연출 2 | [2026-11-18] 꽃자리 표시(돗자리 판 + 테두리, 판정 영역에서 자동 생성). 전투 구역 벽은 **표시하지 않음** (개발자 결정 — 기획 "보이지 않는 벽" 그대로) | 공통 + MB1 | **implemented** (§5.11), 1인 Play PASS, 2인 NOT RUN |
| 연출 3 | 반전 시퀀스(춤 → 꺾임 → 얼굴 공개), 페이즈 전환 동작 — 새 상태 값·카메라·입력 잠금 필요 | 공통 + MB1 | 결정 대기 |


## 문서 지도 (2026-11-25 단계별 분할)
이 파일은 색인이다. 본문은 단계·주제별로 `MiniBoss01/` 폴더에 나눠 두었다 (DEC-099). 다른 문서·코드에 적힌 `Enemy_MiniBoss01.md §번호`는 아래 표로 찾는다. **새 단계·주제는 이 파일에 쓰지 말고 새 파일을 만들어 아래 표에 한 줄을 더한다.**

| § | 파일 | 내용 |
|---|---|---|
| 4 | [00_Stage0_CommonRuleCheck.md](MiniBoss01/00_Stage0_CommonRuleCheck.md) | 0단계 점검 결과 |
| 5 | [01_Stage1_AttackSelection.md](MiniBoss01/01_Stage1_AttackSelection.md) | 1단계 — 공격 선택 규칙 |
| 5.1 | [02_Stage2_Targeting.md](MiniBoss01/02_Stage2_Targeting.md) | 2단계 — 타겟 규칙 |
| 5.2 | [03_Stage3_PostureTable.md](MiniBoss01/03_Stage3_PostureTable.md) | 3단계 — 태세 감소 표·단독 축적 끄기 |
| 5.3 | [04_Stage4_PhaseTransition.md](MiniBoss01/04_Stage4_PhaseTransition.md) | 4단계 — 페이즈 전환 |
| 5.4 | [05A_EnemyWiring_Data_Prefab.md](MiniBoss01/05A_EnemyWiring_Data_Prefab.md) | 5-A단계 — 적 동작 연결·데이터·프리팹 |
| 5.5 | [05B_PhaseWiring_EntryLunge.md](MiniBoss01/05B_PhaseWiring_EntryLunge.md) | 5-B단계 — 페이즈 연결·진입 돌진 |
| 5.7 | [06A_PreFight_Arena.md](MiniBoss01/06A_PreFight_Arena.md) | 6-A단계 — 전투 전 대기·전투 시작·전투 구역 |
| 5.8 | [06B_Wall_Stage_NoRespawn.md](MiniBoss01/06B_Wall_Stage_NoRespawn.md) | 6-B단계 — 플레이어 벽·꽃자리·처치 후 리스폰 없음 |
| 5.6 | [06_LevelPlacement.md](MiniBoss01/06_LevelPlacement.md) | 정식 레벨 배치 |
| 5.9 | [09_TempModel_LungeClips.md](MiniBoss01/09_TempModel_LungeClips.md) | 임시 모델·돌진 클립 연결 |
| 5.10 | [10_FX1_FeedbackCues.md](MiniBoss01/10_FX1_FeedbackCues.md) | 연출 1단계 — 적 연출 큐 구조·임시 연출 |
| 5.11 | [11_FX2_StageVisual.md](MiniBoss01/11_FX2_StageVisual.md) | 연출 2단계 — 꽃자리 표시 |
| 5.12 | [12_FX3_Lotus_Mask_Moonlight.md](MiniBoss01/12_FX3_Lotus_Mask_Moonlight.md) | 연출 3단계(일부) — 흩날리는 연꽃·가면 |
| 5.13 | [13_Intro1_CutsceneSkeleton.md](MiniBoss01/13_Intro1_CutsceneSkeleton.md) | 보스전 진입 컷씬 1단계 — 뼈대 |
| 5.14 | [14_IntroBundle1_Engage_Lighting.md](MiniBoss01/14_IntroBundle1_Engage_Lighting.md) | 등장 연출 개정 묶음 1 — 근접 발동·따뜻한 기본 조명 |
| 5.15 | [15_IntroBundle2_CinematicCamera.md](MiniBoss01/15_IntroBundle2_CinematicCamera.md) | 등장 연출 개정 묶음 2 — 시네마틱 화면: 컷씬 카메라·레터박스·HUD 숨김 |
| 5.16 | [16_ZoneFog.md](MiniBoss01/16_ZoneFog.md) | 구역 전체 안개 — 거리 안개 당기기 + 연못 물안개 |
| 5.17 | [17_IntroBundle3_Mask_Twist.md](MiniBoss01/17_IntroBundle3_Mask_Twist.md) | 등장 연출 개정 묶음 3 — 가면 벗기·관절 뒤틀림·구간별 조명 |
| 5.18 | [18_TempModel_KillerDoll.md](MiniBoss01/18_TempModel_KillerDoll.md) | 임시 모델 교체 — UE4 마네킹 → Killer Doll 몸체 |
| 5.19 | [19_FinalModel_Height36.md](MiniBoss01/19_FinalModel_Height36.md) | 정식 모델 교체 + 키 3.6m |
| 5.20 | [20_ChaseRun_FootSlide.md](MiniBoss01/20_ChaseRun_FootSlide.md) | 추적 달리기 발 미끄러짐 |
| 5.21 | [21_Intro_ArmSnap.md](MiniBoss01/21_Intro_ArmSnap.md) | 컷씬 두 번째 꺾임(팔) — 둥글게 말리지 않고 팍 꺾이게 |
| 5.22 | [22_UpperBodyJitter_Clips.md](MiniBoss01/22_UpperBodyJitter_Clips.md) | 전투 중 상체 떨림 — 걷기·추적 클립 교체 |
| 5.23 | [23_BossTwitch_Removed.md](MiniBoss01/23_BossTwitch_Removed.md) | [2026-11-24 제거, DEC-098] 전투 중 경련 통일 — `BossTwitch` |
| 5.24 | [24_LungeP03_HitLength.md](MiniBoss01/24_LungeP03_HitLength.md) | 돌진 P03 판정 길이 — 몸 앞에서 맞게 |
| 5.25 | [25_HitBlood.md](MiniBoss01/25_HitBlood.md) | 타격 피 — 평소는 적게, 합동 성공 때 1배 |
| 5.26 | [26_ModelRevert_BaseBody.md](MiniBoss01/26_ModelRevert_BaseBody.md) | 모델 되돌림 — KillerDollUnity_BaseBody, 키 3.6m 유지 |
| 5.27 | [27_SpecSync1127_Data_Clips.md](MiniBoss01/27_SpecSync1127_Data_Clips.md) | 기획 11/27판 반영 — 수치·클립 (1·2단계) |
| 5.28 | [28_BossDetour_BlockedByPlayer.md](MiniBoss01/28_BossDetour_BlockedByPlayer.md) | 다른 플레이어 몸에 막히면 옆으로 돌아가기 |
| 5.29 | [29_CloseRangeGuardRelease.md](MiniBoss01/29_CloseRangeGuardRelease.md) | 3단계 — 근거리 공격 가드: 가드 뚫림 + 경직 0.8초, 피해 0 (DEC-110, 임시) |
| 5.30 | [30_ComboHitStun.md](MiniBoss01/30_ComboHitStun.md) | 연타 공격만 플레이어 피격 경직 0.2초 |
| 5.31 | [31_RetreatLeap_M01M02.md](MiniBoss01/31_RetreatLeap_M01M02.md) | 6단계 — 물러나기 M01 · 도약 M02 (DEC-111) |
| 5.32 | [32_HitReaction_R04R05.md](MiniBoss01/32_HitReaction_R04R05.md) | 7단계 — 피격 들썩임 R04 · 강공격 경직 R05 (DEC-112) |
| 5.33 | [33_Chain1202_ComboRetreat.md](MiniBoss01/33_Chain1202_ComboRetreat.md) | 기획 12/02판 — 연속 행동·연속 중단·세 갈래·물러나기 반응 R06·근거리 회전 (DEC-124, 브랜치 MB1_Chain1202) |
| 5.34 | [34_ColorZoneRemoved.md](MiniBoss01/34_ColorZoneRemoved.md) | 흑백 화면 연출 제거 — 전투 시작 컬러 전환·쇼크웨이브 포함 (DEC-127) |
| 5.35 | [35_Model_Yeoryeong.md](MiniBoss01/35_Model_Yeoryeong.md) | 정식 모델(여령) 교체 + MagicaCloth2 한삼·치마 (DEC-128), 치마·한삼 렌더러 분리·천 2개 (DEC-129, §9) |
| 5.36 | [36_HitTrace_ArmsHansam.md](MiniBoss01/36_HitTrace_ArmsHansam.md) | 공격 판정 — 양팔·한삼 소매 따라가기, 프레임 사이 쓸기 (DEC-130) |
| 5.37 | [37_HitTrace_P01Legs.md](MiniBoss01/37_HitTrace_P01Legs.md) | P01 회전 발차기 — 다리 판정, 판정 시각을 발차기에 맞춤 (DEC-131) |
| 5.38 | [38_Telegraph_GroundRing.md](MiniBoss01/38_Telegraph_GroundRing.md) | 돌진 P03·P04·P07 예고 — 발밑 붉은 고리 |
| 5.39 | [39_Phase2_PondArena.md](MiniBoss01/39_Phase2_PondArena.md) | 페이즈 2 연못 전장 — 전장 이동·전환 컷 1단계 (DEC-149) |
| 5.40 | [40_Phase2_RunLeap.md](MiniBoss01/40_Phase2_RunLeap.md) | 페이즈 2 전환 2단계 — 플레이어 달려 나가기·보스 뛰어들기·컷 샷 형식 확장 (DEC-150) |
| 5.41 | [41_Phase2_Collapse.md](MiniBoss01/41_Phase2_Collapse.md) | 페이즈 2 전환 3단계 — 정자 붕괴 연출·전환 10초·샷 흔들림·이동 전 구역 지점 (DEC-151) |
| 5.42 | [42_Phase2_PavilionRuin.md](MiniBoss01/42_Phase2_PavilionRuin.md) | 페이즈 2 — 무너진 경회루로 바꿔치기·잔해·꺼진 초롱 (DEC-152) |
| 5.43 | [43_CharacterReadLights.md](MiniBoss01/43_CharacterReadLights.md) | 피아식별 캐릭터 조명 — 전투 중 보스·플레이어의 카메라 쪽만 (렌더링 레이어 Characters·Boss 분리, 12-06 전신 비추기) |
| 5.44 | [44_Phase2_CutLookAndTone.md](MiniBoss01/44_Phase2_CutLookAndTone.md) | 페이즈 전환 컷 — 진입 컷씬 얼굴 조명·얼굴 구도·색보정 톤 |
| 5.45 | [45_LungeCameraShake.md](MiniBoss01/45_LungeCameraShake.md) | 센 공격 카메라 흔들림 — 돌진 P03·P04·P07, 내려찍기 P05·P06·P08, 도약 착지 M02 |
| 5.46 | [46_Music_BoneSounds.md](MiniBoss01/46_Music_BoneSounds.md) | 전투곡·뼈 소리, 준비 칸 바닥 고리 연결 비움 (DEC-213) |
| 6 | [90_Verification.md](MiniBoss01/90_Verification.md) | 검증 |
| 6.9 (전투·배치·모델 (1~21번)) | [91_TempValues_Combat.md](MiniBoss01/91_TempValues_Combat.md) | 임시값 — 전투·배치·모델 (1~21번) |
| 6.9 (연출·컷씬 (22~56번)) | [92_TempValues_Presentation.md](MiniBoss01/92_TempValues_Presentation.md) | 임시값 — 연출·컷씬 (22~56번) |
| 6.9 (막타·피·흔들림·P03 (57번~)) | [93_TempValues_Finisher_Blood.md](MiniBoss01/93_TempValues_Finisher_Blood.md) | 임시값 — 막타·피·흔들림·P03 (57번~) |
| 7 | [99_OpenIssues.md](MiniBoss01/99_OpenIssues.md) | 미해결 |
