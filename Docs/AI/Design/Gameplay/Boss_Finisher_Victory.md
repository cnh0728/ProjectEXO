---
id: DESIGN-GAMEPLAY-009
area: gameplay
type: feature
status: implemented (컴파일 Error 0, EditMode 684/684 PASS 2026-11-22 사망 연출 개편 후; 개편 전 Play 1인 쌍검·배너·건너뛰기 PASS, 개편 후 Play NOT RUN, 활·2인 NOT RUN)
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/VictoryBannerTimeline.cs
  - Assets/Scripts/Combat/Core/EEnemyCue.cs
  - Assets/Scripts/Combat/Data/VictoryBannerData.cs
  - Assets/Scripts/Combat/Data/BossFinisherData.cs
  - Assets/Scripts/Combat/Data/PlayerAnimationSetData.cs
  - Assets/Scripts/Gameplay/Feedback/VictoryBanner.cs
  - Assets/Scripts/Gameplay/Feedback/SlowMotion.cs
  - Assets/Scripts/Gameplay/Feedback/BgmDuck.cs
  - Assets/Scripts/Gameplay/Feedback/VolumeWeightDriver.cs
  - Assets/Scripts/Gameplay/Enemy/IKillFinisherPresenter.cs
  - Assets/Scripts/Gameplay/Enemy/BossFinisherRules.cs
  - Assets/Scripts/Gameplay/Enemy/BossFinisherPlayer.cs
  - Assets/Scripts/Gameplay/Enemy/FinisherPosePlayer.cs
  - Assets/Scripts/Networking/NetworkEnemy.cs
  - Assets/Scripts/Networking/NetworkFinisherActor.cs
  - Assets/Scripts/Networking/PartyRespawnManager.cs
  - Assets/Scripts/Networking/Hud/VictoryBannerView.cs
  - Assets/Scripts/Networking/Hud/BossFinisherDebugKeys.cs
  - Assets/Tests/EditMode/VictoryBannerTests.cs
  - Assets/Tests/EditMode/BossFinisherTests.cs
  - Assets/VFX/Screen/SH_UI_InkSpread.shader
related_decisions: [DEC-089, DEC-078, DEC-071, DEC-074, DEC-018]
last_verified: 2026-11-22
read_when:
  - "보스 막타 컷씬(피니셔)·승리 배너를 고치거나 새 보스에 붙일 때"
  - "배너 문구·색·시간, 컷씬 카메라 컷·슬로모션 값을 바꿀 때"
  - "무기별 피니셔 클립을 바꿀 때 (DA_AnimSet_*)"
---

> 2026-12-12 DEC-195: 사망 뒤 몸이 입자로 분해되어 사라진다 — `Design/Gameplay/Boss_DeathDissolve.md`. 같은 날 `FinisherImpact` 큐의 임시 사망 입자 `PF_FX_Temp_Death` 연결을 비웠다(개발자 결정, 큐는 북 소리 자리로 남음). 테스트 `MiniBoss01_DeathEffect_MovedToFinisherImpact` → `MiniBoss01_HasNoEffectOnDeathCue`(임팩트 큐 연출 필수 조건 삭제).
> 2026-12-06 DEC-161: 컷신 뒤 "살이 풀리다" 배너는 꺼졌고 UI 명세서 14장 "퇴마 성공" 화면이 대신 뜬다 (`Design/UI/Death_Wipe_Defeat.md`). 아래 배너 설명은 코드가 남아 있어 기록으로 둔다.

# 보스 막타 컷씬 + 사망 연출(먹 번짐·자막)

