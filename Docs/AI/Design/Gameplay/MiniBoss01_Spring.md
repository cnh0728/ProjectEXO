# 미니보스 1(한복 귀신) 흔들림 — 땋은 머리·댕기·치마·한삼 (`SpringChain`)

상태: `test` (2026-11-20, 테스트 프리팹에만 연결. 한삼 선분 충돌 켬(§5-6 판정 통과). 최신 상태 1인 Play 확인 §5-7. 한삼 현재 값: 감쇠 0.08·속도 상한 8(§5-8), 중력 4.9·펄럭임 30(§5-9·§5-10) — 1인 Play 확인 §5-11. 천 옵션 6종 추가(기본 끔) §5-13. v30 한삼(3줄 띠) 재연결·열린 띠 링크 0.5·B·C 뿌리 충돌 제외 §5-14. 굽힘 3차(가운데 질점 방식)로 말림 해결, 데이터는 끔 §5-15. **한삼 흔들림 개선·비용 절감(약 1.7 ms)은 사용자 결정으로 보류(Magica Cloth 2 검토) §5-16**. 개발 프리팹 `PF_Enemy_MiniBoss01` 미연결, 2인 NOT RUN, 체크인 전)

## 1. 목적
- 사용자 지시(옷 세션 경유 "흔들림 스크립트 다시 붙여서 테스트해줘", 이 세션에서 "넣어줘"): 이전에 되돌려 백업했던 흔들림 스크립트를 다시 넣어 테스트.
- 사용자 결정(옷 세션 경유 "1번 만"): 발차기 때 다리가 치마를 뚫는 문제를 **치마 뼈 줄 + 흔들림 + 다리 충돌**로 해결. 리그 세션이 v28에 치마 뼈 32개(`Skirt_{F,FL,L,BL,B,BR,R,FR}_01~04`, 부모 Hips)를 넣었고, 옷 세션이 `SK_MiniBoss01.fbx`에 덮어씀(GUID 유지).

## 2. 파일
| 파일 | 내용 | 비고 |
|---|---|---|
| `Assets/Scripts/Combat/Data/SpringChainData.cs` | `FSpringCollisionCapsule`, `FSpringChainConfig`, `SpringChainData`(SO) | 백업에서 복원 + `RingLinkStiffness` 추가 |
| `Assets/Scripts/Gameplay/Enemy/SpringChainSolver.cs` | Verlet 한 서브스텝, 캡슐 밀어내기 | 백업에서 복원 + `KeepDistance`, `ResolveCapsules` 추가 |
| `Assets/Scripts/Gameplay/Enemy/SpringChain.cs` | 체인 본 회전을 애니메이션 위에 덮어씀 (LateUpdate) | 백업에서 복원 + 둘레 간격 유지 경로 `TickRing` 추가 |
| `Assets/Data/Feedback/DA_HairSpring_MiniBoss01.asset` | 머리 수치·캡슐 7개 | 백업에서 복원(값 그대로) |
| `Assets/Data/Feedback/DA_SkirtSpring_MiniBoss01.asset` | 치마 수치·캡슐 5개 | 새로 만듦 |
| `Assets/Art/Characters/MiniBoss_01/_Test/PF_MiniBoss01_SpringTest.prefab` | 모델 + `AC_Enemy_MiniBoss01`(루트 모션 끔) + `SpringChain` 2개(머리, 치마) | 새로 만듦, 테스트 전용 |
| `Assets/Tests/EditMode/SpringChainTests.cs` | 계산·데이터·모델·프리팹 연결 검사 | 백업에서 복원 + 치마 테스트 6개 추가 |
| `Assets/Tests/EditMode/SpringChainBenchmarkTests.cs` | 1프레임 비용 | 백업에서 복원 + 치마 벤치마크 추가 |

