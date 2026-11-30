# 최종보스 — 국무 (FinalBoss_ShamanGhost)

상태: **1~5단계 implemented** (규칙 코어·판정 모양·넋 소환·데이터/프리팹/임시 아트·근정전 배치/등장/엔딩, EditMode 751/751 PASS, **1인 Play PASS (결함 2건 수정 후 재확인 PASS), 2인 NOT RUN**). 결정: DEC-107.
기획 출처: 노션 "최종보스 기획" 7장 (2026-11-27 개발자 전달). 우선순위: 개발자 지시 > 기획 문서 > 기존 구현.

## 범위 (2026-11-27 개발자 결정)
- 모델·애니: 임시로 만들어 보스를 먼저 완성. 정식 모델은 개발자가 직접 만들어 넣는다 → 데이터·프리팹 교체만으로 바뀌게 둔다.
- 넋 소환(FB_S01): 여령(MB1_P05·P06·P08)만. 재인은 미니보스 2가 생기면 데이터로 추가.
- 등장: 시네마틱 없이 대체 연출(전원 진입 → 문 닫힘 → 조명 붉게 → 국무 등장). 재도전도 같은 흐름.
- 왕: 임시 앉은 휴머노이드(피격 없음) + 처치 시 고개 듦 → 기존 `LevelEndTrigger` 엔딩.
- 약점: 전 보스 공통 방식 그대로(원거리 활 약점, 무작위 본, DEC-083). 기획의 "고깔 꼭대기"는 따르지 않는다.

## 단계
| # | 단계 | 상태 |
|---|---|---|
| 1 | 공통 규칙 코어 확장 (구간별 가중치·행동 쿨타임·물러나기·다가가기·연결 공격·페이즈별 간격·넋 소환 규칙·전원 진입) | **implemented** ([01](FinalBoss/01_Stage1_ActionRules.md)) |
| 2 | 판정 모양 (원형·부채꼴·직사각형·경기장 전체, 관통·발마다 조준 투사체, 꽃비 공격력 배율 제외) | **implemented** ([02](FinalBoss/02_Stage2_HitShapes.md)) |
| 3 | 넋 소환 (여령, 비타겟 앞 2m, 무적 소환체) | **implemented** ([03](FinalBoss/03_Stage3_SpiritSummon.md)) |
| 4 | 데이터·프리팹·임시 아트 (`DA_Enemy_FinalBoss`, `PF_Enemy_FinalBoss`, 오행 임시 이펙트, 체력바 "국무") | **implemented** ([04](FinalBoss/04_Stage4_Data_Prefab_TempArt.md)) |
| 5 | 근정전 배치·등장·재도전·임시 왕·엔딩 | **implemented** ([05](FinalBoss/05_Stage5_Placement_Intro_Ending.md)), 1인 Play PASS (2026-11-28) |

## 문서 지도
| § | 파일 | 내용 |
|---|---|---|
| 1 | [01_Stage1_ActionRules.md](FinalBoss/01_Stage1_ActionRules.md) | 1단계 — 규칙 코어 확장 |
| 2 | [02_Stage2_HitShapes.md](FinalBoss/02_Stage2_HitShapes.md) | 2단계 — 판정 모양·관통 투사체·공격 중 조준·배율 제외 |
| 3 | [03_Stage3_SpiritSummon.md](FinalBoss/03_Stage3_SpiritSummon.md) | 3단계 — 넋 소환 (로컬 소환체·보고 넘김·예외) |
| 4 | [04_Stage4_Data_Prefab_TempArt.md](FinalBoss/04_Stage4_Data_Prefab_TempArt.md) | 4단계 — 행동 표·임시값·임시 아트 목록 |
| 5 | [05_Stage5_Placement_Intro_Ending.md](FinalBoss/05_Stage5_Placement_Intro_Ending.md) | 5단계 — 배치·등장·재도전·왕·엔딩, Play 체크리스트 |
| 99 | [99_OpenIssues.md](FinalBoss/99_OpenIssues.md) | 나중에 할 일 (체크포인트·연출·구역) |