## 1. 목적
미니보스를 처치하면 막타를 친 플레이어가 피니셔 동작을 하고, 맞는 순간 보스가 쓰러지며(사망 클립), 컷씬이 끝나면 사망 연출(배너)이 나온다. [2026-11-22 변경] 개발자 요청 "미니보스 사망 연출 개편": "BOSS DEFEATED" 대신 화면 가운데에 먹이 번지고(인벤토리와 같은 먹 이미지) 그 위에 덕온공주체 "살이 풀리다"가 좌→우로 드러나는 약 7초 연출 (§4). [같은 날 변경] 처음 구현한 "가장자리에서 중앙으로 번짐"은 개발자 Play 확인 뒤 "인벤토리때처럼 가운데에 먹이 번지고"로 바꿨고, 글씨가 두껍다는 지적에 굵기를 줄였다. 문구·색·시간은 보스별 데이터. 개발자 요청(2026-11-22): 막타 컷씬 + 피니셔 동작 포함, 두 명 모두 같은 컷씬, 컷씬이 끝난 뒤 배너, 보스 사망 클립 `KillerDoll_Death02`.

## 2. 기존 동작
- 보스 HP 0 → 호스트 `NetworkEnemy.ServerDie` → `StateValue = Dead` + `DeathRpc` → 모든 피어에서 바로 사망 트리거. 사망 클립은 영웅 클립 `A_Hero_DualBlade_Dead_02`.
- Dead 상태 전환 큐 `EEnemyCue.Death`에 임시 사망 입자 `PF_FX_Temp_Death`가 붙어 있었다.

## 3. 흐름 (구현됨)
| 시각 | 일 | 어디서 |
|---|---|---|
| 0.0 | 막타 명중 → 호스트가 막타 친 사람을 실어 `DeathRpc(bHasKiller, KillerRef)` | `NetworkEnemy` |
| 0.0 | 각 피어: 입력 잠금(=무적, 기존 `NetworkPlayer.ServerApplyDamage`가 잠금 중 피해를 무시), 레터박스, 인벤토리 닫기, 보스는 그로기(휘청) 자세로 대기 | `BossFinisherPlayer.TryPlayFinisher` |
| 0.0 | 처치자 소유자만 자기 캐릭터를 옮긴다: 근접은 보스 중심에서 1.8m 정면·보스를 봄, 활은 제자리에서 보스를 봄. 다른 피어는 NetworkTransform으로 따라온다 | `BossFinisherRules.GetStandPose`, `NetworkFinisherActor.PlaceForFinisher` |
| 0.0~ | 처치자 피니셔 동작 — 각 피어가 로컬로 Playable 출력 하나를 애니메이터 위에 덮어 재생 (`AC_Player` 수정 없음, 네트워크 메시지 없음) | `FinisherPosePlayer` |
| 임팩트 | 보스 사망 트리거(호스트 것이 NetworkAnimator로 퍼짐) + `EEnemyCue.FinisherImpact`(사망 입자·**낮은 북 1회 자리**) + 슬로모션 0.4배 **0.8초**(실제 시간, 사망 연출 개편 요청값) | `BossFinisherPlayer.PlayImpact` |
| 임팩트 + 2.0초 | 컷씬 끝: 잠금·레터박스 해제, 카메라 0.6초에 플레이어 시점으로, 사망 연출 시작 — 보스당 1회(`bBannerShown`) | `BossFinisherPlayer.Finish` |
| 연출 0~7.0초 | 아래 §4 | `VictoryBannerView` |

- 임팩트 시각 = 피니셔 클립 길이 × `ImpactNormalizedTime` ÷ 배속. 쌍검 0.825초, 활 1.58초. 처치자가 없거나(발화 피해로 죽음 — 마지막으로 때린 사람을 쓴다, 접속 끊김) 클립이 없으면 `FallbackImpactSeconds` 0.4초, 카메라만.
- 건너뛰기 키(`GameplayInputLock.SkipPressed`): 임팩트 전이면 바로 임팩트(슬로모션 없이) → 컷씬 끝 → 배너. 자기 화면만 넘어간다.
- 컷씬 중 부활 게이지는 멈춘다 (`PartyRespawnManager`: 입력 잠금 중에는 게이지를 올리지도 줄이지도 않음). 진입 컷씬에도 같이 적용된다.
- 피니셔 연출이 없는 적(금군 등)은 `KillFinisherPresenters`가 비어 예전처럼 바로 사망 트리거.

