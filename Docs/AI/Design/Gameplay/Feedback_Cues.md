---
id: DESIGN-GAMEPLAY-004
area: gameplay
type: feature
status: implemented (EditMode PASS, VARCO 클립 적용, 1인 Play 스모크 PASS 2026-11-02), 2인 전파·청취 검수 NOT RUN
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/EFeedbackCue.cs
  - Assets/Scripts/Combat/Data/FeedbackCueData.cs
  - Assets/Scripts/Gameplay/Feedback/PlayerFeedbackPlayer.cs
  - Assets/Scripts/Gameplay/Feedback/FeedbackAnimEventReceiver.cs
  - Assets/Scripts/Gameplay/Feedback/DelayedCueQueue.cs
  - Assets/Scripts/Gameplay/Player/PlayerMotor.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/CombatMessages.cs
  - Assets/Data/Feedback/DA_PlayerFeedbackCues.asset
  - Assets/VFX/Player/ (PF_FX_*.prefab, Materials/M_FX_*.mat)
  - Assets/Audio/Player/ (SFX_Player_<큐>_<1~3>.wav: VARCO Sound 생성·트림본, Raw/: 원본)
  - Assets/Prefabs/PF_Player.prefab
  - Assets/Tests/EditMode/DelayedCueQueueTests.cs
related_decisions: [DEC-020]
last_verified: 2026-11-02
read_when:
  - "점프·패링·회피·적중·아이템 등 플레이어 연출(사운드·이펙트)을 추가·교체할 때"
  - "애니메이션 클립에 이벤트(anim notify)를 찍어 연출 타이밍을 맞출 때"
  - "VARCO Sound로 만든 클립을 넣을 때 (DA_PlayerFeedbackCues만 바꾸면 됨)"
---

# 플레이어 연출 큐 (사운드 + 이펙트, anim notify 방식)

## 1. 목적
개발자 지시(2026-11-02): 점프, 패링 성공, 정밀 회피, 공격 적중, 아이템 사용에 사운드와 이펙트를 "적당히" 넣고, **anim notify처럼 원하는 타이밍에** 쓸 수 있게 한다. 사운드는 VARCO Sound로 만든다.

## 2. 쓰는 법 (기획·애니메이션 담당)
| 하고 싶은 것 | 방법 |
|---|---|
| 클립·이펙트·볼륨·피치·수명 바꾸기 | `Assets/Data/Feedback/DA_PlayerFeedbackCues.asset`의 해당 큐 항목만 수정. 클립을 여러 개 넣으면 무작위 재생 |
| **애니메이션 타임라인의 원하는 프레임에 연출** | 클립(또는 FBX 임포터 Animation 탭)에 Animation Event 추가 → Function `PlayCue`, String 파라미터에 큐 이름(`Jump`, `ParrySuccess`, `PerfectDodge`, `AttackHit`, `ItemUse`). 정수로 넣으려면 `PlayCueById`(EFeedbackCue 값). 수신기 `FeedbackAnimEventReceiver`는 `PF_Player`의 모델(`SK_Hero`, Animator가 있는 오브젝트)에 이미 붙어 있다 |
| 코드에서 n초 뒤 연출 | `PlayerFeedbackPlayer.PlayDelayed(EFeedbackCue, 초)` |
| 코드에서 즉시 연출 | 소유자 코드: `Play(cue, 위치)` (다른 피어에 자동 전파). 전파가 필요 없을 때: `PlayReplicated(cue, 위치)` |
| 새 큐 추가 | `EFeedbackCue` 끝에 값 추가 → 에셋에 항목 추가 → 필요하면 코드 훅이나 애니메이션 이벤트에서 호출 |

이미 들어 있는 코드 훅(소유자에서만 발생): 점프 시작(`PlayerMotor.Jumped`), 패링 성공·정밀 회피(`PlayerCombatController.IncomingAttackJudged`), 내 공격 적중(`AttackHit`, 적중 지점에 재생), 물약 사용(모든 피어가 `ConsumableCount` 감소를 보고 각자 재생). 같은 큐가 애니메이션 이벤트와 코드 훅으로 겹치면 `MinInterval` 안에서는 한 번만 난다.

