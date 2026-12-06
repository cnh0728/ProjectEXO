# 14 — 달려왔다 튕겨 물러나기 왕복·적 위치 보간 (2026-12-06)

상태: **implemented**, EditMode 1000/1000 PASS, 1인·2인 Play NOT RUN.

## 증상 (개발자 보고)
최종보스가 빠르게 달려오다가 버벅이며 뒤로 돌아간다. 네트워크 지연 탓으로 의심.

## 원인
1. **행동 규칙 (호스트에서도 보임, 코드로 확인)**
   - 다가가기(`FB_다가가기`, 8번)는 2.5m 안에 들어오면 간격 없이 바로 다음 행동을 고른다 (`BossAttackRules.TickAttack` 다가가기 분기).
   - 0~2.5m 구간에서 물러나기(`FB_M01`, 7번)는 가중치 25/100. 0.35초에 3m(초속 약 8.6m)를 이동하고, 앞뒤 0.15·0.17초는 멈춰 있다.
   - 물러나기 금지는 "직전도 물러나기"일 때뿐이라, 다가가기 → 물러나기 → 추적/돌진 → … 왕복이 생겼다.
2. **위치 보간 (클라이언트 화면, 설정 확인·영향은 추론)**
   - `PF_Enemy` NetworkTransform이 `LegacyLerp`였다. NGO 2.13.3 설명상 LegacyLerp는 버퍼 깊이에 실제 지연(TickLatency)을 쓰지 않아, Relay 지연이 흔들리면 멈칫했다 따라잡는다. 초속 8~10m 방향 전환(물러나기·돌진)에서 잘 보인다.

## 변경
| 파일 | 내용 |
|---|---|
| `Assets/Scripts/Combat/Core/FinalBossAttackRules.cs` | `PreSelect`에서 직전 행동이 다가가기인지 기록, `IsBlocked`가 그때 물러나기를 뺀다. 최종보스에만 적용(미니보스 규칙 그대로). |
| `Assets/Tests/EditMode/BossActionRulesTests.cs` | `FinalTickAttack_RightAfterApproach_DoesNotRetreat` — 다가가기 직후엔 물러나기 안 고름, 공격 한 번 뒤엔 다시 고를 수 있음. |
| `Assets/Prefabs/PF_Enemy.prefab` | NetworkTransform `PositionInterpolationType`·`RotationInterpolationType` 0(LegacyLerp) → 1(Lerp). 변형 프리팹·씬에 이 값 덮어쓰기 없음 → **모든 적**에 적용. |

물러나기의 거리·속도·가중치 데이터(`DA_Enemy_FinalBoss`)는 바꾸지 않았다.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 에러 | PASS — 재컴파일 후 Error 0건 |
| EditMode 전체 | PASS 1000/1000 (새 테스트 포함) |
| 1인 Play | NOT RUN |
| 2인 Play (Relay 지연) | NOT RUN |

## Play 체크리스트
- [ ] 호스트 화면: 보스가 뛰어와 멈춘 직후 곧바로 뒤로 튕기지 않는다 (공격을 한 번 한 뒤에는 물러날 수 있음).
- [ ] 클라이언트 화면: 추적·돌진·물러나기 중 보스가 멈칫하거나 뒤로 되돌아가는 끊김이 줄었다.
- [ ] 다른 적(몹·미니보스 1·2)도 클라이언트 화면에서 움직임이 이전보다 나쁘지 않다 (보간 변경이 모든 적에 적용됨).

## 남은 위험
- 보간 `Lerp`는 지연에 맞춰 버퍼를 늘리므로, 클라이언트에서 보이는 적 위치가 이전보다 조금 더 늦을 수 있다. 피해자 화면 판정 구조라 판정 불일치는 늘지 않지만, 체감은 2인 테스트로 확인해야 한다.
- 물러나기 자체(0.35초 3m)가 여전히 빠르다. 그래도 튕겨 보이면 `DA_Enemy_FinalBoss` 7번의 Active를 늘리는 데이터 조정만으로 고친다.
