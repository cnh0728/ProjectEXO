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
related_decisions: [DEC-020, DEC-079, DEC-080, DEC-081, DEC-203]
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
| **받은 공격 세기별로 다른 소리** (가드·패링) | 큐 항목의 `DamageTiers`에 단계 추가: `MinDamage`(받은 공격 피해 이상) + 그 단계 `Clips`·`PitchMin/Max`·`Filter`. 피해가 넘는 단계 중 가장 높은 단계를 쓰고, 어느 단계에도 못 미치거나 피해를 모르면(점프·다른 피어 재생) 기본 값. **단계 `Clips`를 비우면 기본 클립을 단계 음색으로** 낸다(기준 소리 하나로 무거움/가벼움). 단계의 0인 값은 기본 항목 값 (DEC-079, DEC-080) |
| **매번 조금씩 다른 음색** | 항목·단계의 `Filter`: `LowPassMin~Max`(이 위 고음 깎기)·`LowPassQ`(1 평탄, 클수록 차단점 근처가 솟아 묵직)·`HighPassMin~Max`(이 아래 저음 깎기). 재생마다 범위 안 무작위, 0이면 필터 꺼짐. 피치 `PitchMin~Max`도 재생마다 무작위 (DEC-080) |
| 코드에서 n초 뒤 연출 | `PlayerFeedbackPlayer.PlayDelayed(EFeedbackCue, 초)` |
| 코드에서 즉시 연출 | 소유자 코드: `Play(cue, 위치)` (다른 피어에 자동 전파). 전파가 필요 없을 때: `PlayReplicated(cue, 위치)` |
| 새 큐 추가 | `EFeedbackCue` 끝에 값 추가 → 에셋에 항목 추가 → 필요하면 코드 훅이나 애니메이션 이벤트에서 호출 |

**무기별 큐** (DEC-081): 휘두르기·강휘두르기·적중·강적중·발사 큐는 무기 수치 데이터(`DA_Weapon_*`의 `FeedbackCues`)에서 고른다. 쌍검 = SwordSwing / SwordSwingHeavy / AttackHit / HeavyHit, 활 = 적중 ArrowImpactBody / 발사 BowRelease. 강 칸이 None이면 보통 칸을 쓴다. 새 무기는 데이터만 넣으면 된다.

[2026-11-20 추가, DEC-081] 코드 훅: 판정 창 열림 → 휘두르기, 강공격·패링 강화 적중 → 강적중, 가드가 깨짐(`bGuardBroken`) → GuardBreak(GuardBlock 대신), 그대로 맞음 → PlayerHurt(피해 단계), 발사 → BowRelease, 화살 지형 박힘 → ArrowImpactWorld(각 피어 로컬), 공중 0.3초 이상 뒤 착지 → Land(`LandMinAirTime`), 체력 0→회복 → Revive(전멸 재시작 포함).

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
- **할당:** 이펙트는 프리팹별 풀(Stack)에서 꺼내 수명 뒤 돌려보낸다. 사운드는 AudioSource 3개를 순환(피치를 바꾸므로 PlayOneShot 공유 안 함). [2026-11-21 변경] 쉬고 있는 소스를 먼저 쓰고, 셋 다 재생 중일 때만 순서대로 덮어쓴다 — 긴 소리(부활)가 발소리에 빼앗기지 않게. 핫패스 문자열 없음(애니메이션 이벤트의 문자열 파싱은 이벤트 때 1회).
- **씬 닫을 때 (2026-12-04):** 풀 루트(`<이름>_FX`, 씬 맨 위)가 주인보다 먼저 지워지면 `ReturnEffect`가 루트를 다시 만들지 않고 끝낸다 — 다시 만들면 "Some objects were not cleaned up when closing the scene" 경고가 났다(최종보스 Play 종료 때 발견). 플레이어 `PlayerFeedbackPlayer.ReturnEffect`·적 `EnemyFeedbackPlayer.ReturnEffect` 둘 다.