머리카락 셰이더(`SH_HairCard`)와 마스크 텍스처 2장은 이번 범위가 아니라 넣지 않았다 (백업: `D:\Work\Unity\ZombieGhost\02_Hair\V3_Final_Clean\ProjectBackup\`).

## 3. 동작
- 질점 = 체인 본 위치 + 끝 본 연장점 1개. 질점 0(뿌리)은 애니메이션 위치에 고정.
- 매 서브스텝: 관성·중력·포즈 복원(Stiffness) → 길이 유지 + 캡슐 밖으로 밀기(ConstraintIterations회).
- 캡슐 = Humanoid 부위 두 개의 위치(본 이름을 쓰지 않음), 반지름 = 몸통 길이(Hips → Head) 비율. 모델 크기가 바뀌어도 값 유지.
- **둘레 간격 유지(치마, `RingLinkStiffness` > 0)**: `Chains` 배열 순서를 둘레 순서로 보고(마지막 ↔ 처음도 이웃), 이웃 체인의 같은 마디끼리 애니메이션 포즈 간격을 서브스텝마다 Stiffness만큼 맞춘 뒤 캡슐을 다시 푼다. 체인끼리 벌어지거나 겹치는 것을 막는다. 모든 체인 본 수가 같아야 하며 다르면 Error 로그 후 흔들림을 끈다.
- 머리(`RingLinkStiffness` 0)는 기존과 같이 체인을 순서대로(땋은 머리 → 댕기) 계산한다.
- 화면 연출 전용 — 네트워크 동기화 없음, 새 RPC 없음.

## 4. `DA_SkirtSpring_MiniBoss01` 값
| 항목 | 값 | 근거 |
|---|---|---|
| Stiffness / Damping | 0.12 / 0.25 | 머리(0.05 / 0.12)보다 무겁고 덜 출렁이게 (옷 세션 요청) |
| Substeps / Iterations | 4 / 3 | |
| RingLinkStiffness | 0.5 | |

| 캡슐 | 부위 | 반지름 비율(시작/끝) | 실제(m, 몸통 0.760) |
|---|---|---|---|
| 왼·오른 허벅지 | UpperLeg → LowerLeg | 0.099 / 0.089 | 0.075 / 0.068 |
| 왼·오른 정강이 | LowerLeg → Foot | 0.125 / 0.092 | 0.095 / 0.070 |
| 엉덩이 | Hips (구) | 0.171 | 0.130 |

- 반지름 정한 방법: 몸 메시(LOD0)에서 다리 피부 반지름을 재면 허벅지 위 0.135m·무릎 0.09m·종아리 0.10m지만, **기본 자세에서 치마 옆 체인(L·R)이 다리 축에서 7.8~8.2cm에 있어** 피부 기준으로 잡으면 시작하자마자 치마가 튀어나간다. 그래서 기본 자세의 치마 질점이 모두 캡슐 밖(여유 5mm)에 있도록 줄였다 (`SkirtRestPose_ParticlesOutsideCapsules`가 검사).
- 결과: 다리를 크게 들면 치마 질점은 밀려나지만, 피부가 반지름보다 두꺼운 곳(허벅지 앞·뒤)은 천이 1~6cm 정도 파고들 수 있다. 질점 사이 구간(뼈와 뼈 사이 천)은 충돌하지 않는다. Play에서 확인 후 조정.

## 5. 검증 (2026-11-20)
- 컴파일 Error 0, 콘솔 Error 0. 씬 변경 없음(열린 씬 3개 dirty=False).
- EditMode `SpringChainTests` + `SpringChainBenchmarkTests` 15/15 PASS. 전체 EditMode 582/583 — 실패 1개 `BossIntroTests.MiniBoss01Petals_StopDuringIntro_WithoutPopping`은 이번 작업 전부터 있던 실패.
- 비용(벤치마크, 에디터, 20,000프레임 평균): 머리 47.3 µs/프레임(체인 2, 캡슐 7, 서브스텝 4, 반복 2), 치마 249.6 µs/프레임(체인 8 × 질점 5, 캡슐 5, 서브스텝 4, 반복 3, 둘레 유지). 할당 0(Step 테스트). 빌드 비용 NOT RUN.
- NOT RUN: Play(흔들림 모양, 발차기 때 치마가 밀리는지), 2인, 개발 프리팹 연결.

## 5-1. 한삼 + 바닥 높이 제한 (2026-11-20 추가)
- 요청: 사용자 직접 요청(질문 답변 세션 경유) → 이 세션에서 "추가해줘".
- 데이터 `FSpringChainConfig.bHasFloor`·`FloorHeight`(m, 캐릭터 루트 = Animator 오브젝트 높이 기준): 켜면 질점(뿌리 제외)이 바닥 아래로 내려가지 않는다 (`SpringChainSolver.ClampAboveFloor`, 서브스텝마다). 머리·치마 데이터는 꺼진 상태(기존 동작 그대로).
- `DA_HansamSpring_MiniBoss01`: Stiffness **0**, Damping **0.02**, Substeps 4, Iterations 2, 바닥 켬 0.02m.
  - 처음 값(Stiffness 0.04, Damping 0.15)은 에디터 시뮬레이션(미리보기 씬, 기본 자세, Tick 1/60 × 300)에서 한삼 끝이 5초 동안 1.67m → 1.67m로 **전혀 늘어지지 않았다**. 한삼 뼈에는 애니메이션이 없어 "포즈로 당기는 힘"이 팔을 벌린 기본 자세(수평)를 계속 유지시키기 때문(막대기처럼 보이던 원인과 같음). Stiffness 0.001·0.002도 거의 수평을 유지.
  - Stiffness 0 + Damping 0.02: 0.5초에 1.12m, 1초에 0.64m까지 떨어지며 흔들리다 6초 뒤 0.26m(손에 매달린 상태)로 멈춤. 이 값으로 정함. Damping 0.15는 서브스텝마다 감쇠라 꿀처럼 느리게 떨어졌다(5초에 0.56m).
  - 치마·머리는 뼈 자체가 아래로 늘어진 자세라 지금 Stiffness를 유지. 캡슐 5개 = 머리 데이터와 같은 저고리 등판·어깨 / 저고리 밑단 / 치마 원뿔 / 치마 좌우 허벅지(옷 바깥 기준이라 한삼이 옷을 뚫지 않게).
- 테스트 프리팹에 세 번째 `SpringChain` 추가: `Chains` = `Hansam_L_01~08`, `Hansam_R_01~08` (뿌리 부모 LeftHand·RightHand).
- 기본 자세(팔 벌림) 한삼 길이: 왼쪽 약 1.6m, 오른쪽 약 1.3m. 팔을 내리면 끝이 바닥까지 닿을 수 있어 바닥 제한이 필요.
- 검증: 컴파일 Error 0, `SpringChainTests`+`SpringChainBenchmarkTests` 19/19 PASS. 비용(에디터): 머리 45.3 µs, 치마 243.8 µs, 한삼 60.2 µs/프레임(체인 2 × 질점 9, 캡슐 5, 서브스텝 4, 반복 2, 바닥). 에디터 미리보기 씬에서 세 컴포넌트 Build·Tick 240프레임 NaN 없음. Play NOT RUN(수정 후).
- [2026-11-20 변경] Play 중 스크립트 재컴파일 때 `SpringChain.OnEnable`에서 NullReference 2건 발생(원인: 도메인 리로드 때 `bIsReady`만 살아남고 계산 배열이 비어 있음). `bIsReady`·`bUseRingLink`를 `[NonSerialized]`로 바꾸고 `OnEnable`에서 배열이 없으면 다시 만들도록 수정.

## 5-2. Play 확인 (2026-11-20, 사용자 승인 "AI가 해줘", 1회)
- 방법: 열린 씬 3개 구성 기록 → 빈 임시 씬(기본 카메라·조명 + 바닥 평면)에 `PF_MiniBoss01_SpringTest` 배치 → Play. 인스턴스의 컨트롤러를 끄고 Manual PlayableGraph로 Killer Doll 클립을 1/60초씩 Evaluate한 뒤 세 `SpringChain.Tick(1/60)` 호출. 화면은 LOD0 SkinnedMesh를 BakeMesh한 대리 메시로 찍음(한 호출 안에서는 GPU 스키닝이 갱신되지 않기 때문). 끝나고 Play 종료, 씬 3개(LV_DEV 활성, LV_Game, LV_ART) 복원 — dirty 없음.
- 초기화: 컴포넌트 3개 모두 `bIsReady=True`, 계산 배열 있음, 콘솔 Error 0 (이전 NullReference 해결 확인).
- 클립: `AttackForwardHandStandKicks01`(4.67초), `AttackInPlacePowerSpin`(4.83초), `DodgeLeft`(1.0초), `RunForward01`.
- 관찰: 한삼은 아래로 늘어지고 움직임을 따라 휘날리며, 물구나무 때 바닥에 쌓인다(바닥 아래로 내려가지 않음). 치마는 회전·발차기 때 펄럭이고 물구나무 때 중력으로 뒤집힌다. 땋은 머리·댕기도 흔들린다. NaN 없음.
- 한계: 물구나무에서 한삼 끝 본 높이가 최저 −0.025m(바닥 0.02m보다 4.5cm 아래) — 손(뿌리)이 바닥에 닿은 상태에서 바닥으로 올린 질점과 본 길이가 어긋나 본 위치가 질점과 조금 다르다. 회전 공격에서 다리가 치마 앞으로 일부 나온다(v29 치마 웨이트 다리 90% + 체인 10%). 루트 모션을 꺼서 캐릭터가 제자리에서 동작.
- 캡처: 이 작업 세션 스크래치 폴더 `play3_KillerDoll_*.png` (사용자에게 전송).

## 5-3. 한삼 천 폭까지 바닥 위로 (2026-11-20)
- 요청: 리그 세션 측정(사용자 "한삼 바닥 고쳐지면 다시 테스트해줘") — 바닥 제한이 본(관절)만 막아 천 가장자리가 바닥 아래로 내려감.
- 원인 측정: 한삼 LOD0 정점의 본 축으로부터 거리(천 반폭) 중앙값 0.089m, p95 0.21m, 최대 0.24m(좌우 비슷). 천이 세로로 선 채 바닥에 닿으면 아래 가장자리가 반폭만큼 바닥을 뚫는다.
- 수정: 데이터 `FloorClearance`(천 반폭, m)·`FloorWidthAxis`(기본 자세의 천 폭 방향, 캐릭터 루트 기준) 추가. 질점마다 천 폭 방향(본 회전 × 기본 자세 폭 방향, 현재 구간에 수직으로 정리)의 세로 성분만큼 `FloorClearance`를 더 띄운다 — 세로로 선 천은 반폭만큼, 납작하게 누운 천은 그대로(떠 보이지 않게). `SpringChainSolver.ClampAboveFloor(Pos, Count, FloorY, WidthAxis, Clearance)`, `SpringChain.ClampFloor`. 한삼 값: FloorClearance 0.22, FloorWidthAxis (0,1,0). 머리·치마는 바닥 제한 꺼짐(변화 없음).
- 전·후 비교 (에디트 모드 미리보기 씬, Play 없음, Killer Doll 6동작, 1/60초 Manual PlayableGraph + Tick, 루트 모션 끔, 3프레임마다 LOD0 BakeMesh로 한삼 정점 최저 높이):

| 동작 | 전: 천 최저 y (m) / 바닥 −1cm 아래 프레임 | 후: 천 최저 y (m) / 프레임 |
|---|---|---|
| Idle02 | −0.063 / 12 of 160 | +0.003 / 0 |
| WalkForward01 | +0.292 / 0 | +0.292 / 0 |
| DodgeLeft | +0.300 / 0 | +0.300 / 0 |
| AttackForward02 | +0.292 / 0 | +0.292 / 0 |
| AttackForwardHandStandKicks02 | +0.156 / 0 | +0.156 / 0 |
| AttackInPlacePowerSpin | −0.061 / 7 of 97 | +0.003 / 0 |

- **[2026-11-20 정정] 위 표는 무효.** 에디트 모드 미리보기에서 Manual PlayableGraph가 포즈를 바꾸지 못해 팔 벌린 기본 자세로 잰 값이다(본 최저 0.26~0.60m). 올바른 측정·최종 결과는 §5-5.
- 검증: 컴파일 Error 0, `SpringChainTests` 17/17 PASS (`ClampAboveFloor_WithWidth_LiftsByVerticalPartOfHalfWidth` 추가, 한삼 데이터 검사에 여유·폭 방향 추가). 비용 재측정 NOT RUN(서브스텝마다 질점 9개 × 회전 1회 추가, 작음).

## 5-4. 한삼 몸 충돌 강화 + 선분 충돌 시도 (2026-11-20, 옷 세션, 사용자 "한삼에도 몸 충돌 켜줘" → "코드 수정 진행")

**데이터 (적용 중)** `DA_HansamSpring_MiniBoss01`: 기존 캡슐 5개 반지름 비율 +0.066(약 5cm = 천 반폭 일부), 정강이 캡슐 2개 추가(LowerLeg→Foot, 0.191/0.158). 변경 전 파일은 옷 세션 scratchpad에 보관.

**코드 (추가 — 이 시점엔 꺼 뒀고, [2026-11-20] 속도 보정 후 켬, §5-6)** `FSpringChainConfig.bCollideSegments`(기본 false) → `SpringChainSolver.Step(..., bCollideSegments)` 오버로드 → `ResolveSegmentCapsules`: 질점 사이 선분이 캡슐을 가로지르면 최근접점 비율로 두 질점을 민다(뿌리 고정, 뿌리 옆 접촉은 최대 4배). 끝 질점이 이미 캡슐 안이면 건너뜀. 보조: `ClosestPointsSegmentSegment`, `IsInsideCapsule`. 기존 Step 시그니처·머리·치마 동작은 그대로.

**미리보기 측정** (Play 없음, AnimationMode 샘플 + Tick 1/60, 한삼 LOD0 정점이 원래 크기 몸 캡슐 안 1cm 이상인 비율·최대 깊이, 한삼 끝 본 평균 속도)

| 방식 | 공격 AttackInPlace01 | Idle01 | Idle03 (가만히 선 동작) |
|---|---|---|---|
| 캡슐 확대 전 | 2.0% / 16.4cm | 3.8% / 22.1cm | 21.3% / 18.3cm |
| 캡슐 확대 + 정강이 (현재) | 2.2% / 15.6cm | 3.0% / 19.2cm | 21.2% / 14.8cm, 끝 0.61 m/s |
| + 선분 충돌 1차 | 1.5% / 14.7cm | 2.9% / 17.0cm | 14.2% / 18.2cm, 끝 **3.79 m/s (들썩임)** |
| + 선분 충돌 2차 (현 깊이 허용) | 2.2% / 19.2cm | 2.6% / 18.9cm | 20.1% / 15.1cm, 끝 0.39 m/s |

- Idle03 20%는 대부분 팔을 내리면 손이 치마 부피 캡슐 안에 들어가서 생긴다(뿌리가 안에서 시작 — 충돌로 못 품).
- 1차는 큰 동작에서 효과가 있지만 치마 표면에 기댄 한삼을 계속 밀어 정지 동작에서 들썩인다(Verlet은 위치 보정이 속도가 됨). 2차는 들썩임을 없앴지만 효과도 사라짐 → 같은 문제 2회 실패로 중단(CLAUDE.md §5), 데이터는 꺼 둠(동작 = "현재" 줄).
- 비용 (`Frame_MiniBossHansam_SegmentCollision_OffVsOn_Microseconds`, 체인 2 × 질점 9, 캡슐 7, 서브스텝 4, 반복 2, 20000프레임, 에디터): 끔 85.6 µs → 켬 201.0 µs (×2.35). 기존 `Frame_MiniBossHansam_Microseconds`(캡슐 5) 수정 전 61.6 → 후 62.6 µs (꺼진 경로, 차이 없음).
- 테스트: SpringChainTests·Benchmark 26/26 PASS (선분 충돌 5개 추가).

**다음 선택지 (결정 필요)**: ① 선분 보정 이동을 `Prev`에도 같이 더해 속도가 생기지 않게(들썩임 원인 제거) 다시 시도, ② 빠른 동작일 때만 켜기, ③ 지금(캡슐만)으로 두기. → [2026-11-20] 사용자가 ①을 승인했고 통과해서 켬 (§5-6).

## 5-5. 한삼 바닥 — 메시 기준으로 다시 (2026-11-20, 머리카락 세션, 사용자 "옷 세션 끝나면 바로 이어서 해줘")
- 측정 방법(리그 세션과 같음, Play 없음): 미리보기 씬에 `PF_MiniBoss01_SpringTest`, Animator `Rebind`·루트 모션 끔, `clip.SampleAnimation(0)` → Build → `bIsReady` → `ResetSimulation`, 이후 f/60마다 `SampleAnimation` → `Tick(1/60)`, 10프레임 이후 2프레임마다 `SM_Hanbok_Hansam_LOD0` BakeMesh 정점 최저 y.
- 원인 3가지(진단): ① 천 폭 방향을 한 프레임 늦은 회전으로 추정 → 빠른 동작에서 누웠다고 오판. ② 폭 방향 기준을 Build 때의 자세(이미 동작이 적용된 손 회전)로 잡음 → 축이 틀어짐. ③ 천이 평평한 판이 아님(찢어진 끝자락이 말림) → 축 하나로는 가장 낮은 점을 못 잡음.
- 수정 (`SpringChain`):
  - 천 폭 방향·메시 극점은 **메시 bindposes**(바인드 포즈)에서 읽는다 — `SetWidthFromBindPose`, `CollectExtremeOffsets`(본별로 그 본 웨이트가 가장 큰 정점 중 26방향 극점, 본당 16~21개, Build 때 한 번).
  - 바닥 판정 때 본 회전을 Apply와 같은 순서로 뿌리부터 다시 계산하고(한 프레임 늦지 않게), 본마다 "가장 낮은 메시 점"이 바닥 위에 오도록 본 원점(질점)을 띄운다. 한 서브스텝에 두 번 푼다. 메시를 못 찾은 본은 폭 방향 근사(§5-3)로 대체.
  - 이전 시도(지난 프레임 회전 `AppliedRotation`)는 제거.
  - 데이터: `FloorClearance` 0.22 → 0.24(메시 극점이 없을 때의 반폭 근사, 측정 최대 0.24m).
- 전·후 (한삼 메시 최저 y m / 바닥 −1cm 아래 프레임 수):

| 동작 | 바닥 여유 없음(본만) | 최종 |
|---|---|---|
| Idle02 | −0.211 / 187 of 236 | −0.031 / 1 |
| WalkForward01 | −0.168 / 4 of 67 | +0.018 / 0 |
| DodgeLeft | −0.195 / 17 of 26 | −0.033 / 1 |
| AttackForward02 | −0.201 / 4 of 61 | +0.017 / 0 |
| AttackForwardHandStandKicks02 | −0.221 / 71 of 96 | −0.066 / 21 (손·첫 마디 제외하면 11) |
| AttackInPlacePowerSpin | −0.028 / 2 of 141 | +0.042 / 0 |

- 남은 한계: 물구나무에서 손이 바닥을 짚으면 손·첫 마디(고정된 뿌리) 쪽 천은 막을 수 없다. 본 원점만 올리므로 한 프레임짜리 튐이 가끔 3cm 정도 남는다.
- 비용: 한삼 컴포넌트 Tick(리플렉션 호출 포함, 에디터) 약 0.11 → 0.14 ms/프레임. 벤치마크 재측정 NOT RUN.
- 검증: 컴파일 Error 0, `SpringChainTests`+`SpringChainBenchmarkTests` 26/26 PASS. Play NOT RUN.
- [2026-11-20 추가] **바닥 들썩임 수정**: 위 방식은 질점을 올리기만 해서(Prev 그대로) 위쪽 속도가 생겨, 길이 제약과 번갈아 당기며 Idle03 한삼 끝 평균 속도가 5.89 m/s였다(바닥 제한 끔 0.47, 본만 0.19). 올린 만큼 `Prev.y`도 올리도록 고쳐 0.46 m/s. 바닥 판정을 `ClampFloorPass` 안에서 직접 적용(메시 극점 또는 폭 근사 중 하나로 MinY를 정하고 Pos·Prev를 함께 올림).
- 참고: Killer Doll 큰 동작의 한삼 끝 속도(공격 31~37, 회전 55~62 m/s)는 바닥·캡슐을 모두 꺼도 같아 이 수정과 무관 — Stiffness 0·Damping 0.02의 긴 체인이 채찍처럼 휘는 원래 동작.

## 5-6. 한삼 선분 충돌 — 속도 보정 재시도 (2026-11-20, 옷 세션 요청·사용자 승인 "속도 보정으로 재시도")
- 수정: `SpringChainSolver.ResolveSegmentCapsules(Pos, Prev, ...)` 오버로드 추가 — 질점을 민 만큼 `Prev`에도 더해(질점 0 제외) 위치 보정이 속도로 남지 않게 함. `Step(..., bCollideSegments)`와 `TickRing`이 Prev를 넘김. Prev 없는 기존 함수는 그대로(테스트용). 건너뛰기 조건은 옷 세션 2차(끝 질점이 캡슐 안이면 건너뜀) 유지 — 뿌리만 건너뛰게 좁혀 보니 Idle03 끝 속도가 0.90 → 1.36 m/s로 올라 되돌림.
- 데이터: `DA_HansamSpring_MiniBoss01.bCollideSegments` = true.
- 테스트: `ResolveSegmentCapsules_WithPrev_PreservesVelocity` 추가. `SpringChainTests`+`SpringChainBenchmarkTests` 27/27 PASS.
- 머리카락 세션 측정(참고, 미리보기, 바닥 들썩임 수정 후, 두 한삼 끝 평균 속도 / 한삼 정점이 "원래 크기"(현재 캡슐 비율 −0.066) 몸 캡슐 안 1cm 이상 비율 — 옷 세션 측정과 기준이 달라 절대값 비교 불가): 선분 끔 Idle03 0.46 m/s·22.6%, Attack 0.62% / 선분 켬 Idle03 0.90 m/s·19.7%, Attack 1.36%.
- **[2026-11-20 판정] 통과 — `bCollideSegments` = true 유지.** 옷 세션 측정(§5-4와 같은 방법: Play 없는 미리보기 씬에서 AnimationMode 샘플 후 `Tick(1/60)`. 박힌 비율 = 한삼 LOD0 정점 중 원래 크기 몸 캡슐 7개 안으로 1cm 넘게 들어간 비율(2프레임마다), 속도 = `Hansam_L_08`·`Hansam_R_08` 평균. 바닥 Prev 수정까지 반영된 현재 파일. 같은 실행에서 끔 = 데이터 복제본, 켬 = 실제 에셋):

| 항목 | 끔 | 켬 | 기준 | 판정 |
|---|---|---|---|---|
| 공격 AttackInPlace01 박힌 비율 / 최대 깊이 | 1.8% / 15.6cm | **1.5%** / 14.3cm | ≤ 1.7% | PASS |
| Idle01 박힌 비율 / 최대 깊이 | 1.8% / 18.6cm | 1.3% / 14.2cm | — | 참고 |
| Idle03 한삼 끝 평균 속도 | 0.26 m/s | **0.78 m/s** | ≤ 0.8 m/s | PASS (여유 적음) |
| Idle03 박힌 비율 | 23.0% | 20.9% | — | 참고(손이 치마 캡슐 안에서 시작, §5-4) |

- NaN 없음. 렌더(`D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\v5_KillerDoll_AttackInPlace01.png`, `v5_KillerDoll_Idle03.png`): 발차기 때 한삼이 들어 올린 다리를 더 이상 가로지르지 않는다. Idle03은 처음에 자리 잡은 뒤 발 옆 바닥에 차분히 놓인다.
- 남은 점: 바닥에 닿은 한삼 끝이 발 주변에서 살짝 구겨진다. Idle03 속도 여유가 0.02 m/s뿐이라 한삼 수치·캡슐을 바꾸면 다시 재야 한다. 켠 상태 비용은 §5-4 벤치마크 201.0 µs/프레임(꺼짐 85.6, 속도 보정 추가 후 재측정 NOT RUN). Play NOT RUN.

## 5-7. Play 재확인 — 최신 상태 (2026-11-20, 머리카락 세션, 사용자 승인 "AI가 Play 확인해줘", 1회)
- 대상: 바닥 메시 극점(§5-5)·바닥 Prev 수정·한삼 선분 충돌 켬(§5-6)까지 반영된 현재 파일.
- 방법: §5-2와 같다 — 빈 임시 씬에 `PF_MiniBoss01_SpringTest` 배치 → Play, 컨트롤러 끄고 Manual PlayableGraph로 1/60초씩 Evaluate → 컴포넌트 3개 `Tick(1/60)`, 화면은 LOD0 BakeMesh 대리 메시. 끝나고 Play 종료, 씬 3개 복원(dirty 없음).
- 초기화: 3개 모두 `bIsReady`, 계산 배열 있음, 한삼 메시 극점 로드(본 0에 17개), 콘솔 Error 0.

| 동작 | 한삼 메시 최저 y (m) | 바닥 −1cm 아래 프레임 | 두 한삼 끝 평균 속도 (m/s) | NaN |
|---|---|---|---|---|
| AttackForwardHandStandKicks02 | −0.082 | 23 / 96 | 26.3 | 없음 |
| AttackInPlacePowerSpin | +0.008 | 0 / 140 | 54.4 | 없음 |
| AttackInPlace01 | +0.011 | 0 / 46 | 30.5 | 없음 |
| Idle03 | −0.036 | 4 / 235 | 1.62 | 없음 |
| WalkForward01 | −0.006 | 0 / 66 | 5.2 | 없음 |

- 관찰: 한삼은 다리를 가로지르지 않고 물구나무 때 바닥에 놓인다. 치마는 펄럭이고 물구나무 때 뒤집힌다. 땋은 머리도 흔들린다. 큰 문제는 보이지 않았다.
- **속도 수치 주의:** Play에서는 `LateUpdate`의 `Tick`도 실제 프레임마다 함께 돌아(측정 Tick과 이중 진행), 미리보기 측정(§5-6 Idle03 0.78 m/s)과 직접 비교하지 않는다. Idle03 1.62가 그 예.
- 물구나무 −0.082m / 23프레임은 §5-5의 손·첫 마디(고정된 뿌리) 한계와 같은 종류로 본다(이번 측정은 손·첫 마디를 따로 빼지 않음 — 추정).
- 캡처: `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\play4_*.png` (5장, 스크래치에서 복사).
- NOT RUN: 2인, 개발 프리팹 연결, 선분 충돌 켠 상태의 벤치마크 재측정.

## 5-8. 한삼 과한 휘날림 — 감쇠 + 속도 상한 (2026-11-20, 사용자 "한삼이 너무 지랄발광을 하는데 어캄" → "①+② 새 세션에 맡겨줘")
- 원인: 한삼 Stiffness 0, Damping 0.02인 1.6m 체인이 채찍처럼 증폭돼, 손이 약 5 m/s로 움직일 때 끝이 30~60 m/s까지 휘날린다(§5-5 참고, §5-7 Play 26~54 m/s).
- 코드 (추가): `FSpringChainConfig.MaxParticleSpeed`(m/s, 0 = 끔) → `SpringChainSolver.Step(..., bCollideSegments, MaxSpeed)` 오버로드: 서브스텝마다 관성 이동(감쇠 후 Pos − Prev)이 MaxSpeed × dt를 넘으면 그 길이로 자른다(방향 유지). Prev는 이번 위치로 갱신한 뒤 잘린 이동만 더하므로 다음 속도도 잘린 값으로 이어진다. 손이 끄는 이동(길이 제약)은 자르지 않는다 — 그래서 상한을 걸어도 최대 속도가 15~21 m/s 남는다. `SpringChain`의 일반·둘레 경로 둘 다 데이터 값을 넘긴다. 기존 Step 시그니처 유지(0 전달).
- 데이터: 머리·치마·한삼 모두 **MaxParticleSpeed 0(끔), 한삼 Damping 0.02 그대로** — 아래 표로 사용자가 값을 고른 뒤 바꾼다.
- 측정 (미리보기, Play 없음, 리그 세션 방법: `SampleAnimation(0)` → `Build`(리플렉션) → `bIsReady` → `ResetSimulation` → f/60마다 `SampleAnimation` + `Tick(1/60)`. 한삼 데이터 복제본에 값만 바꿔 같은 실행에서 비교. 끝 속도 = `Hansam_L_08`·`R_08`, 10프레임 이후. 바닥 = LOD0 BakeMesh 최저 y, 2프레임마다, −1cm 아래 프레임 수. 박힌 비율 = LOD0 정점 중 원래 크기(비율 −0.066) 몸 캡슐 7개 안 1cm 넘게, 2프레임마다. §5-6 옷 세션 측정과 프레임 범위가 달라 박힌 비율 절대값은 직접 비교하지 않는다.)

| 동작 | Damping / 상한 | 끝 평균 / 최대 (m/s) | 바닥 최저 (m) / 아래 프레임 | 박힌 비율 / 최대 깊이 |
|---|---|---|---|---|
| AttackInPlace01 | **0.02 / 끔 (현재)** | 30.6 / 135.7 | +0.025 / 0 of 45 | 0.8% / 14.8cm |
| | 0.02 / 8 | 2.0 / 15.5 | +0.016 / 0 | 0.3% / 10.1cm |
| | 0.06 / 끔 | 15.0 / 111.2 | +0.008 / 0 | 0.0% / 0.8cm |
| | 0.06 / 8 | 1.4 / 15.2 | +0.038 / 0 | 0.1% / 12.6cm |
| | 0.06 / 12 | 1.5 / 15.5 | +0.080 / 0 | 0.1% / 11.3cm |
| | 0.08 / 8 | 1.3 / 15.1 | +0.040 / 0 | 0.1% / 11.8cm |
| AttackInPlacePowerSpin | **0.02 / 끔** | 54.5 / 181.2 | −0.014 / 1 of 140 | 0.2% / 14.4cm |
| | 0.02 / 8 | 4.2 / 19.9 | +0.024 / 0 | 0.8% / 14.5cm |
| | 0.06 / 끔 | 43.2 / 134.5 | +0.024 / 0 | 0.2% / 15.7cm |
| | 0.06 / 8 | 3.6 / 16.5 | +0.025 / 0 | 0.8% / 14.4cm |
| | 0.06 / 12 | 3.8 / 18.7 | +0.024 / 0 | 0.8% / 15.1cm |
| | 0.08 / 8 | 3.6 / 16.3 | +0.023 / 0 | 0.8% / 14.6cm |
| AttackForwardHandStandKicks02 | **0.02 / 끔** | 27.8 / 105.8 | −0.088 / 17 of 95 | 0.1% / 10.6cm |
| | 0.02 / 8 | 4.8 / 20.9 | −0.057 / 15 | 0.0% / 2.0cm |
| | 0.06 / 끔 | 11.3 / 107.3 | −0.079 / 20 | 0.0% / 8.6cm |
| | 0.06 / 8 | 3.6 / 21.0 | −0.052 / 10 | 0.0% / 0.3cm |
| | 0.06 / 12 | 3.7 / 21.7 | −0.052 / 9 | 0.0% / 0.3cm |
| | 0.08 / 8 | 3.5 / 21.1 | −0.052 / 9 | 0.0% / 0.3cm |
| Idle03 | **0.02 / 끔** | 0.90 / 23.5 | −0.015 / 1 of 235 | 19.6% / 16.2cm |
| | 0.02 / 8 | 0.44 / 12.6 | −0.005 / 0 | 18.1% / 16.2cm |
| | 0.06 / 끔·8·12 | 0.16 / 1.9 | +0.004 / 0 | 15.2% / 14.4cm |
| | 0.08 / 끔·8·12 | 0.16 / 2.1 | +0.009 / 0 | 13.7% / 12.9cm |

  (0.02 / 12, 0.08 / 끔·12도 쟀다: 0.02/12는 Idle03 1.68 m/s·바닥 아래 5프레임으로 오히려 나빴고, 0.08/12는 0.08/8과 거의 같다. NaN은 36조합 모두 없음.)
- 읽는 법: 감쇠만 올리면(0.06/끔) 큰 동작 끝 속도가 절반 정도만 줄고 최대 100 m/s대가 남는다. 상한을 걸면 평균이 1/10 아래로 떨어진다. 감쇠 0.06과 0.08, 상한 8과 12는 서로 차이가 작다. 감쇠 0.02에 상한만 걸면 Idle03이 덜 가라앉는다. 바닥(물구나무 아래 프레임 17 → 9~10)과 박힌 비율은 나빠지지 않았다(PowerSpin 0.2 → 0.8%는 한삼이 몸 가까이 머물러 생김, 최대 깊이는 같음).
- 캡처 (조합 4행 × 6프레임, 위에서부터 0.02/끔(현재) · 0.06/8 · 0.06/12 · 0.08/8): `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\v6_damp_cap_AttackInPlacePowerSpin.png`, `v6_damp_cap_AttackInPlace01.png`, `v6_damp_cap_AttackForwardHandStandKicks02.png`. 현재 값은 한삼이 몸 밖으로 크게 뻗어 휘둘리고, 나머지 세 행은 손에 매달려 몸 가까이 따라온다. 동작 끝에서 한삼 끝이 위로 말린 채 아직 내려오는 중인 프레임이 있다.
- 비교 영상: `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\v6_hansam_damp_cap_compare.mp4` (14.8초, 30fps, 왼쪽부터 0.02/끔 · 0.06/8 · 0.08/8, PowerSpin → AttackInPlace01 → HandStandKicks02 → Idle03 앞 5초). 같은 미리보기 방법으로 60Hz Tick, 2프레임마다 LOD0 BakeMesh 대리 메시를 렌더해 ffmpeg로 묶음. Play 없음.
- 권장: Damping 0.06 + MaxParticleSpeed 8. → **[2026-11-20 결정] 사용자가 영상을 보고 0.08 + 8 선택("0.08+8이 제일 나은데").** `DA_HansamSpring_MiniBoss01` Damping 0.02 → 0.08, MaxParticleSpeed 0 → 8 적용(SerializedObject, 다른 값 그대로).
- 비용 (벤치마크, 에디터, 20,000프레임, 변경 전 → 후): 한삼 59.4 → 59.9 µs, 선분 끔 81.6 → 82.4, 선분 켬 192.3 → 193.4, 선분 켬 + 상한 8 193.5, 머리 44.8 → 45.0, 치마 239.4 → 242.5 µs — 측정 오차 범위.
- 테스트: `Step_MaxSpeed_ClampsInertialStep`, `Step_MaxSpeedZero_SameAsWithout` 추가, 머리·치마 데이터는 상한 0 검사. `SpringChainTests`+`SpringChainBenchmarkTests` 29/29 PASS, 콘솔 Error 0. Play NOT RUN.

## 5-9. 한삼 더 오래 떠 있게 — 중력 비교 (2026-11-20, 사용자 "0.08+8이 제일 나은데 공중에서 부유하는 시간이 오래 걸려도 좋을 듯")
- 확인한 사실: 감쇠 0.08(서브스텝 1/240초마다)에서는 낙하 속도가 약 g × dt / Damping = 9.8 × (1/240) / 0.08 ≈ 0.5 m/s에서 더 붙지 않는다(종단 속도). 그래서 상한 5와 8은 낙하에 차이가 없다(측정값 동일). 떠 있는 시간은 **중력 ÷ 감쇠**로 정해진다 → 한삼 데이터의 기존 `Gravity` 칸만 낮추면 된다(코드 변경 없음).
- 측정 (§5-8과 같은 미리보기 방법, Damping 0.08 · 상한 8 고정, 중력만 바꿈. 끝−손 = 한삼 끝 높이 − 손 높이 평균, 클수록 덜 처짐. Idle03 끝 높이 = 시작(팔 벌린 자세) 후 시간별 두 끝 평균 y(m), 0.20m에서 멈춤):

| 중력 (m/s²) | 공격 끝−손 | 회전 끝−손 | Idle03 끝 높이 0.25 / 0.5 / 1 / 2 / 4초 | Idle03 박힌 비율 | 바닥 아래 프레임 (물구나무) |
|---|---|---|---|---|---|
| 9.8 (현재) | −0.68 | −0.32 | 0.31 / 0.25 / 0.20 / 0.20 / 0.21 | 13.7% | 9 of 95 |
| 4.9 | −0.61 | −0.29 | 0.35 / 0.31 / 0.25 / 0.20 / 0.20 | 8.5% | 9 |
| 3.0 | −0.59 | −0.27 | 0.37 / 0.34 / 0.29 / 0.22 / 0.20 | 5.1% | 9 |
| 2.0 | −0.58 | −0.26 | 0.38 / 0.36 / 0.32 / 0.26 / 0.20 | 3.3% | 9 |

  - 끝 평균 속도는 모두 비슷(공격 1.2~1.3, 회전 3.5~3.6, 물구나무 3.4~3.5, Idle03 0.07~0.16 m/s). NaN 없음. 상한 5(중력 9.8·4.9)도 쟀으나 상한 8과 같았다.
  - 중력을 낮추면 내려앉는 시간이 약 1초(9.8) → 2초(3.0) → 4초(2.0)로 늘고, 몸 박힘도 줄어든다(Idle03 13.7 → 3.3%). 큰 동작 중 모양 차이는 작다 — 큰 동작에서는 손이 끄는 힘이 대부분이라서.
- 비교 영상: `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\v7_hansam_gravity_compare.mp4` (14.8초, 왼쪽부터 중력 9.8 · 4.9 · 3.0 · 2.0, 동작 순서 §5-8 영상과 같음).
- 데이터: [2026-11-20] 펄럭임과 함께 중력 −4.9로 결정·적용(§5-10).
- 참고(미해결): 감쇠가 서브스텝마다 곱해지므로 프레임이 30fps로 떨어지면(서브스텝 4 고정 → 서브스텝 시간 2배) 같은 값이라도 낙하가 더 빨라진다. 지금 측정은 60fps 기준.

## 5-10. 한삼 리본처럼 하늘하늘 — 펄럭임 물결 (2026-11-20, 사용자 "리본체조 선수처럼 한삼이 하늘하늘하게 움직이게" + 머리 위로 길게 굽이치는 곡선 스케치)
- **시도 1 (되돌림): 옆 방향 감쇠 `LateralDamping`** — 속도를 마디 방향/옆으로 나눠 옆만 더 감쇠(공기 저항 흉내, 궤적을 따라 흐르게). 감쇠 0.005~0.08 × 옆 감쇠 0~0.8 × 상한 0/8/12 조합 7개를 미리보기로 쟀으나 한삼 펴짐 비율(손→끝 거리 ÷ 체인 길이)이 모든 조합 0.63~0.71로 같았고 렌더도 구분되지 않았다(지금 한삼 모양은 손이 끄는 길이 제약이 정한다). 상한을 끄면 옆 감쇠를 세게 줘도 끝 속도 100 m/s대가 돌아왔다. 효과가 없어 코드·테스트·데이터 칸을 모두 지웠다.
- **시도 2 (추가, 꺼 둠): 펄럭임 물결** `FSpringChainConfig.FlutterAccel`(m/s², 0 = 끔)·`FlutterFrequency`(Hz, 기본 1.2)·`FlutterWaves`(체인 길이당 물결 수, 기본 1) → `SpringChainSolver.ApplyFlutter`: 서브스텝마다 Step 전에 질점(뿌리 제외)을 마디에 수직인 두 방향으로 Accel × dt² × (I/끝) × 물결값만큼 민다. 물결값 = sin(2π(f·t − Waves·s)) (+ 두 번째 수직 방향은 cos의 절반 → 나선형). 끝으로 갈수록 크고 뿌리 → 끝으로 흘러간다. `SpringChain`이 시각(`FlutterTime`, NonSerialized, 연출용·동기화 안 함)을 서브스텝마다 진행하고, 체인마다 0.37초씩 박자를 어긋나게 한다(좌우 한삼이 똑같이 움직이지 않게). 일반·둘레 경로 둘 다 호출(치마·머리는 0이라 변화 없음).
- 측정 (§5-8과 같은 미리보기 방법, 감쇠 0.08·상한 8·주파수 1.2·물결 1. 끝 = 두 한삼 끝 평균 속도 m/s, 펴짐 = 손→끝 거리 ÷ 길이):

| 동작 | 지금 (0) | 펄럭임 15 | 30 | 50 | 30 + 중력 4.9 |
|---|---|---|---|---|---|
| AttackInPlace01 끝 / 펴짐 | 1.32 / 0.71 | 1.54 / 0.69 | 2.01 / 0.64 | 3.21 / 0.60 | 2.02 / 0.64 |
| PowerSpin 끝 / 펴짐 | 3.58 / 0.69 | 3.77 / 0.69 | 4.05 / 0.68 | 4.70 / 0.68 | 4.00 / 0.68 |
| HandStandKicks02 끝 / 펴짐 | 3.52 / 0.88 | 3.63 / 0.88 | 3.98 / 0.87 | 4.85 / 0.83 | 3.94 / 0.88 |
| Idle03 끝 / 펴짐 | 0.16 / 0.73 | 0.64 / 0.73 | 1.26 / 0.74 | 2.99 / 0.69 | 1.20 / 0.77 |
| Idle03 바닥 아래 / 박힌 비율 | 0 / 13.7% | 0 / 14.1% | 0 / 13.1% | **1** / 10.2% | 0 / 6.9% |

  - 물구나무 바닥 아래 프레임은 모두 9 of 95(변화 없음). NaN 없음.
  - 펄럭임은 손이 덜 움직일 때(Idle03) 가장 잘 드러난다. 큰 동작 중에는 손이 끄는 힘이 대부분이라 차이가 작다. 50은 Idle03에서 바닥을 1프레임 뚫고 펴짐이 줄어(굽이침이 커서) 후보에서 뺐다.
- 비교 영상: `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\v8_hansam_flutter_compare.mp4` (14.8초, 왼쪽부터 0 · 15 · 30 · 30+중력 4.9).
- 한계(관찰): 팔을 내린 자세에서는 한삼(약 1.3~1.6m)이 바닥까지 닿아 바닥 위에서 옆으로 쓸리는 모양이 된다. 스케치처럼 머리 위로 길게 뻗는 리본 궤적은 손을 크게 돌리는 동작(애니메이션)이 있어야 나온다 — 지금 Killer Doll 동작은 짧은 찌르기·발차기라 물리 값만으로는 만들 수 없다.
- **[2026-11-20 결정] 사용자 "펄럭임 30 + 중력 4.9".** `DA_HansamSpring_MiniBoss01`: FlutterAccel 0 → 30, FlutterFrequency 1.2, FlutterWaves 1, Gravity (0,−9.8,0) → (0,−4.9,0) 적용(SerializedObject, 다른 값 그대로: Damping 0.08, MaxParticleSpeed 8, bCollideSegments true). §5-9 중력 선택도 이것으로 끝남.
- 비용 (벤치마크 `Frame_MiniBossHansam_SegmentCollision_OffVsOn_Microseconds`, 에디터, 20,000프레임, 같은 실행): 선분 켬 + 상한 8 193.2 µs → + 펄럭임 30 207.0 µs (+13.8 µs, +7%). 머리 44.8, 치마 239.3, 한삼(캡슐 5) 59.5 µs — 변화 없음.
- 테스트: `ApplyFlutter_PushesPerpendicular_GrowsTowardTip_RootFixed`(처음 허용 오차 1e-6이 앞 질점 이동으로 생기는 1.25e-6 기울기에 걸려 실패 → 이동량의 1%로 조정), `ApplyFlutter_ZeroAccel_Unchanged`, 머리·치마 데이터 펄럭임 0 검사. `SpringChainTests`+`SpringChainBenchmarkTests` 31/31 PASS(데이터 적용 후), 콘솔 Error 0. Play NOT RUN.

## 5-11. Play 확인 — 한삼 최종 값 (2026-11-20, 사용자 승인 "AI가 해줘", 1회)
- 대상 값: 한삼 Damping 0.08 · MaxParticleSpeed 8 · Gravity −4.9 · FlutterAccel 30(1.2Hz, 물결 1) · 선분 충돌 켬. 머리·치마 값 변화 없음.
- 방법: §5-7과 같다(열린 씬 3개 구성 기록 → 빈 임시 씬 + 바닥 평면 + `PF_MiniBoss01_SpringTest` → Play → 컨트롤러 끄고 Manual PlayableGraph로 1/60초씩 Evaluate → 컴포넌트 3개 `Tick(1/60)`, LOD0 BakeMesh 대리 메시를 장면 조명으로 렌더). **이번에는 `SpringChain` 3개를 `enabled = false`로 꺼서 LateUpdate의 Tick이 같이 돌지 않게 했다**(§5-7의 이중 진행 문제 없음 → 속도를 미리보기와 같은 기준으로 비교 가능).
- 초기화: 3개 모두 `bIsReady`, 계산 배열 있음. 콘솔 Error 0. 끝나고 Play 종료, 씬 3개 복원(LV_DEV 활성, dirty 없음), 한삼 데이터 변경 없음.

| 동작 | 한삼 메시 최저 y (m) | 바닥 −1cm 아래 프레임 | 두 한삼 끝 평균 속도 (m/s) | 박힌 비율 | NaN |
|---|---|---|---|---|---|
| AttackForwardHandStandKicks02 | −0.052 | 9 / 95 | 1.57 | 0.1% | 없음 |
| AttackInPlacePowerSpin | +0.022 | 0 / 140 | 4.02 | 0.6% | 없음 |
| AttackInPlace01 | +0.017 | 0 / 45 | 1.99 | 0.2% | 없음 |
| WalkForward01 | +0.049 | 0 / 66 | 1.59 | 1.8% | 없음 |
| Idle03 (앞 5초) | +0.003 | 0 / 145 | 1.20 | 6.7% | 없음 |

- §5-7(이전 값, Play) 대비: 끝 속도 HandStand 26.3 → 1.57, PowerSpin 54.4 → 4.02, AttackInPlace01 30.5 → 1.99, Walk 5.2 → 1.59(§5-7은 이중 Tick이라 속도는 참고만). 바닥 아래 프레임 HandStand 23 → 9, Idle03 4 → 0. 미리보기 측정(§5-10 "30 + 중력 4.9")과 Idle03·공격·회전이 거의 같다. HandStand만 미리보기 3.94 → Play 1.57로 다른데, 샘플 방식(SampleAnimation vs PlayableGraph) 차이로 본다(추정).
- 물구나무 −5.2cm / 9프레임은 §5-5의 손·첫 마디(고정된 뿌리) 한계.
- 영상: `D:\Work\Unity\ZombieGhost\10_Assembly\SpringTest_2026-11-20\play5_hansam_final.mp4` (17.2초, 회전 → 공격 → 물구나무 → 걷기 → 가만히).
- NOT RUN: 2인, 개발 프리팹 연결, 30fps 이하 프레임에서의 모양(§5-9 참고).

## 5-12. 타입 이름 `Hair*` → `SpringChain*` (2026-11-20, 개발자 결정 "SpringChain")
- 이유: 같은 컴포넌트를 머리·치마·한삼에 쓰는데 이름이 `Hair*`라 헷갈림. 체크인 전(모두 "추가됨")이라 팀원 영향 없이 바꿀 수 있는 시점.

| 이전 | 이후 |
|---|---|
| `HairSpringChain` (MonoBehaviour, `HairSpringChain.cs`) | `SpringChain` (`SpringChain.cs`) |
| `HairSpringSolver` | `SpringChainSolver` |
| `HairSpringData` (SO) | `SpringChainData` — 메뉴 "ProjectEXO/Feedback/Spring Chain", 새 에셋 기본 이름 `DA_Spring_` |
| `FHairSpringConfig` / `FHairCollisionCapsule` / `FHairChain` | `FSpringChainConfig` / `FSpringCollisionCapsule` / `FSpringChainBones` |
| `HairSpringTests` / `HairSpringBenchmarkTests` | `SpringChainTests` / `SpringChainBenchmarkTests` |

- 바꾸지 않은 것: `.cs` 스크립트 GUID(Unity `AssetDatabase.MoveAsset`으로 이름 변경 → 프리팹·데이터 참조 그대로), 직렬화 필드 이름(`Data`·`Chains`·`Config`·`Capsules`·`Bones` 등 → 저장 값 그대로, `FormerlySerializedAs` 불필요), 데이터 에셋 이름(`DA_HairSpring_`·`DA_SkirtSpring_`·`DA_HansamSpring_MiniBoss01` — 부위 구분용).
- 검증: 컴파일 Error 0, 테스트 프리팹 스크립트 누락 0·`SpringChain` 3개의 `Data` 참조 정상(머리·치마·한삼), 데이터 값 그대로(한삼 감쇠 0.08·중력 −4.9·펄럭임 30), `SpringChainTests`+`SpringChainBenchmarkTests` 31/31 PASS. UVCS(읽기 조회): 새 이름 5개 + `.meta`가 "추가됨", 옛 이름 항목 없음.

## 5-13. 한삼 "줄 → 천" 옵션 6종 (2026-11-20, 옷 세션 요청 B, 사용자 승인 "동시에 진행해"·"길이는 그대로")
- 근거: 인사 동작 비교 영상(`Showcase_2026-11-20\MiniBoss01_Hansam_Compare_Curtsy.mp4`) — 지금 설정(중력 4.9·펄럭임 30)은 떠다니고, 이전 설정은 고리처럼 말려 오래 돈다. 원인 = 폭 약 40cm 비단 판을 뼈 한 줄의 점으로만 계산(굽힘 저항·비틀림 방향 없음).
- **모두 데이터 옵션, 기본값 = 기존 동작.** 머리·치마·한삼 데이터 값은 바꾸지 않았다(한삼도 끔 상태). 테스트 프리팹 체인 연결도 바꾸지 않았다.

| # | 데이터 칸 (`FSpringChainConfig`) | 기본값(끔) | 동작 | 코드 |
|---|---|---|---|---|
| 1 | `BendStiffness` 0~1 | 0 | 반복마다 질점 I-2와 I 사이를 애니메이션 포즈 거리로 맞춤(뿌리 옆은 I만) → 한 점에서 접혀 고리 만드는 것 억제 | `SpringChainSolver.ApplyBend` |
| 2 | `bTransportTwist` | false | 본 회전을 "앞 본 폭 방향을 이번 본 방향에 수직 투영해 넘김(parallel transport) + 본 끝 방향"으로 정함. 뿌리는 손이 돌린 애니메이션 폭 방향. 투영 불가면 지난 프레임 폭 → 기존 최소 회전. 기존 `FromToRotation`은 본 방향이 기본 자세와 거의 반대일 때 회전축이 임의라 천 면이 뒤집힐 수 있다. 바닥 판정(`ClampFloorPass`)도 같은 함수 사용 | `SpringChain.SolveBoneRotation`, `SpringChainSolver.TransportWidth` |
| 3 | `NormalDamping` 0~1 | 0 | 천 면 법선(마디 방향 × 폭 방향, 지난 프레임 본 회전 기준) 성분 속도만 추가로 줄임 | `Step(..., in FSpringClothParams)` |
| 4 | `TipDampingScale` | 1 | 질점 I 감쇠 = Damping × Lerp(1, 값, I/끝) | 같음 |
| 5 | `DampingReferenceSeconds` (초) | 0 | 0보다 크면 Damping·NormalDamping을 "이 시간 동안 줄어드는 비율"로 보고 유지율 = (1 − D)^(dt/기준) = exp(−k·dt), k = −ln(1 − D)/기준. **기존 느낌 그대로 = 1/240(0.004167, 60fps × 서브스텝 4)**. 30fps로 떨어져도 감쇠가 같다(§5-9 미해결 해소) | 같음 |
| 6 | `SpringChain.SpringWeight` (컴포넌트, 직렬화 `Weight` 0~1) | 1 | 0 = 애니메이션 포즈 그대로, 1 = 계산 100%(Slerp). 계산은 계속 돌아 다시 올릴 때 튀지 않음. 애니메이션 키로 잡을 수 있음. Animator 파라미터 연결 없음(AC 수정 = 승인 대상). 바닥 판정은 계산 위치 기준이라 0~1 사이에서는 화면 천이 바닥과 조금 어긋날 수 있다 | `SpringChain.Apply` |

- 함께 고친 것: `SpringChain.Build`가 모델 교체로 사라진 본("Missing" 참조)을 `Array.IndexOf(Bones, null)`로 못 잡아 `MissingReferenceException`이 났다 → Unity 비교(`== null`)로 검사해 Error 로그 후 흔들림 끔. (v30 한삼 뼈 교체 직후 발견)
- `FChainState.WidthWorld`(쓰이지 않던 칸)를 "지난 프레임 적용 회전 기준 질점별 폭 방향"으로 사용. `FrameLocalInv`(본별 기준 틀 역회전) 추가.
- **v30 연결 때 주의(옷 세션 전달):** 둘레 간격 유지(`RingLinkStiffness`)는 `Chains` 마지막 ↔ 처음도 이웃으로 묶는다. 왼·오른 한삼 줄 6개를 컴포넌트 하나에 넣으면 왼 C ↔ 오른 A가 묶이므로 **왼쪽·오른쪽을 컴포넌트 2개로 나눠야** 한다(같은 데이터 공유 가능). 폭 방향(A·B·C)을 이으려면 3줄 모두 마디 수가 같아야 한다(v30 = 12, 조건 충족).

**전·후 비교 (DEC-039)**

솔버 벤치마크 (`SpringChainBenchmarkTests`, 에디터 EditMode, 20,000프레임, 같은 조건 — 옵션 끈 경로 비교):

| 항목 | 전 (µs/프레임) | 후 | 차이 |
|---|---|---|---|
| 한삼 기본 (체인 2 × 질점 9, 캡슐 5, 바닥) | 59.6 | 62.0 | +4% |
| 한삼 선분 끔 / 켬 (캡슐 7) | 81.8 / 194.1 | 83.1 / 194.6 | +2% / 0% |
| + 상한 8 / + 펄럭임 30 | 193.3 / 208.0 | 194.6 / 207.6 | +1% / 0% |
| **+ 천 옵션(굽힘 0.3·끝 ×2·시간 기준·면 수직 0.3)** | — | **228.3** | 펄럭임 대비 +20.7 µs (+10%) |
| 머리 (체인 2, 캡슐 7) | 45.2 | 45.7 | +1% |
| 치마 (체인 8 × 질점 5, 둘레 유지) | 240.1 | 243.5 | +1% |

컴포넌트 `Tick` (미리보기 씬, PowerSpin 290프레임 × 5회, SampleAnimation 제외, Stopwatch):

| 항목 | 전 (2회) | 후 (3회) | 비고 |
|---|---|---|---|
| 머리 (옵션 끔) | 53.0 / 54.6 | 57.7 / 78.4 / 55.6 | 78.4는 다른 세션 작업과 겹친 값 |
| 치마 (옵션 끔) | 252.9 / 255.2 | 271.4 / 273.5 / 269.1 | +6~7% |
| 한삼 (현재 데이터) | 317.7 / 325.4 | NOT RUN | v30 모델로 프리팹 한삼 본이 Missing → Build 실패 |
| 머리 + 비틀림 이어 넘기기 | — | 59.1 / 56.5 / 59.7 | 끔 대비 약 +2~4 µs |
| 머리 + 천 옵션 전부 | — | 66.7 / 64.6 / 66.8 | 끔 대비 약 +9~11 µs |

- **컴포넌트 전·후는 같은 조건이 아니다**: 전 측정(12:58) 직후 13:02에 모델이 v30(한삼 뼈 16 → 72개)으로 바뀌어 본 계층이 커졌고, 후 측정 중 다른 세션도 같은 에디터에서 코드를 실행했다. 치마 +7%가 코드 때문인지 모델·부하 때문인지 분리하지 못했다(추정: 솔버 차이 +1%이므로 대부분 환경 차이). 같은 조건 재측정 NOT RUN.
- 검증: 컴파일 Error 0. `SpringChainTests`+`SpringChainBenchmarkTests` 38개 중 **36 PASS / 2 FAIL** — 실패 2개(`MiniBossModel_HasHansamChains_UnderHands`, `SpringTestPrefab_ChainsWired`)는 v30 모델에 `Hansam_L_01~08`이 없어서(새 이름 `Hansam_L/R_A/B/C_01~12`). 프리팹 재연결(옷 세션) 때 테스트도 새 뼈 구조로 바꿔야 한다 — 테스트를 끄거나 지우지 않았다. 새 테스트 7개 PASS(굽힘·시간 기준 감쇠·끝 감쇠·면 수직 저항·비틀림 투영·기본값 동일·할당 0). 모양(미리보기·Play) NOT RUN — 옷 세션이 같은 동작으로 비교 영상 촬영 예정.

## 5-14. v30 한삼(3줄 띠) 연결 + 띠 기능 3종 (2026-11-20, 옷 세션 요청 — 사용자 요청으로 옷 세션이 v30 FBX를 로컬에 덮어씀, 체크인 안 함)
- v30 뼈: `Hansam_{L,R}_{A,B,C}_01~12` (A 위 가장자리·B 가운데·C 아래 가장자리, _01 부모 = 손, 끝 절반 2배 촘촘). 옛 `Hansam_L/R_01~08` 없음. v29 백업: `ZombieGhost\10_Assembly\UnityImport_Backup_2026-11-20\v29_before_v30`.
- **코드 추가 (모두 기본 끔):**
  1. 열린 띠 `FSpringChainConfig.bRingLinkOpen` — 이웃 간격 유지를 A–B, B–C만(마지막 ↔ 처음 안 이음). 좌우는 컴포넌트를 나눔.
  2. 띠 폭 방향 — 둘레·띠 모드에서 비틀림 이어 넘기기나 면 수직 저항을 켜면 질점 폭 방향 = 이웃 줄 같은 마디 위치 차이(`SpringChainSolver.StripWidths`, 부호는 지난 값 쪽으로). 비틀림은 이 폭을 본마다 바로 쓴다(이어 넘기기 대신).
  3. 줄별 뿌리 쪽 충돌 제외 `FSpringChainBones.NoCollisionRootCount` — 그 줄의 질점 1..N은 몸 캡슐·선분 충돌을 하지 않는다(바닥은 적용). `FSpringClothParams.CollisionStartIndex`, `ResolveCapsules`·`ResolveSegmentCapsules`에 `StartIndex`(기본 1).
- **테스트 프리팹 재연결:** 한삼 `SpringChain` 2개(왼쪽 A·B·C / 오른쪽 A·B·C, 각 12본, 같은 `DA_HansamSpring_MiniBoss01`). 머리·치마 연결 그대로. [2026-11-20 정정] 옷 세션도 같은 시각에 프리팹을 좌우로 나눠 재연결했다(메시지 엇갈림). 이 세션의 연결 코드가 "마지막 한삼 컴포넌트"를 왼쪽으로 덮어쓰고 오른쪽을 하나 더 추가해 왼쪽이 2개가 됐던 것 — 중복 하나를 지워 최종 `SpringChain` 4개(머리·치마·한삼 왼쪽·한삼 오른쪽, 빈 본 0, B·C 뿌리 충돌 제외 1). 두 세션이 같은 파일을 고친 것이므로 이후 프리팹 변경은 이 세션만 한다.
- **뿌리 충돌 제외 값 정한 근거** (미리보기, Idle03 81샘플 / IdleCurtsy 57샘플, 애니메이션 위치가 몸 캡슐 안 0.5cm 넘는 샘플 수·최대 깊이): Idle03 마디 1 — A 2개·3.6cm, **B 39개·6.5cm, C 80개·9.3cm**, 마디 2·3은 A 2개 외 0. IdleCurtsy 0. → **B·C 줄 `NoCollisionRootCount` = 1, A = 0.**
- **데이터 (`DA_HansamSpring_MiniBoss01`):** `RingLinkStiffness` 0 → **0.5**(치마와 같은 값으로 시작), `bRingLinkOpen` → **true**. 그 밖(감쇠 0.08·상한 8·중력 4.9·펄럭임 30·선분 충돌·바닥)과 천 옵션(끔)은 그대로.
- **테스트 수정:** `HansamData_ValuesAreValid`(링 0 → 0.5·열린 띠 검사), `MiniBossModel_HasHansamChains_UnderHands`(L/R × A/B/C × 12), `SpringTestPrefab_ChainsWired`(컴포넌트 3 → 4). 추가: `StripWidths_UsesNeighborDifference_KeepsSign`, `Step_CollisionStartIndex_SkipsRootSideParticles`. **`SpringChainTests`+`SpringChainBenchmarkTests` 40/40 PASS**, 콘솔 Error 0.

**미리보기 확인 (v30, 좌우 한삼 컴포넌트, Play 없음, 1초 이후 B줄 끝 본 평균 속도)**

| 설정 (복사본) | Idle03 평균 / 최대 (m/s) | PowerSpin 평균 / 최대 | 좌우 Tick (µs/프레임, Idle03) |
|---|---|---|---|
| 천 옵션 끔 (현재 데이터) | 0.73 / 3.3 | 4.79 / 13.1 | 1731.7 |
| 굽힘 0.3 (처음 구현: 포즈 거리로 양방향) | **14.59 / 15.1 (떨림)** | — | 1852.5 |
| 비틀림 이어 넘기기 | 0.77 / 2.8 | — | 1848.5 |
| 면 수직 저항 0.3 | 0.43 / 2.8 | — | 1790.8 |
| 끝 감쇠 ×2 | 0.45 / 0.8 | — | 1728.5 |
| 시간 기준 감쇠 (1/240) | 0.73 / 3.3 (같음 — 60fps에서 기존과 동일, 의도대로) | — | 1729.1 |
| 굽힘 0.1 / 0.3 (2차: 접힐 때만 벌림) | **13.04 / 13.4, 14.58 / 15.2 (여전히 떨림)** | 7.31 / 13.0, 10.29 / 15.6 | — |

- **굽힘 = 같은 문제 2회 실패로 중단 (CLAUDE.md §5).** 1차(포즈 거리로 양방향)·2차(접힐 때만) 모두 가만히 선 동작에서 끝이 13~15 m/s로 계속 떨린다. 추정 원인: 포즈(Target)가 팔 벌린 기본 자세의 곧은 거리라, 바닥에 접혀 놓인 한삼을 계속 벌리려 하고 바닥 제한(Prev 함께 올림)·줄 간격 유지(Step 밖, 서브스텝마다)와 번갈아 당긴다. NaN 없음. **굽힘은 끈 채로 둔다(기본 0).** 코드는 2차(접힐 때만) 상태로 남김. 다음 선택지: ① 굽힘 보정도 Prev에 같이 더해 속도를 만들지 않게(바닥·선분 충돌에서 효과 있었던 방법) ② 기준 거리를 포즈가 아니라 "현재 마디 길이 합 × 비율"(최소 펼침 각도)로 ③ 굽힘 없이 띠 연결 + 면 수직 저항 + 끝 감쇠로 간다.
- **[2026-11-20 추가] 굽힘 원인 조사 (코드 수정 없음, 옷 세션 제보 "켜면 뿌리 쪽으로 말려 올라감, 뿌리→끝 1.68 → 0.26m"):**
  - 가설 "포즈(Target) 기준 거리가 어긋남" → 아님. v30 기본 자세(IdleCurtsy t=0)에서 I−2→I 거리 ÷ 두 마디 길이 합 = 0.98~1.00(거의 일직선), 줄 길이 합 1.68~1.72m.
  - 재현(스크립트, 한삼 L_B 한 줄 13질점만, 캡슐·띠·선분 없이 Step + 바닥 0.02, 감쇠 0.08·중력 −4.9·상한 8, 180프레임 × 서브스텝 4): 굽힘 없음 끝 y 0.02·뿌리→끝 1.31m / **현재 ApplyBend 0.3 끝 y 1.02·뿌리→끝 0.26m(재현)** / 가운데 질점을 양 끝 중점으로 0.3(스크립트 안 시험) 끝 y 0.05·1.79m.
  - 결론: **굽힘 계산 방식 문제.** 양 끝(I−2, I)을 줄 방향으로 서로 밀면 앞 질점이 뿌리 쪽으로 밀려 이웃 마디를 누르고, 길이 제약과 맞서며 체인이 꺾여 말린다. 표준 방식(가운데 질점 I−1을 양 끝 중점 쪽으로, 반복 루프 안·길이 제약 앞)으로 바꾸면 말리지 않는다 — 시험 배치(길이 제약 뒤)에서는 마디 길이가 0.83~1.38배로 늘어 실제 구현은 길이 제약 앞에 둬야 한다. 3번째 수정은 사용자 결정 대기(같은 문제 2회 실패 규칙).
- **비용 위험:** v30(좌우 6줄 × 12마디)은 천 옵션을 꺼도 좌우 Tick **약 1.73 ms/프레임**(에디터) — v29 한삼(2줄 × 8마디) 약 0.32 ms의 5배 이상. 항목별(끈 만큼 줄어든 양): 선분 충돌 −0.71 ms, 줄 간격 유지 −0.37 ms, 바닥 −0.33 ms. 줄여야 한다 — 제안: 선분 충돌을 가장자리 줄(A·C)만, 바닥(메시 극점)을 아래 줄(C)만, 서브스텝 4 → 2 (각각 줄별 옵션 코드 필요 → 결정 대기). 빌드(IL2CPP) 비용 NOT RUN.
- NOT RUN: 천 옵션 켠 모양(영상), Play, 2인.

## 5-15. 굽힘 3차 — 가운데 질점 방식 (2026-11-20, 사용자 승인 "굽힘 수정 진행" — 옷 세션 경유, 같은 문제 3번째 시도로 승인)
- 수정 (`SpringChainSolver.ApplyBend`): 가운데 질점 I−1을 양 끝(I−2, I)의 중점 + 포즈의 휨(Target[I−1] − 포즈 중점) 쪽으로 BendStiffness만큼 당긴다. 양 끝·뿌리는 움직이지 않는다. 반복 루프 안 **길이 제약 앞**으로 옮겨, 가운데를 옮겨 생긴 마디 길이 변화를 바로 뒤 길이 제약이 맞춘다. 포즈의 휨은 월드 오프셋이라 포즈와 크게 다르게 돈 휜 체인에는 근사(한삼은 포즈가 일자라 휨 0).
- 테스트: `ApplyBend_FoldedChain_OpensTowardRestDistance` → `ApplyBend_MovesMiddleTowardMidpoint_EndsFixed`(새 의미로 교체), 회귀 `Step_Bend_HangingChain_DoesNotCurlUp`(일자 포즈 13질점이 굽힘 0.3에서 끝이 뿌리보다 0.5m 이상 아래·뿌리→끝 60% 이상·마디 길이 ±10%). **`SpringChainTests`+`SpringChainBenchmarkTests` 41/41 PASS**, 콘솔 Error 0.
- 미리보기 확인 (v30 좌우 한삼, 현재 데이터 복제본에 옵션만 바꿈, Play 없음):

| 확인 | 굽힘 끔 | **굽힘 0.3** | 굽힘 0.3 + 비틀림·면 수직 0.3·끝 ×2·시간 기준 |
|---|---|---|---|
| Idle03 B줄 끝 속도 평균 / 최대 (1초 이후, m/s) | 0.73 / 3.3 | **0.49 / 1.7** (기준: 끔과 비슷 → 통과) | 0.31 / 1.5 |
| IdleCurtsy t=0 고정 180프레임 뒤 왼쪽 B줄 뿌리→끝 (쉰 길이 1.68m) / 끝 y (뿌리 1.10) | 1.22m / 0.08 | **1.61m / 0.17** (말림 없음 → 통과, 이전 방식 0.26m) | 1.34m / **0.89** (3초 뒤에도 높이 떠 있음 — 면 수직 저항·끝 감쇠로 천천히 내려옴) |
| PowerSpin 끝 속도 평균 / 최대 | 4.79 / 13.1 | 8.99 / 21.0 | 8.67 / 20.5 |
| 좌우 Tick (µs/프레임, Idle03, 에디터) | 1698 | 1711 | 1835 |

- 관찰: 굽힘은 말림·떨림 없이 동작한다. 체인이 곧게 유지되는 만큼 회전 같은 큰 동작에서 끝 속도가 약 2배(채찍처럼 끝까지 힘이 전달). 천 옵션을 모두 켜면 내려오는 속도가 느려져 떠 보일 수 있다 — 값 조정은 옷 세션 비교 영상으로.
- 데이터는 바꾸지 않았다(한삼 굽힘 0 = 끔). 비용 1.7 ms 절감은 승인 전이라 손대지 않음(측정값만).

## 5-16. 한삼 흔들림 작업 보류 (2026-11-20, 사용자 결정 — 옷 세션 경유)
- 결정: 한삼 흔들림 개선은 **보류**. 나중에 Magica Cloth 2(유료 에셋) 구매를 검토할 수 있음. 비용 절감(v30 좌우 약 1.7 ms)도 보류.
- 그대로 두는 상태 (확인함): `DA_HansamSpring_MiniBoss01` 굽힘 0, 띠 간격 0.5·열린 띠, 천 옵션 모두 끔(비틀림·면 수직·끝 감쇠 1·시간 기준 0), 감쇠 0.08·상한 8·중력 −4.9·펄럭임 30. 테스트 41/41. Unity 모델은 v30(한삼 3줄 × 12마디) 유지 — Magica BoneCloth에도 그대로 쓸 수 있음.
- 옷 세션 미리보기 결과(참고): 굽힘 0.3은 막대처럼 뻣뻣했고, 0.015~0.08도 여전히 뻣뻣함. 사용자 판단 "뻣뻣한 건 안 됨". 추정 원인: 한삼 메시가 팔처럼 생긴 판, 12마디 직선 꺾임, 뼈 근사(질점 사이는 곧은 선분)의 한계.
- 영상: `D:\Work\Unity\ZombieGhost\10_Assembly\Showcase_2026-11-20\MiniBoss01_Hansam_*.mp4` (Compare·Compare3·Bend·BendLow·Soft·v29_vs_v30·v30_Strip·v30_ClothOptions, 모두 인사 동작).
- 다시 시작하면: Magica Cloth 2 도입 여부(패키지 추가 = 개발 승인 대상) → 쓰면 SpringChain 한삼 컴포넌트 2개를 끄고 BoneCloth로 교체, 안 쓰면 §5-14 비용 절감안부터.
- [2026-11-20 추가] **테스트 프리팹에서 한삼 끔** (사용자 결정 "한삼은 프리팹에서 끄기", 옷 세션 경유): `PF_MiniBoss01_SpringTest`에서 `SM_Hanbok_Hansam_LOD0~2` GameObject 비활성(삭제 안 함, LODGroup 참조 그대로), `DA_HansamSpring_MiniBoss01`를 쓰는 SpringChain 2개(L·R) `enabled=false`(연결 유지). 머리·치마 체인은 켜짐. 데이터·코드·FBX는 그대로, 테스트 41/41 PASS. **다시 켜는 방법:** 프리팹을 열어 LOD0~2 세 오브젝트를 활성화하고 한삼 SpringChain 2개의 체크를 켠다.

## 6. 미해결·제안
- 치마 비용 250 µs는 보스 1명 기준으로 작지 않다. Play로 모양을 본 뒤 서브스텝 4 → 2 또는 반복 3 → 2로 줄여 다시 재는 것을 제안 (DEC-039 전·후 표).
- ~~타입 이름이 `Hair*`인데 치마에도 쓴다~~ → [2026-11-20] `SpringChain*`으로 변경 완료(§5-12).
- `PF_MiniBoss01_SpringTest`·`DA_*Spring_MiniBoss01` 파일 안의 `m_EditorClassIdentifier`에 옛 타입 이름(`HairSpringChain`/`HairSpringData`)이 남아 있다. 참조는 스크립트 GUID로 하므로 동작 영향 없음(Unity가 해당 에셋을 편집·저장할 때 갱신). 손으로 고치지 않았다.
- 한삼은 §5-1에서 테스트 프리팹에 연결함. 바닥은 캐릭터 루트 높이 기준이라 경사·계단에서는 실제 지면과 다를 수 있다.
- 개발 프리팹 연결·체크인은 별도 승인.

## 7. 결정 기록 — DEC-076 (2026-11-20 기록)
[2026-11-20 변경] 팀 확인 뒤 개발자 "체크인해도 된대" → 서버 마지막 번호 DEC-075 확인 후 **DEC-076으로 `DECISIONS.md` 색인 + `Decisions/CharacterAnimation.md`에 기록함**(천 옵션·v30 띠 연결·남은 결정 2건 포함). 아래는 처음 초안(기록 전 내용, 참고용).

- **DEC-076(예정) | 캐릭터 연출 (본 체인 흔들림)** — 주 카테고리: 캐릭터·애니메이션·연출 / 관련: 프로젝트
- 결정: 미니보스 1(한복 귀신)의 땋은 머리·댕기·치마·한삼을 본 체인 Verlet 흔들림으로 움직인다. 컴포넌트 `SpringChain`(Gameplay, LateUpdate)·계산 `SpringChainSolver`·데이터 `SpringChainData`(`DA_*Spring_*`).
  ① 화면 연출 전용 — 각 피어가 로컬 계산, 새 RPC·동기화 변수 없음 ② 몸 충돌 = Humanoid 부위 캡슐(반지름 = 몸통 길이 비율) ③ 치마 = 이웃 체인 둘레 간격 유지 ④ 한삼 = 바닥 제한(메시 극점)·선분 충돌(속도 보정)·속도 상한·펄럭임 물결 — 모두 데이터 칸, 기본 꺼짐 ⑤ 한삼 값 감쇠 0.08·상한 8 m/s·중력 4.9·펄럭임 30 ⑥ 타입 이름 `SpringChain*` ⑥-1 [2026-11-20 추가] 천 옵션 6종(굽힘·비틀림 이어 넘기기·면 수직 저항·끝 감쇠·시간 기준 감쇠·흔들림 세기 `SpringWeight`), 모두 기본 끔(§5-13) ⑦ 지금은 테스트 프리팹에만 연결, 개발 프리팹 `PF_Enemy_MiniBoss01` 연결은 별도 결정.
- 근거: 개발자 지시·선택 — "넣어줘", 치마 "1번 만", 한삼 "속도 보정으로 재시도", "①+②", "0.08+8", "펄럭임 30 + 중력 4.9", 이름 "SpringChain".
- 상태(예정): approved — 테스트 프리팹, EditMode 31/31 PASS, 1인 Play PASS(§5-11), 2인 NOT RUN.
- 영향: 이 문서, `SpringChainData.cs`·`SpringChainSolver.cs`·`SpringChain.cs`, `SpringChainTests.cs`·`SpringChainBenchmarkTests.cs`, `DA_HairSpring_`·`DA_SkirtSpring_`·`DA_HansamSpring_MiniBoss01`, `PF_MiniBoss01_SpringTest`.
