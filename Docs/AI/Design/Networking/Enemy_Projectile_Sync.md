# 적 투사체 호스트 발사·각 피어 비행 (DEC-134, DEC-133 대체)

## 목적
적 투사체(최종보스 나비 P05·P06, 수련 보스 화살)의 발사는 호스트 한 곳에서 정해 피어마다 발 수·출발점이 같게 하고, 위치는 동기화하지 않는다. 프레임 끊김이나 전송 지연으로 늦게 나온 발은 시간상 있어야 할 위치에서 나타나게 한다.

## 이전 구조
- DEC-062·DEC-119·DEC-125: 모든 피어가 자기 공격 재생기로 직접 쏘고 유도했다. 판정 창(나비 0.1초) 안에 프레임이 한 번 돌지 않으면 그 발이 빠졌다 (Play 7회 중 2회).
- DEC-133 (2026-12-02, 1인·2인 Play PASS 뒤 대체됨): 호스트만 쏘고 운반 프리팹 `PF_Net_EnemyProjectile`(NetworkTransform)로 위치를 동기화했다. 개발자 지시로 위치 동기화를 걷어냈다 — 운반 프리팹·`NetworkEnemyProjectile.cs`는 삭제.

## 구조 (DEC-134)
| 역할 | 어디서 | 코드 |
|---|---|---|
| 발 시각 판단, 놓친 발 몰아 요청 + 늦은 시간 | 모든 피어의 재생기. 요청을 받는 것은 호스트뿐 | `Gameplay/Enemy/EnemyAttackPlayback.cs` `RequestDueProjectiles` (`FEnemyProjectileRequest.Late` = 경과 − 발 시작) |
| 발사 결정·전송 | 호스트 | `Networking/NetworkEnemy.Projectiles.cs:17` `ServerOnProjectileRequested` → `FireProjectileRpc` (`FEnemyProjectileFireMessage`) |
| 투사체 생성·앞당기기 | 모든 피어(호스트 포함) | `NetworkEnemy.Projectiles.cs:50` → `Projectile.Advance(늦은 시간)` (`Gameplay/Combat/Projectile.cs:128`) |
| 이동·유도·벽·수명 | 각 피어 | `Projectile.ComputeNext` (나비는 `ButterflyProjectile`) |
| 맞는 판정 | 맞는 사람 화면 | 각 피어의 투사체는 자기 플레이어 Hurtbox만 친다(`SetStrikeFilter`). 보고 경로 `FIncomingAttackReportMessage` 그대로 |
| 다른 화면 정리 | 호스트 | 관통이 아닌 투사체의 적중 보고를 받으면 `EndProjectileRpc(인스턴스)` (`NetworkEnemy.cs:354` → `NetworkEnemy.Projectiles.cs:83`) |

### 늦은 시간 계산
- 호스트: 쏴야 했던 서버 시각 = `ServerTime.Time − Late`.
- 받는 쪽: 지금 서버 시각 추정 = `LocalTime.Time − NetworkTimeSystem.LocalBufferSec` (NGO `NetworkTimeSystem.Sync`: 클라이언트 LocalTime = 실제 서버 시각 + 반 RTT 보정 + LocalBufferSec(1/틱레이트). 호스트는 버퍼 0). 늦은 시간 = 추정 − 쏴야 했던 시각, 0 미만이면 0.
- `Projectile.Advance`는 남은 수명까지만 앞당기고(Play 뒤 빠진 제한을 고침, `Advance_LongerThanLifetime_StopsAtLifetimeEnd`), 1/60초 조각마다 `ComputeNext` + Sweep(`Step`)을 돈다. 출발점 → 앞당긴 위치 사이의 벽에서 멈추고, 그 사이의 자기 플레이어는 맞는다. 나비 경로(이동 거리·흔들림)는 경과 시간으로 정해지므로 한 번에 앞당겨도 매 프레임 날린 것과 같은 자리다 (EditMode로 확인).
- 트레일은 앞당긴 위치부터 그려진다 (개발자 확인: 괜찮음).

### 전송량
- 발사 메시지 43바이트(타겟 없음) / 51바이트(타겟 있음) + RPC 헤더, 발마다 1회. P06 = 3회. 끝 메시지 4바이트 + 헤더(관통 아닌 투사체 적중 시).
- DEC-133의 운반체 위치 갱신(30Hz × 비행 시간)이 없어진다. 실측은 NOT RUN (필드 합 계산값).

