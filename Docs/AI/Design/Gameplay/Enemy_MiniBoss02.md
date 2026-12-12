# 미니보스 2 — 상모 화랭이 (MiniBoss02)

상태: **4단계 implemented** (1: 공용 판정 규칙, 2: 상모 끈 임시 리그·데이터 곡선 움직임·매직클로스 끝 더미, 3: 두뇌 — 물러나기 막힘·곡선 이동 공격, 4: `DA_Enemy_MiniBoss02`·`PF_Enemy_MiniBoss02`·임시 아트). 컴파일 Error 0, EditMode 835/836 — 실패 1건은 기존 `FinalBossDataTests.ActionClips_StayNearGround`. Play 1인 호스트 PASS(4단계 보스 단독, 전투 전 대기·패링 입력은 NOT RUN). 결정: DEC-120, DEC-121, DEC-122, DEC-123.
기획 출처: 노션 "몬스터 기획안" 6장 (11/18 확정, 2026-12-01 개발자 전달 zip). 우선순위: 개발자 지시 > 기획 문서 > 기존 구현.

## 범위 (2026-12-01 개발자 결정)
- 배치: 근정전 앞마당 (Z05, G04 → 전투 → G05). 개발자 담당.
- 임시 모델: 기본 휴머노이드. 임시 애니메이션: 주인공 클립.
- 상모 끝 더미: 매직클로스2로 흔들림(보이는 용도). 피격 판정은 코드가 같은 시간값으로 움직이는 판정용 체인에 둔다 (기획 6-8 — 물리 끈은 피어마다 위치가 달라서).
- 약점: 목 고정 (`FWeakPointConfig.Bones` = Neck, 기획 그대로).
- 가드 불가 행동의 첫 접촉: 기획 그대로 (피해 0, 가드만 풀림, 경직 없음).

## 단계
| # | 단계 | 상태 |
|---|---|---|
| 1 | 공용 판정 규칙 (본 체인 판정·피해 쿨타임 1초·부위 우선·타별 패링·첫 접촉 가드·금지 조합) | **implemented** ([01](MiniBoss02/01_Stage1_ContactRules.md)) |
| 2 | 상모 끈 임시 리그·움직임(데이터 곡선) + 매직클로스2 끝 더미 | **implemented** ([02](MiniBoss02/02_Stage2_RopeRig.md)) |
| 3 | MiniBoss02 두뇌 (M01 물러나기 막힘, P03·P04·P07 곡선 이동, 페이즈 2 첫 공격 P04는 데이터) | **implemented** ([03](MiniBoss02/03_Stage3_Brain.md)) |
| 4 | `DA_Enemy_MiniBoss02`·`PF_Enemy_MiniBoss02`·임시 모델/클립·페이즈 VFX·체력바 이름 | **implemented** ([04](MiniBoss02/04_Stage4_Data_Prefab_TempArt.md)) |
| 5 | 근정전 앞마당 배치 (구역·G04 닫힘·재도전·CP03, G05 열림은 보류) | **implemented** ([05](MiniBoss02/05_Stage5_Placement.md)) |
| 6 | 연출·사운드 | 진행 중 — 피아식별 조명 implemented ([08](MiniBoss02/08_CharacterReadLights.md)). 상모 끈 끝 궤적 implemented·Play 확인, 끈 위 흐르는 빛 implemented·Play 미확인 ([09](MiniBoss02/09_FX_SangmoTrail.md)). 엽전 터짐은 P04 착지에 연결 implemented·Play 미확인, 엽전 비는 연결 안 함 ([07](MiniBoss02/07_FX_CoinRain.md)). 전투 분위기(흙·황토빛) implemented·Play 미확인 ([10](MiniBoss02/10_FightMood_Earth.md)). 등장 컷씬·분위기 조명·무대 프롭은 계획 단계 |
| 7 | (선택) 최종보스 넋 소환에 재인 추가 | 대기 |