## 3. 구조와 책임 (의존 방향 유지)
```
Combat.Core          Combat.Data                      Gameplay (네트워크 모름)                                   Networking
 EFeedbackCue (byte)  FeedbackCueData (SO)             PlayerFeedbackPlayer  코드 훅 구독, 재생(AudioSource 3개 순환, 프리팹별 풀), CueTriggered   NetworkPlayer  소유자 CueTriggered → PlayFeedbackCueRpc(SendTo.NotMe) → 상대 PlayReplicated
                       FFeedbackCueEntry (클립·프리팹)   FeedbackAnimEventReceiver  Animator 오브젝트에서 애니메이션 이벤트 수신 → PlayReplicated      ConsumableCount 감소 → PlayReplicated(ItemUse) (RPC 없음)
                                                        DelayedCueQueue  순수 C# 지연 예약 (고정 용량)                                   FFeedbackCueMessage (byte + Vector3)
                                                        PlayerMotor.Jumped 이벤트
```
- **전파 규칙:** 소유자가 코드로 일으킨 큐만 RPC로 복제한다. 애니메이션 이벤트는 NetworkAnimator가 같은 클립을 모든 피어에서 재생하므로 각 피어가 스스로 재생하고 전파하지 않는다(중복 방지). 물약은 NetworkVariable 변화로 모두가 본다.
- **판정과 무관:** 연출은 표시용이다. 호스트의 피해·표식 처리(`NetworkEnemy`)와 분리돼 있고, RPC가 늦거나 빠져도 게임 규칙에 영향이 없다.
- **할당:** 이펙트는 프리팹별 풀(Stack)에서 꺼내 수명 뒤 돌려보낸다. 사운드는 AudioSource 3개를 순환(피치를 바꾸므로 PlayOneShot 공유 안 함). 핫패스 문자열 없음(애니메이션 이벤트의 문자열 파싱은 이벤트 때 1회).

## 4. 에셋 (임시, "적당히")
| 큐 | 사운드 (`Assets/Audio/Player`, VARCO Sound 프로젝트 → 테이크 3개, 트림 길이) | 이펙트 (`Assets/VFX/Player`) | 위치 |
|---|---|---|---|
| Jump | `SFX_Player_Jump_1~3.wav` ("jump sfx", 0.88/0.47/0.28s) | `PF_FX_JumpDust` 발밑 먼지 링 | 발 |
| ParrySuccess | `SFX_Player_ParrySuccess_1~3.wav` ("sword parry", 0.62/0.81/0.29s) | `PF_FX_ParrySpark` 노란 불꽃 + 흰 플래시 | 몸 중심 |
| PerfectDodge | `SFX_Player_PerfectDodge_1~3.wav` ("narrow escape", 0.22/0.16/0.26s) | `PF_FX_PerfectDodge` 청록 확산 + 줄무늬 | 몸 중심 |
| AttackHit | `SFX_Player_AttackHit_1~3.wav` ("sword hit", 0.70/0.53/0.64s) | `PF_FX_HitSpark` 주황 불꽃 + 플래시 | **적중 지점** |
| ItemUse | `SFX_Player_ItemUse_1~3.wav` ("heal potion", 1.21/0.47/0.32s) | `PF_FX_HealGlow` 초록 입자 상승 (플레이어에 붙음) | 플레이어 |
| BowDraw | `SFX_Player_BowDraw_1.wav` ("bow draw", 0.81s, 트림 없음 — 연속음이라 원본 그대로. 원본·미연결 후보 1.32s는 `Raw/VARCO_Bow_draw_1~2.wav`) | 없음 | 플레이어 (충전 진입 재생·이탈 정지) |
| [2026-11-10] Footstep | **비어 있음** (VARCO 로그인 없음) | 없음 | 발바닥 (`FootWaterEmitter`, 클립 이벤트 `Footstep`) |
| [2026-11-10] FootstepWater | **비어 있음** | 없음 | 수면 위 발 위치 |
| [2026-11-10] WaterSplash | **비어 있음** | `PF_FX_WaterSplash_L` 큰 물보라 | 수면 진입 지점 |
| [2026-11-10] WaterWade | 없음 (발소리는 FootstepWater가 냄) | `PF_FX_WaterSplash_S` 작은 물보라 | 물속 보행 걸음 |
| [2026-11-13] GuardBlock | 패링 소리 3종 낮은 피치 0.74~0.84 (임시 — 전용 막기 소리 필요) | `PF_FX_HitSpark` 정면 0.45m | 가드로 막음 (Guarded 판정, 가드 브레이크 포함) — DEC-060 |

