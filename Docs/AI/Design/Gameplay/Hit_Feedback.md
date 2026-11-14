---
id: DESIGN-GAMEPLAY-008
area: gameplay
type: feature
status: implemented (컴파일 PASS, EditMode 292/292 PASS, 2인 Play 로그·픽셀 검증 PASS 2026-11-09 — 호스트·클라이언트 양 역할을 메인 에디터에서 관찰)
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/FHitFeedbackTuning.cs
  - Assets/Scripts/Combat/Core/HitFeedbackState.cs
  - Assets/Scripts/Combat/Data/HitFeedbackData.cs
  - Assets/Scripts/Gameplay/Feedback/HitFeedback.cs
  - Assets/Scripts/Gameplay/Camera/ThirdPersonFollowCamera.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Data/Feedback/DA_HitFeedback.asset
  - Assets/Data/Feedback/VP_HitFeedback.asset
  - Assets/Scenes/LV_DEV_Gyeongbokgung.unity (Main Camera)
  - Assets/Scenes/LV_NetSpike.unity (Main Camera)
  - Assets/Tests/EditMode/HitFeedbackStateTests.cs
  - Assets/Tests/EditMode/HitFeedbackDataTests.cs
related_decisions: [DEC-056, DEC-027, DEC-020]
last_verified: 2026-11-09 (2인 Play)
read_when:
  - "피격 카메라 셰이크·붉은 비네팅·저체력 비네팅의 수치·색을 바꿀 때 (DA_HitFeedback만 바꾸면 됨)"
  - "셰이크 강도 옵션 슬라이더를 연결할 때 (HitFeedback.ShakeIntensityScale)"
  - "피격 외 다른 화면 연출(힐 플래시, 그로기 블러 등)을 같은 Volume·카메라 경로에 붙일 때"
  - "Cinemachine을 도입하거나 카메라 구조를 바꿀 때 (ThirdPersonFollowCamera.SetShakeOffset 대체)"
---

# 플레이어 피격 연출 (카메라 셰이크 + 피격 비네팅 + 저체력 비네팅)

## 1. 목적
개발자 지시(2026-11-09): 피격 시 카메라 셰이크와 붉은 비네팅, 저체력 시 맥동하는 비네팅을 넣는다. 2인 협동이므로 **피격당한 본인의 로컬 카메라에서만** 재생되고 동료 피격은 내 화면에 영향이 없어야 한다. 모든 수치는 데이터로 노출하고, 셰이크 강도 배율은 옵션 슬라이더 연결용으로 따로 둔다.

## 2. 조사로 확인한 사실 (2026-11-09)
| 항목 | 사실 |
|---|---|
| 카메라 | Cinemachine **미설치**. 씬 `Main Camera`에 직접 구현한 `ThirdPersonFollowCamera`(위치·회전을 LateUpdate에서 직접 씀) → 노이즈 오프셋 방식 |
| 렌더 파이프라인 | URP 17.3.0 (Unity 6000.3.27f1). `LV_DEV_Gyeongbokgung` 카메라 `renderPostProcessing=1`, `LV_NetSpike` 카메라는 꺼져 있었음(이번에 켬) |
| Volume | 시스템 씬(`LV_DEV_*`, `LV_NetSpike`)에는 Volume 없음. 아트 씬 `LV_ART_Gyeongbokgung`에 global Volume + `VP_LV_Z01_Mood`(검정 Vignette 0.269 등). 아트 씬은 아트 담당 소유라 수정하지 않음(DEC-049) |
| 피격 처리 지점 | 호스트 `NetworkPlayer.ServerApplyDamage` → `Health` NetworkVariable(Server 쓰기) → **소유자만** `NetworkPlayer.OnHealthChanged(Previous, Current)`(`IsOwner` 분기) → `PlayerCombatController.SetHealth`. 피격 이벤트는 따로 없고 HP 감소가 유일한 신호 |
| 시간 | 프로젝트는 `Time.timeScale`을 어디서도 바꾸지 않는다. 인벤토리 페이드만 unscaled 사용 |