## 4. 에셋 (임시, "적당히")
| 큐 | 사운드 (`Assets/Audio/Player`, VARCO Sound 프로젝트 → 테이크 3개, 트림 길이) | 이펙트 (`Assets/VFX/Player`) | 위치 |
|---|---|---|---|
| Jump | `SFX_Player_Jump_1~3.wav` ("jump sfx", 0.88/0.47/0.28s) | `PF_FX_JumpDust` 발밑 먼지 링 | 발 |
| ParrySuccess | `SFX_Player_ParrySuccess_Counter_1.wav` (원본 `Raw/VARCO_Parry_CounterB_3.wav` 첫 소리, 칼날 간파 반격 느낌, 첫 40 ms +6 dB 후 60 ms에 걸쳐 원래대로 = 임팩트 강조, 1.2s·끝 0.35s 페이드). 기본 피치 0.97~1.03, 피해 0↑ 가벼움(1.04~1.10, 저음 250~400 Hz 깎기), 25↑ 무거움(0.88~0.94, 고음 5~7 kHz 깎기, Q 1.4). 이전 `SFX_Player_ParrySuccess_1~3.wav`는 미연결로 남김 | `PF_FX_ParrySpark` 노란 불꽃 + 흰 플래시 | 몸 중심 |
| PerfectDodge | `SFX_Player_PerfectDodge_1~3.wav` ("narrow escape", 0.22/0.16/0.26s) | `PF_FX_PerfectDodge` 청록 확산 + 줄무늬 | 몸 중심 |
| AttackHit | `SFX_Player_FleshHit_1~2.wav` (살 타격음: `Hit_FleshSlash_2` 첫 소리 0.31s, `Hit_FleshStab_3` 첫 소리 0.24s, 무작위). 이전 `SFX_Player_AttackHit_1~3`("sword hit")은 미연결로 남김 | `FX_Hit_Slash_Light_01` ([2026-11-21] `FX_Hit_Slash_01`의 은은한 변형 — 조명·큰 빛 번짐 끔, 불꽃 유지) | **적중 지점** |
| ItemUse | `SFX_Player_ItemUse_1~3.wav` ("heal potion", 1.21/0.47/0.32s) | `PF_FX_HealGlow` 초록 입자 상승 (플레이어에 붙음) | 플레이어 |
| BowDraw | `SFX_Player_BowDraw_Joseon_1.wav` (조선 나무활, 원본 `Raw/VARCO_BowDraw_Joseon_1.wav` 앞 0.115s만 자름, 0.86s, +8 dB 정규화), 고음 10~16 kHz 무작위. 이전 `SFX_Player_BowDraw_1.wav`(현대 활 느낌)는 미연결로 남김 | 없음 | 플레이어 (충전 진입 재생·이탈 정지) |
| Footstep | `SFX_Player_Footstep_1~4.wav` (원본 `Raw/VARCO_Footstep_Stone_3.wav`의 걸음 4개, 0.45/0.23/0.28/0.26s. 3·4는 원본이 작아 +13 dB 정규화 — 잡음 커지면 빼기), 저역 통과 9~16 kHz 무작위 | 없음 | 발바닥 (`FootWaterEmitter`, 클립 이벤트 `Footstep`) |
| FootstepWater | `SFX_Player_FootstepWater_1.wav` (원본 `FootstepWater_3`의 두 번째 소리, 0.47s), 저역 통과 8~14 kHz | 없음 | 수면 위 발 위치 |
| WaterSplash | **소리 없음** (개발자: 너무 번잡해서 뺌, 2026-11-20). `SFX_Player_WaterSplash_1.wav`는 미연결로 남김 | `PF_FX_WaterSplash_L` 큰 물보라 (물 시트·방울·안개·물결 고리, DEC-201) | 수면 진입 지점 |
| [2026-11-10] WaterWade | 없음 (발소리는 FootstepWater가 냄) | `PF_FX_WaterSplash_S` 작은 물보라 (같은 구성 0.5배, DEC-201) | 물속 보행 걸음 |
| GuardBlock | **1차(기준 소리 하나):** `SFX_Player_GuardBlock_1.wav` (원본 `GuardBlock_Heavy_1` 첫 소리, 0.58s). 기본 피치 0.96~1.04 필터 없음(피해 모름·다른 피어). 단계 피해 0 이상 = 가벼움(피치 1.06~1.14, 저음 350~500 Hz 깎기), 25 이상 = 무거움(피치 0.86~0.92, 고음 3.5~5 kHz 깎기, Q 1.6). 비교용 `SFX_Player_GuardBlock_Light_1.wav`(원본 `GuardBlock_Light_2`, 0.85s)는 미연결 — 2차(분리안)는 가벼움 단계 `Clips`에 이 파일을 넣고 그 단계 피치·필터를 0으로 | `PF_FX_HitSpark` 정면 0.45m | 가드로 막음 (Guarded 판정, 가드 브레이크 포함) — DEC-060 |