## 4. 사망 연출 타임라인 (`FVictoryBannerTiming`, 실제 시간) — [2026-11-22 변경] 개편
시작 시점: 막타 컷씬이 끝나는 순간(개발자 결정 "권장안대로" — 사망 순간 슬로모션·북은 컷씬 임팩트에 둔다, DEC-089 "컷씬이 끝난 뒤" 유지).

| 시각 | 일 |
|---|---|
| 0.0~0.8 | 채도를 낮추며 어두워짐 (전용 global Volume `VP_VictoryBanner`: 비네트 0.42 + 채도 -40 + 노출 -0.25, weight 0→1 smoothstep). BGM 배율 0.3으로 0.8초 |
| 0.8~2.3 | 먹 번짐: 셰이더 진행도 `_Spread` 0→1 (ease-out). 먹 영역(화면 가로 12.5~87.5%·세로 30~70%) 가운데에서 노이즈로 불규칙하게 바깥으로 퍼지고, 번지는 경계 쪽은 옅고(0.35) 안쪽은 진함. 다 번지면 먹 이미지 모양(`T_UI_InkWash`)을 채운다 |
| 1.5~3.3 | 자막 "살이 풀리다"가 좌→우로 드러남 (정점 알파, 경계 폭 자막 폭의 20%). 같은 순간 `Stinger`(가야금·대금 한 음) |
| 5.0~6.5 | 자막 페이드아웃 (smoothstep). 5.0초부터 BGM 2.0초에 걸쳐 원복 |
| 6.5~7.0 | 먹 번짐·어둡게가 걷히며(진행도 절반으로 줄고 알파 0) 원래 화면. 총 7.0초 |

- 단독 재생 옵션(컷씬 없는 보스): `bSlowMotion`이면 0.0초에 슬로모션 0.4배 0.8초 + `SlowMotionImpact`(낮은 북). 미니보스 1은 꺼 둠(컷씬이 맡음).
- 입력 잠금 옵션 `bLockInput`(기본 꺼짐 — 조작 유지).
- 안전 중단(`VictoryBannerView.StopImmediately`): 활성 씬이 바뀔 때(`SceneManager.activeSceneChanged`), 시작 때 살아 있던 로컬 플레이어가 죽거나 사라질 때(재생 중에만 매 프레임 `NetworkPlayer.Local` 확인). 잠금·BGM·Volume·슬로모션·먹·자막을 모두 되돌린다.
- 중복 방지: `BossFinisherPlayer.bBannerShown` — 같은 보스 인스턴스는 사망 연출을 한 번만 띄운다. 뷰는 재생 중 다시 `Play`가 오면 이전 것을 멈추고 새로 시작한다.

### 조절 위치
- `Assets/Data/Feedback/DA_VictoryBanner_MiniBoss01`:
  - 문구 `Text`, 색 `TextColor`, 크기 `FontSize`, 자간 `CharacterSpacing`, 글로우 `GlowColor`·`GlowSoftness`·`GlowDilate`, 굵기 `FaceDilate`, 드러남 경계 `RevealSoftness`
  - 먹 `InkColor`(이미지에 곱하는 색·진하기)·`InkReach`(다 번졌을 때 경계 거리)·`InkEdgeNoise`·`InkNoiseScale`·`InkEdgeSoftness`·`InkFadeWidth`·`InkEdgeAlpha`(경계 쪽 진하기)
  - 어둡게 `DimWeight`, 시간 `Timing`(각 시각·길이 초), 소리 `Stinger`·`BgmDuckVolume`·`BgmDuckFadeSeconds`·`BgmRestoreSeconds`, 단독 슬로모션 `bSlowMotion`·`SlowMotionSeconds`·`SlowMotionImpact`, `bLockInput`