## 3. 채택한 설계와 근거
```
Combat.Core (순수 C#)          Combat.Data (SO)                 Gameplay (네트워크 모름)                                  Networking
 FHitFeedbackTuning  규칙 수치   HitFeedbackData / FHitFeedbackConfig  HitFeedback (Main Camera)                                NetworkPlayer (소유자 분기)
 HitFeedbackState    시뮬레이션   Tuning + 표현(m·도·Hz·색·Volume)     Update: State.Tick(unscaledDt) → 카메라 오프셋·Volume weight     OnHealthChanged: HP↓ → Play(Δ/Max), SetHealthRatio(HP/Max)
                                 DA_HitFeedback.asset                ThirdPersonFollowCamera.SetShakeOffset(pos, rot)           스폰: FindFirstObjectByType<HitFeedback>, 이탈: Clear
                                 VP_HitFeedback.asset (Vignette)      Volume(global, priority 100, weight = 비네팅 강도)
```
- **로컬 전용 보장:** `OnHealthChanged`의 `IsOwner` 분기 안에서만 부른다. 동료의 HP 변화는 같은 콜백이 오지만 `!IsOwner`로 빠져나가므로 내 카메라는 변하지 않는다. RPC·NetworkVariable 추가 없음(동기화 비용 0).
- **셰이크(Cinemachine 없음):** `HitFeedback`이 펄린 노이즈로 위치(카메라 로컬 m)·회전(피치·요·롤 도) 오프셋을 만들어 `ThirdPersonFollowCamera.SetShakeOffset`에 넘긴다. 카메라는 추적 위치를 `SmoothedPosition`에 따로 들고 마지막에 오프셋만 더하므로 흔들림이 다음 프레임 보간에 섞이지 않고, 입력 각도(Pitch/Yaw)에도 누적되지 않는다. 셰이크 0이면 이전 동작과 동일. 카메라 부모 오브젝트를 새로 만드는 대안은 씬 계층 변경이라 피했다.
- **비네팅(겹치기):** 카메라에 전용 `Volume`(global, priority 100, `VP_HitFeedback`: 붉은 Vignette intensity 0.6)을 두고 **`weight`를 비네팅 강도(0~1)로** 쓴다. URP Volume 블렌딩은 weight만큼 스택 값에서 이 프로필 값으로 보간하므로, 아트 씬 무드 비네팅(검정 0.27)을 줄이지 않고 그 위에 붉은 비네팅이 올라간다. 런타임에 색·세기를 쓰는 대상은 `Volume.profile`(인스턴스 복사본)이라 에셋이 더럽혀지지 않는다. 대안(아트 프로필의 Vignette 값을 직접 조작)은 아트 소유 에셋 수정·값 충돌 때문에 제외.
- **규칙은 순수 C#:** 강도 계산·누적 상한·감쇠·페이드·맥동은 `HitFeedbackState`에 있어 EditMode 테스트로 완료 기준을 Play 없이 검증한다. `Tick(DeltaTime)`에 Gameplay가 `Time.unscaledDeltaTime`을 넘긴다.
- **데이터 주도(DEC-027):** 수치·색은 전부 `DA_HitFeedback`. 코드 기본값은 데이터가 비었을 때 Error 로그를 내는 대비용.

## 4. 규칙 (DA_HitFeedback 기본값, 전부 [임시])
| 항목 | 규칙 | 기본값 |
|---|---|---|
| 셰이크 강도 | `clamp(데미지비율 × ShakeStrengthPerDamageRatio, Min, Max)`. 연속 피격은 **남은 강도 + 새 강도를 `ShakeStackCap`으로 자름**, 타이머 재시작 | 배율 2, Min 0.15, Max 1, Cap 1.3 |
| 셰이크 지속·감쇠 | 지속 `lerp(MinDuration, MaxDuration, 데미지비율)`, 강도 × `(1−t)^DecayPower` (ease-out) | 0.15~0.25 s, 지수 2 |
| 셰이크 표현 | 강도 1 기준 위치 `ShakePositionMeters`, 회전 `ShakeRotationDegrees`, 노이즈 `ShakeFrequencyHz`; 최종 × `ShakeIntensityScale` | 0.12 m, 1.5°, 25 Hz, 배율 1 |
| 피격 플래시 | `clamp(데미지비율 × FlashIntensityPerDamageRatio, Min, Max)`를 즉시 켜고(기존 값과 max) `FlashFadeSeconds` 선형 페이드아웃 | 배율 2.5, 0.2~1, 0.4 s |
| 저체력 | 체력 비율 < `LowHealthThreshold`면 기본 강도 `lerp(Min, Max, (임계−비율)/임계)`, 주기 `LowHealthPulsePeriod` cos 맥동(깊이 `PulseDepth`), 목표로 `LowHealthFadeSeconds` 속도로 따라감(회복 시 같은 속도로 사라짐) | 0.3, 0.15~0.5, 1 s, 깊이 0.4, 페이드 0.6 s |
| 합성 | 비네팅 weight = `max(플래시, 저체력)`. 색은 두 값의 비율로 `FlashColor`↔`LowHealthColor` 보간 | 플래시 (0.8,0.05,0.05), 저체력 (0.55,0,0) |
| Volume | `VignetteFullIntensity`, `VignetteSmoothness`, `VolumePriority` | 0.6, 0.45, 100 |

