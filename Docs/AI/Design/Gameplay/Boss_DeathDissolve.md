---
id: DESIGN-GAMEPLAY-BOSS-DEATH-DISSOLVE
area: gameplay
type: feature
status: implemented (컴파일 Error 0, EditMode 새 테스트 12/12 PASS 2026-12-12, Play 1인·2인 NOT RUN)
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/DeathDissolveRules.cs
  - Assets/Scripts/Combat/Data/BossDeathDissolveData.cs
  - Assets/Scripts/Gameplay/Enemy/BossDeathDissolve.cs
  - Assets/Scripts/Gameplay/Enemy/DeathDissolveSampler.cs
  - Assets/Scripts/Networking/NetworkEnemy.cs
  - Assets/Scripts/Networking/NetworkEnemy.Presentation.cs
  - Assets/Art/Shaders/Character/SH_CH_LitDissolve.shader
  - Assets/Art/Shaders/Character/SH_CH_DissolveCommon.hlsl
  - Assets/Tests/EditMode/BossDeathDissolveTests.cs
related_decisions: [DEC-195, DEC-089, DEC-078, DEC-027]
last_verified: 2026-12-12
read_when:
  - "보스 사망 때 몸이 입자로 분해되는 연출의 시점·색·입자 수를 바꿀 때"
  - "새 보스에 사망 분해를 붙일 때"
  - "분해 셰이더를 고치거나 URP 버전을 올릴 때"
---

# 보스 사망 입자 분해

## 1. 목적
보스(미니보스 1·2, 최종보스)가 죽으면 몸 모양을 유지한 채 표면에서 작은 빛 입자가 떨어져 나오며 아래에서 위로 사라진다. 폭발·연기·단순 페이드가 아니라 "몸 모양을 가진 입자 분해"가 핵심이다 (개발자 요청 2026-12-12, DEC-195).

## 2. 기존 동작
- 보스는 사망 클립 뒤 시체가 그대로 남았다. 시체 숨김(`ServerTickMobCorpse`)은 몹 전용이다.
- 미니보스 1 막타 순간(`FinisherImpact` 큐)에 임시 입자 `PF_FX_Temp_Death`(90개, 지름 12~30cm, 폭발형)가 붙어 있었다 — 2026-12-12 개발자 결정으로 연결을 비웠다(프리팹 파일은 남김). 미니보스 2·최종보스에는 원래 없다.
- 보스 몸 머티리얼은 모두 기본 `Universal Render Pipeline/Lit`이라 몸을 잘라낼 수단이 없었다.

## 3. 동작 (구현됨)
| 순서 | 일 | 어디서 |
|---|---|---|
| 사망 | 각 피어가 동기화된 `Dead` 상태를 받으면 대기 시작 | `NetworkEnemy.ApplyStateVisuals` → `BossDeathDissolve.SetDead(true)` |
| 대기 | 막타 컷씬이 돌면 끝날 때까지, 없으면 `StartDelaySeconds`만큼 기다린다 | `BossDeathDissolve.IsStartDue` |
| 시작 | 애니메이터를 멈춰 자세 고정 → 켜져 있는 몸 렌더러의 머티리얼을 분해 셰이더 사본으로 교체 → 메시를 구워 표면 점 추출 → 입자 재생 준비 → `StartCue` | `BossDeathDissolve.Begin` |
| 진행 | 경계가 아래에서 위로 올라가며 몸을 자르고, 경계가 지나간 표면 점에서 입자를 하나씩 낸다 | `BossDeathDissolve.Update`, `DeathDissolveRules` |
| 끝 | 보스 아래 렌더러를 모두 끈다. 남은 입자는 수명대로 흩어진다 | `BossDeathDissolve.HideAllRenderers` |
| 리셋 | 상태가 `Dead`가 아니게 되면 머티리얼·렌더러·애니메이터 속도·멈춘 입자를 되돌린다 | `BossDeathDissolve.Restore` |

