---
name: combat-smoke
description: ProjectEXO 전투 스모크를 Unity MCP로 자동 실행한다 (1인 호스트 또는 MPPM 2인). 검·활·락온·회피공격(DEC-014), Phase B 표식·태세·그로기·발화 규칙을 입력 주입으로 검증하고 기대값과 대조해 PASS/FAIL을 보고한다. 개발자가 /combat-smoke 를 호출한 것 자체가 그 1회 Play Mode 진입 승인이다.
---

# /combat-smoke — 전투 스모크 (AI 자동 실행)

인자: `solo`(기본) | `coop` | `all`
- `solo`: 1인 호스트. 검·활 기본 전투(시나리오 10·11) + Phase B 규칙 1인 범위(시나리오 20).
- `coop`: MPPM Player 2를 띄워 2인 세션. Phase B 협동(시나리오 30·31).
- `all`: solo → coop 순서.

## 승인 규칙
개발자가 이 명령을 호출한 것이 **이번 실행 1회**에 한한 Play Mode 진입 승인이다 (CLAUDE.md §5). 실행이 끝나면 승인은 소멸한다. 명령 없이 재진입하지 않는다.

## 사전 조건
1. Unity 에디터가 열려 있고 MCP가 연결돼 있다. 씬 `Assets/Scenes/LV_NetSpike.unity`가 활성 씬이어야 한다 (아니면 `manage_scene`으로 열고 개발자에게 알린다).
2. 콘솔 Error 0 (`read_console types=["error"]`). Error가 있으면 스모크를 시작하지 않고 보고한다.
   - [2026-11-02 추가] **스크립트·씬을 바꾼 뒤 coop를 돌릴 때는 Player 2를 비활성화 → 재활성화**해야 한다. MPPM 클론은 디스크 변경을 자동으로 가져오지 않아 옛 씬으로 Play할 수 있다(`Docs/AI/Design/UI/Combat_HUD.md` §6.3). 01 스크립트는 활성화만 보장하므로 변경이 있었다면 먼저 비활성화한다.
