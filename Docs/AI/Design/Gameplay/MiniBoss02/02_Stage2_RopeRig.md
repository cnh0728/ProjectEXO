# 미니보스 2 2단계 — 상모 끈 임시 리그·움직임·매직클로스 끝 더미

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 결정: DEC-121
상태: implemented (2026-12-01), 컴파일 Error 0, EditMode 822/823 PASS (신규 18 전부 PASS, 실패 1건은 기존 `FinalBossDataTests.ActionClips_StayNearGround`), Play NOT RUN.

## 목적
기획 6-8: 상모 끈은 3m, 끝으로 갈수록 두껍고, 피격 판정이 있다. 물리 끈은 피어마다 위치가 달라지므로 **판정 끈과 보이는 흔들림을 나눈다.**
- 판정 끈: 코드가 시간값(공격 경과 시간 / 대기 경과 시간)만으로 자세를 정한다 → 같은 시간이면 모든 피어에서 같은 자세.
- 보이는 끝 흔들림: 끈 끝 약 0.4m만 MagicaCloth2 BoneCloth. 판정 본이 아니라 판정 본의 자식인 꼬리 본만 움직인다.

## 구조
| 대상 | 파일 | 역할 |
|---|---|---|
| 자세 계산 (순수 C#) | `Assets/Scripts/Combat/Core/BoneChainMotionRules.cs` | `WrapTime`(반복/멈춤), `SegmentDirection`(회전각·기울기·들기·본마다 뒤처짐·처짐 → 단위 방향), `BlendAlpha` |
| 움직임 데이터 | `Assets/Scripts/Combat/Data/BoneChainMotionData.cs` (`DA_ChainMotion_*`) | 길이·반복·전환 시간 + 곡선 5개 (Angle·Bank·Lift·AngleLag·Droop) |
| 행동별 움직임 | `FEnemyCombatConfig.cs:73` `FEnemyAttackDefinition.ChainMotion` | 비어 있으면 평소 움직임 |
| 평소 움직임 | `FEnemyCombatConfig.cs:262` `ChainMotionPreFight`, `:264` `ChainMotionDefault` | 전투 전 느린 상모 / 그 외 |
| 끈 구동 | `Assets/Scripts/Gameplay/Enemy/BoneChainMotion.cs` | LateUpdate에 본 방향을 정한다. 공격 중이고 `ChainMotion`이 있으면 `EnemyAttackPlayback.GetElapsed`(이미 동기화된 시간)로 읽는다. 바뀔 때 `BlendSeconds` 동안 이전 자세에서 넘어온다 |
| 판정 | 1단계 `EnemyStrikeChain`·`EnemyChainStrike` | 같은 본 배열을 판정 체인으로 쓴다 |
| 생성 도구 | `Assets/Editor/SangmoRopeBuilder.cs` | 메뉴 `ProjectEXO/Enemy/상모 끈 만들기`(선택 프리팹에 끈 추가), `…/미니보스 2 상모 시험 프리팹 만들기` |

`bPreFight`(`BoneChainMotion.cs:26`)는 아직 아무도 켜지 않는다 — 4단계에서 NetworkEnemy 전투 전 상태와 연결한다.

## 리그 (생성 도구 결과)
- `Sangmo_Root` 앵커: 머리 본(`HumanBodyBones.Head`) 자식, 머리 + 위 0.3m, 정면 반대쪽을 봄. 모델 키 배율이 끈 길이에 들어가지 않게 앵커에서 배율을 되돌린다(`SangmoRopeBuilder.cs:116`).
- 판정 체인 `Sangmo_00..08`: 본 9개(구간 8개, 0.375m 간격, 로컬 +Z). `EnemyStrikeChain` 반지름 뿌리 0.05 → 끝 0.15.
- 꼬리 `Sangmo_Tail_00..03`: `Sangmo_07`의 자식, 0.125m 간격(끝 약 0.4m). `Sangmo_TailCloth`(MagicaCloth BoneCloth, rootBones = `Sangmo_Tail_00`, 충돌체 없음).
- 띠 `Sangmo_Ribbon`: SkinnedMeshRenderer, 본 13개(판정 9 + 꼬리 4), 정점 50.
- 공격 재생(`EnemyAttackPlayback`)이 있으면 `StrikeChains` 빈칸에 등록한다.

## 생성 에셋
| 경로 | 내용 |
|---|---|
| `Assets/Prefabs/PF_MiniBoss02_RopeTest.prefab` | 시험 프리팹: 마네킹(`SK_Mannequin.fbx`, 키 2.4m 배율) + 끈. 두뇌 없음 → `StandaloneMotion` = Idle |
| `Assets/Data/Combat/DA_ChainMotion_MB2_Idle.asset` | 느린 상모: 4초 반복(좌우 한 번 2초), 2바퀴, 기울기 ±25°, 전환 0.3초 |
| `Assets/Data/Combat/DA_ChainMotion_MB2_TestSpin.asset` | 시험용 1초 1바퀴 |
| `Assets/Art/Characters/MiniBoss_02/Models/SM_MB2_SangmoRibbon.asset` | 띠 메시 (임시 아트) |
| `Assets/Art/Characters/MiniBoss_02/Materials/M_MB2_SangmoRibbon.mat` | URP Lit 양면, #D9D2C3 (임시 아트) |

## 임시값 표
| 항목 | 값 | 출처 |
|---|---|---|
| 끈 길이 | 3m (시험 프리팹). **미니보스 2 프리팹은 4.5m** — 기획 3m와 다름 | 기획 6-8, DEC-154 (2026-12-05 개발자 승인) |
| 판정 본 수 | 8구간 (약 0.375m) | 개발자 승인 2026-12-01 |
| 판정 굵기 (반지름) | 뿌리 0.05m → 끝 0.15m | 개발자 승인 |
| 보이는 띠 폭 (반) | 뿌리 0.025m → 끝 0.06m (판정과 분리) | 개발자 승인 2026-12-01 (채찍 조정) |
| 매직클로스 끝 더미 | 끝 약 0.4m (꼬리 3구간 × 0.125m) | 개발자 승인 |
| 끈 뿌리 | 머리 본 + 0.3m | 개발자 승인 |
| 대기 느린 상모 | 좌우 한 번에 2초 (Duration 4초) | 개발자 승인 |
| 기울기 Bank | ±25° | 시각용 임시값 |
| 들기 Lift | 15° | 시각용 임시값 |
| 뒤처짐 AngleLag / 처짐 Droop | 본마다 0° / 0.8° (대기). 이전 6° / 1.5° | 시각용 임시값 (2026-12-01 채찍 조정) |
| 본당 시간 지연 TimeLag | 대기 0.03초 · 걷기 0.06초 · 공격: 준비·전환·끝 0.03~0.035초, 빠른 회전 구간 0.006~0.008초 → 0.010~0.014초(2026-12-12, [21](21_Rope_ArcWave.md)) | 시각용 임시값 (2026-12-01 채찍 조정, Play 뒤 구간별로 재조정) |
| 지연 분배 LagProfile / 물결 Wave* | [21_Rope_ArcWave.md](21_Rope_ArcWave.md) 참고 | 시각용 임시값 (2026-12-12) |
| 전환 BlendSeconds (Idle) | 0.3초 | 시각용 임시값 |
| MagicaCloth gravity / damping | 1 / 0.05 (이전 3) | 시각용 임시값 (2026-12-01 채찍 조정) |

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (콘솔 Error) | PASS (0) |
| 시험 프리팹 끈 경로 길이 (여러 시각) | PASS 3.000m (처음 3.925m → 앵커 배율 되돌리기로 수정) |
| 같은 움직임 시간 → 같은 자세 | PASS (끝 위치 차 < 1mm). 첫 프레임에 경과 시간이 전환 전 기준으로 계산되던 문제를 찾아 고침(`BoneChainMotion.cs:55`) |
| 매직클로스 rootBones가 판정 본이 아님 | PASS |
| `MiniBoss02RopeRigTests` (16) · `BoneChainMotionBenchmarkTests` (1) 외 | PASS |
| EditMode 전체 | 822/823 PASS, 실패 1건 기존 `FinalBossDataTests.ActionClips_StayNearGround` |
| Play: 끈 모양·느린 상모·매직클로스 끝 흔들림 | NOT RUN |

### 성능 (새 기능 비용 측정, 비교 대상 없음)
| 조건 | 값 |
|---|---|
| `BoneChainMotion.Apply`, 본 9개, 1000회, 에디터 EditMode | 13.67 µs/회, GC 0 B |
매직클로스 BoneCloth(꼬리 4본) 비용은 Play 필요 → NOT RUN.

### Play 체크리스트 (개발자)
1. `PF_MiniBoss02_RopeTest`를 빈 씬(또는 개발 씬 빈 곳)에 놓고 Play.
2. 끈이 머리 위에서 뒤로 나와 4초마다 좌우로 기울며 천천히 도는지.
3. 끝 약 0.4m만 관성으로 흔들리고, 띠가 꼬이거나 뒤집히지 않는지.
4. 씬 뷰 기즈모(체인 선택)로 판정 캡슐이 띠를 따라가는지.

## 남은 위험
- 띠는 본 방향만 쓰므로 원을 빠르게 돌면 띠 면이 비틀려 보일 수 있다 (Play 확인 후 조정).
- `GetSegmentRadius`는 구간 두 끝 중 큰 반지름 — 캡슐이 실제 띠보다 약간 두껍다 (1단계 shortcut).
- 시험 프리팹은 체크인 여부를 개발자가 정한다 (4단계에서 본 프리팹 생성 후 지워도 됨).

## 채찍 조정 (2026-12-01, 개발자 "얇고 채찍처럼", 권장안 승인)
- 원인: 모든 본이 같은 시각 자세를 써서 굽은 막대가 통째로 도는 모양이었고, 처짐·띠 폭이 컸다.
- `BoneChainMotionData.TimeLag`(`Assets/Scripts/Combat/Data/BoneChainMotionData.cs:27`, 계산 `:32`): i번째 본은 t − TimeLag×i 시각 자세를 쓴다. 뿌리의 꺾임이 끝으로 물결처럼 전해진다. 시간값 계산이라 피어마다 판정 위치가 같다. 기본 0 = 기존 에셋 동작 그대로.
- 보이는 띠 폭을 판정 반지름과 분리 (`SangmoRopeBuilder.cs:38`, `:214`). 판정 난이도는 그대로.
- 곡선: 처짐 축소, AngleLag 0, 회전 끝에 넘쳤다 돌아오는 키(P01·P03·P04), P02 끝에서 위로 튕김, 걷기 주기 2초 → 1.2초. 값은 `MiniBoss02Builder.Data.cs:47~`·`SangmoRopeBuilder.cs:363`.
- 기존 에셋 반영: 메뉴 `ProjectEXO/Enemy/미니보스 2 상모 움직임·띠 다시 넣기` (`MiniBoss02Builder.cs:67`) — 움직임 6종 덮어쓰기, 띠 정점만 교체(바인드 포즈·가중치 유지), 두 프리팹 끝 더미 중력 1. `CopySerialized`는 기존 메시 에셋에 반영되지 않아 정점 직접 교체로 바꿨다.
- 공격의 예고·판정 시간은 바꾸지 않았다.

| 검증 | 결과 |
|---|---|
| 컴파일 (Error) | PASS 0 |
| EditMode 전체 | 838/839 PASS (신규 3: `BoneChainMotionTimeLagTests` 2, 지연 벤치마크 1. 실패 1은 기존 `FinalBossDataTests.ActionClips_StayNearGround`) |
| Play 화면 확인 (AI 실행, 1인 호스트) | 부분 PASS — 띠가 얇아짐 확인, 걷기·대기는 등 뒤로 가볍게 늘어짐(끝 마디 꺾임 약 22°). **문제:** 빠른 회전(P03 등) 판정 중 끝 마디가 뿌리 대비 124° 꺾인 갈고리 모양으로 고정(직선거리/끈 길이 0.77). 원인: 시간 지연 × 회전 속도(초당 450~720°) = 본당 11~18° 말림. 조정안 개발자 결정 대기 |

최적화 전·후 (성능 변경 아님, 기능 추가의 비용 확인): `BoneChainMotion.Apply`, 시험 프리팹 본 9개, 1000회, 에디터, 벤치마크 단독 실행 2회.

| 조건 | 전 (µs/회) | 후 (µs/회) | GC |
|---|---|---|---|
| 지연 없음 (TestSpin) | 9.05 · 8.81 (평균 8.93) | 9.52 · 10.67 (평균 10.10) | 0 B → 0 B |
| 지연 0.03초 | — | 9.22 · 10.73 (평균 9.98) | 0 B |

본마다 곡선 한 번 더 읽어 약 +1µs(약 12%, 측정 흔들림 범위와 겹침). 보스 1체 기준 프레임 영향은 무시할 수준으로 본다(추정).

### 구간별 지연 재조정 (2026-12-01, 개발자 "구간별 지연으로 조정")
Play에서 빠른 회전 중 끝이 갈고리로 말리는 문제(위 표)를 고쳤다. 코드 변경 없이 지연 곡선만 바꿨다 — 빠르게 도는 구간은 0.006~0.008초, 들어 올리기·기울기 전환·회전 끝은 0.03~0.035초, 둘 사이는 0.15~0.2초에 걸쳐 바뀐다(이때 끝이 한 번 앞으로 튀어 채찍처럼 끊어 친다). 대기는 0.05 → 0.03초. 값: `MiniBoss02Builder.Data.cs`(P01~P04 `D.TimeLag = Keys(...)`), `SangmoRopeBuilder.cs` `FillIdle`. 메뉴 "상모 움직임·띠 다시 넣기"로 에셋에 반영.

끈 모양 계산 (움직임 데이터로 직접 계산, 0.02초 간격, 본 8구간 × 0.375m; 꺾임 = 첫 마디와 마지막 마디 방향 차, 직선 = 뿌리~끝 직선거리 / 끈 길이). 변경 전 P03 계산값 116~124°는 Play 실측 124°와 맞는다.

| 움직임 (구간) | 전: 꺾임 평균 / 최대, 직선 최소 | 후: 꺾임 평균 / 최대, 직선 최소 |
|---|---|---|
| 대기 (전체) | 61° / 69°, 0.92 | 37° / 44°, 0.97 |
| 걷기 (전체) | 22° / 23°, 0.99 | 22° / 23°, 0.99 (그대로) |
| P01 (0.6~3.0초) | 77° / 102°, 0.80 | 27° / 57°, 0.95 |
| P02 (0.6~2.2초) | 84° / 90°, 0.87 | 25° / 51°, 0.96 |
| P03 (0.4~1.9초) | 116° / 124°, 0.77 | 32° / 78°, 0.90 |
| P04 (0.6~1.6초) | 121° / 162°, 0.57 | 31° / 65°, 0.93 |

최대값은 지연이 바뀌는 0.15~0.2초 동안의 순간 꺾임(채찍 끊어 치기)이다. 검증: 컴파일 Error 0, EditMode 838/839 PASS(실패 1 기존).

Play 재확인 (2026-12-01, AI 실행, 1인 호스트, 0.1초 간격 판정 중 실측): PASS.

| 공격 | 꺾임 평균 / 최대 | 직선 최소 |
|---|---|---|
| P01 | 29° / 49° | 0.96 |
| P02 | 25° / 38° | 0.98 |
| P03 | 31° / 51° (전 124°) | 0.95 (전 0.77) |
| P04 | 29° / 45° | 0.97 |
| P05·P06·M01 (걷기 움직임) | 22° / 23° | 0.99 |

화면: P03 회전 중 끈이 바깥으로 거의 곧게 뻗고 끝만 살짝 휜다(캡처 `Temp/MB2Captures/MB2_P03_spin_after.png`, 체크인 대상 아님). 시험 중 플레이어 HP를 계속 채웠다(사망 리셋으로 페이즈 2가 끊기지 않게, Play 중에만). 씬 더티 없음, 콘솔 Error는 시험 방식의 Arena 경고 1건뿐. 움직임의 "느낌"은 개발자 눈 확인이 필요하다.