## 변경 파일 (2026-12-04)
- `Assets/Scripts/Gameplay/Combat/Projectile.cs`: 따라가기 모드(`BeginDriven`·`DriveTo`·`EndAt`) 삭제, `Advance` 추가(`:128`), 이동 한 조각 `MoveBy`(`:166`)
- `Assets/Scripts/Gameplay/Enemy/FEnemyProjectileRequest.cs`·`EnemyAttackPlayback.cs`: 요청에 `Late`
- `Assets/Scripts/Networking/NetworkEnemy.Projectiles.cs`: 발사·끝 RPC, 피어별 투사체 목록으로 다시 씀
- `Assets/Scripts/Networking/FEnemyProjectileFireMessage.cs` (새 파일)
- 삭제: `Assets/Scripts/Networking/NetworkEnemyProjectile.cs`, `Assets/Prefabs/Weapons/PF_Net_EnemyProjectile.prefab` (+`.meta`), `Assets/DefaultNetworkPrefabs.asset`의 등록 줄 → 이 파일은 체크인된 내용과 같아졌다
- 테스트: `ProjectileAdvanceTests.cs` (새 파일), `EnemyAttackPlaybackTests.cs` (`Late` 검사), `EnemyProjectileNetworkTests.cs` (운반체 검사 삭제, "투사체 프리팹에 NetworkObject 없음" 유지)

## 검증 (2026-12-04)
| 항목 | 상태 |
|---|---|
| 컴파일 | PASS (콘솔 Error 0) |
| EditMode 전체 | PASS 928/928 (Play 뒤 수명 제한·`Update` 조각 나누기 수정 포함) |
| 몰아 쏘기 + 늦은 시간(0.4 → 1.0초: 0.5·0.1초, 3.0초: 1.7초) | PASS |
| `Advance` 직선 0.5초 = 5m, 수명(5초)보다 길게 앞당기면 50m에서 끝 | PASS |
| `Advance` 구간 사이 플레이어(3m)를 0 → 5m 앞당기며 맞힘 | PASS |
| 나비 0.6초 한 번 vs 0.1초 × 6번 위치 차 < 1cm | PASS |
| 플레이어를 유도하는 나비를 0.95초 한 번에 날려도 맞힘 (`Fly` 조각 나누기) | PASS |
| 1인 호스트 Play | PASS (아래). 비행 중 끊김 빗나감은 Play 뒤 고치고 재확인 PASS |
| 2인 MPPM Play | PASS (아래), 게스트 콘솔 전송 경고 1건 |

## Play 확인 (2026-12-04, 개발자 승인 1회 "AI가 Play 실행")
`LV_DEV_Gyeongbokgung`. 국무를 (-8, 248)에 고정하고 자연 공격은 멈췄다. `OnAttackRequested`로 P05·P06을 실행했다. 맞는 쪽 플레이어는 (-8, 241)에서 국무를 보고, 입력은 `Combat.Tick`에 직접 넣었다. 에디터는 약 90fps.

**1인 호스트**
| 시험 | 결과 |
|---|---|
| P06 가드 유지 | 1차: `Guarded` 100 → 53.8 → 7.6, 셋째 발은 판정 없이 z 244.8에서 끝 (내 조회 호출이 비행 중 에디터를 멈춤 — 아래 "프레임 중간 끊김"). 재시험: `Guarded` ×2 + 셋째 발 가드 브레이크(HP 80.7 → 61.4) — PASS |
| P05 패링 | `Parried` 95 → 100 — PASS |
| P06 첫 발 패링 + 누르고 있기 | `Parried`, `Guarded`, `Guarded` — PASS |
| 벽 (플레이어를 근정전 벽 너머 z 258에) | 3발 모두 판정 없음, 벽 앞 z 255.4~255.9에서 끝, 남은 투사체 0 — PASS |
| 발사 직전 끊김 (둘째 발 시작 0.05초 전 0.35초 멈춤) | 둘째 발이 출발점보다 앞(z 247.10, 평소 247.51)에서 나타나 늦은 만큼 앞당겨짐. 3발 모두 판정(`Guarded` ×2 → 가드 브레이크 HP 80.7) — PASS |
| (우연) 조회 호출로 셋째 발 발사가 약 0.3초 늦음 | z 247.0에서 나타나 원래 시각대로 도착해 가드 브레이크 — PASS |
| 비행 중 끊김 (셋째 발 0.55초 비행 중 0.35초 멈춤) | 판정 없이 z 245.0 → 236.3으로 넘어가 끝 — **FAIL(기존 동작)**. 한 프레임 0.33초를 직선 한 번으로 Sweep해 휘는 경로가 플레이어를 감싸 도는 부분을 지나쳤다(직선은 플레이어 옆 약 1m). `Advance`가 아니라 기존 `Update`의 한 프레임 한 Sweep 문제 |

