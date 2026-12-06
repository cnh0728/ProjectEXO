---
id: DESIGN-UI-HUD-SPEC
area: ui
type: design-rationale
status: implemented
related_decisions: [DEC-160, DEC-159, DEC-091, DEC-094, DEC-083]
last_verified: 2026-12-06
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
| E01·E02 | HP 35,60 · 620×36 / 기력 35,120 · 620×20. HP ≤ 30%면 테두리 붉게 깜빡임(0.8초 주기). 기력 부족 시 0.3초 간격 2번 깜빡임 | `CombatHud.UpdatePlayerGauges`, `PlayerCombatController.StaminaShort` |
| E05·E06 | 보스 바 폭 1200·높이 80·아래 125. 이름 → HP(36) → 태세(20), 막대마다 테두리(`BarFrame`). 태세: 그로기 중 노란색으로 비웠다가 그로기 시간만큼 다시 참, 끝나면 0.5초 동안 목표까지 | `BossHealthBar.Posture.cs`, `BossHealthBarSource.PushPosture` |
| E07 | 보스에게만. 락온 조준점 위치에 고리 88 + 점 30, 남은 시간만큼 고리 감소(위에서 시작). 상대 표식은 강조색·1.22배. 발화 = 1.8배로 커지며 0.25초 사라짐 | `CoopMarkIndicator`, `CombatHud.FindMarkedBoss` |
| E08 | 머리 위 280×16, 전투 상태만(`HudVisibilityRules.IsMobBarVisible`), 40m 안 | `EnemyHealthBarLayer` |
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
- 명세에 없어 정한 값: 색(HP #B84A4A, 기력 #4B8DBD, 옅게 0.55, 내 연계 표식 먹색 — 어두운 보스 위에서 잘 안 보여 바꿀 후보), 위험 깜빡임 0.8초, 보스 이름 글자 26, 일반몹 머리 높이 2.1m·최대 거리 40m, 줍기 안내 높이 0.5m, 연계 표식 강조 1.22배·발화 1.8배.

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
