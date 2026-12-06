# 미니보스 2 4단계 — 데이터·프리팹·임시 아트

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 결정: DEC-123 · 이전 단계: [03](03_Stage3_Brain.md)
상태: implemented (2026-12-01). 컴파일 Error 0, 생성 도구 실행 Error 0, EditMode 835/836 PASS (신규 8개 모두 PASS, 실패 1건은 원래부터 실패하던 `FinalBossDataTests.ActionClips_StayNearGround`). Play 1인 호스트 PASS (AI 실행, 개발자 승인 2026-12-01, 아래 "Play 결과").

## 목적
기획 6-3·6-4 행동 표를 `DA_Enemy_MiniBoss02`로 옮긴다. 임시 마네킹·주인공 클립·프리미티브 소품으로 `PF_Enemy_MiniBoss02`를 만들어 근정전 배치(5단계) 전에 단독으로 시험할 수 있게 한다.

## 결정 (개발자 2026-12-01, "권장안대로 승인")
- A-①: 전투 전 여부는 네트워크 파일을 고치지 않는다. `EnemyAnimatorDriver.bIsPreFight`(모든 피어에서 갱신)로 `BoneChainMotion`에 전달한다.
- B-①: 에셋은 생성 도구 `MiniBoss02Builder`로 만든다. 이미 있는 에셋은 건드리지 않아 손으로 고친 값이 보존된다.
- C-①: 아래 임시값 표대로 만든다.

## 생성 도구
메뉴: `ProjectEXO/Enemy/미니보스 2 데이터·프리팹 만들기` (`Assets/Editor/MiniBoss02Builder.cs:41`).

| 만드는 것 | 경로 | 방식 |
|---|---|---|
| 상모 움직임 5종 | `Assets/Data/Combat/DA_ChainMotion_MB2_{Walk,P01..P04}.asset` | 새로 만듦. 전투 전 대기는 기존 `DA_ChainMotion_MB2_Idle` |
| 애니메이터 | `Assets/Art/Animation/MiniBoss_02/Controllers/AC_Enemy_MiniBoss02.controller` | `AC_Enemy` 복사 + 트리거 8개·상태 (최종보스와 같은 구조) |
| 전투 데이터 | `Assets/Data/Combat/DA_Enemy_MiniBoss02.asset` | `DA_Enemy_MiniBoss01` 복사 후 값 덮어씀 (태세 표·그로기·예고 표시 재사용) |
| 연출 데이터 | `Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset` | 미니보스 1 복사. 페이즈 전환·광폭만 남기고 공격 연출 칸은 빈 10칸 |
| 체력바 | `Assets/Data/UI/DA_BossHealthBar_MiniBoss02.asset` | 최종보스 복사, 이름 "상모 화랭이" |
| 재질 4종 | `Assets/Art/Characters/MiniBoss_02/Materials/M_MB2_{White,Yellow,Ink,Brass}.mat` | URP Lit |
| 프리팹 | `Assets/Prefabs/PF_Enemy_MiniBoss02.prefab` | `PF_Enemy` 베리언트 → 몸 크기 2.4m → 소품 → 상모 끈 → 발 체인 |

## 임시값 표
공격력 기준값 30. 피해 = 30 × 기획 배율이다. 페이즈 2에서는 ×1.3이 붙는다.

| # | 행동 | 트리거 / 임시 클립 | 예고·판정·빈틈(초) | 판정 | 구간 가중치 | 기타 |
|---|---|---|---|---|---|---|
| 0 | P01 좌우 상모 | MB2_SideSangmo / DualBlade_Idle | .6 / .8 / .8 | 끈 18, 3타, 3타째만 패링 | 0–2.5:20 | 가드 불가·첫 접촉 가드 |
| 1 | P02 앉아 상모 | MB2_LowSangmo / Avoid_Down | .6 / 1.6 / .9 | 끈 21 | 0–2.5:15 | 〃 |
| 2 | P03 돌며 상모 | MB2_SpinSangmo / Combo_06_3 | .4 / 1.5 / .8 | 끈 ~~24~~ → **16, 쿨타임 0.45초** (DEC-156, 기획과 다름), 넉백 1 | 0–2.5:15, 2.5–6:35 | 이동 곡선 .4→1.9초, 대상 1m 앞까지 최대 3m |
| 3 | P04 점프 상모 | MB2_JumpSangmo / DualBlade_Jump | ~~.6 / 1.0 / 1.0~~ → **1.95 / .4 / .25** (착지, DEC-155) | 끈 36 · 왼발 45 · 오른발 45, 넉백 2 | 2.5–6:15 | 페이즈 2만, 이동 .6→1.6초 최대 5m, 다음 P04·P07 금지 |
| 4 | P05 소고 내려치기 | MB2_SogoSlam / Attack_StingDown | 1.0 / .3 / .8 (DEC-153, 전 .9 / .2 / 1.0) | 무기 45, 넉백 1 | 0–2.5:20 | 가드·패링 가능 |
| 5 | P06 소고 2연타 | MB2_SogoDouble / Combo_03 | .6 / .2(+.4 간격) / .8 | 무기 24 ×2 | 0–2.5:15 | 〃 |
| 6 | P07 점프 소고 | MB2_JumpSogo / Avoid_Up | .8 / .25 / .9 (DEC-153, 전 .7 / .25 / 1.0) | 무기 39, 넉백 1 | 2.5–6:35 | 이동 .1→.7초, 대상 1.5m 앞까지 최대 5m |
| 7 | M01 물러나기 | MB2_Retreat / Step_Back2 | .15 / .5 / .2 | 없음 | 0–2.5:15 | 3m, 막히면 제외 (3단계) |
| 8 | 추적 (중거리) | — | — | — | 2.5–6:15 | 2.5m까지, 3초 제한 |
| 9 | 추적 (원거리) | — | — | — | 6~:100 | 6m까지, 6초 제한 |