| SwordSwing / SwordSwingHeavy | `SFX_Player_SwordSwing_1.wav` (원본 `SwordSwing_Light_2` 첫 소리, 0.31s) 하나. 보통 피치 0.95~1.08·고음 10~16 kHz, 강 피치 0.78~0.86·고음 3.5~5 kHz·Q 1.5 | 없음 | 몸 중심 |
| HeavyHit | `SFX_Player_FleshHit_1~2`, 피치 0.86~0.92·고음 4~6 kHz·Q 1.5 | `PF_FX_HitSpark` | 적중 지점 |
| GuardBreak | `SFX_Player_GuardBreak_1.wav` (원본 `GuardBreak_1` 마지막 소리, 1.16s) | `PF_FX_HitSpark` 정면 | 몸 중심 |
| BowRelease | `SFX_Player_BowRelease_1.wav` (원본 `BowRelease_2` 첫 소리, 0.28s) | 없음 | 발사 위치 |
| ArrowImpactBody | `SFX_Player_ArrowImpact_Body_1.wav` (원본 `ArrowImpact_Flesh_5` 첫 소리, 0.16s) | `PF_FX_HitSpark` | 적중 지점 |
| ArrowImpactWorld | `SFX_Player_ArrowImpact_Wood_1.wav` (원본 `ArrowImpact_Wood_2` 첫 소리, 0.33s) | 없음 | 박힌 지점 |
| Land | `SFX_Player_Land_1.wav` (원본 `Land_3` 마지막 소리, 0.41s), 간격 0.2s | 없음 | 발 |
| Revive | `SFX_Player_Revive_1.wav` (원본 `Raw/VARCO_Revive_1.wav` 0.025s~끝, 6.87s 종소리, +1.38 dB, 마지막 3초 cos² 페이드아웃으로 0까지 — [2026-11-21 변경] 개발자 지시 "뚝 끊기지 않게, 더 길게"), 피치 0.85~0.88(재생 약 7.9s) | 없음 | 몸 중심 |
| PlayerHurt | `SFX_Player_FleshHit_1~2`. 단계: 피해 0↑ 가벼움(1.04~1.10, 저음 250~400 Hz 깎기), 25↑ 무거움(0.86~0.92, 고음 4~6 kHz·Q 1.5) | 없음 | 몸 중심 |