- 글꼴: 프리팹 `PF_UI_VictoryBanner`의 `Canvas/Text/Label` 폰트(`KR_Deogon SDF`). 자막 위치: 같은 라벨의 앵커(가로 10~90%, 높이 42~58%). 먹 영역: `Canvas/Ink` 앵커(가로 12.5~87.5%, 세로 30~70%).
- 글씨 굵기: `FaceDilate` -0.25(얇게), 글로우 `GlowDilate` 0·`GlowSoftness` 1·알파 0.22 — 글로우 두께를 양수로 두면 글자가 두꺼워 보인다.
- 컷씬 슬로모션·북: `Assets/Data/Combat/DA_BossFinisher_MiniBoss01` `SlowMotionSeconds`(0.8), 북 소리는 `DA_EnemyFeedback_MiniBoss01`의 `FinisherImpact` 큐 Clips.
- 디버그: 에디터·개발 빌드에서 **F2** = 사망 연출만 즉시(보스 프리팹 `BossFinisherDebugKeys.BannerKey`), F10 = 막타 처치(컷씬 → 연출).
- 붙은 프리팹 (2026-12-05): `PF_Enemy_MiniBoss01`, `PF_Enemy_MiniBoss02`. 미니보스 2는 `BossFinisherPlayer`가 없어 F2는 동작하지 않고 F1(HP 10%↓, 4번이면 60% → 페이즈 2 전환)·F10만 쓴다. 전투 시작 전(PreFight·Intro)엔 보스 무적이라 안 깎인다.
- 전체를 한 번에 늘리고 줄이려면 코드에서 `FVictoryBannerOptions.DurationScale`.

### 재사용 (미니보스 2·3)
1. `DA_VictoryBanner_MiniBoss01`을 복제해 `Text`(예: "꽃이 지다")·`TextColor`·`InkColor`만 바꾼다.
2. `DA_BossFinisher_MiniBoss01`을 복제해 `Banner`를 1의 에셋으로, 사망 클립 길이에 맞춰 `PostImpactSeconds`를 바꾼다.
3. 보스 프리팹 루트에 `BossFinisherPlayer`(데이터·`EnemyAnimatorDriver`·`EnemyFeedbackPlayer`)와 필요하면 `BossFinisherDebugKeys`를 붙이고, `DA_EnemyFeedback_*`의 사망 연출을 `FinisherImpact` 큐에 둔다. 코드 수정 없음.
- 글자가 덕온공주체에 없으면 대체 폰트(`KR_Serif SDF`)로 그려진다 — `VictoryBannerTests.MiniBoss01Banner_FontHasEveryGlyph`가 미니보스 1 문구를 원본 TTF로 검사한다. 새 보스 데이터를 만들면 같은 검사를 그 에셋에도 붙인다.
- 배너만 따로 띄우기: `VictoryBanner.Play(data)` 또는 `VictoryBanner.Play(data, options)`.