**수정 뒤 재확인 (2026-12-04, 개발자 승인 1회 "AI가 Play 실행", 1인 호스트)** — `Update` 1/60초 조각 나누기 뒤
| 시험 | 결과 |
|---|---|
| P06 가드 유지 | `Guarded` 100 → 53.8 → 7.6 → 가드 브레이크(HP 100 → 80.7) — PASS |
| 셋째 발 비행 0.55초에 0.35초 멈춤 | 멈춘 다음 프레임 안에서 셋째 발이 판정됨 → 가드 브레이크(HP 80.7 → 61.4). 수정 전에는 판정 없이 지나쳤다 — PASS |
| 플레이어 활 (같은 `Projectile`) | 0.8 충전 발사 `v=39.6`, 국무 적중 `HIT Ranged ch=80`. 발사 직후 0.35초 멈춤에도 적중. 국무 HP 14000 → 13802.1 — PASS |
| 콘솔 | Error 0 |

**2인 MPPM (호스트 + Player 2 게스트)**: 호스트는 (-14, 248), 보스 타겟을 게스트로 고정.
| 시험 | 결과 |
|---|---|
| 게스트 P06 (첫 발 패링 + 누르고 있기) | 게스트 화면 3발 생성, `Parried`(95 → 100), `Guarded`(100 → 53.8), `Guarded`(53.8 → 7.6) — PASS |
| 게스트 P05 (가드 없음) | `Hit`, 호스트가 게스트 HP 100 → 57.1 — PASS |
| 호스트 화면 (`EndProjectileRpc`) | 게스트를 맞힌 P06 3발의 호스트 쪽 투사체가 게스트 위치 z 241.1~241.5, 나이 0.73~0.74초에 끝남(수명 1초 전) — 보고로 끝남 확인, PASS. P05(관통)는 계속 날아 수명 끝 z 235.2에서 끝 — 의도대로 |
| 도착 시각 | 게스트 화면에서 나타나서 판정까지 0.72초, 호스트 쪽 같은 발의 나이 0.74초 — 지연 보정이 맞음. 게스트 늦은 시간 값 자체는 직접 재지 않았다 |
| 콘솔 | 호스트 Error 0. 게스트 "Receive queue is full ... (128)" 1건 — 운반체가 없어도 나므로 DEC-133 운반체와 관계없다. 원인 미확인(이전 2인 테스트에도 있음) |

## Play 체크리스트
1. ~~1인 가드·패링·벽·발사 직전 끊김~~ PASS.
2. ~~2인 발 수·판정·HP·호스트 쪽 끝 RPC~~ PASS. 호스트가 맞을 때 게스트 화면 쪽 끝은 NOT RUN.
3. ~~비행 중 끊김 빗나감~~ 고침, Play 재확인 PASS.
4. 실제 원격(Relay) 지연에서 게스트 늦은 시간이 반 RTT 정도인가 — NOT RUN (MPPM은 같은 PC).
5. 수련 보스 화살 — NOT RUN.

## 미해결 위험
- (해결, 2026-12-04) 비행 중 큰 끊김에 휘는 투사체가 빗나가던 문제: `Update`도 `Advance`와 같은 `Fly`로 1/60초 조각마다 이동·Sweep한다(`Projectile.cs:161`). 플레이어 화살(같은 `Projectile`)도 48fps 아래에서는 프레임당 Sweep이 2번 이상이 되고, 낮은 프레임에서 포물선을 더 정확히 따른다. 수정 뒤 Play 재확인 PASS (아래 "수정 뒤 재확인").
- 화면마다 각자 계산하므로 유도 경로가 피어마다 조금 다르다 (DEC-125 때와 같은 수준). 판정은 맞는 사람 화면 기준이다.
- 늦은 시간이 길면(큰 끊김·지연) 앞당긴 구간에서 반응할 틈 없이 맞을 수 있다 — 개발자 지시대로 맞는 판정까지 한다.
- 투사체가 만들어진 프레임에는 `Update`도 한 번 돌아 한 프레임(약 16ms)만큼 앞선다. 바로잡지 않았다.
- 클라이언트의 지금 서버 시각 추정은 NGO 시간 동기 주기와 보정 속도에 따라 수십 ms 오차가 날 수 있다. Play로 재지 않았다.
- shortcut: 원거리 넋(BossSpirit)은 요청을 받는 곳이 없어 쏘지 않는다. 지금 넋 공격은 모두 근접이다. 원거리 넋이 생기면 넋의 보고 주체(`ReportOwner`) 쪽에서 요청을 받게 한다.