데미지 비율 = `(Previous − Current) / MaxHealth`. 사망(HP 0)도 피격으로 처리돼 플래시가 나고, 체력 비율 0이라 저체력 비네팅은 최대로 맥동한다. 부활(0 → 양수)은 피격이 아니며 체력 비율만 갱신돼 저체력 비네팅이 페이드아웃된다.

## 5. 변경 파일·영향
- 추가: `Core/FHitFeedbackTuning.cs`, `Core/HitFeedbackState.cs`, `Data/HitFeedbackData.cs`, `Gameplay/Feedback/HitFeedback.cs`, `Assets/Data/Feedback/DA_HitFeedback.asset`, `Assets/Data/Feedback/VP_HitFeedback.asset`, `HitFeedbackStateTests.cs`(15), `HitFeedbackDataTests.cs`(3).
- 변경: `ThirdPersonFollowCamera.cs`(셰이크 오프셋 필드·`SetShakeOffset`·`SmoothedPosition` 보간 분리), `NetworkPlayer.cs`(필드 1, 스폰 시 탐색·초기 체력 비율, 이탈 시 `Clear`, `OnHealthChanged`에서 `Play`/`SetHealthRatio`, `ComputeHealthRatio`), `ProjectEXO.Gameplay.asmdef`·`ProjectEXO.Tests.EditMode.asmdef`(참조 추가 `Unity.RenderPipelines.Core.Runtime`, `Unity.RenderPipelines.Universal.Runtime`), 씬 `LV_DEV_Gyeongbokgung`·`LV_NetSpike`의 `Main Camera`(Volume + HitFeedback 컴포넌트, NetSpike는 `renderPostProcessing` 켬).
- 성능: 프레임당 펄린 노이즈 5회·float 몇 개·Volume weight 쓰기. 할당 없음(상태 객체 1개 스폰 전 생성). 비네팅이 0이면 weight 0이라 Volume 스택에 기여하지 않는다. 네트워크 비용 0.
- 어셈블리 의존: Gameplay → URP 런타임 참조 추가. `AssemblyLayoutTests`의 금지 목록(NGO·UGS·Networking·Session)과 무관.

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 (2026-11-09). Warning은 기존 CS0618 3건(NGO `RequireOwnership`, UGS `ReadOnlyTags`)뿐 |
| EditMode 전체 | PASS 292/292 | `run_tests(EditMode)` — 기존 274 + 신규 18 |
| 데이터 ↔ 에셋 | PASS | `HitFeedbackDataTests`: DA 범위, VP Vignette 오버라이드, priority |
| 완료 기준 — 데미지 클수록 강함 / 누적 상한 / ease-out / 플래시 페이드 / 저체력 맥동·회복 소멸 / max 합산 | PASS (규칙 수준) | `HitFeedbackStateTests` 15건 |
| 씬 연결 | PASS (직렬화 확인) | 두 씬의 `Main Camera`에 `Data`·`FollowCamera`·`FeedbackVolume` 참조와 `sharedProfile` 기록됨 |
| Play 2인 — 호스트 피격 → 호스트 연출 | PASS | §7 Run A: 적 실제 공격(20 피해)마다 `Health.OnValueChanged` → `Play(0.2)` → 비네팅 0.50·셰이크 0.40, Volume weight 추종, 카메라 셰이크 오프셋 적용. 픽셀: 플래시 유지 시 모서리 붉은기 −9.8 → +29.0 |
| Play 2인 — 클라이언트 피격 → 호스트 화면 불변 | PASS | Run A: 게스트 HP 50→40 시 호스트 HitFeedback 비네팅 0.00·셰이크 0.00 유지 |
| Play 2인 — 클라이언트 피격 → 클라이언트 연출 | PASS | Run B(메인=클라이언트): 내 HP 30→0 → 비네팅 0.75·셰이크 0.60, 50→30 → 0.50·0.40 |
| Play 2인 — 호스트 피격 → 클라이언트 화면 불변 | PASS | Run B: 호스트 HP 30→0 시 내 HitFeedback 0.00 유지(0.5 s) |
| 저체력 비네팅(양쪽) | PASS | 호스트 HP 20 → 0.16↑, HP 0 → 0.35~0.46 맥동, 부활 100 → 페이드아웃 0; 클라이언트 HP 0 → 0.25↑, 부활 50 → 페이드아웃 |
| 클론(Player 2) 화면 직접 관찰 | NOT RUN | 클론은 MCP에 연결되지 않아 화면·값을 읽을 수 없다. 대신 역할을 바꿔 메인 에디터에서 양쪽을 관찰했다 |