## 5. 데이터·에셋
| 에셋 | 내용 |
|---|---|
| `Assets/Art/Animation/MiniBoss_01/A_MiniBoss01_Death.anim` | `KillerDoll_Death02` 복제(외부 팩 원본 무수정, DEC-074 규칙), Loop 끔, XZ 위치 포즈에 굽기(제자리에서 넘어짐), 2.0초. `AC_Enemy_MiniBoss01` Death 상태 |
| `Assets/Prefabs/UI/PF_UI_VictoryBanner.prefab` | [변경] Overlay Canvas(정렬 250, 평소 꺼짐, 1920×1080 기준 높이 맞춤) > `Ink`(RawImage, 텍스처 `T_UI_InkWash` — 인벤토리와 같은 이미지, 화면 가운데 앵커 가로 12.5~87.5%·세로 30~70%, 평소 꺼짐) + `Text`(CanvasGroup) > `Label`(TMP, `KR_Deogon SDF`) / `ScreenDim` Volume(우선순위 90) / 2D AudioSource. 띠·불씨 파티클은 뗐다 |
| `Assets/VFX/Screen/SH_UI_InkSpread.shader` (`EXO/UI/InkSpread`) | [새로, 같은 날 변경] UI 호환(스텐실·RectMask2D 클립) 먹 번짐. 먹 영역 중심에서의 거리(타원)에 절차적 값 노이즈(해시, 2옥타브, 텍스처 없음)를 더해 진행도 경계를 만들고, 경계 쪽 옅게 → 안쪽 진하게. 알파는 먹 이미지 알파 × 번짐 마스크. 처음 구현은 화면 가장자리 → 중앙이었다 |
| (삭제됨) `Assets/VFX/Screen/T_FX_InkNoise.png` | 처음 구현(가장자리 번짐)의 노이즈 텍스처. 가운데 번짐으로 바꾸며 셰이더 안 노이즈로 대체돼 참조가 없어 개발자 승인("지워 주세요")으로 png·meta를 Windows 휴지통으로 옮겼다 (미체크인 파일) |
| `Assets/VFX/Screen/M_UI_InkSpread.mat` | [새로] 위 셰이더. 실행 중에는 뷰가 인스턴스 1개를 만들어 파라미터만 바꾼다 |
| `Assets/Data/Feedback/VP_VictoryBanner.asset` | 비네트·색 보정 프로필 (그대로) |
| `DA_EnemyFeedback_MiniBoss01` | 사망 입자 줄의 큐 Death(10) → FinisherImpact(14) |
| (삭제됨) `T_FX_VictoryBand.png`·`T_FX_SoftDot.png`·`M_FX_VictoryEmber.mat` | 이전 배너의 띠·불씨. 개편으로 참조가 없어져 개발자 지시("안쓰는 에셋 3개지워줘")로 .meta와 함께 Windows 휴지통으로 옮겼다(2026-11-22, 체크인된 적 없음 — cs:82에서 제외) |

- 폰트: 덕온공주체 TTF는 원본 그대로이고, DEC-091에서 만든 TMP Dynamic SDF `KR_Deogon SDF`(실행 중 원본 TTF에서 필요한 글자만 그림, 빌드 때 동적 데이터 비움)를 다시 썼다. 새 폰트 변환은 없다(개발자 결정 "권장안대로", 라이선스 판단은 개발자). [2026-11-22 21:44 복구] 이 에셋은 만든 뒤 머티리얼·아틀라스 하위 에셋과 최종 설정이 한 번도 파일로 저장되지 않았다 — 프로젝트의 `DynamicFontSaveGuard`(`Assets/Editor/DynamicFontSaveGuard.cs`, 11-04)가 `Assets/Art/UI/Fonts/` 안 Dynamic 폰트의 자동 저장을 막기 때문. Unity가 메모리 부족으로 꺼진 뒤 두 프리팹의 머티리얼 참조가 끊겨 `MissingReferenceException`이 났고, 같은 GUID로 다시 만들어 가드의 1회 통과로 저장, 두 프리팹(`PF_UI_VictoryBanner`·`PF_UI_BossHealthBar`) 라벨 머티리얼을 새 하위 에셋으로 다시 연결했다(개발자 승인 "1~3번 진행"). 이후 이 폰트를 다시 만들거나 설정을 바꾸면 메뉴 `ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)`로 저장해야 한다. `VictoryBannerTests.DeogonFont_*`가 파일 저장·프리팹 참조를 검사한다.
- 글로우: 폰트 셰이더가 모바일 SDF라 Underlay로 그린다(재생 때 라벨 인스턴스 머티리얼에 한 번 설정).
- 자막 드러남: TMP 모바일 SDF 셰이더는 RectMask2D의 부드러운 경계(`_UIMaskSoftnessX`)를 지원하지 않아(에디터에서 속성 확인), 마스크 대신 TMP 정점 색 알파를 가로 위치로 계산한다(`TMP_Text.UpdateVertexData(Colors32)`). TMP가 메쉬를 다시 만들면(`OnPreRenderText`) 다음 프레임에 다시 적용한다.