- 같은 행동은 두 번 연속 나오지 않는다 (0~6 각자 `BlocksNext`).
- 몸: HP 12000, 추적 4.5m/s, 6m 안에서 걷기 2m/s, 정지 1.5m, 키 2.4m, 넉백 면역, 약점 목(Neck), 피격 반응 끔.
- 규칙: 간격 0.7~1.2초. 페이즈 2(HP 60%)는 전환 2초, 공격력 ×1.3, 간격 0.4~0.8초, 첫 공격 P04(최대 3초 대기). 소환 없음. `RuleSet = MiniBoss02`.
- 상모 움직임은 회전각(180 = 등 뒤) 곡선이다. P01은 0.6초에 90°로 들어 3.0초까지 3바퀴 돌고, 기울기 ±35°를 번갈아 준다. P02는 낮게(Lift −15) 2바퀴, P03은 3바퀴, P04는 2바퀴에 기울기 60°까지 준다. 걷기는 170↔190° 흔들림이다. (2026-12-01 채찍 조정 뒤: 본당 시간 지연·처짐 축소·회전 끝 오버슈트, 걷기 168↔192° 1.2초 — [02 "채찍 조정"](02_Stage2_RopeRig.md))

## 프리팹 구조
- `EnemyAttackPlayback.StrikeChains`: 0 = `Sangmo_Root`(끈), 1 = `MB2_FootChain_L`, 2 = `MB2_FootChain_R` (반지름 0.15m). 데이터의 `ChainParts.Chain` 번호와 맞다.
- `WeaponTrace`: 칼날 = 채(`Chae_Base` → `Chae_Tip`, 오른손에서 0.6m), 보조 칼날 = 소고 지름 양끝(`Sogo_EdgeA/B`).
- 추가 컴포넌트: `EnemyFeedbackPlayer`, `BossHealthBarSource`. NetworkAnimator 파라미터에 MB2 트리거 8개가 들어간 것을 확인했다.

## 변경 파일
- `Assets/Scripts/Gameplay/Enemy/EnemyAnimatorDriver.cs:66` — `bIsPreFight` (`SetPreFight`가 모든 피어에서 갱신)
- `Assets/Scripts/Gameplay/Enemy/BoneChainMotion.cs:16,27,35` — `AnimatorDriver` 참조, `bPreFight`가 드라이버 값을 읽음, 비어 있으면 부모에서 찾음
- `Assets/Editor/SangmoRopeBuilder.cs:155` — 끈에 드라이버 연결. `:276` `AddPointChain`(본 하나짜리 판정 체인 + 등록)
- 새 파일: `Assets/Editor/MiniBoss02Builder.cs`, `Assets/Editor/MiniBoss02Builder.Data.cs`(값 표), `Assets/Tests/EditMode/MiniBoss02DataTests.cs`
- 새 에셋: 위 "생성 도구" 표의 경로들

## 임시 아트
> 2026-12-03: 몸·전립·채·소고는 정식 모델로 바뀌었다 — [A1 §6](A1_FormalModel_Rig.md). 아래 표는 교체 전 기록.