### Play 체크리스트 (개발자)
1. `LV_DEV_Gyeongbokgung` Host → 적에게 맞기: 카메라가 짧게(0.15~0.25 s) 흔들리고 붉은 비네팅이 즉시 켜졌다 0.4 s에 꺼진다. 큰 피해일수록 세다.
2. 연속으로 3~4회 맞기: 흔들림이 계속 커지지 않고 상한(1.3)에서 멈춘다.
3. HP 30% 미만: 붉은 비네팅이 약 1초 주기로 맥동한다. 물약(R)으로 회복하면 0.6 s에 걸쳐 사라진다.
4. 2인(MPPM): 동료가 맞을 때 내 화면은 흔들리지도 붉어지지도 않는다.
5. 콘솔 Error/Warning 없음. 아트 씬 무드 비네팅(검정)이 피격 비네팅 때문에 줄어들지 않는다.

## 7. 2026-11-09 "호스트에서 연출이 안 나온다" 조사 결과 (코드 결함 아님)
개발자 보고: 조인한 클라이언트에서는 나오는데 호스트가 맞으면 호스트 화면에 안 나온다. 요청대로 경로 1~6을 로그로 끊어 확인했다.

| # | 확인 항목 | 결과 (메인 에디터 = 호스트, Run A) |
|---|---|---|
| 1 | `ServerApplyDamage`가 호스트 플레이어에 실행 | PASS — 적 실제 공격으로 HP 40→20→0, 주입 호출 50→40 |
| 2 | `Health.OnValueChanged`가 호스트에서 발생, 구독이 늦지 않음 | PASS — 서버 쓰기 즉시 같은 프레임에 호출(prev=50 cur=40). 구독은 `OnNetworkSpawn`에서 초기값 설정 뒤, 첫 피해보다 먼저 |
| 3 | `OnHealthChanged` 소유자 분기 통과 | PASS — IsOwner=True·IsServer=True·IsHost=True·IsClient=True 모두 참, 조기 return 없음 → 콜백 직후 `HitFeedback.VignetteIntensity=0.25, ShakeStrength=0.2`(ratio 0.1) |
| 4 | HP 감소량 계산 | PASS — ratio = (Previous−Current)/MaxHealth = 0.1·0.2, 0이 되지 않음 |
| 5 | `HitFeedback` 탐색(NetworkPlayer.cs:210) | PASS — 호스트 필드 = `Main Camera/LV_DEV_Gyeongbokgung`, 그 카메라가 `Camera.main`이고 렌더 중(아트 씬 미리보기 카메라는 로더가 끔) |
| 6 | 화면 적용 | PASS — `SetShakeOffset` 오프셋 최대 0.0064 m(ratio 0.1), Volume weight 0.20→0.50 추종, `renderPostProcessing=True`. Game view 캡처 모서리 평균색 (42,45,60) → 플래시 중 (48,17,21) |