## 6. 성능 설계
- 평소: Canvas·먹 이미지·Volume 꺼짐, 뷰 컴포넌트 `enabled = false`(LateUpdate 호출 없음) → 그리기·매 프레임 비용 0. 프리팹은 처음 재생할 때 한 번 만들고 다시 쓴다(DontDestroyOnLoad).
- 재생 중: 전용 Canvas 1개에 가운데 RawImage 1장(화면의 약 30% 면적, 텍스처는 인벤토리와 같은 `T_UI_InkWash` — 새 텍스처 메모리 없음, 머티리얼 파라미터 2개만 매 프레임) + TMP 라벨 1개. 다른 HUD Canvas는 다시 그리지 않는다.
- 먹 진행도는 머티리얼 값이라 Canvas 재구성이 없다. 자막 알파는 CanvasGroup(페이드)·정점 색(드러남 1.8초 동안만, 글자 5개 = 정점 20개) 갱신.
- 타임라인 평가는 할당 0 (`Timeline_Evaluate_DoesNotAllocate`, 1000회 0바이트).
- 노이즈는 셰이더 안에서 계산(픽셀당 해시 8회) — 먹 영역에서만. 픽셀 비용은 Play 측정 필요.
- 제안(미적용): `T_UI_InkWash`가 무압축 RGBA32(2048×1152, 약 9MB)다. 압축하면 줄지만 인벤토리에도 영향이 있어 별도 결정.
- 이전 배너 측정(개편 전, §7): 켬/끔 SetPass +3, 배치·프레임 차이 측정 오차 안. 개편 후 같은 조건 측정은 NOT RUN.

## 7. 검증
- **[2026-11-22 덕온 폰트 에셋 복구]** 컴파일 Error 0, EditMode 687/687 PASS(새 검사 3개: 폰트 파일 저장·두 프리팹 머티리얼 참조), 오프스크린 렌더로 두 프리팹 글자 확인, 테스트 뒤 에디터 프로파일러 꺼짐 확인, 원본 TTF 해시·`.meta` GUID 그대로. 폰트 머티리얼이 없을 때 연출이 예외로 멈추지 않게 [VictoryBannerView] 에러 로그만 남기도록 가드. Play NOT RUN
- **[2026-11-22 가운데 먹 번짐·얇은 글씨로 변경]** (개발자 Play 확인 뒤 "인벤토리때처럼 가운데에 먹이 번지고… 글씨체 너무 두꺼운데", 계획 승인 "권장안대로 진행")
  - 컴파일 Error 0·셰이더 메시지 0 — PASS
  - EditMode 684/684 — PASS (첫 실행은 626/684에서 Play Mode 진입·어셈블리 리로드가 겹쳐 테스트 러너가 중단 — 테스트 실패 아님, 다시 실행해 통과)
  - 오프스크린 렌더 (프리팹 그대로, 960×540, 진행도 0.3·0.65·1.0 + 자막) — PASS: 가운데에서 불규칙하게 퍼져 먹 이미지 모양을 채움, 자막이 먹 안에 가늘게 보임. 글씨 굵기 3가지 비교 렌더로 -0.25 선택
  - Play NOT RUN
- **[2026-11-22 사망 연출 개편]**
  - 컴파일 Error 0 — PASS
  - EditMode 전체 684/684 — PASS (`VictoryBannerTests` 6개: 타임라인 박자·길이 배율·할당 0·BGM 덕킹·데이터/프리팹 연결·글리프. `BossFinisherTests`의 슬로모션 기대값을 0.6 → 0.8로 갱신 — 요청값 변경, 갱신 전 실행에서 이 1건만 FAIL)
  - 먹 번짐 오프스크린 렌더 (미리보기 씬, 640×360, 진행도 0.35·0.7·1.0) — PASS: 가장자리에서 불규칙하게 들어오고 안쪽이 옅음, 중앙은 비어 있음
  - 자막 모양·글로우·드러남, 실제 타이밍, 씬 전환·플레이어 사망 중단, 배치·SetPass 전·후 비교 — NOT RUN (Play 필요)
  - Play 체크리스트: ① F2 → 0.8초까지 채도 낮춤, 0.8초 먹 번짐, 1.5초 자막 좌→우, 5.0초 페이드, 7.0초 원래 화면 ② 창 크기·비율을 바꿔도 자막 가운데·먹이 네 가장자리 ③ 연출 중 플레이어 사망(디버그) → 즉시 원래 화면·조작 가능 ④ F10 막타 → 컷씬 임팩트 슬로모션 0.8초 → 컷씬 끝 → 연출 1회 ⑤ 1인 배너 끔/켬 배치·SetPass·프레임 시간