- [2026-11-10] 발소리·물 큐 4개는 `Design/Gameplay/Water_Ripple_Footstep.md`. 애니메이션 이벤트 함수는 `PlayCue`가 아니라 `Footstep(int 발)`이며 `FootWaterEmitter`가 받는다(표면 판정이 필요해서).

- **사운드는 VARCO Sound(sound.varco.ai, 개발자 로그인 세션)에서 텍스트 프롬프트로 생성**했다(2026-11-02, 프로젝트 5개 × 테이크 3개, 음악 Off). 원본은 2~7초로 길고 여러 번 울리는 테이크가 있어, 각 테이크의 **첫 이벤트만 자동 트림**(온셋 −30 dB, 종료 −38 dB 120 ms 유지, 큐별 상한, 페이드아웃, −1 dBFS 정규화)해 넣었다. 트림 전 원본은 `Assets/Audio/Player/Raw/VARCO_*.wav`(48 kHz mono)에 두어 담당자가 다시 자를 수 있다. 청취 검수는 AI가 못 하므로 **개발자가 들어 보고 마음에 안 드는 테이크를 Clips에서 빼면 된다**(테이크가 여러 개면 무작위 재생). VARCO Sound 웹의 다운로드 API는 `?original=true`를 붙여야 WAV 원본이고 기본은 MP3 미리듣기였다.
- 이펙트는 URP 기본 파티클 머티리얼(`ParticlesUnlit`) 복사본 2개(`M_FX_ParticleSoft` 알파, `M_FX_ParticleAdditive` 가산)로 만든 ParticleSystem 프리팹. 텍스처·메시 없음.

## 5. 변경 파일·영향
- 추가: `EFeedbackCue.cs`, `FeedbackCueData.cs`, `Gameplay/Feedback/PlayerFeedbackPlayer.cs`·`FeedbackAnimEventReceiver.cs`·`DelayedCueQueue.cs`, `DelayedCueQueueTests.cs`(4), `DA_PlayerFeedbackCues.asset`, VFX 프리팹 5 + 머티리얼 2, 임시 WAV 5.
- 변경: `PlayerMotor.cs`(:49 `Jumped` 이벤트, :100 발화), `CombatMessages.cs`(:48 `FFeedbackCueMessage`), `NetworkPlayer.cs`(:71 재생기 참조, :114 물약 감소 구독, :156 소유자 전파 구독, :258 `OnFeedbackCueTriggered`, :265 `PlayFeedbackCueRpc`, :270 `OnConsumableCountChanged`), `PF_Player.prefab`(루트에 `PlayerFeedbackPlayer`(Data·Combat·Motor 연결), 모델 `SK_Hero`에 `FeedbackAnimEventReceiver` 추가 컴포넌트 오버라이드).
- 성능: 큐당 RPC 1개(5바이트 + Vector3). 이펙트 풀로 Instantiate는 프리팹당 첫 몇 회만. AudioSource 3개는 스폰 시 생성.
- 새 에셋 폴더 `Assets/Audio`, `Assets/VFX`, `Assets/Data/Feedback` (코드 어셈블리 아님).

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 (2026-11-02) |
| EditMode (`DelayedCueQueueTests` 4: 이른 순서·미도래·용량·Clear) | PASS 112/112 (전체) | `run_tests` |
| 에셋·프리팹 연결 | PASS | `DA_PlayerFeedbackCues` 5항목 모두 clip(VARCO 테이크 3개씩)·vfx 참조 있음, `TryGetEntry` 조회 OK. `PF_Player` 재로드: `PlayerFeedbackPlayer` Data 연결, `FeedbackAnimEventReceiver`가 Animator와 같은 오브젝트(`SK_Hero`) |
| VARCO 클립 청취 검수 | NOT RUN | AI는 들을 수 없음. 개발자가 테이크별로 듣고 선별 |
| Play 1인 (2026-11-02, 개발자 승인 "AI가 1인 스모크", `/combat-smoke` 시나리오 40: 입력 주입 + 가짜 적 궤적 적중) | PASS | 점프 → `CUE Jump`, 보이스 `SFX_Player_Jump_3` 재생, `PF_FX_JumpDust` 활성. 검 1타 적중 → `CUE AttackHit @(0.4,1.5,1.3)`(적중 지점), `SFX_Player_AttackHit_3`, `PF_FX_HitSpark`, 적 HP 300→220. 패링 중 적 궤적 → `CUE ParrySuccess`, 상태 Counter, 반격 적중까지 이어져 보이스 2개(`ParrySuccess_1`+`AttackHit_1`)·이펙트 2개 동시. 회피 0.12s 시점 궤적 → `CUE PerfectDodge`, `PF_FX_PerfectDodge`(사운드는 0.16~0.26s라 스냅 전에 끝남, 즉시 스냅으로 `PerfectDodge_3` 재생 확인). 물약 사용(개수 2→1, HP 5→35) → `SFX_Player_ItemUse_3`, `PF_FX_HealGlow`가 플레이어에 붙어 활성. 콘솔 Error 0, 씬 더티 없음 |
| Play 2인: 상대 화면에서 소리·이펙트가 보이는가 (RPC 전파) | NOT RUN | 개발자 체크리스트 또는 `/combat-smoke coop` 뒤 확인 |
| 애니메이션 이벤트 경로 | NOT RUN | 클립에 이벤트를 아직 찍지 않음(§7). 수신기만 준비 |
| 스모크 하네스 메모 | — | `EditorApplication.update`는 프레임당 여러 번 불려 `Combat.Tick`을 중복 호출하면 회피 이동이 수십 m로 과장된다(연출 판정에는 영향 없음). 시나리오 40에 프레임당 1회 가드를 넣었다 |