- **상황별 이펙트 (DEC-203, 위 표의 이펙트 칸보다 우선):** PerfectDodge만 `PF_FX_Element_PerfectDodge`를 쓰고 `bTintByElement`로 오행 색을 칠한다(프리팹 색은 흰색이어야 하고 테스트가 검사). HeavyHit·ParrySuccess·EmpoweredHit·DodgeAttackHit·ComboFinisherHit·WeakPointHit는 이전 이펙트의 프리팹 변형(`PF_FX_Hit_*`·`PF_FX_Parry_Small`)이며 크기는 변형의 루트 스케일로 바꾼다. 소리는 EmpoweredHit = HeavyHit, DodgeAttackHit·ComboFinisherHit = AttackHit, WeakPointHit = ArrowImpactBody와 같다. 무기별 연결은 `DA_Weapon_*`의 `FeedbackCues`.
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
- 적 피격·그로기·보스 연출, 히트스톱, 카메라 흔들림은 범위 밖 (스탑모션은 DEC-212로 넣었다가 철회). [2026-11-18 추가] 적 연출은 별도 구조로 만들었다 — `EnemyFeedbackPlayer` + `DA_EnemyFeedback_*` (DEC-078, `Enemy_MiniBoss01.md` §5.10). 이 문서의 플레이어 큐(`EFeedbackCue`·`PlayerFeedbackPlayer`)는 그대로다.
- 수치(볼륨·수명·입자 수)는 전부 `[임시]`.
- [2026-11-20] **세기별 소리는 소유자 화면에서만 구분된다.** 다른 피어로 가는 `FFeedbackCueMessage`(byte 큐 + 위치)에 피해 정보가 없어 상대 화면에서는 기본 `Clips`가 난다. 같게 하려면 메시지에 단계 1바이트 추가 필요(네트워크 메시지 형식 변경 — 승인 대기).
- [2026-11-20] **필요한 효과음 목록** (뼈대 1 + 변형 2~3, ⚖️ = 가벼움/무거움 단계): ⚖️ 가드 막기, ⚖️ 패링 성공, 가드 브레이크, 검 휘두르기(약·강), 강화 공격·백어택 적중, 활 발사·화살 적중, 활시위 변형, 구르기, ⚖️ 플레이어 피격·넉백, 사망·부활, 발소리(돌·나무)·물 발소리·첨벙·착지, 적 공격 예고(일반·잡기)·휘두르기·피격·사망·그로기 진입/해제·페이즈 전환, 컷씬(가면 낙하·뼈 꺾임·붉은 달빛 스팅어), UI(줍기·장착·인벤토리·클릭)·체크포인트. 피격·휘두르기 등은 큐(`EFeedbackCue`) 자체가 아직 없다.