## 문서 지도
| § | 파일 | 내용 |
|---|---|---|
| 1 | [01_Stage1_ContactRules.md](MiniBoss02/01_Stage1_ContactRules.md) | 1단계 — 공용 판정 규칙 |
| 2 | [02_Stage2_RopeRig.md](MiniBoss02/02_Stage2_RopeRig.md) | 2단계 — 상모 끈 리그·움직임·끝 더미, 임시값 표 |
| 3 | [03_Stage3_Brain.md](MiniBoss02/03_Stage3_Brain.md) | 3단계 — 두뇌, 기획 → 구현 표 |
| 4 | [04_Stage4_Data_Prefab_TempArt.md](MiniBoss02/04_Stage4_Data_Prefab_TempArt.md) | 4단계 — 생성 도구, 임시값 표, 프리팹 구조, 임시 아트, Play 체크리스트 |
| 5 | [05_Stage5_Placement.md](MiniBoss02/05_Stage5_Placement.md) | 5단계 — 근정전 앞마당 배치·문·체크포인트 |
| 6 | [06_HitTrace_Accuracy.md](MiniBoss02/06_HitTrace_Accuracy.md) | 공격 판정 정확도 — 측정 방법·전후 표, 상모 끈 4.5m·내림 각, P04 착지 판정, P03 쿨타임 (DEC-153~156) |
| 7 | [07_FX_CoinRain.md](MiniBoss02/07_FX_CoinRain.md) | 엽전 이펙트(비·터짐) 에셋 — 임시 텍스처, 연결 방법, 측정, P04 착지 연결 |
| 8 | [08_CharacterReadLights.md](MiniBoss02/08_CharacterReadLights.md) | 피아식별 조명 — MB1 구조 재사용, 보스 값·측정 전후 표 |
| 9 | [09_FX_SangmoTrail.md](MiniBoss02/09_FX_SangmoTrail.md) | 상모 끈 궤적 — Vefects Earth 트레일, 켜는 시점·위치, 임시값·비용 |
| 10 | [10_FightMood_Earth.md](MiniBoss02/10_FightMood_Earth.md) | 전투 분위기 — 흙(土) 황토빛, StageMoodOverride 재사용, 측정·체크리스트 |
| 11 | [11_JumpAvoid_Measure.md](MiniBoss02/11_JumpAvoid_Measure.md) | 상모 공격 점프 회피 측정 — 거리별 피할 수 있는 칸·타이밍 여유 |
| 12 | [12_Anim_Priority1_Clips.md](MiniBoss02/12_Anim_Priority1_Clips.md) | 1순위 애니메이션 5종(P03·P05·P07·그로기·사망) — VARCO 클립·구간·보정, 판정 전후 표, P03 끈 내림 각 −42° |
| 13 | [13_Rhythm_BodyFollow_Beat.md](MiniBoss02/13_Rhythm_BodyFollow_Beat.md) | 흥 넣기 1단계 — 끈 따라 도는 고개·상체, 장단 들썩임 층(100/130 BPM), 임시값·판정 전후 표 |
| 14 | [14_PreFight_SogoDance.md](MiniBoss02/14_PreFight_SogoDance.md) | 전투 전 소고 동작 — Blender 제작 클립, 컨트롤러 전투 전 상태, 끈 곡선·임시값, 미리보기 측정 |
| 15 | [15_Rope_SlackSag.md](MiniBoss02/15_Rope_SlackSag.md) | 상모 끈 느릴 때 처짐 — 빠르기 기반 계산, 땅 한계, 임시값·판정 전후 표 |
| 16 | [16_FX_LandImpact.md](MiniBoss02/16_FX_LandImpact.md) | P07 점프 소고 착지 충격 이펙트 — 연출 칸 연결, 시점·위치 측정, 임시값·비용 |
| 17 | [17_Anim_P03_Jaban.md](MiniBoss02/17_Anim_P03_Jaban.md) | P03 자반뒤집기 클립 교체 — 공격 시간 3.5초, 끈 내림 각 재측정, 피격 영역·락온이 몸을 따라감, 판정 전후 표 |
| 18 | [18_HitBlood.md](MiniBoss02/18_HitBlood.md) | 타격 피 — 미니보스 1 피 프리팹 그대로 연결, 임시값·체크리스트 |
| 19 | [19_Intro_RopeCutscene.md](MiniBoss02/19_Intro_RopeCutscene.md) | 등장 컷씬(줄타기) — 흐름·시각, 보스 시작 위치, 씬 기준점·끈 곡선·줄 처짐, 임시값·체크리스트 |
| 20 | [20_ExtraArms_LimbEcho.md](MiniBoss02/20_ExtraArms_LimbEcho.md) | 추가 팔 움직임 — 기본 팔 따라 하기 + 흔들림 |
| 21 | [21_Rope_ArcWave.md](MiniBoss02/21_Rope_ArcWave.md) | 상모 끈 뿌리~중간 호·물결 — 지연 분배 곡선, 수식 물결, 임시값·판정 전후 표 |
| 22 | [22_Sound.md](MiniBoss02/22_Sound.md) | 배경음악·효과음 — 연결 표, 반복 재생, 임시값, Play 체크리스트 (implemented, 개발자 Play 확인 2026-12-13, 2인 NOT RUN) |
| A1 | [A1_FormalModel_Rig.md](MiniBoss02/A1_FormalModel_Rig.md) | 정식 모델(연희 원혼) — 리깅·얼굴 셰이프 키·페이즈 2 텍스처·프리팹 교체 |
