# 최종보스 10단계 — 불꽃 나비 투사체·초승달 경로·Projectile 상속 (DEC-119)

## 목적
국무의 원거리 1(P05, 관통)·원거리 2(P06, 세 발)를 컨셉 그림의 부채 끝 불꽃 나비로 바꾼다. 일직선이 아니라 팔랑이며 초승달(다이애나 Q)처럼 휘어 타겟 거리에서 조준선으로 돌아온다. 반짝이는 소리가 나비를 따라간다.

## 기존 동작
- P05·P06 모두 `PF_Projectile_FB_Earth`(황토 발광 구), 직선 20m/s × 1초.
- `Projectile`은 `sealed`, 이동은 직선+중력 고정. 끝나면 오브젝트를 바로 지우고 `TrailRenderer`만 떼어 냈다 — 파티클은 그 순간 사라졌다.

## 구조
| 책임 | 위치 |
|---|---|
| 판정(SphereCast·관통)·트레일·수명·`Lingering` 떼어 내기 | `Projectile` (기반, `Assets/Scripts/Gameplay/Combat/Projectile.cs:23`) |
| 이동 계산 지점 (기본 = 직선+중력) | `Projectile.ComputeNext` `:94`, 호출 `:121` |
| 하위 클래스 진입점 | `OnLaunched` `:85`, `SetTargetDistance` `:90` (기반은 아무것도 안 함) |
| 끝날 때 남는 연출 | `ReleaseLingering` `:274` — 자식을 떼어 방출만 멈추고, 가장 긴 입자 수명·남은 소리 길이 뒤에 지움 |
| 초승달+팔랑임 이동 | `ButterflyProjectile` (`Assets/Scripts/Gameplay/Combat/ButterflyProjectile.cs`) |
| 경로 수식 (순수 C#) | `ProjectileArcPath` (`Assets/Scripts/Combat/Core/ProjectileArcPath.cs`) |
| 경로 수치 | `ProjectileFlightData` → `Assets/Data/Combat/DA_ProjectileFlight_FB_Butterfly(Large).asset` |

새 투사체 종류 = `Projectile` 파생 클래스 하나(이동만 재정의) + 프리팹 + 필요하면 수치 데이터. 같은 종류의 새 투사체는 프리팹·데이터만 추가한다.

## 경로
- 조준선 거리 `s = 사거리 × (r·u + (1−r)·uᵖ)`, `u = 경과 / 수명`, `r = StartSpeedRatio`, `p = AccelerationPower` (2026-12-02 추가, 개발자 "처음에 느리고 시간 갈수록 빨라지는 거" — ease-in → 같은 날 "여전히 빨라 … 가속도 붙어서 올수록 빨라지게"로 p 추가). 시작 속도 = 평균 × r, 끝 = 평균 × (r + (1−r)·p). p = 2는 일정 가속, p ≥ 3은 갈수록 가속도가 커진다. 사거리·수명은 그대로. `ProjectileArcPath.EasedDistance` (`Assets/Scripts/Combat/Core/ProjectileArcPath.cs:28`), 사용 `ButterflyProjectile.cs:53`. 경로 모양은 거리 기준이라 그대로이고 지나가는 시간만 바뀐다. r = 1이면 등속(필드 기본값).
- 옆 거리 = `휘는 폭 × sin(π s / L)` (s ≤ L), 그 뒤엔 끝 접선(`−휘는 폭 × π / L`)을 따라 반대쪽 사선.
- `L`(수렴 거리) = 발사 순간 타겟 수평 거리, [하한, 사거리 × `MaxConvergeRatio`]로 자름. 거리를 모르면(0) `DefaultConvergeDistance`.
- 팔랑임: 위아래 `A sin(2πft)`, 좌우 `0.5A sin(1.7 × 2πft)`. 무작위 없음 — 모든 피어에서 같은 경로.
- 휘는 쪽: 인스턴스 ID 짝수 = 오른쪽, 홀수 = 왼쪽. P06 세 발은 ID가 연속이라 좌우로 번갈아 나간다.
- 회전은 기반이 이동 방향으로 맞춘다(기존 코드 그대로).

## 네트워크 (데이터 흐름)
호스트 `OnAttackRequested`가 `ServerCurrentTarget`까지 수평 거리를 재서 `PlayAttackRpc(AttackIndex, InstanceId, TargetDistance)`로 보낸다 (`Assets/Scripts/Networking/NetworkEnemy.cs:274`~`:281`). 각 피어의 `EnemyAttackPlayback.Play`가 저장(`:52`)했다가 발사 때 `SetTargetDistance`로 넘긴다(`:165`). 전송량 +4바이트/공격 시작. 넋(`BossSpirit`)은 거리를 넘기지 않아 기본값을 쓴다.

## 임시값 (DEC-101 임시 — Play에서 손맛 보고 조정)
| 항목 | P06 `DA_ProjectileFlight_FB_Butterfly` | P05 `DA_ProjectileFlight_FB_ButterflyLarge` |
|---|---|---|
| 휘는 폭 | 1.5m | 2.0m |
| 팔랑임 폭 / 빈도 | 0.25m / 3Hz | 0.2m / 2.5Hz |
| 기본 수렴 거리 / 하한 / 상한 비율 | 7m / 3m / 0.8 | 7m / 3m / 0.8 |
| 시작 속도 비율 r / 가속 지수 p (시작 → 끝 속도) | 0.05 / 4 (1 → 77 m/s) | 0.05 / 4 (1 → 77 m/s) |
| 도달 시간 4m / 7m / 10m (계산, 발사 지점 기준) | 약 0.62 / 0.74 / 0.82초 (이전 r 0.1·p 3: 0.51 / 0.66 / 0.76, r 0.4·p 2: 0.31 / 0.47 / 0.60, 등속: 0.17 / 0.33 / 0.48) | 같음 |
| 이펙트 배율 | 1 | 1.5 (나비 크기·개수·꼬리 밀도) |

속도·수명·판정 반지름은 기존 데이터 그대로(20m/s × 1초, 0.4 / 0.6).

## 아트·소리 (전부 임시 아트)
| 에셋 | 내용 |
|---|---|
| `Assets/Art/VFX/FinalBoss/Textures/T_FX_FB_Butterfly_01.png` | 256px, 타원 날개 4장 + 몸통을 코드로 그린 회색조 나비(가장자리 밝음·결·바깥 번짐). 파티클 색으로 물든다 |
| `M_FX_FB_Butterfly.mat` | URP Particles Unlit, 알파 블렌드, 위 텍스처 |
| `M_FX_FB_ButterflyGlow.mat` | URP Particles Unlit, 가산(기존 `M_FX_FinalBoss_Particle` 복사) |
| `Assets/Prefabs/Weapons/PF_Projectile_FB_Butterfly(Large).prefab` | `ButterflyProjectile`(StickSeconds 0, `Lingering` = FX) + FX: 중심 나비(로컬, 4/6마리, 노이즈) · 꼬리 나비(월드, 거리당 방출) · 불티(가산) · 발광 · AudioSource |
| 날갯짓 | 텍스처 한 장의 가로 크기 곡선(1 ↔ 0.25, 수명 동안 9번)을 두 위상 곡선 사이 무작위로 |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_ButterflyShimmer.wav` | VARCO 후보 4개 중 가장 밝고(영교차율 19k/s) 빨리 올라오는 4번을 0.1~1.6초로 자르고 0.4초 페이드. 후보 `Audio_Candidates/FB_ButterflyShimmer_1~4.wav`, fileId는 `fileIds.txt` |
| 소리 재생 | 3D, 볼륨 0.45, 3~35m 로그 감쇠, 도플러 0, 시작 시 재생. 끝나면 FX와 함께 떼어져 끝까지 재생 |
| 덤 | `FX_FB_Butterfly`·`FX_FB_ButterflyBurst`(전투 중·사망 나비)도 나비 머티리얼 + 크기 0.15~0.3 + 날갯짓 |

`PF_Projectile_FB_Earth`는 이제 아무 데이터도 참조하지 않지만 지우지 않았다(삭제는 승인 사항).

## 검증 (2026-12-02)
| 항목 | 결과 |
|---|---|
| 컴파일 (콘솔 Error) | PASS (0) |
| EditMode 전체 822 | 820 PASS / 2 FAIL — 실패 2건은 이번 변경과 무관한 기존 데이터(`EnemyFeedbackTests.MiniBoss01Feedback_AttackCueCount_MatchesCombatData`, `FinalBossDataTests.ActionClips_StayNearGround`). 두 테스트가 읽는 미니보스 1 연출 데이터·연격2 클립은 이번에 건드리지 않았다(변경 전 기준 실행은 하지 않음) |
| 신규 `ProjectileArcPathTests` 6개 (출발·수렴점 0, 수렴 뒤 반대쪽 연속, 좌우 대칭, 흔들림 상한, 결정성, 수렴 거리 자르기·기본값) | PASS |
| 신규 `ButterflyProjectileDataTests` 2개 (P05·P06 → `ButterflyProjectile` + Flight + Lingering 자식, 충돌체 없음) | PASS |
| 편집 모드 파티클 시뮬레이션 스크린샷 (저장 안 한 임시 씬, 0.45초 비행) | 중심 나비 + 꼬리 나비 줄기 + 불티 확인 |
| Play Mode 1인 (아래 표) | PASS — 소리 클립 누락 1건 발견·수정. 가속(ease-in) 추가 전 측정 |
| Play Mode 1인, 가속 추가 뒤 (아래 "가속 Play 확인", r 0.4·p 2 기준) | PASS |
| 가속 강화 r 0.1·p 3 (2026-12-02): 컴파일·EditMode 826 | Error 0, 824 PASS / 2 FAIL(기존 2건). `EasedDistance` 테스트 갱신(두 설정의 사거리·시작/끝 속도, p 3에서 가속도 증가, r=1 등속) PASS |
| Play Mode 1인, r 0.1·p 3 (아래 "가속 강화 Play 확인") | PASS |
| B안 r 0.05·p 4 (2026-12-02, 개발자 "지금도 빨라 B안으로") | 데이터 값만 변경. 관련 EditMode 12개 PASS. **Play NOT RUN** |
| 가속 추가 (2026-12-02): 컴파일·EditMode 824 | Error 0, 822 PASS / 2 FAIL(위와 같은 기존 2건). 신규 `EasedDistance` 테스트 2개(사거리 유지·시작/끝 속도 0.4/1.6배, r=1 등속) PASS |
| 2인 (두 화면 경로 일치) | NOT RUN |

## Play 확인 (2026-12-02, 개발자 승인 1회 "AI가 실행")
`LV_DEV_Gyeongbokgung` 1인 호스트, 입력 없음. 등장 시네마틱이 끝난 뒤 보스 자연 공격을 멈추고(`NextAttackTime` 무한) 국무를 (-8, 248)에 고정한 채 `NetworkEnemy.OnAttackRequested`로 P05·P06을 하나씩 실행했다. 매 프레임 투사체 위치(국무 기준)·플레이어 HP·떼어 낸 FX·AudioSource 상태를 기록했다. 좌표는 (옆, 높이, 앞).

| 시험 | 결과 |
|---|---|
| P06 7m (+Z) | 3발 모두 맞음 (23.1 × 3). 명중 지점 옆 거리 −0.78 / +0.76 / −0.79 — 좌우 번갈아 |
| P06 4m (+Z) | 3발 모두 맞음. 옆 +0.95 / −0.80 / +0.97 |
| P06 10m (+Z) | **무효** — 플레이어가 근정전 건물 충돌체(`GJJ_Geunjeongjeon`, z≈256.3) 너머라 직선이어도 막히는 자리. 나비는 벽에서 끝나고 FX가 떼어져 사라짐(벽 정지 경로 확인으로만 씀) |
| P06 10m (−Z, 트인 곳) | 3발 모두 맞음. 최대 옆 1.6m(5m 지점), 명중 지점 옆 ±0.7 |
| P05 9m (−Z) | 맞음 (42.9). 최대 옆 +2.0m(5.5m), 9.6m에서 조준선 통과, 20m 끝에서 옆 −6.9m (사선 이탈) |
| 끝난 뒤 잔상 | 명중·벽·수명 끝 모두 FX가 떼어져 약 1.2초 뒤 지워짐, 그동안 나비가 남아 흩어짐 |
| 소리 | **처음엔 안 남** — 프리팹 AudioSource 클립이 비어 있었다(wav를 쓰고 임포트 전에 프리팹을 만들어 참조가 null). 두 프리팹에 클립을 다시 넣은 뒤 비행 중 재생 → 떼어진 뒤 1.5초 끝까지 재생 확인. 재발 방지로 `ButterflyProjectileDataTests`에 AudioSource 클립 검사 추가 |
| 기반 클래스 회귀 (화살) | `PF_Projectile_Arrow`를 직접 발사 → 중력으로 떨어지며 직선 비행, 벽에 꽂혀 3초 유지 후 삭제 (기존과 같은 계산 순서) |
| 콘솔 Error / 종료 후 씬 | 0 / 세 씬 모두 변경 없음 |

- 청취 품질(밝기·크기·P06 방울과 겹침)은 AI가 판단할 수 없어 NOT RUN.

## 가속 Play 확인 (2026-12-02, 개발자 승인 1회 "AI가 실행")
같은 씬·방법, 국무 (-8, 248) −Z 고정, 3.5초 간격 자동 발사. 비행 시간 = 투사체 첫 프레임 → 명중(끝) 프레임.

| 시험 | 명중 | 비행 시간 (가속 뒤) | 가속 전 (위 측정) |
|---|---|---|---|
| P06 4m | 3/3 | 0.28~0.29초 | 약 0.15초 |
| P06 7m | 3/3 | 0.45초 | 약 0.29초 |
| P06 10m | 3/3 | 0.58초 | 약 0.41초 |
| P05 9m | 1/1 (42.9) | 명중까지 0.55초, 20m 끝까지 0.97초 | 명중까지 0.39초 |

- 사거리 유지: P05가 수명 끝에 20m(−19.54) 도달 — 계산과 같음.
- 계산(발사 지점 기준 도달 0.31 / 0.47 / 0.60초)보다 조금 짧은 것은 몸 반지름+투사체 반지름만큼 앞에서 맞기 때문이다.
- 전투 시작 직후 국무가 자연 공격(P06)을 한 번 냈다 — 정지 장치가 전투 시작 뒤부터 걸려서. 측정에서 뺐다.
- 출발 구간 꼬리 나비 밀도(보기)는 화면으로 확인하지 않았다 — NOT RUN.
- 콘솔 Error 0, 종료 후 세 씬 변경 없음.

## 가속 강화 Play 확인 (r 0.1·p 3, 2026-12-02, 개발자 승인 1회 "AI가 실행")
같은 방법. 시네마틱 뒤 자동 재진입 → 전투 시작 4초 뒤부터 3.5초 간격 자동 발사(이번엔 전투 시작 직후 자연 공격 없음).

| 시험 | 명중 | 비행 시간 | 직전 (r 0.4·p 2) |
|---|---|---|---|
| P06 4m | 3/3 | 0.49~0.50초 | 0.29초 |
| P06 7m | 3/3 | 0.63~0.64초 | 0.45초 |
| P06 10m | 3/3 | 0.73~0.74초 | 0.58초 |
| P05 9m | 1/1 (42.9) | 명중 약 0.71초, 20m 끝까지 0.98초 | 0.55초 |

- 느린 출발 확인: 발사 뒤 0.17초 동안 약 0.4m, 0.33초에 약 1.3m만 나아가고, 그 뒤 급가속(P05 0.73→0.85초 사이 4.3m, 0.85→0.97초 사이 5.5m).
- 사거리 유지: P05 수명 끝 −19.32m.
- 콘솔 Error 0, 종료 후 세 씬 변경 없음. 출발 구간 꼬리 나비 밀도(보기)는 NOT RUN.
- 수렴 거리는 국무 중심부터 잰 거리인데 경로는 발사 지점(앞 0.6m)부터 재서, 실제 수렴점이 타겟보다 0.6m 뒤다. 시험한 모든 거리에서 맞았으므로 고치지 않았다(고치려면 `EnemyAttackPlayback`에서 발사 지점 앞 거리만큼 빼면 된다).

## Play 체크리스트
1. P06: 세 발이 좌우로 번갈아 휘고, 가만히 서 있으면 맞는다(4m·7m·10m).
2. P05: 큰 나비 줄기가 휘어 관통하고, 기둥에 막히면 나비 잔상이 남아 흩어진다.
3. 명중·수명 끝에 나비가 뚝 끊기지 않고 1초 안쪽으로 사라진다. 소리도 끊기지 않는다.
4. 반짝임 소리 크기 — P06 방울 ×3과 겹쳐 시끄럽지 않은가.
5. 플레이어 활: 화살이 기존처럼 날고 벽에 3초 꽂힌다(기반 클래스 회귀).
6. 2인: 클라이언트 화면의 나비 경로가 호스트와 같다.

## 미해결 위험
- P06은 공격 시작 순간 거리 하나만 보낸다. 세 발 사이에 타겟이 크게 움직이면 2·3발째 수렴점이 어긋난다 — 보스가 발마다 방향은 다시 맞춘다.
- 수렴 뒤 사선 구간이 옆에 있던 다른 플레이어를 칠 수 있다(협동 규칙 영향, Play에서 확인).
- 텍스처는 코드로 그린 실루엣이라 정면 그림의 디테일(무늬·불꽃 가장자리)이 없다 — 정식본은 나비 플립북.