| 항목 | 지금 | 정식본 수단 |
|---|---|---|
| 몸 | SK_Mannequin, 흰 재질(#D9D2C3) + 먹색 로고 | VARCO 3D (3D_Asset_Guide) |
| 전립 | 원기둥 2개 (먹색) | 모델 |
| 채 | 가는 원기둥 0.6m (황) | 모델 |
| 소고 | 원판 지름 0.4m (놋쇠) | 모델 |
| 상모 끈 | 2단계 띠 메시 + 매직클로스 끝 | 유지 가능 (텍스처만) |
| 동작 클립 8종 | 주인공 쌍검 클립 | Blender 제작 |
| 공격 연출·소리 | 없음 (빈 칸 10개) | 6단계 |
| 노랑 재질 `M_MB2_Yellow` | 채에만 씀 | 옷 장식에 쓸 예정 |

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error만 조회) | PASS — 0 |
| 생성 도구 실행 | PASS — 콘솔 Error 0, 빠진 스크립트 0, 프리팹 참조 모두 연결 |
| EditMode 전체 | 835/836 PASS — 실패 1은 원래부터 실패하던 최종보스 클립 높이 테스트 |
| `MiniBoss02DataTests` (8) | PASS — 프리팹·데이터·AC 연결, 체인 순서, 구간 합 100 ×3, 규칙·약점, 상모 피해·첫 접촉 가드·타별 패링, 연출 칸 수 |
| Play (1인 호스트) | PASS — AI 실행 (개발자 "AI가 실행"). 아래 "Play 결과" |

## Play 결과 (2026-12-01, AI 실행)
방법: `LV_NetSpike`에서 Play → 1인 호스트 시작 → 실행 중에만 `PF_Enemy_MiniBoss02`를 플레이어 앞 8m에 생성·Spawn (씬 저장 안 함). 행동 시작(`EnemyAttackPlayback.PhaseChanged`·`AttackRequested`)과 0.25초 간격 위치·상모 끝 위치를 기록했다. 플레이어는 가만히 서 있었다 (약 150초).

| 항목 | 결과 |
|---|---|
| 0–2.5m 행동 | PASS — P01·P02·P03·P05·P06·M01 모두 나옴. 같은 행동 연속 없음 |
| M01 물러나기 | PASS — 3회 (방향 검사 3방향 열림, `MiniBoss02AttackRules` 동작) |
| P03·P04·P07 이동 | PASS — P03 5.98→2.98m, P04 6.00→2.18m, P07 6.00→2.18m로 대상 쪽 이동 |
| 페이즈 2 | PASS — HP 55%로 깎자 페이즈 1로 전환, 보스가 7.75m까지 물러났다가 6m에서 P04 먼저. P04 다음은 P02 (P07 아님) |
| 상모 움직임 | PASS (수치) — 걷기: 끝이 등 뒤 아래(높이 −0.3m, 뒤 1.3m). P01: 머리 둘레 반경 약 3m, 높이 0.8~4m. P02: 끝이 바닥 높이를 쓸음. P04: 위로 크게 들림(높이 5~6m) |
| 플레이어 피해·리셋 | PASS — 가만히 선 플레이어가 맞아 죽고 체크포인트 리셋(보스 HP·위치 복귀)이 정상 동작 |
| 콘솔 Error | 1건 — 시험 방식 때문(전투 구역 없이 생성해 "Arena 비어 있음" 경고 후 바로 전투). 이 Error로 Error Pause가 걸려 1회 해제함 |
| 씬 더티 | 없음. 종료 뒤 `LV_DEV_Gyeongbokgung`을 다시 열었다 |

확인하지 못한 것 (NOT RUN): 전투 전 느린 상모(전투 구역이 있어야 함 → 5단계), P01 3타째 패링·첫 접촉 가드(플레이어 입력 필요, EditMode로는 검증됨), 체력바 이름·약점 표시 화면, 2인 연결. 화면 모양(소품 위치, P04 끈이 위로 크게 들리는 모습)은 개발자 눈 확인이 필요하다.

## Play 체크리스트 (개발자 확인용)
1. 빈 시험 씬에 `PF_Enemy_MiniBoss02`를 놓고 호스트로 시작한다. 전투 전에 상모가 느리게 돌고, 다가가면 전투가 시작된다.
2. 0–2.5m에서 P01·P02·P03·P05·P06·M01이 나오고, 같은 행동이 연속으로 나오지 않는다.
3. P01: 3번째 타만 패링되고, 가드하면 첫 접촉에 가드만 풀리고 피해는 0이다.
4. HP 60% 아래로 떨어지면 전환 뒤 P04가 먼저 나온다. P04 다음에 P07이 나오지 않는다.
5. P03·P04·P07은 대상 쪽으로 이동하고, 벽 앞에서 멈춘다.
6. 체력바 이름이 "상모 화랭이"이고, 약점 표시는 목에 나온다.

## 위험·미해결
- 주인공 클립은 동작 의미가 기획과 다르다. 판정 시각은 데이터의 예고·판정 시간이 정하므로 규칙 검증에는 지장이 없다.
- 소품 위치는 마네킹 T포즈 기준이다. 정식 모델이 들어오면 `Chae_*`·`Sogo_Edge*`를 다시 맞춘다.
- 생성 도구는 이미 있는 에셋을 건너뛴다. 값을 새로 반영하려면 해당 에셋을 지우고 다시 실행해야 한다 (지우기는 개발자 판단).