## 7. 미해결·다음 단계
- **VARCO 클립 선별·재생성:** 테이크를 들어 보고 빼거나, 마음에 안 들면 같은 프로젝트에서 Variation/재생성 후 `Raw/`에 두고 트림 스크립트 기준(첫 이벤트)으로 다시 자른다. 추가 생성은 내장 브라우저에 로그인돼 있으면 AI가 할 수 있다.
- **애니메이션 이벤트 찍기:** 현재 클립(`A_Hero_*`)은 VARCO 생성 FBX라 임포터의 Animation 탭에서 이벤트를 추가해야 한다. 어디에 찍을지는 애니메이션 담당 결정(예: 회피 클립 무적 시작 프레임에 `PerfectDodge` 대신 `Dodge` 바람 소리 등). 에셋 교체(`/hero-asset-swap`) 뒤에 하는 편이 안전.
- 적 피격·그로기·보스 연출, 히트스톱, 카메라 흔들림은 범위 밖. [2026-11-18 추가] 적 연출은 별도 구조로 만들었다 — `EnemyFeedbackPlayer` + `DA_EnemyFeedback_*` (DEC-070, `Enemy_MiniBoss01.md` §5.10). 이 문서의 플레이어 큐(`EFeedbackCue`·`PlayerFeedbackPlayer`)는 그대로다.
- 수치(볼륨·수명·입자 수)는 전부 `[임시]`.

## 변경 이력
- 2026-11-13: GuardBlock(11) 큐 추가 — 가드 성공 효과음·이펙트 (DEC-060, 임시 에셋 재사용).
- 2026-11-04 (DEC-033): 큐 `BowDraw`(6) 추가 — 무기 데이터의 `ChargeCue`로 충전 진입 시 재생, 충전 이탈 시 `PlayerFeedbackPlayer.StopCue`로 정지(로컬). `DA_PlayerFeedbackCues`에 항목만 추가, 클립은 VARCO Sound에서 받을 예정(비어 있으면 무음).
- 2026-11-04 (DEC-037): `BowDraw`(6) 클립 연결 — `Assets/Audio/Player/SFX_Player_BowDraw_1.wav`(VARCO Sound 웹 생성, 0.81초·모노·48kHz, 원본 `Raw/VARCO_Bow_draw_1.wav`와 동일). 후보 `Raw/VARCO_Bow_draw_2.wav`(1.32초)는 미연결 보관. 무료 플랜 결과물은 비상업 한정이라 출시 전 교체·플랜 확인 필요. 개발자 직접 Play 테스트(이상 보고 없음).
- 2026-11-02: 최초 구현 (DEC-020). 컴파일 Error 0, EditMode 112/112. Play NOT RUN. 사운드는 임시 합성음(VARCO 로그인 필요).
- 2026-11-02 (2차): 개발자 로그인 후 VARCO Sound로 5큐 × 3테이크 생성·트림·적용, 임시 합성음 제거. 청취 검수 NOT RUN.
- 2026-11-02 (3차): 1인 Play 스모크 PASS(5큐 모두 사운드·이펙트 재생, 적중은 적중 지점). 시나리오 `40_feedback_solo.cs`를 `/combat-smoke`에 추가.