- **몸과 입자가 같은 자리에서 맞는 이유**: 진행 순서 값(키) = 높이(0~1) × (1 − 노이즈 비율) + 노이즈 × 노이즈 비율. 셰이더(`ExoDissolveNoise`)와 C#(`DeathDissolveRules.SmoothNoise`)이 같은 사인 조합 식을 쓴다. 식이 달라지면 `NoiseFormula_MatchesShaderConstants`가 실패한다.
- **실루엣 유지 + 바깥으로 흩어짐** (2026-12-12 수정, 개발자 Play 지적 "안으로 흩어지는 느낌"): 출발 방향 = 표면 법선과 "몸 중심축에서 바깥으로 향하는 수평 방향"을 `OutwardBias`(0.6)로 섞은 것. 섞은 뒤에도 안쪽을 향하면 바깥으로 뒤집는다(`DeathDissolveSampler.GetOutwardDirection`). 처음 속도 0.15~0.45 m/s. 프리팹의 속도 배율 곡선이 수명 처음 12% 동안 0.15 → 1로 올라, 몸이 사라진 자리에 점 윤곽이 잠깐 남은 뒤 바깥·위로 퍼진다.
  - 수정 전 측정(프리팹 기본 자세): 몸 중심 쪽으로 출발하는 점 미니보스 1 34.3% · 미니보스 2 34.2% · 최종보스 25.8%, 평균 바깥 성분 0.25 · 0.19 · 0.37. 수정 후: 0% · 0% · 0%, 0.89 · 0.88 · 0.91 (`BossSurfacePoints_NeverStartTowardBodyAxis`가 검사).
- **경계 모습**: 경계 띠(폭 `EdgeWidth`)는 보스별 색으로 빛나고, 화면 픽셀 무늬로 듬성듬성 잘려 알갱이처럼 보인다(`EdgeGrain`).
- **대상 렌더러**: 켜져 있는 `SkinnedMeshRenderer`·`MeshRenderer` 중 머티리얼 셰이더가 `ReplaceShaders`에 있는 것만 분해한다. 나머지 렌더러(궤적 등)는 시작 때 끄고, 방출 중인 입자 시스템은 방출만 멈춘다.
- **늦은 접속**: 이미 죽은 보스를 받은 피어는 `CompleteImmediately`로 분해 없이 사라진 상태가 된다 (`NetworkEnemy.cs:112`).
- 네트워크 메시지 추가 없음.

## 4. 조절 위치 (`Assets/Data/Feedback/DA_BossDeathDissolve_*`)
| 값 | 미니보스 1 | 미니보스 2 | 최종보스 |
|---|---|---|---|
| `StartDelaySeconds` (컷씬 없을 때) | 2.0 | 0.95 (사망 클립 0.93초) | 1.5 |
| `bWaitForFinisher` / `AfterFinisherDelaySeconds` | 켬 / 0 (컷씬 끝 = 시작) | 켬 (컷씬 없음) | 켬 (컷씬 없음) |
| `DurationSeconds` | 3.5 | 3.5 | 3.0 |
| 강조·경계색 | 옅은 옥색 | 묵은 황 #9C8240 | 붉은빛 |

공통: 바탕색 바랜 흰빛 #D9D2C3(HDR 1.6배), 강조 입자 비율 30%, `NoiseWeight` 0.3, `NoiseScale` 1.6, `EdgeWidth` 0.08, `EdgeGrain` 0.85, 표면 1㎡당 900개, 총 6,000개·동시 4,000개 상한, 지름 1.2~3.5cm, 수명 1.4~2.6초, 바깥 섞기 `OutwardBias` 0.6, 처음 바깥 속도 0.15~0.45 m/s.
입자의 움직임(상승 곡선·흩어짐 세기·알파·크기 변화)은 `Assets/VFX/Enemy/PF_FX_BossDeathDissolve.prefab` 모듈에서 고친다.