- 아래는 개편 전(BOSS DEFEATED 배너) 기록이다.
- 컴파일 Error 0, EditMode 667/667 PASS (2026-11-22, 새 13개: `VictoryBannerTests` 4, `BossFinisherTests` 9 — 사망 복귀 회귀 테스트 포함).
- **Play 1인 (2026-11-22, AI 실행, 개발자 승인 "AI가 1인 실행", `LV_DEV_Gyeongbokgung` 호스트, Game 뷰 1691×846)** — 프레임마다 상태를 기록하는 에디터 측정기로 확인:

| 항목 | 결과 | 판정 |
|---|---|---|
| 처치자 정렬 | 보스 정면 5m에서 처치 → 1.8m로 옮겨짐 | PASS |
| 피니셔 동작 덮어쓰기 (Playable) | 오른손 높이(루트 기준) 대기 0.99m → 0.56(첫 찍기) → 1.52(들어 올림) → 0.49m(임팩트) | PASS |
| 임팩트·슬로모션 | 컷씬 0.85초에 `timeScale` 0.40, 실제 약 0.6초 뒤 1.00 복귀, 보스 Death 진입 | PASS |
| 보스 사망 동작 유지 | **FAIL → 수정**: Death 0.2초 뒤 Groggy로 되돌아감. 원인 `AnyState → Groggy (bGroggy)` 전이 + 피니셔 대기용 bGroggy가 켜진 채. 임팩트 때 bGroggy를 끄도록 고침(`BossFinisherPlayer.PlayImpact`). 같은 컨트롤러 수동 평가로 수정 전 2.3초 내내 Groggy / 수정 후 Death 끝까지 유지 확인, 회귀 테스트 추가. **수정 후 Play 재확인 (같은 날, 개발자 승인 "AI가 다시 실행")**: 임팩트 0.83초에 bGroggy 꺼짐, 0.90초 Death 진입, 처치 뒤 8.9초까지 Death 유지(정규화 4.05 — 마지막 자세 고정), 캡처로 쓰러진 채 배너가 뜨는 것 확인 | PASS (수정 후) |
| 잠금·레터박스 | 컷씬 동안 잠금·레터박스 켜짐, 끝나면 둘 다 꺼지고 배너 시작 (임팩트 + 2.0초) | PASS |
| 배너 타임라인 | 0.29초 Volume 0.59, 0.6초까지 글자 0, 1.74초 글자 1.0, 1.29초부터 불씨(최대 37개 관찰), 3.14초 페이드 시작, 약 4.5초에 꺼짐 | PASS |
| 배너 화면 | Game 뷰 캡처: 가운데 아래 금색 "BOSS DEFEATED", 글로우, 비네트·채도 낮춤 확인. 띠는 어두운 장면에서 거의 보이지 않음, 불씨는 작고 은은함 → 조정 후보 | PASS (조정 후보) |
| 건너뛰기 | 컷씬 0.33초에 건너뛰기 → 같은 프레임 임팩트(슬로모션 없음)·잠금 해제·배너 시작 | PASS |
| 막타 순간 끊김 | 처치 호출 1.3ms, 전후 프레임 5.4~10.6ms (처음 본 0.8초 끊김은 측정 도구 MCP 호출 때문 — 호출 밖에서 다시 재서 확인) | PASS |
| 활 막타 | 캐릭터가 활을 갖고 있지 않아 실행 못 함 | NOT RUN |
| 2인 | — | NOT RUN |