## 변경 이력
- 2026-12-13 (DEC-203 수정): 정밀 회피 성공만 오행 색 이펙트를 남기고 나머지 6종은 이전 이펙트로 되돌림(크기만 반영, 프리팹 변형 6개). Play NOT RUN.
- 2026-12-13 (DEC-206): 큐 22·23·25 적중 때 때린 사람 화면 0.1초 슬로우 뒤 시간 건너뛰기(`HitSlowMotion`, 큐 항목 `SlowSeconds`·`SlowScale`). EditMode PASS, Play NOT RUN. 끄기·제거 순서는 DEC-206.
- 2026-12-13 (DEC-203): 상황별 이펙트 7종 오행 색, 적중 큐 4개(22~25) 추가. Play 1인 PASS(`LV_NetSpike`, 토 오행: 7상황 + 일반 1·2타·일반 회피공격·약점 아닌 화살은 기존 이펙트), 2인·보스 표식 스파크 겹침 NOT RUN.
- 2026-12-12 (DEC-211·212·201): 표식·연계 스파크 오행 색, (스탑모션은 같은 날 철회), 물 튀김 자체 제작. Play NOT RUN.
- 2026-12-10 (DEC-180): 플레이어 칼 트레일 제거(타격 섬광 유지), 적 4종 무기에 흰 트레일(`FX_Trail_Slash_EnemyWhite`, `WeaponTrace` 판정 창에만), 금군·최종보스 타격 지점 피(`PlayerHit`), 표식을 찍거나 갱신할 때 스파크(`EEnemyCue.MarkHit` 22, 호스트 `NetworkEnemy.MarkSparkRpc`), 드랍 템 상시 외곽선(`PickupHighlight.SetIdle`, `FPickupHighlightConfig.IdleOutlineScale`·`IdleAlpha`, 소유자 `NetworkPlayer.ShowIdlePickupOutlines`). 부활 진행 이펙트는 근접 부활 재도입 뒤로 보류.
- 2026-11-20 Play 1인 2차 (개발자 승인 "AI가 Play 확인", `LV_NetSpike`, 소리 + 아트 이펙트 통합): PASS — 패링 `ParrySuccess_Counter_1` + `FX_Parry_01`, 막기 `GuardBlock_1` + `PF_FX_HitSpark`, 1타 휘두르기 + 검기 트레일(양손 on/off) + `FleshHit_1~2` + `FX_Hit_Slash_01`, 패링 강화·완충 강공격 `HeavyHit`(p0.88~0.90, 고음 깎기) + `FX_Hit_Slash_01`, 강휘두르기 p0.86 lp4203, 후방 피격 `PlayerHurt` = `FleshHit_1` p1.05 hp272(가벼움 단계), 활 당김·발사 → 적 적중 `ArrowImpact_Body_1`, 빗나간 화살 → `ArrowImpact_Wood_1`. 콘솔 Error 0, 씬 더티 없음, 작업 씬 복원. 2인·청취 NOT RUN.
- 2026-11-20: 살 타격음 연결 — AttackHit·HeavyHit·PlayerHurt = `SFX_Player_FleshHit_1~2`(개발자 선별 `Hit_FleshSlash_2`·`Hit_FleshStab_3` 첫 소리), ArrowImpactBody = `SFX_Player_ArrowImpact_Body_1`(`ArrowImpact_Flesh_5` 첫 소리). 데이터만 변경, 클립 참조 Null 0, 콘솔 Error 0, Play·청취 NOT RUN.
- 2026-11-20 Play 1인 (개발자 승인 "AI가 실행해", `LV_NetSpike`, 41 가드 시나리오 변형 + 휘두르기·활·점프 시나리오, 보이스 클립·피치·필터 모니터): PASS — 패링 `ParrySuccess_Counter_1` p1.04 hp395(피해 20 → 가벼움 단계), 막기 `GuardBlock_1` p1.09 hp385, 1타 `SwordSwing` p1.02~1.06 lp10~14k + `AttackHit`, 패링 강화 1타 `HeavyHit` p0.87 lp4000 q1.5, 가드 브레이크 `GuardBreak_1`(막기 소리 대신), 후방·잡기 `PlayerHurt` 큐(클립 없음 = 무음, 의도), 완충 강공격 `SwordSwingHeavy` p0.84 lp3692 q1.5 + `HeavyHit`, 활 `BowDraw_Joseon_1` → `BowRelease_1` → 적중 `ArrowImpactBody`(임시 AttackHit 클립), 바닥 조준 → `ArrowImpact_Wood_1` lp8431, 점프 → 착지 `Land_1`(공중 0.6s), 전멸 재시작 때 `Revive_1`. 콘솔 Error 0, 씬 더티 없음, 작업 씬(LV_DEV/Game/ART_Gyeongbokgung) 복원. 2인 전파·청취 NOT RUN.
- 2026-11-20 (DEC-081): 큐 12~21 추가, 무기별 `FWeaponFeedbackCues`, 투사체 `Stuck`·모터 `Landed`·전투 `SwingStarted`·`ProjectileStuck`·판정 `bGuardBroken` 추가, `WeaponDefinition.SpawnCosmeticProjectile`이 투사체를 돌려줌. 건드린 파일의 주석 제거(DEC-077). 클립 6개 연결, 살 타격음 3큐는 선별 대기(HeavyHit·ArrowImpactBody는 이전 AttackHit 클립 임시, PlayerHurt 무음). Unity 컴파일 Error 0, 클립 참조 Null 0, EditMode 575/576(실패 `BossIntroTests.MiniBoss01Petals_StopDuringIntro_WithoutPopping` — 미니보스 전투 전 연출 데이터가 1개뿐, 이번 변경과 무관), Play·2인 NOT RUN.
- 2026-11-20 (DEC-080 데이터): ParrySuccess를 간파 반격풍 1개(임팩트 +6 dB 강조) + 가드와 같은 가벼움/무거움 단계로 교체, BowDraw를 조선 나무활로 교체, WaterSplash 소리 뺌(이펙트는 유지). 이전 클립 파일은 지우지 않고 미연결. 코드 변경 없음, Unity 임포트·Play·청취 NOT RUN.
- 2026-11-20 (DEC-080): `FFeedbackFilter`(저역·고역 통과 범위·Q) 추가, 항목·단계에 피치·필터, 단계 클립이 비면 기본 클립 + 단계 음색. `FFeedbackCueEntry.ClipsFor` → `SoundFor`(`FFeedbackSound`). `PlayerFeedbackPlayer` 슬롯마다 필터 2개(안 쓰면 꺼짐). Footstep·FootstepWater·WaterSplash 클립 연결, GuardBlock 기준 소리 1개 + 가벼움/무거움 단계(피해 25). dotnet 컴파일 PASS(Unity 꺼짐), EditMode `FeedbackCueDataTests` 5개 NOT RUN, Play·청취 NOT RUN. `.meta`는 Unity가 꺼져 있어 기존 WAV 메타를 복사해 새 GUID로 만듦.
- 2026-11-20 (DEC-079): 피해량 단계 클립 `FFeedbackClipTier`·`FFeedbackCueEntry.DamageTiers`·`ClipsFor(피해)` 추가. `FIncomingAttackJudgement.IncomingDamage`(적 공격 정의 피해)를 가드(GuardBlock)·패링(ParrySuccess) 재생에 넘김. 에셋 단계는 비어 있어 지금 소리는 이전과 같음. dotnet 컴파일 PASS(Unity 꺼짐), EditMode `FeedbackCueDataTests` 4개 NOT RUN, Play NOT RUN.
- 2026-11-13: GuardBlock(11) 큐 추가 — 가드 성공 효과음·이펙트 (DEC-060, 임시 에셋 재사용).
- 2026-11-04 (DEC-033): 큐 `BowDraw`(6) 추가 — 무기 데이터의 `ChargeCue`로 충전 진입 시 재생, 충전 이탈 시 `PlayerFeedbackPlayer.StopCue`로 정지(로컬). `DA_PlayerFeedbackCues`에 항목만 추가, 클립은 VARCO Sound에서 받을 예정(비어 있으면 무음).
- 2026-11-04 (DEC-037): `BowDraw`(6) 클립 연결 — `Assets/Audio/Player/SFX_Player_BowDraw_1.wav`(VARCO Sound 웹 생성, 0.81초·모노·48kHz, 원본 `Raw/VARCO_Bow_draw_1.wav`와 동일). 후보 `Raw/VARCO_Bow_draw_2.wav`(1.32초)는 미연결 보관. 무료 플랜 결과물은 비상업 한정이라 출시 전 교체·플랜 확인 필요. 개발자 직접 Play 테스트(이상 보고 없음).
- 2026-11-02: 최초 구현 (DEC-020). 컴파일 Error 0, EditMode 112/112. Play NOT RUN. 사운드는 임시 합성음(VARCO 로그인 필요).
- 2026-11-02 (2차): 개발자 로그인 후 VARCO Sound로 5큐 × 3테이크 생성·트림·적용, 임시 합성음 제거. 청취 검수 NOT RUN.
- 2026-11-02 (3차): 1인 Play 스모크 PASS(5큐 모두 사운드·이펙트 재생, 적중은 적중 지점). 시나리오 `40_feedback_solo.cs`를 `/combat-smoke`에 추가.