## 5. 새 보스에 붙이기 (코드 수정 없음)
1. `DA_BossDeathDissolve_*`를 복제해 시점·색을 바꾼다.
2. 보스 프리팹 루트에 `BossDeathDissolve`를 붙이고 `Data`를 연결한다 (`Finisher`·`AnimatorDriver`·`Feedback`은 같은 오브젝트에서 자동으로 찾는다. 막타 컷씬이 있으면 `Finisher`를 연결).
3. 몸 머티리얼이 URP Lit이 아니면 그 셰이더를 `ReplaceShaders`에 넣는다 — 단, 속성 이름이 URP Lit과 같아야 값이 복사된다.
4. `BossDeathDissolveTests`의 `BossPrefabPaths`에 프리팹 경로를 넣는다.

## 6. 셰이더
- `SH_CH_LitDissolve.shader` (`ProjectEXO/Character/Lit Dissolve`): URP 17.3 Lit의 속성·ForwardLit 패스 복사본. 프래그먼트만 감싸(`SH_CH_LitDissolveForward.hlsl`) 경계 아래를 자르고 경계 빛을 더한다. 속성 이름이 Lit과 같아 `Material.CopyPropertiesFromMaterial`로 원본 값·키워드가 그대로 넘어온다.
- 그림자·깊이·깊이+노멀 패스는 URP 것에 월드 좌표가 없어 직접 썼다 (`SH_CH_LitDissolveDepth.hlsl`). 그림자도 같이 잘린다.
- 분해 값은 전역 셰이더 값 `_ExoDissolveOrigin`·`_ExoDissolveParams`·`_ExoDissolveEdgeColor`. 머티리얼 값이 아니라서 SRP 배처 묶음이 유지되고 매 프레임 호출 3번으로 끝난다.
- 한계(`shortcut:`): 보스 둘이 동시에 분해되면 값이 겹친다 / GBuffer·Meta·2D·모션 벡터 패스 없음(PC 렌더러 Forward+ 전제) / URP를 올리면 Lit 원본과 다시 맞춰야 한다.

## 7. 성능
- 평소 비용 0: 컴포넌트는 꺼져 있고(`enabled = false`), 분해 머티리얼·입자 오브젝트는 사망 때 처음 만든다.
- 사망 때 1회 비용 — 표면 점 추출 (EditMode 벤치마크 `Benchmark_SampleBossSurface`, 에디터, 프리팹 기본 자세, 5회 중 첫 회 제외 최솟값):

| 보스 | 삼각형 | 표면적 | 입자 점 | 시간 | 두 번째 실행 할당 |
|---|---|---|---|---|---|
| 미니보스 1 | 63,923 | 4.67 ㎡ | 4,181 | 9.94 ms | 0 B |
| 미니보스 2 | 79,918 | 8.21 ㎡ | 6,000 | 12.69 ms | 0 B |
| 최종보스 | 62,502 | 12.22 ㎡ | 5,990 | 10.89 ms | 0 B |

  2026-12-12 방향 보정 뒤 같은 벤치마크는 15.3~17.5 / 21.8~21.9 / 16.8~18.4 ms로 나왔다. 방향 계산만 따로 재면 6,000회 0.94 ms라서 나머지 차이는 측정 시점의 에디터 상태 차이로 본다(추정, 분리 측정 안 함).
  첫 실행은 정점·점 버퍼를 한 번 할당한다(보스당 수 MB, 측정 안 함). 새 기능이라 "전" 값은 없다(이전에는 이 처리가 없었음).
- 진행 중: 입자 그리기 1회(가산 혼합, 32px 텍스처), 충돌·조명·그림자 없음, 입자 노이즈 품질 Medium·1옥타브. 프레임당 방출은 평균 30개 안팎(6,000개 ÷ 3.5초 ÷ 60fps).
- 배치·SetPass·프레임 시간 전후 비교, 입자 겹침 픽셀 비용: **NOT RUN** (Play 필요).
- 미니보스 2·최종보스는 총수 상한(6,000)에 걸려 밀도가 900 → 약 730·490개/㎡로 자동으로 줄었다. 최종보스는 동시 상한(4,000)에 거의 닿는다(추정 약 3,990개) — 입자가 비어 보이면 수명을 줄이거나 상한을 올리는 결정이 필요하다.