- **배너 비용 측정 (같은 카메라·같은 자리, 에디터, 배너 끔 87프레임 vs 켬 1.5~3.0초 81프레임)**: 배치 평균 1133.1 → 1133.0 (장면 변동 ±55 안, 차이 구분 안 됨), SetPass 308.0 → 310.8 (+3), 프레임 6.4 → 6.5ms. 측정: `UnityStats`·`Time.unscaledDeltaTime`.
- 캡처 주의: 에디터 업데이트 문맥에서 `ScreenCapture`를 부르면 Game 뷰가 아닌 크기(1002×564)로 찍혀 오버레이 UI가 어긋나 보인다. Game 뷰에 포커스를 주고 찍어야 한다.
- Play 체크리스트 (남은 것):
  1. 에디터·개발 빌드에서 `F9` → 배너만. 0.6초 텍스트, 1.0초 불씨, 3.0초 페이드, 4.5초에 원래 화면. 창 크기를 바꿔도 가운데 아래·불씨가 화면 아래에서.
  2. 호스트에서 보스 앞 `F10` → 내 캐릭터 막타 처치: 레터박스·잠금, 쌍검이면 보스 앞 1.8m로 이동 후 내려찍기, 두 번째 찍기에 보스가 Death02 + 슬로모션, 약 2.8초 뒤 배너.
  3. 활로 막타: 제자리에서 Skill01, 1.58초에 사망.
  4. 건너뛰기 키: 바로 사망·배너.
  5. 2인: 두 화면 모두 컷씬, 동료가 쓰러져 있으면 컷씬 중 게이지 정지 후 다시 진행, 컷씬 중 피해 없음.
  6. 피니셔 동작이 컨트롤러 포즈를 덮는지(Playable 두 번째 출력 가중치 1) — 안 덮이면 §8.

## 8. 미해결·위험
- Playable 덮어쓰기는 1인 Play에서 동작 확인(§7). 2인에서 상대 화면의 처치자 포즈는 미확인.
- 디버그 처치(`F10`)를 전투 시작 전에 쓰면 흑백 화면(전투 시작에 풀림)이 남은 채로 컷씬이 나온다 — 디버그 경로만의 모습.
- **피니셔 클립은 임시**: 쌍검 `A_Hero_DualBlade_Attack_StingDown`(임팩트 55% = 두 번째 내려찍기), 활 `A_Hero_Archer_Skill01`(65% = 시위 놓음, 화살은 나가지 않음). 포즈 샘플링으로 정함. 전용 클립이 오면 데이터만 바꾼다.
- **사운드 없음**: 낮은 북(`FinisherImpact` 큐 Clips 또는 단독 재생용 `SlowMotionImpact`), 가야금·대금 한 음(`Stinger`) 슬롯만 있다. BGM 시스템이 없어 `BgmDuck`은 배율만 계산한다 — BGM 재생기가 생기면 `BgmDuck.CurrentScale`을 곱한다.
- **2인 시차**: 각 피어가 사망 RPC를 받은 순간 시작하므로 RTT/2만큼 어긋난다. 보스 사망 트리거는 호스트 박자 기준이라 클라이언트에서는 자기 임팩트보다 그만큼 늦게 넘어질 수 있다.
- **슬로모션은 각 피어의 `Time.timeScale`**: 0.6초 동안 호스트의 시간 기반 로직(다른 적·쿨다운)도 느려진다. 컷씬 중이라 조작은 없다.
- 처치자 이동은 장애물 검사를 하지 않는다(보스 구역이 평지라 가정). 보스 사망 클립의 루트 이동은 포즈에 굽혀 제자리 — 넘어지는 모양이 어색하면 클립 설정을 다시 본다.
- 건너뛰기는 자기 화면만 넘긴다. 호스트가 넘기면 보스 사망 동작이 두 화면 모두 앞당겨진다.
