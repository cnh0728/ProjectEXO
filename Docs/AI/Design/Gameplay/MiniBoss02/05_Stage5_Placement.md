# 미니보스 2 5단계 — 근정전 앞마당 배치·G04 닫힘·CP03

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md)

상태: **implemented** (2026-12-03, 개발자 승인 "막지 않고 승인"). 컴파일 Error 0, EditMode 909/912(실패 3은 미니보스 1·최종보스 테스트, 이번 변경과 무관). Play NOT RUN.

## 측정 (아트 씬, 읽기만)
- 앞마당 평지 x −84 ~ −36, z 약 200 ~ 285, 바닥 0 (어도 0.15). x −35부터 월대(1.67 ~ 3.07), 근정전 문 G05 x −15.4.
- 서쪽 입구(G04 자리) 틈: x ≈ −90 ~ −84, z ≈ 227 ~ 251. 입구 바깥 (−95, 241) 바닥 ≈ 0.07.
- NavMesh(기존 굽기): 보스 위치·구역 모서리·입구 바깥 모두 NavMesh 위. 월대 (−30, 241)은 NavMesh 밖이라 체크포인트를 평지에 뒀다. 다시 굽지 않았다.
- 아트 씬에 `G04`·`BossSpawn_MB2`·`CP03` 표시는 없다.

## 씬 `LV_Game_Gyeongbokgung` (이 씬만 저장, `LV_DEV`·`LV_ART` 변경 없음)
| 오브젝트 | 위치 | 내용 |
|---|---|---|
| `MiniBoss02_Z05` (`PF_Enemy_MiniBoss02`) | (−60, 0.2, 241.2), 서쪽 입구(−X)를 봄 | `EnemyBrain.Arena` = `MiniBoss02_Arena`, `CheckpointIndexOnDeath` = 2 |
| `MiniBoss02_Arena` (`BossArena`) | 중심 (−60, 2.5, 241.2), 44 × 5 × 40m | 평지만, 월대·행각 제외. 가장자리 여유 보스 0.5·플레이어 0.3 (미니보스 1과 같음). 꽃자리 없음 |
| `MiniBoss02_Door_G04` | (−87, 2.5, 239.2), 0.4 × 5 × 26m, 충돌체 있음 | 최종보스 문과 같은 재질. 전투 중에만 켜짐 |
| `MiniBoss02_StageObjects` (`BossStageObjects`) | – | 문: 전투 중만. 전멸 → 보스가 대기로 돌아가면 문도 열림 |
| `Checkpoint_2_AfterMiniBoss2` (CP03) | (−40, 0.2, 241.2), +X(근정전)를 봄 | `Checkpoint_1` 복제, Index 2 |

- **G05는 막지 않았다** (개발자 결정): 공용 시작점 `DebugStart_GyeonghoeruEntrance`가 G05 바로 앞이라 막으면 최종보스 테스트가 미니보스 2에 묶인다. 기획의 "처치 후 G05 열림"은 시작점 정리 때 넣는다.
- 내 PC 전용 시작점(`Assets/Editor/Local.private/MyDevStartPoint.cs`, 체크인 제외): `Tools/Local/내 시작점/미니보스2 앞` = (−95, 0.2, 241.2), Y 90.

## 임시값
| 항목 | 값 | 근거 |
|---|---|---|
| 보스 위치 | (−60, 0.2, 241.2) | 평지 가운데 어도 위 (기획에 수치 없음) |
| 전투 구역 | 44 × 40m | 평지 크기 |
| 문 G04 | 블록아웃 상자 | 정식 문 모델 없음 |

## 테스트
- `BossRulesTests.GameLevelScene_HasOneMiniBoss01`: 전투 구역 수 2 → 3.
- 새 `MiniBoss02DataTests.GameLevelScene_HasMiniBoss02InCourtyard`: LV_Game에 1개·오브젝트 이름·처치 체크포인트 2·LV_DEV에는 없음.

## Play 체크리스트 (진입 전 질문)
1. `내 시작점/미니보스2 앞`으로 시작 → 입구 바깥에서 보스가 보이고 대기 중(무적)
2. 구역에 들어가면 전투 시작, G04 문이 나타나 막힘, 체력바 "상모 화랭이"
3. 보스가 구역 밖(월대·행각)으로 나가지 않음
4. 전멸 → 문 열림·보스 대기 복귀
5. 처치 → 문 열림, 이후 전멸하면 CP03(−40, 241)에서 부활