**실제 원인 — MPPM 클론이 옛 씬으로 Play한 상태에서 클론이 호스트였다.** 근거:
- 메인 에디터 로그(개발자 테스트 세션): `[CombatHud] 로컬 플레이어 바인딩: clientId=1 … isHost=False` → 메인은 **클라이언트**. 클론 로그 같은 세션: `clientId=0 … isHost=True` → 클론이 **호스트**.
- 클론은 13:46에 띄워졌고(클론 `Editor.log` 머리), 그 뒤 모든 Asset Pipeline Refresh가 `new=0, changed=0`. 16시경 저장한 `LV_DEV_Gyeongbokgung.unity`(Main Camera에 Volume·HitFeedback 추가)를 다시 읽지 않았다.
- 결정적: Play 진입 시 메모리 씬 스냅샷 `Temp/__Backupscenes/*.backup`에서 문자열 검색 — 메인: `ThirdPersonFollowCamera` 2건·`Gameplay.HitFeedback` **1건**, 클론(`Library/VP/mppm77ef85a5/Temp/__Backupscenes`): `ThirdPersonFollowCamera` 1건·`Gameplay.HitFeedback` **0건**. 즉 호스트(클론)의 카메라에는 HitFeedback·Volume 컴포넌트 자체가 없었다.
- 같은 현상이 2026-11-02에도 있었다(`Design/UI/Combat_HUD.md` §6.3: 클론 호스트에 HUD 미표시).

**조치:** 코드 결함이 아니므로 연출 코드·네트워크는 바꾸지 않았다. 조용히 빠지는 것을 막기 위해 `NetworkPlayer.OnNetworkSpawn`에 HitFeedback 미발견 **경고 1줄**만 추가했다(`NetworkPlayer.cs:216-220`; 정상 씬에서는 출력되지 않음). **씬·프리팹을 바꾼 뒤 MPPM 2인 테스트를 할 때는 Player 2를 비활성화 → 재활성화**해야 한다(`/combat-smoke` 사전 조건 2와 같음).

**재검증(Player 2 재기동 후):** Run A(메인=호스트)·Run B(메인=클라이언트, 태그 교대) 결과는 §6 표. 콘솔 Error 0(테스트 중 MCP 스크린샷 유틸의 `PlayerLoop … recursively` Error 1건은 MCP 도구 내부 문제로 프로젝트 코드와 무관, Error Pause를 유발해 재개함).

## 8. 미해결·위험
- 사망 중 저체력 비네팅이 최대로 맥동한다. 사망 연출을 따로 만들면 `SetHealthRatio` 호출을 사망 시 끄거나 별도 큐로 바꾼다 (제안).
- `HitFeedback`은 `FindFirstObjectByType`로 1회 탐색한다. 카메라가 여러 개인 씬(관전 카메라 등)이 생기면 로컬 카메라를 명시적으로 넘기는 API로 바꾼다 (제안).
- Volume은 카메라 오브젝트에 global로 붙어 있다. 피격 외 화면 연출(힐·그로기)을 더하려면 같은 `HitFeedback`에 상태를 추가하기보다 Volume을 공유하는 별도 컴포넌트로 나누는 편이 낫다 (제안).
- MPPM 클론은 디스크의 씬 변경을 자동으로 다시 읽지 않는다. 씬을 바꾼 뒤에는 Player 2를 재기동하지 않으면 옛 씬으로 Play해 "한쪽에서만 안 나오는" 현상이 재발한다 (§7).
- 셰이크가 `ThirdPersonFollowCamera` 전용 API에 묶여 있다. Cinemachine 도입 시 `SetShakeOffset` 호출부를 ImpulseSource로 바꾸면 된다 (규칙·데이터는 그대로).

## LV_Game 카메라 (2026-11-14, DEC-065)
정식 레벨 `LV_Game_Gyeongbokgung`의 Main Camera에는 `HitFeedback`·전용 `Volume`이 없었다(LV_Game은 2026-11-08에 LV_DEV에서 복사됐고 이 기능은 다음 날 LV_DEV·LV_NetSpike 카메라에만 붙었다) — 정식 흐름에서는 피격 셰이크·비네팅이 나오지 않던 상태. LV_DEV가 LV_Game을 Additive로 부르게 바꾸고 2인 Play를 돌리다 `no HitFeedback in scene` 경고로 발견해, LV_Game 카메라에 같은 값(`VP_HitFeedback` 전역 Volume 우선순위 100·가중치 0, `DA_HitFeedback`)으로 추가했다. `LevelSceneLoaderDataTests`가 검사한다. 추가 후 Play 확인은 NOT RUN.