3. 도구 로드: `ToolSearch select:mcp__unityMCP__manage_editor,mcp__unityMCP__execute_code,mcp__unityMCP__read_console,mcp__unityMCP__refresh_unity`
4. `execute_code`는 반드시 `action:"execute"`. 컴파일러는 CodeDom(C# 6): `out var` 금지, `in` 매개변수는 호출 시 `ref`, `UnityEngine.Object`는 전체 이름.

## 실행 절차 (solo)
1. `manage_editor play`.
2. [scripts/00_host_start_solo.cs](scripts/00_host_start_solo.cs) 실행 → 게이트 solo 허용 + Host 시작(메인 에디터에 `AutoHost` 태그가 있으면 이미 떠 있으므로 게이트 `Refresh()`만 호출됨). 2초 뒤 [scripts/90_check_status.cs](scripts/90_check_status.cs)로 `host=True started=True`, 플레이어·적 존재, 전략 `MeleeWeaponStrategy` 확인.
3. [scripts/10_melee_scenario.cs](scripts/10_melee_scenario.cs) 실행 → 11초 대기(`python -c "import time; time.sleep(11)"`) → [scripts/91_read_log.cs](scripts/91_read_log.cs)에서 키 `exo_t5`로 로그 읽기 → 아래 기대값과 대조.
4. [scripts/11_bow_scenario.cs](scripts/11_bow_scenario.cs) 실행 → 11초 대기 → 키 `exo_t6` 읽기 → 대조.
5. [scripts/20_phaseb_solo.cs](scripts/20_phaseb_solo.cs) 실행 → 45초 대기 → 키 `exo_t7` 읽기 → 대조.
5-1. [scripts/40_feedback_solo.cs](scripts/40_feedback_solo.cs) 실행 → 10초 대기 → 키 `exo_t11` 읽기 → 대조 (연출 큐 5종, DEC-020).
5-2. [2026-11-13 추가] [scripts/41_guard_solo.cs](scripts/41_guard_solo.cs) 실행 → 10초 대기 → 키 `exo_t12` 읽기 → 대조 (가드·패링 강화·가드 브레이크, DEC-060).
6. `read_console types=["error"]` 0건 확인 → `manage_editor stop` → [scripts/92_after_stop.cs](scripts/92_after_stop.cs)로 씬 더티 없음 확인.

## 실행 절차 (coop)
1. `manage_editor play` 전에 [scripts/01_two_player_prepare.cs](scripts/01_two_player_prepare.cs) 실행 → MPPM 태그 `AutoHost`(메인)·`AutoJoin`(Player 2) 보장 + Player 2 활성화. `state=Launching`이면 60초 대기 후 [scripts/02_two_player_state.cs](scripts/02_two_player_state.cs)로 `Launched` 확인.
2. `manage_editor play` → 25초 대기 → [scripts/90_check_status.cs](scripts/90_check_status.cs)로 `clients=2 gateStarted=True`, client 1의 `element=Metal primary=Counter` 확인 (부트스트랩이 태그로 자동 Host/Join 한다: `NetworkSpikeBootstrap.Start`).
   - **`clients=1`이면** 클론이 메인의 Play에 동기화되지 않은 것이다(2026-11-01 관찰). MCP에 두 인스턴스가 연결돼 있으므로 `set_active_instance`로 클론(`mppm…` 해시)을 고른 뒤 `execute_code`로 `Application.isPlaying`·`CurrentPlayer.ReadOnlyTags()`를 확인하고, Play가 아니면 그 인스턴스에서 `manage_editor play` → 15초 대기 → `set_active_instance`로 메인(`ProjectEXO@…`)으로 복귀해 다시 확인한다. 태그가 비어 있으면 01 스크립트로 `AutoJoin`을 다시 붙인다(비활성화 시 풀릴 수 있음).
   - 메인 에디터에서 도메인 리로드가 일어나면 활성 인스턴스가 풀린다. `Multiple Unity instances are connected` 오류가 나면 `set_active_instance 1c932660`(메인)로 다시 고정한다.
   - 사망·부활 2인 시나리오(DEC-018)는 `Docs/AI/Design/Gameplay/Respawn_Checkpoint.md` §6의 절차(호스트 HP 0 → 시신 위치 이동 → 게이지 → 전멸 → 보스 처치 → 체크포인트)를 같은 방식으로 주입한다.
3. [scripts/30_phaseb_coop_pass1.cs](scripts/30_phaseb_coop_pass1.cs) 실행 → 27초 대기 → 키 `exo_t8` 읽기 → 대조.
4. [scripts/31_phaseb_coop_pass2.cs](scripts/31_phaseb_coop_pass2.cs) 실행 → 24초 대기 → 키 `exo_t9` 읽기 → 대조.
5. Error 0 확인 → `manage_editor stop` → [scripts/92_after_stop.cs](scripts/92_after_stop.cs) (Player 2 비활성화 포함).

게스트의 입력은 원격 조종이 안 되므로, 게스트 적중은 호스트 수신 경로 `NetworkEnemy.ServerApplyMeleeHit(게스트 NetworkPlayer, 메시지)`를 직접 호출해 넣는다 (RPC 핸들러가 하는 일과 같음). 게스트 화면의 표시는 AI가 볼 수 없으므로 `NOT RUN`으로 남긴다.

## 기대값 (임시 수치 기준: 공격력 100, 일반 0.8/0.9/1.3, 완충 강공격 2.5, 반격 1.2, 스킬 피해 보정 = 명식 배율(아래), 태세 25 +0.25/인, 그로기 8s ×1.5, 활 20% = 속도 23.4·배율 0.32, 발화 3발·틱 0.2/1s)

[2026-11-11 변경] 주스킬 +20%가 명식의 스킬 5종 배율로 바뀌었다 (DEC-059 ⑦). 개발 씬은 확정 명식이 없어 `PF_Player` 인스펙터 날짜(2000-01-01, 클라이언트마다 +2일)와 일주 번호 시드로 **항상 같은 명식**이 나온다. `DA_SajuStat` 수치나 인스펙터 날짜를 바꾸면 아래 피해 기대값도 다시 계산해야 한다 (피해 = 예전 무보정 피해 × 배율). **아래 피해 수치는 계산값이며 이 변경 뒤 스모크는 아직 돌리지 않았다.**

| 플레이어 | 명식 (시/일/월/연) | 일반 | 강 | 원거리 | 반격 | 회피 |
|---|---|---|---|---|---|---|
| 호스트 (토, 주스킬 원거리) | 戊午 / 戊午 / 癸未 / 庚申 | 0.804 | 1.143 | 1.867 | 0.938 | 0.880 |
| 게스트 (금, 주스킬 반격) | 丙戌 / 庚申 / 壬寅 / 壬戌 | 1.041 | 0.952 | 1.012 | 1.673 | 1.046 |

| 시나리오 | 확인 항목 | 기대 |
|---|---|---|
| 10 검 | 1타 중 클릭 무시, 유예 안 재클릭 → 2타·3타(`m=True`), 3타 뒤 클릭 → 1타 | 적 HP 300→235.7→163.3→58.8 (64.3/72.4/104.5 = 80/90/130 × 0.804). **3타로 죽지 않는다** (예전 300→0) |
| 10 검 | 홀드 0.25s → `[Charging]`, 완충 release → `HeavyAttack m=True ch=100`, 회피 중 클릭 → `[DodgeAttack]` | 로그에 상태 전이 |
| 11 활 | 검 락온 → 걸림, 완충 강공격 피해 285.8(=250×1.143), 활 교체 → `RangedWeaponStrategy canLock=False lock=False`, 0.5s 당김 → `FIRE v≈31.5`, 적중 `ch=50` → 피해 **79.4**(=100×0.425×1.867, 호스트 오행 토 = 원거리 주스킬; 적 HP가 그보다 적으면 0), 활로 회피 중 클릭 → `[DodgeAttack]`, 검 복귀 → `canLock=True` | 로그 |
| 20 Phase B 1인 ([2026-11-04] 적 HP 5000 고정·시작 시 락온 — 6타 600이 기본 HP 300을 넘고, 루트 이동 연타가 빗나가지 않게) | 3타 → `MarkPlaced mark=0 post=100 cd≈7.6`; 쿨타임 중 3타 → `IgnoredCooldown`; 6초 뒤 `mark=-1`; 가짜 표식+완충 ×4 → `CoopCompleted` 75→50→25→0 → `Groggy`; 그로기 중 1타 96.5(=120×0.804); 8초 뒤 `Normal post=100`; 활 3발 → `ign=True MarkPlaced`, 피해 59.7(=32×1.867), 틱 37.3×5(=20×1.867); 활 회피 중 클릭 → `[DodgeAttack]` | 로그 |
| 40 연출 1인 | 점프 → `{CUE Jump}` + 보이스 `SFX_Player_Jump_*` + `PF_FX_JumpDust`; 1타 적중 → `{CUE AttackHit @적중점}` + `HitSpark`, 적 HP −64.3(=80×0.804); 패링 중 가짜 궤적 → `{CUE ParrySuccess}` + state **Guard emp=True**(2026-11-13 DEC-060, 이전 Counter) + `ParrySpark`; 회피 0.12s 궤적 → `{CUE PerfectDodge}` + `PF_FX_PerfectDodge`(사운드는 짧아 스냅에 안 잡힐 수 있음); 물약 → `SFX_Player_ItemUse_*` + `PF_FX_HealGlow(attached)`, 개수 −1 | 로그 |
| 41 가드 1인 (DEC-060) | 가드 직후 적중 → `Parried` Guard `emp=True` 기력 85; 0.55s 적중 → `Guarded` 기력 45, HP 유지; 떼면 Idle; 다음 1타 `emp=True` 피해 90.0(=80×1.2×0.938) `MarkPlaced`; 기력 10에 Slash 20 → HP −15, 기력 0, HitStun 0.8s; 후방 → `Hit`(HP는 가짜 공격자라 보고 안 됨); 잡기 → `Hit` HP −35 | 로그 |
| 30 2인 1차 | 게스트 반격 → `dmg=200.8(=120×1.673) MarkPlaced mark=1 cdG≈7.5`; 호스트 3타 완성 → `post=68.75 cdH=0`; 게스트 표식(주스킬) → 호스트 활 3발 발화 완성 → `post` −37.5, `ign=True`, 틱 37.3 | 로그 |
| 31 2인 2차 | 게스트 표식 → 호스트 완성 → `post=0 Groggy brain=Groggy`; 그로기 중 게스트 보고 → `IgnoredGroggy`, `cdG` 계속 감소; 종료 → `post=100 Normal`; 호스트 표식(`cdH≈7.4`) → 게스트가 `cdG` 남은 채 완성 → `CoopCompleted` −31.25 | 로그 |

[2026-11-13] 11·20·30의 활·검 교체는 슬롯 값을 직접 쓰지 않고, 호스트가 활을 파티 인벤토리에 넣은 뒤 `TryEquipSlot`으로 장착한다 (공유 인벤토리 DEC-023 이후 직접 쓰기는 호스트 보유 검증이 기본 슬롯으로 되돌림 — 2026-11-13 스모크에서 확인). 로그 `equip bow ->True`가 아니면 장착 실패.

[2026-11-04] 10·11·20 스크립트는 `NetworkManager.LocalClient.PlayerObject`로 호스트 자신의 플레이어를 고른다 (MPPM Player 2가 접속해 있으면 첫 `NetworkPlayer`가 게스트일 수 있음). 40은 팀원 cs:17 변경과 병합 후 같은 방식으로 바꾼다.

판정: 항목별 PASS/FAIL. 같은 FAIL 2회면 중단하고 보고 (CLAUDE.md §5). 주입 타이밍이 후딜과 겹쳐 입력이 무시된 경우(예: 3타 후딜 0.6s 안의 클릭)는 코드 결함이 아니므로 타이밍을 0.3s 늦춰 1회 재시도한다.

## 부수 효과 (2026-11-01, Phase F)
게이트가 시작되면 1초 뒤 `CheckpointSaveService`가 `persistentDataPath/Saves/slot0.json`에 체크포인트 0 스냅샷을 쓰고, 보스 처치로 체크포인트가 오르면 다시 쓴다(콘솔 `[CheckpointSaveService] 저장(...)` Info 로그, Error 아님). 스모크는 이어하기 플래그가 꺼진 채 돌므로 매번 새 게임으로 덮어쓴다. 이어하기 검증 절차는 `Docs/AI/Design/Save/Checkpoint_Snapshot.md` §6·§7.

## 보고
- 표: 항목 / 로그 근거 / 판정. 콘솔 Error 수, 씬 더티 여부, Player 2 상태.
- `Docs/AI/Design/Gameplay/Combat_Spike.md` §6에 행 추가 + 변경 이력. 코드 변경이 없었으면 "코드 변경 없음" 명시.
- 에셋 교체(`/hero-asset-swap`) 뒤 실행했다면 `ForwardAssistLength`가 0인지, 적중이 보조 캡슐 없이 나는지를 함께 적는다.
