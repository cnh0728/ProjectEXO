---
id: DESIGN-UI-HUD-SPEC
area: ui
type: design-rationale
status: implemented
related_decisions: [DEC-225, DEC-224, DEC-160, DEC-159, DEC-091, DEC-094, DEC-083]
last_verified: 2026-12-17
read_when:
  - "HUD(내 HP·기력, 보스 바, 일반몹 HP, 연계 표식, 알림, 줍기 안내, 퀵슬롯)의 위치·크기·색·문구·시간을 바꿀 때"
  - "게이지 줄어든 구간 규칙이나 알림을 새로 추가할 때"
---

# HUD — UI 명세서 2단계 (DEC-160)

## 1. 목적
기획 "UI 명세서"(2026-12-03 초안) 8장 HUD를 그대로 맞춘다. 수치·문구·색·그림은 `Assets/Data/UI/DA_Hud.asset`(`HudData`)과 `DA_BossHealthBar_*`에 둔다. 좌표는 1920×1080 피그마 왼쪽 위 기준.

## 2. 기존 동작
- 내 HP·기력과 동료 HP 막대가 왼쪽 위에 있었다(`CombatHud` 인라인 설정 필드). 줄어든 구간 없음.
- 보스 바는 장식 프레임 한 장 위에 태세 → HP 순(태세가 위).
- 일반몹 HP는 항상 보였고, 연계 표식은 화면 아래 줄로 표시(DEC-083).
- 아이템 획득·장착 칸 알림은 인벤토리의 `ItemNoticeToast`. 인벤토리 가득 알림 없음. 줍기 범위 2m.

