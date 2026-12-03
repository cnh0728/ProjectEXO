# 미니보스 1 §5.36 공격 판정 — 양팔·한삼 소매 따라가기 (2026-12-04)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-130](../../../Decisions/EnemyMiniBoss01/DEC-130.md) (DEC-086 5항 대체)

## 1. 목적
개발자 관찰: "분명 보스가 날 때린 것 같은데(닿은 것 같은데) 피는 그대로". 보이는 휘두름과 판정을 맞춘다.

## 2. 기존 동작
- 판정 = 루트 자식 `AttackOrigin`(높이 1.1m)에서 정면 2.5m, 반지름 0.25m 캡슐 하나(DEC-086 5항). 손·한삼을 따라가지 않는다.
- 플레이어 피격 캡슐 반지름 0.4m → 맞는 곳은 보스 정면 폭 1.3m 통로.
- 판정 창 동안 손·한삼이 이 통로 안에 있는 비율: 공격마다 7~56% (PlayableGraph로 클립 평가).

## 3. 바뀐 동작
| 항목 | 값 | 위치 |
|---|---|---|
| 오른팔 판정 | `lowerarm_r` → `HansamTip_R` | `PF_Enemy_MiniBoss01` `WeaponTrace.BladeBase/BladeTip` |
| 왼팔 판정 | `lowerarm_l` → `HansamTip_L` | `OffHandBladeBase/OffHandBladeTip` |
| 끝 지점 | 손 뼈 자식, 쉬는 자세에서 손에서 가장 먼 한삼 소매 점의 70% (손에서 약 1.16m) | `HansamTip_R/L` |
| 반지름 | 0.25 → **0.35m** (임시) | `BladeRadius` |
| 정면 보조 막대 | 1.1 → **0** | `ForwardAssistLength` |
| 프레임 사이 쓸기 | **0.2m** 간격, 한 프레임 최대 16번 | `MaxSweepStep` (새 값, 기본 0 = 꺼짐) |

- `WeaponTrace.Tick`: 판정 창의 첫 프레임은 지금 위치만, 그 뒤로는 직전 프레임 위치 → 지금 위치를 `MaxSweepStep` 간격으로 나눠 `OverlapCapsule`을 부른다. 같은 창에서 같은 대상은 한 번만 맞는다(기존 `HitThisWindow`). `GetSweepSteps`는 테스트용 `public static`.
- 공용 `PF_Enemy`·플레이어 무기는 그대로다(`MaxSweepStep` 0).
- [2026-12-04] P01(회전 발차기)은 팔 대신 다리 체인으로 판정한다 → [37_HitTrace_P01Legs.md](37_HitTrace_P01Legs.md), DEC-131.

## 4. 고른 값의 근거 (같은 측정 방법, 후보 6개)
측정: 보스 앞 0~4m·옆 ±3m, 0.5m 격자 117칸에 플레이어 캡슐(반지름 0.4, 키 1.8)을 두고, 판정 창 동안 "판정에 맞는가"와 "팔·한삼 메시가 닿아 보이는가"를 비교. 한삼 천 시뮬레이션은 넣지 않았다(뼈에 붙은 모습).

| 판정 | 일치 | 닿아 보이는데 안 맞음 (150칸 중) | 안 닿는데 맞음 | P01 / P07 |
|---|---|---|---|---|
| 변경 전 (정면 막대) | 41% | 66 | 54 | 32% / 17% |
| 손 + 0.2m, r 0.45 | 54% | 44 | 48 | **0% / 0%** (머리 위 휘두름) |
| 소매 끝, r 0.45 | 47% | 7 | 150 | 39% / 45% |
| 소매 70%, r 0.45 | 58% | 12 | 86 | 60% / 68% |
| 소매 70%, r 0.30 | 59% | 29 | 54 | 50% / 31% |
| **소매 70%, r 0.35 (채택)** | **59%** | **21** | **67** | 57% / 58% |

공격별(채택): P01 57%, P02 46%(안 닿는데 맞음 29칸 — 가장 넓다), P03 72%, P04 53%, P05 50%, P06 73%, P07 58%, P08 86%.

## 5. 검증
- 컴파일 Error 0. EditMode 915/917 PASS — 실패 2건은 이전부터 있던 `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`(가면 크기 결정 대기), `FinalBossDataTests.ActionClips_StayNearGround`.
- 새 검사: `BossRulesTests.MiniBoss01Prefab_TraceFollowsBothArms_WithSweep`(양팔 뼈·끝 지점·쓸기 켜짐·공용 `PF_Enemy` 그대로), `WeaponTraceSweepTests`(쓸기 횟수 4개).
- 고친 검사: `MiniBoss01Prefab_BladeReachCoversMeleeBand` → 위 새 검사로 대체(고정 막대 전제), `MiniBoss01Prefab_Model_IsVisualOnly`는 팔 판정 4개 필드만 모델을 가리킬 수 있게.
- **Play NOT RUN**: 실제 타격감, 한삼 천이 늘어진 모습과 판정, 2인 클라이언트 지연.

## 6. 남은 위험
- 판정이 옆·대각선으로 넓어져 난이도가 오를 수 있다(특히 P02).
- 머리 위만 지나가는 휘두름은 이제 맞지 않는다(보이는 대로).
- P03·P04 `TraceLength` 1.3은 끝 마커가 있으면 쓰이지 않는다. 몸통 박치기 판정이 필요하면 공격별 판정 방식 데이터가 필요하다(미결).
- 직선 보간이라 크게 도는 휘두름의 호 안쪽을 조금 놓칠 수 있다(`shortcut:` 주석).
- 모델을 바꾸면 `HansamTip_R/L`을 새 손 뼈 아래에 다시 만든다(검사가 잡는다).