## 8. 검증
- 컴파일 Error 0 — PASS
- 분해 셰이더: 오류 0, 보스 머티리얼 4종 키워드 조합으로 전 패스 강제 컴파일 — PASS
- EditMode `BossDeathDissolveTests` 12/12 — PASS (입자 출발 방향이 안쪽이 아님, 경계 범위, 키 범위, 셰이더·C# 노이즈 식 일치, 방출 순서, 밀도 상한, 표면 점 위치·정렬, 재실행 할당 0, 셰이더 속성·패스, 보스 3종 연결·성능 예산, 최종보스 분해가 엔딩 전에 끝남, 벤치마크)
- EditMode 전체 1315개 중 1311 PASS, 4 FAIL — 실패 4건은 이 기능과 무관: `CameraOcclusionFadeTests.VariantKeepers_CoverEveryEnvironmentHoleVariant`(환경 잎 머티리얼 변형), `MiniBoss02DataTests.GameLevelScene_HasMiniBoss02InCourtyard`(레벨 씬 체크포인트), `MobRulesTests.GameLevelScene_HasPlannedMobs_BowFocusPoint_AndNavMeshData`(NavMesh 데이터 없음), `ProjectileAdvanceTests.Advance_LongerThanLifetime_StopsAtLifetimeEnd`(전체 실행에서만 실패, 단독 5/5 PASS)
- Play 1인·2인 — **NOT RUN**
- Play 체크리스트:
  1. 미니보스 1: F10 막타 → 컷씬 끝나는 순간 발끝부터 옥색 경계가 올라가며 3.5초에 사라짐, 한삼·치마도 같이, 입자가 몸 표면에서 나와 위로 흩어짐
  2. 미니보스 2: F10 → 사망 동작 직후 분해 시작, 상모 띠·덧팔·징 포함, 줄 궤적이 꺼짐
  3. 최종보스: 처치 → 1.5초 뒤 분해, 4.5초에 끝, 5초에 엔딩. 방울·부채는 입자 없이 사라짐. 넘어지는 도중 자세가 멈추는 모습이 어색한지
  4. 분해 중 몸 그림자도 같이 사라지는지, 경계 빛이 블룸으로 번지는 정도
  5. 전멸 리셋·디버그 리셋 → 보스가 원래 모습(머티리얼·렌더러·동작)으로 돌아오는지
  6. 2인: 두 화면 모두 분해, 클라이언트에서 컷씬과 분해 순서
  7. 분해 켬/끔 배치·SetPass·프레임 시간

## 9. 미해결·위험
- **최종보스 사망 클립이 Loop + 넘어지는 클립**(`KillerDoll_Death02`, 2.0초): 승인된 1.5초 시점에는 클립 75% 자세에서 멈춘다. 다 쓰러진 뒤 분해하려면 시작 2.0초·길이 3.0초 = 5.0초로 엔딩과 겹치므로 `EndingDelaySeconds`를 늘리는 결정이 필요하다.
- **기획과 클립 차이**: 미니보스 1 기획은 "바르게 앉아 고개를 숙인 뒤 사라진다"인데 현재 사망 클립은 쓰러지는 동작이다(이번 범위 밖).
- **천(MagicaCloth)**: 애니메이터는 멈추지만 천 시뮬레이션은 계속 돌아, 굽는 순간 이후 천이 움직이면 입자 위치와 조금 어긋난다.
- **소리 없음**: `StartCue`가 `None`이다. 소리를 넣으려면 `EEnemyCue`에 큐를 정하고 `DA_EnemyFeedback_*`에 클립을 넣는다.
- **동시 분해**: 전역 셰이더 값이라 보스 둘이 같은 순간 분해되면 한쪽 값으로 그려진다.
- **2인 시차**: 각 피어가 `Dead` 상태를 받은 순간부터 세므로 RTT/2만큼 어긋난다(기존 사망 연출과 같음).