## 3. 항목별 구현 (구현된 사실)
| 명세 | 내용 | 코드 |
|---|---|---|
| 공통 | 줄어든 구간 = 같은 색을 `LostLighten`만큼 옅게, 0.5초 유지 → 0.3초 줄어듦, 늘 때는 바로 | `UiGauge`(`BossGaugeDelayTracker`) |
| E01 | **명세 바 제거 (DEC-210).** 체력 = 화면 기준 캐릭터 왼쪽(기력 원 아래) 오행주머니의 끈 길이(두 사람 모두 보임, 컷씬 중 숨김). 위치·따라오는 시간·흔들림은 `PF_HealthPouch` | `HealthPouch`, `NetworkPlayer.HealthPouch.cs`, `SH_CH_HealthPouch` |
| E02 | **명세 바 제거 (DEC-209).** 기력 = 캐릭터 왼쪽 위(오행주머니 위)를 따라다니는 노란 원(지름 64px, 쓰면 나타나고 다 차면 0.6초 뒤 사라짐). 부족하면 0.3초 동안 2번 빨갛게 깜빡임. 수치는 `DA_Hud` `StaminaRing*` | `StaminaRing`, `PlayerCombatController.StaminaShort` |
| E05·E06 | 보스 바 폭 1200·높이 80·아래 125. 이름 → HP(36) → 태세(20), 막대마다 테두리(`BarFrame`). 태세: 그로기 중 노란색으로 비웠다가 그로기 시간만큼 다시 참, 끝나면 0.5초 동안 목표까지 | `BossHealthBar.Posture.cs`, `BossHealthBarSource.PushPosture` |
| E07 | 보스에게만. 락온 조준점 위치에 붙어 따라감(명세). **모양은 DEC-083 초안(DEC-164, 개발자 지시 — 명세 그림과 다름):** 지름 56 남은 시간 원(바탕 흰색 18%) + 가운데 마름모 18 + 아래 글자 14 "내 표식"/"동료 표식", 내 표식 벚꽃색·동료 표식 하늘색, 동료 표식이면 바깥 강조 고리 1.22배(미색 #F4EAD0, 명세). 등장 1.35배→1배 0.15초, 발화 = 1.8배로 커지며 0.25초 사라짐 | `CoopMarkIndicator`, `CombatHud.FindMarkedBoss` |
| E08 | 머리 위 월드 UI, 폭 `MobBarWorldWidth` 1.2m(높이는 280×16 비율) — 멀수록 작아지고 벽에 가려짐 (2026-12-09 개발자 지시로 화면 고정 크기에서 변경), 전투 상태만(`HudVisibilityRules.IsMobBarVisible`), 40m 안 | `EnemyHealthBarLayer` |
| E09 | 1406,595부터 아래로 최대 3개, 3초, 0.2초 페이드, 같은 알림 합침. 동료 사망(붉은 글), 획득(을/를 자동), 인벤토리 가득, 장착 칸 +1(흰 글) | `HudToastQueue`(Core), `HudToastStack`, `CombatHud.Notices.cs` |
| E10 | 줍기 가능한 아이템 위 151×80, E 키 칸(`DA_UiCommon`) + "줍기". 범위 1m | `HudPickupPrompt`, `PF_Item_*` |
| E03 | 퀵슬롯 1702,873 · 136×136, R 40×40 오른쪽 위, 개수 40×40 오른쪽 아래, 0개 회색 | `PF_UI_QuickSlot` |

## 4. 데이터 흐름
- 인벤토리 가득: 호스트 `NetworkWorldItem`에서 `ServerTryAdd` 실패 → `NetworkPlayer.ServerNotifyInventoryFull()` → 주운 사람에게만 `NotifyInventoryFullRpc` → `LocalInventoryFull` 이벤트 → 알림.
- 동료 사망: `CombatHud`가 동료 사망 상태 변화(산 → 죽음)를 보고, 내가 살아 있을 때만 알림.
- 보스 그로기 시간: 호스트 설정 `Config.Rules.GroggyDuration`(아이템 보정 미반영 — shortcut).

## 5. 측정 (DEC-039, EditMode `UiBatchingBenchmarkTests`, 에디터, 같은 조건)
| 항목 | 전 | 후 |
|---|---|---|
| CombatHud (적 바 4 + 이름표, 움직임) | 4 batch · 2 canvas · 424 verts · BuildBatch 0.0155 ms/61f | 4 batch · 2 canvas · 168 verts · 0.0144 ms/60f |
| 보스 바 (HP 70%·태세 60%, 피격 후 정지) | 2 batch · 1 canvas · 44 verts · 정지 시 Update 꺼짐 | 2 batch · 1 canvas · 120 verts · 정지 시 Update 꺼짐(tickFrames 1) |
| 퀵슬롯 (개수 3) | 3 batch · 2 canvas · 72 verts | 3 batch · 2 canvas · 72 verts |

임시 테두리 때는 보스 바가 3 batch였다(테두리가 `SA_UI_Common`에 있어 텍스처가 갈림). 정식 테두리를 같은 그림 2벌로 나눠 보스용 `T_UI_BossBarFrame`을 `SA_UI_BossBar`에 넣어 2 batch로 돌아왔다(측정).

## 6. 임시 아트·임시값
- 정식 그림(VARCO A안, 2026-12-06 개발자 선택, `AI_Asset_Sources.md` P24~P27): 게이지 테두리 `T_UI_GaugeFrame`·`T_UI_BossBarFrame`, 연계 고리 `T_UI_LinkRing`, 점 `T_UI_LinkDot`, 알림 상자 `T_UI_ToastBack`. 막대 채움은 단색 `T_UI_HudSolid`(그림 아님).
- 보스 태세는 개발자 지시로 노란 계열 유지(2026-12-06): 채움 #E8B83A, 줄어든 구간 #F4DEA6. 그로기 중 색은 구분되게 주황 #E07A2E(임시값).
- 명세에 없어 정한 값: 색(HP #B84A4A, 기력 #F2CF3F, 옅게 0.55, ), 위험 깜빡임 0.8초, 보스 이름 글자 26, 일반몹 머리 높이 2.1m·최대 거리 40m, 줍기 안내 높이 0.5m, 연계 표식 강조 1.22배·발화 1.8배.

## 7. 검증
- 컴파일 Error 0, EditMode 전체 1097/1097 PASS(2026-12-06), 이후 퀵슬롯 배치 테스트 추가 11/11 PASS.
- `HudTests`(조사·알림 큐·시간·명세 수치·스프라이트·줍기 1m·전투 상태 규칙·본명조 글자·씬 연결), `BossHealthBarTests.BossData_MatchesHudSpecLayout`·`PostureGauge_DelaysDrop_RefillsDuringGroggy_HidesWithoutPosture`, `QuickSlotTests.Prefab_MatchesHudSpecLayout`.
- Play: NOT RUN.

### 7.1 Play 체크리스트 (개발자 확인용)
1. 내 HP·기력 위치·크기, 맞으면 옅은 구간이 0.5초 남았다가 줄어드는지. HP 30% 이하 테두리 깜빡임.
2. 기력 없을 때 구르기·공격·점프 → 기력 막대 2번 깜빡임.
3. 금군: 순찰 중 HP 바 없음, 전투 시작하면 보임.
4. 보스: 이름·HP·태세 배치, 태세 0 → 노란색으로 다시 차오름 → 끝나면 0.5초 복구. 표식 고리가 보스 몸에 붙고 남은 시간만큼 줄어드는지, 상대 표식 강조, 발화 때 터지듯 사라짐.
5. 아이템 1m 안에서 줍기 안내, 줍으면 "…을/를 얻었습니다.", 인벤토리 가득이면 주운 사람에게만 알림. 동료 사망 알림(2인).
6. 퀵슬롯 위치·R·개수.

## 8. 위험·미해결
- 동료 HP 막대를 뺐다(명세에 없음). 동료 상태는 머리 위 이름표와 사망 알림으로만 보인다. 내가 쓰러져 관전 중일 때만 내 게이지 자리에 동료 HP·기력이 나온다(DEC-161, `Death_Wipe_Defeat.md`).
- 연계 표식은 보스만. 일반몹에 건 표식은 화면에 안 보인다(개발자 결정).
- 그로기 시간에 아이템 보정이 들어가면 게이지가 실제보다 일찍/늦게 찬다(shortcut).

## 9. 통합 테두리 (2026-12-06, DEC-162 ⑦)
개발자 지시: 보스 HP·그로기, 플레이어 HP·기력을 막대마다 따로 두르지 말고 한 장에 담는다.
- 보스: `DA_BossHealthBar_{MiniBoss01,MiniBoss02,FinalBoss}.Frame` = `T_UI_BossBar_FrameDancheong`(1953×162, 단청·소용돌이, 칸 자리 투명), `BarFrame` 비움. 판 크기 1394.79×115.51, 아래 여백 110.70. `GaugeRect`·`PostureRect`를 판 비율로 다시 계산해 HP (360,875) 1200×36, 태세 (360,935) 1200×20을 그대로 지킨다(`BossHealthBarTests`). 이름은 테두리 윗변과 겹치지 않게 `NameGap` 0 → 아래 끝 y≈854(명세 863, 2026-12-06 개발자 승인).
- 플레이어: `HudData.PlayerFrameSprite`·`PlayerFramePosition`(0,46.5)·`PlayerFrameSize`(673,183.5) = `T_UI_PlayerGaugeFrame`(1346×367, 오방색 천·방울). 값이 있으면 `CombatHud`가 판 하나를 깔고 막대별 9분할 테두리를 끈다. HP 위험 깜빡임은 이 판을 물든다(`UiGauge.UseFrame`). 비우면 예전 막대별 테두리.
  - 2026-12-06 개발자 Play 확인 후 "별로" → 이미지 삭제(휴지통), `DA_Hud.PlayerFrameSprite` 비움. 지금은 예전 막대별 테두리(`T_UI_GaugeFrame`). 코드·데이터 칸은 남겨 두어 새 그림(힉스필드 예정)을 넣으면 바로 쓴다.
- 그림 출처: `AI_Asset_Sources.md` P31·P32. 임시 아트.

### 9.1 측정 (`UiBatchingBenchmarkTests`, 에디터, §5와 같은 조건)
| 항목 | 전(§5) | 후 |
|---|---|---|
| CombatHud (적 바 4 + 이름표, 움직임) | 4 batch · 168 verts | 5 batch · 112 verts · BuildBatch 0.0281 ms/62f |
| 보스 바 (HP 70%·태세 60%) | 2 batch · 120 verts | 2 batch · 52 verts |

보스 테두리는 `SA_UI_BossBar` 폴더 안이라 batch가 그대로다. 플레이어 테두리는 아틀라스 밖이라 1 batch 늘었다(`DifferentTexture`). `SA_UI_Hud`(또는 공용 아틀라스)에 넣으면 되돌릴 수 있다 — 아틀라스 크기가 커지므로 제안만 하고 바꾸지 않았다. BuildBatch 시간은 같은 테스트의 이전 값(0.0144 ms)보다 크지만 한 번 측정이라 흔들림 범위로 본다.

## 10. 두께 줄이기·테두리 제거·보스 바 내리기·채도 (2026-12-06, DEC-163 — §9 대체)
개발자 Play 확인 뒤 지시. §9의 통합 테두리 그림은 둘 다 지웠다(휴지통). 코드 경로(`HudData.PlayerFrameSprite`, `BossHealthBarStyle.Frame`)는 남아 그림을 넣으면 다시 켜진다.

| 항목 | 전 | 후 |
|---|---|---|
| 내 HP | (35,60) 620×36 | (35,60) 620×24 |
| 내 기력 | (35,120) 620×20 | (35,100) 620×14 |
| 보스 HP | (360,875) 1200×36, 단청 테두리 | (360,971) 1200×24, 테두리 없음 |
| 보스 태세 | (360,935) 1200×20 | (360,1011) 1200×14 |
| 보스 이름 | 아래 끝 y≈854 | HP 위 8px (아래 끝 y 963) |
| 보스 HP 채움 | #B62D24 | #B65D57 (채도 ×0.65) |
| 보스 태세·그로기 | #E8B83A / #E07A2E | #E8C977 / #E09E6C |

- 보스 바 데이터: `Layout` 폭 1200·높이 54·아래 여백 55, `GaugeRect` (0, 30/54, 1, 24/54), `PostureRect` (0, 0, 1, 14/54).
- 퀵슬롯(x 1702~)과 보스 바(x 360~1560)는 겹치지 않는다.
- 테두리가 없어 피격 때 테두리 번쩍임(`FrameFlashColor`)은 보이지 않는다. 흔들림·줄어든 구간은 그대로.
- 원본 그림 백업: 저장소 밖 작업 폴더(`scratchpad/backup`).

### 10.1 측정 (`UiBatchingBenchmarkTests`, 에디터, §5·§9.1과 같은 조건)
| 항목 | §9.1 (통합 테두리) | 후 |
|---|---|---|
| CombatHud | 5 batch · 112 verts | 4 batch · 156 verts · BuildBatch 0.0292 ms/60f |
| 보스 바 | 2 batch · 52 verts | 2 batch · 48 verts |
| 사망·전멸 화면 | 4 batch (DEC-162 측정 때) | 5 batch (원인 미조사) |

### 10.2 검증
- 컴파일 Error 0, EditMode 1135/1135 PASS. Play NOT RUN.

## 11. 연계 표식 초안 모양 복원 (DEC-164, 2026-12-06)

- 개발자: "연계 표시 초안으로 돌릴 수 있나요" → 명세 E07이 "보스 몸에 붙어 움직인다"임을 확인한 뒤 "따라다니는 게 기획이면 따라야죠", "초안 + 보스만".
- 위치·대상(보스만)·등장/발화/흐려짐 연출과 동료 표식 강조 고리(1.22배, 명세)는 그대로, 원 모양·색·글자만 DEC-083 초안으로. 강조 고리는 초안과 같은 코드 생성 얇은 고리를 쓴다.
- 데이터: `DA_Hud` `LinkMarkSize` 56, `LinkIconSize` 18, `LinkFontSize` 14, `LinkTrackColor`·`LinkMineColor`·`LinkPartnerColor`, `LinkMineText`·`LinkPartnerText`. 빠진 필드: `LinkRingSprite`·`LinkDotSprite`·`LinkDotSize`·`LinkColor`. 유지: `LinkHighlightColor`·`LinkHighlightScale`.
- 원 그림은 조준점과 같은 코드 생성 고리(`AimCrosshair.GetRingSprite`), 글꼴은 `CombatHud.MarkFont`(KR_Sans SDF). `T_UI_LinkRing`·`T_UI_LinkDot`은 이제 쓰이지 않는다(삭제는 개발자 결정).
- 검증: 컴파일 Error 0, EditMode 1135/1135 PASS. Play 화면 확인 NOT RUN.

## 2026-12-12 체력·기력 표시 이동 (DEC-209·210)
- 왼쪽 위 체력·기력 바와 통합 테두리를 없앴다. `HudData`에서 `HealthPosition/Size`, `StaminaPosition/Size`, `PlayerFrame*`, `Danger*`, `GaugeFrameSprite`, `FrameColor`를 지웠다. 바 테두리 그림 파일은 남아 있다(삭제는 개발자 결정).
- 체력 값은 기존 동기화 값(`Health`)을 그대로 읽어 새 네트워크 값이 없다.
- 검증: 컴파일 Error 0, EditMode PASS, 주머니 미리보기 렌더(체력 100·75·60·50·30·25·5%) 확인.
- Play 1인(2026-12-12): 주머니·기력 원 표시, 체력 100→50에 끈이 절반으로, 기력이 다 차면 원이 사라짐 PASS. 달릴 때 끈이 수평으로 뜨던 문제는 `PF_HealthPouch` CordCloth 값으로 고쳤다(중력 3→7, 감쇠 0.06→0.08, 월드 관성 1→0.45, 로컬 관성 1→0.6). 같은 입력으로 다시 재 자연스럽게 늘어지는 것을 확인.
- 2026-12-12 변경: 기력 원을 노란색·왼쪽 위로, 주머니 외곽선 제거. 미리보기 렌더로 주머니 바로 위에 겹치지 않게 놓이는 것 확인. Play 1인 PASS. 단, 기력 원은 화면 왼쪽 기준이고 주머니는 몸 왼쪽 기준이라 캐릭터가 카메라를 보고 서면 주머니가 화면 오른쪽으로 가서 둘이 떨어졌다 → 주머니도 화면 왼쪽 기준으로 바꿈(`HealthPouch.Place`, Play 1인 PASS).
- 기력 부족 깜빡임·컷씬 숨김·2인은 NOT RUN.

## 12. 보스 바 프레임·방울 (2026-12-15, DEC-224 — §10의 "보스 테두리 없음" 대체)
막대의 화면 좌표는 §10과 같다. 프레임이 막대 바깥에 붙어 바 전체 크기만 커졌다.

| 항목 | 값 (1920×1080) |
|---|---|
| 프레임 전체 | x 280~1640, y 936~1078 (`Layout` 폭 1360·높이 142·아래 여백 2) |
| 보스 이름 | 아래 끝 y 957 (`NameGap` -21, `NameLeftInset` 80/1360) |
| 방울 | 고리 x 310, y 약 957 · 높이 90px |

- **데이터:** `DA_BossHealthBar_*`의 `Style.Frame`과 `Bell`(그림·매다는 위치·고리 축·높이·흔들림). `Bell.Sprite`를 비우면 방울이 없다. 지금은 보스 3종 모두 있다(미니보스 1은 2026-12-17 추가, DEC-225).
- **흔들림:** `BellSwing`(순수 C#, 감쇠 진자의 정확한 해)이라 프레임 속도와 관계없이 같은 움직임이다. 초당 1.6회, 감쇠 1.5, 공격 13도, 피격 26도, 최대 35도, 0.3도 아래면 정지.
- **신호:** 피격은 `SetHealth`에서 체력이 줄 때. 공격 직전은 `EnemyAttackPlayback.PhaseChanged`의 `Windup`이고 `bDealsDamage`인 공격만(물러나기·이동 제외). 새 통신은 없다.
- **생성:** 방울 Image는 처음 필요할 때 코드가 프레임 바로 위에 만든다. 뷰 프리팹은 고치지 않았다.
- **그림:** `T_UI_BossBar_Frame.png`는 같은 이름·GUID로 바꿨다. 안 쓰는 옛 그림이 아틀라스에 남지 않게 하려는 것이다.

### 12.1 측정 (`UiBatchingBenchmarkTests`, 에디터, HP 70%·태세 60%, 피격 뒤 정지)
| 항목 | 전 | 후 (미니보스 1, 프레임만) | 후 (미니보스 2, 방울 포함) |
|---|---|---|---|
| batch | 2 | 2 | 2 |
| verts | 48 | 52 | 56 |
| 켜진 그림·글자 | 7 | 8 | 9 |
| 정지 뒤 Update | 꺼짐 | 꺼짐 | 꺼짐 |

방울이 흔들리는 동안에는 Update가 돌고 보스 바 Canvas가 다시 그려진다. 그동안의 CPU 시간은 NOT RUN.

2026-12-17 미니보스 1에 방울을 단 뒤 같은 측정: batch 2, verts 56, 켜진 그림·글자 9, 정지 뒤 Update 꺼짐 (미니보스 2와 같음).

### 12.2 검증
- 컴파일 Error 0, `BossHealthBarTests` 17/17, 보스 바 그리기 측정 2/2 PASS.
- EditMode 전체: 1426개 중 1421 PASS, 5 FAIL. 4개는 이전부터 있던 실패(`BossRulesTests` 미니보스 1 체력 수치, `CameraOcclusionFadeTests`, `MiniBoss02DataTests` 체크포인트, `MobRulesTests` NavMesh). 나머지 `ProjectileAdvanceTests.Advance_LongerThanLifetime_StopsAtLifetimeEnd`는 전체 실행에서만 흔들리며 단독 실행은 PASS.
- 2026-12-17 미니보스 1 방울 추가(DEC-225): 보스 바 관련 EditMode 20/20 PASS.
- Play 1인 호스트, 미니보스 1 (2026-12-17, AI 실행, `LV_DEV`): PASS. 콘솔 Error 0. 피격은 호스트 피격 함수(`ServerApplyMeleeHit`)로 넣었다.
  - 공격 준비: 피해 공격의 준비 동작마다 흔들림. 실제 최대 각도 약 10.4도, 약 2.5초 뒤 정지.
  - 피격: 1회 21.2도, 0.15초 간격 8회 연속 31.6도(한도 35도 안). 설정값 13·26도는 감쇠 전 세기라 실제 각도는 이보다 작다.
  - 소리: 체력바에 `AudioSource` 없음(직접 들어 본 것은 아님).
  - `LV_DEV`의 개발용 접속 창(왼쪽 아래)이 방울과 겹쳐 보인다.
- Play(플레이어가 직접 때린 피격, 미니보스 2·최종보스, 2인 동료 화면): NOT RUN.
