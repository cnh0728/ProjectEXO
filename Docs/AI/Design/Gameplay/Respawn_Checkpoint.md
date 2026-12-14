---
id: DESIGN-GAMEPLAY-003
area: gameplay
type: feature
status: implemented (EditMode PASS, 2인 Play PASS 2026-11-01)
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/FReviveRuleConfig.cs
  - Assets/Scripts/Combat/Core/ReviveRules.cs
  - Assets/Scripts/Combat/Data/RespawnRuleData.cs
  - Assets/Scripts/Gameplay/Checkpoint.cs
  - Assets/Scripts/Networking/PartyRespawnManager.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/NetworkPlayer.Revive.cs
  - Assets/Scripts/Networking/NetworkEnemy.cs
  - Assets/Scripts/Networking/CombatDebugHud.cs
  - Assets/Data/Combat/DA_RespawnRules.asset
  - Assets/Scenes/LV_NetSpike.unity
  - Assets/Tests/EditMode/ReviveRulesTests.cs
related_decisions: [DEC-018, DEC-161, DEC-176]
last_verified: 2026-11-01
read_when:
  - "플레이어 사망·동료 부활·전멸 재시작·체크포인트를 수정할 때"
  - "중간보스 처치 → 체크포인트 활성화 연결을 바꿀 때"
  - "부활 시 물약 리필·체력 비율 등 수치를 바꿀 때 (DA_RespawnRules)"
---

# 사망·부활·체크포인트

## 1. 목적
2인 협동이 기본이므로 한 명이 죽어도 바로 끝나지 않는다. 살아 있는 동료가 쓰러진 플레이어 근처에 일정 시간 머물면 게이지가 차서 부활시킨다. 둘 다 죽으면 마지막 체크포인트에서 다시 시작한다. 체력 물약은 부활·재시작마다 최대 개수로 채운다(다크소울류). 체크포인트는 중간보스를 잡으면 다음 지점으로 옮겨 간다. (개발자 지시 2026-11-01, DEC-018)

## 2. 규칙 (구현됨)
| 상황 | 동작 | 수치 `[임시]` (`DA_RespawnRules`) |
|---|---|---|
| 한 명 사망 | 죽은 자리에 쓰러진 채 남는다. 입력 불가, 적은 무시(`FindNearestAlivePlayer`). | — |
| 동료 부활 | 살아 있는 플레이어가 **반경 안에 있는 동안** 게이지가 쌓이고, 가득 차면 **그 자리에서** 부활. 반경을 벗어나면 게이지는 0으로 돌아간다(설정으로 서서히 줄게 바꿀 수 있음). 부활 체력은 최대의 비율, 물약은 최대 개수로 리필. | 반경 3m, 4초, 체력 50%, 벗어나면 리셋 |
| 전멸 | 접속 플레이어 전원 사망이면 카운트다운 뒤 **활성 체크포인트**에서 전원 재시작: 체력 전부, 물약 리필, 적 전부 초기화(HP·태세·표식·발화, 표식 쿨타임도 비움). | 대기 3초, 적 리셋 켜짐 |
| 체크포인트 | 0번 = 시작 지점. 중간보스(`NetworkEnemy.CheckpointIndexOnDeath`)가 죽으면 그 인덱스를 활성화. 뒤로는 가지 않는다. | `LV_NetSpike`: 0번 (0,0,0)·(2.5,0,0), 1번 (0,0,12); 훈련용 보스 처치 → 1번 |
| 물약 | 부활·재시작 때 `ConsumableSlotCapacity`(5)로 채움. 한 번도 줍지 않아 회복량이 0이면 기본 회복량. | 기본 회복 50 |
| 디버그 부활 버튼 | 활성 체크포인트에서 재시작(정식 경로와 같은 함수). | — |

## 3. 구조와 책임
```
Combat.Core (순수 C#)        Combat.Data              Gameplay              Networking (호스트 소유)
 FReviveRuleConfig  수치      RespawnRuleData (SO)     Checkpoint            PartyRespawnManager  매 프레임: 사망자별 생존자 거리 → ReviveRules.TickProgress → 완료 시 ServerReviveInPlace
 ReviveRules        게이지     DA_RespawnRules.asset    인덱스·슬롯별 스폰 위치                        전멸 → WipeRespawnAtServerTime → ServerRespawnAt(체크포인트) 전원 + 적 ServerResetForCheckpoint
 PartyRules         전멸·물약                           static Find(Index)    NetworkPlayer        RespawnPosition·ReviveProgress NetworkVariable, ServerReviveInPlace / ServerRespawnAt / ServerRefillConsumables
                                                                             NetworkEnemy         CheckpointIndexOnDeath → ServerDie에서 ServerActivateCheckpoint
                                                                             CombatDebugHud       쓰러짐 게이지 / 동료 부활 중 / 전멸 카운트다운 / 체크포인트 번호
```
- **상태 소유:** 게이지·전멸 타이머·활성 체크포인트는 호스트만 쓴다. 클라이언트는 NetworkVariable을 읽어 HUD만 그린다 (Networking/README §3 원칙).
- **부활 위치 전달:** 호스트가 `RespawnPosition`을 먼저 쓰고 `Health`를 올린다(같은 틱, 선언 순서). 소유자는 `OnHealthChanged`(0 → 양수)에서 `ResetForRespawn` 후 `RespawnPosition`으로 텔레포트한다. 살아 있는 플레이어를 체크포인트로 옮길 때(전멸 재시작)는 HP 변화가 없으므로 `TeleportOwnerRpc`로 보낸다.
- **거리 판정:** 호스트가 가진 복제 Transform으로 `ReviveRules.IsInReviveRange`(제곱 거리). 생존자가 여러 명이면 한 명이라도 반경 안이면 된다.
- **적 리셋:** `NetworkEnemy.ServerResetForCheckpoint`는 디버그 리셋과 같은 함수(`ServerResetState`)를 쓴다. 표식 쿨타임(`SharedMarkCooldowns`)도 같이 비운다.

## 4. 설계 근거·선택 (DEC-018)
- **반경을 벗어나면 게이지 0:** "일정 시간 서 있으면"을 연속 체류로 해석. 끊기면 처음부터가 규칙으로 가장 읽기 쉽다. 체감상 가혹하면 `bResetProgressWhenOutOfRange=false` + `ProgressDrainMultiplier`로 서서히 줄게 바꿀 수 있다.
- **제자리 부활:** 동료 부활은 쓰러진 자리에서 일어난다(체크포인트가 아님). 전멸 재시작만 체크포인트.
- **부활 체력 50%:** 임시. 기획 확정 전.
- **적 초기화 범위:** 전멸 재시작 때만 적을 되돌린다. 동료 부활은 전투 중이므로 적을 건드리지 않는다.
- **순수 함수로 분리:** 게이지·전멸·물약 규칙은 `Combat.Core`라 EditMode로 검증한다(§6). 거리·시간은 호출자가 넣는다.

## 5. 변경 파일·영향
- 추가: `FReviveRuleConfig.cs`, `ReviveRules.cs`(ReviveRules·PartyRules), `RespawnRuleData.cs`, `Checkpoint.cs`, `PartyRespawnManager.cs`, `ReviveRulesTests.cs`, `DA_RespawnRules.asset`.
- **[2026-11-04 변경, DEC-023]** 물약 리필은 플레이어별 `ServerRefillConsumables`가 아니라 `PartyRespawnManager`가 공유 `PartyInventory.ServerRefillConsumables`를 부활·재시작마다 한 번(최대로 설정) 호출한다. 기본 회복량 50(`DefaultConsumableHeal`)은 폐기, 회복량은 `DA_Item_Potion`=40.
- 변경: `NetworkPlayer.cs`(RespawnPosition·ReviveProgress NetworkVariable, ServerReviveInPlace/ServerRespawnAt/ServerRefillConsumables, OnHealthChanged가 RespawnPosition 사용, 첫 스폰이 체크포인트 0, 디버그 부활이 체크포인트 경로), `NetworkEnemy.cs`(CheckpointIndexOnDeath, ServerResetForCheckpoint), `CombatDebugHud.cs`(표시), `LV_NetSpike.unity`(PartyRespawnManager 네트워크 오브젝트, 체크포인트 2개, 적 인스턴스 오버라이드).
- 프리팹 변경 없음. NetworkVariable 2개 추가로 플레이어당 동기화 비용 소폭 증가(게이지는 변할 때만).
- **[2026-11-07 변경] 부활 시 바로 선 상태 (개발자 지시):** AC_Player의 Death 상태는 나가는 전이가 없어 부활 후에도 애니메이터가 누운 자세(Death)에 머물렀다. `PlayerCombatController.ResetForRespawn`이 `PlayerAnimatorDriver.PlayRevive`를 불러 Death 트리거를 지우고 `Animator.Rebind()`로 기본 상태(Locomotion)·파라미터 초기값으로 되돌린다(상태 이름을 코드에 두지 않기 위함). 원격 피어는 NetworkAnimator가 상태 변화를 받아 같은 상태를 재생한다. 기상 동작(Rise 클립 4종, `Hero_DualBlade_Clips.md`)을 쓰려면 세트 데이터에 Revive 동작을 추가하는 방식으로 확장한다.

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| EditMode (`ReviveRulesTests` 12 케이스: 게이지 누적·완료·상한, 반경 이탈 리셋, 감소 모드, 거리 판정, 부활 체력, 전멸 판정 5조합, 재시작 시각, 물약 리필·기본 회복) | PASS 90/90 (전체) | `run_tests` |
| 씬 배치 | PASS | `PartyRespawnManager`(GlobalObjectIdHash 842509739, Rules=DA_RespawnRules), `Checkpoint_0_Start`·`Checkpoint_1_AfterMiniBoss`, 적 인스턴스 `CheckpointIndexOnDeath=1` 저장 확인 |
| Play 2인 (2026-11-01, 개발자 승인 "AI가 2인 스모크", MPPM 클론 게스트, 호스트 권한으로 HP·위치 조작) | PASS | **동료 부활:** 게스트가 2.5m 옆에 있는 동안 호스트가 자연 부활(HP 50, 물약 5/50). 호스트 시신을 게스트에서 10m 떨어뜨리면 2초간 게이지 0, 1.5m로 옮기면 1.8s에 1.80, 다시 멀어지면 0으로 리셋, 다시 가까이 두면 4.8s 뒤 **그 자리에서** HP 50 부활. **전멸:** 둘 다 HP 0 → `wipe=True cd≈2.5` → 3초 뒤 둘 다 HP 100, 체크포인트 0 (0,0,0)·(2.5,0,0), 물약 5, 적 HP 120→300 초기화. **체크포인트:** 게스트 반격 3회(144씩)로 보스 처치 → `cp=1` → 다시 전멸 → (0,0,12)·(2.5,0,12)에서 재시작, 적 부활(300·Normal). 콘솔 Error 0, 씬 더티 없음. 게스트 화면 표시는 NOT RUN |
| 호스트 혼자(1인) 전멸 → 재시작 | NOT RUN | 1인이면 사망 즉시 전멸 조건 → 3초 뒤 체크포인트. 2인 전멸 경로와 같은 코드라 위 결과로 갈음 |

## 7. 개발자 테스트 체크리스트 (2인)
1. 한 명이 적에게 죽는다 → 쓰러진 쪽 HUD에 "쓰러짐 — 동료가 3m 안에 있으면 부활" 게이지, 다른 쪽 HUD에 "동료 부활 중". 동료가 3m 안에 4초 머물면 쓰러진 자리에서 HP 50으로 부활하고 물약 5개.
2. 게이지 도중 동료가 3m 밖으로 나가면 게이지 0으로.
3. 둘 다 죽는다 → "전멸 — 3.0초 뒤 체크포인트 0에서 재시작" → 둘 다 (0,0,0)·(2.5,0,0)에서 HP 100, 물약 5, 적 HP·태세 초기화, 표식 없음.
4. 훈련용 보스를 잡는다 → HUD `체크포인트: 1` → 이후 전멸 재시작 위치가 (0,0,12) 부근.
5. 콘솔 Error 0.

## 8. 미해결·다음 단계
- 수치 확정(반경·시간·체력 비율·대기) — 기획자.
- 쓰러진 플레이어의 카메라(관전 모드), 부활 중 동료의 행동 제한(지금은 자유롭게 싸우면서 근처에만 있으면 됨) — 결정 필요.
- 체크포인트 도달 연출. 저장은 2026-11-01 구현됨(DEC-019, `Design/Save/Checkpoint_Snapshot.md`): `ServerActivateCheckpoint`가 올린 인덱스를 `CheckpointActivated` 이벤트로 알리고 `CheckpointSaveService`가 파일에 쓴다.
- 적 리셋 시 월드 아이템 복구 여부(지금은 주운 아이템은 그대로, 디스폰된 아이템은 돌아오지 않음).

## 9. 전멸 리셋 뒤 보스 재시작 (DEC-146, 2026-12-05)
- **기존 동작:** 전멸 리스폰이 보스를 전투 전 대기로 되돌린 직후, 호스트가 아직 부활 전 위치(구역 안)를 보고 0.05초 만에 다시 인트로를 시작했다. 아무도 없는 곳에서 컷씬이 돌고, 보스는 구역 끝에서 플레이어를 향해 제자리로 달렸다. 플레이어가 돌아오면 인트로 없이 이어서 싸웠다.
- **변경:** `ServerResetForCheckpoint`가 `bEngageNeedsClear`를 켠다(`NetworkEnemy.DeathReset.cs`). 시작 판정(`NetworkEnemy.BossFlow.cs`)은 `BossRules.ResolveEngageAfterReset`로 조건 만족 인원이 0명인 프레임을 한 번 본 뒤에만 시작한다. 디버그 리셋·금군 시체 리셋은 그대로.
- **검증:**

| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| EditMode 전체 | PASS 958/958 (`BossIntroTests.EngageAfterReset_WaitsUntilNobodyMeetsCondition` 추가) |
| 2인 Play (MPPM, AI 실행, 미니보스 1) | PASS — 리셋 순간 게스트가 아직 구역 안(-122, 118)이었는데 22초 동안 전투 전 대기 유지. 돌아오자 인트로(18초) → 공격 10회. 게스트 화면도 인트로·조작 잠금·보스 HP 10000 확인. 자연 전멸 1회 더 같은 결과. 콘솔 Error 0 |
| 미니보스 2·최종보스 | NOT RUN (같은 코드 경로) |

- **남은 위험:** 보스 타겟 선택은 구역 밖 플레이어도 후보에 넣는다. 전투 중 한 명이 구역 밖으로 나가는 경우(디버그 부활 등)에는 보스가 그 플레이어를 쫓아 구역 끝에 머물 수 있다 — 구역 잠금 때문에 일반 플레이에서는 드물다.

## 10. 근접 부활 복원·구역 입구 체크포인트 (DEC-176, 2026-12-10)
- **부활:** DEC-161에서 지웠던 동료 근접 부활을 되살렸다. 호스트 `PartyRespawnManager.ServerTickRevive`가 매 프레임 쓰러진 사람마다 산 동료와의 제곱 거리를 `ReviveRules.IsInRange`(3m)로 보고 `TickProgress`(4초, 벗어나면 0)로 게이지를 채운다. 다 차면 `NetworkPlayer.ServerReviveInPlace`가 `RespawnPosition` = 지금 자리, HP 50%로 세운다(소유자 쪽 정리는 기존 `OnHealthChanged` 0 → 양수 경로). 물약은 채우지 않는다. 전멸 선언 뒤·세션 시작 전에는 게이지 0.
- **동기화:** `NetworkPlayer.RevivePercent`(byte, 서버 쓰기) — 1% 바뀔 때만 보낸다(4초 동안 최대 100회 × 1바이트 + 헤더). 서버만 float 원값(`ServerReviveProgress`)을 가진다.
- **표시:** `DeathScreenView`의 문구 한 줄. 쓰러진 쪽 "동료가 깨우는 중 n%", 살리는 쪽 "동료를 깨우는 중 n%". 퍼센트가 바뀔 때만 문자열을 만든다. 문구·위치·색은 `DA_DeathScreen`(`Revived*`/`Reviver*`/`Revive*`). 튜토리얼 안내는 DEC-177.
- **체크포인트:** `Checkpoint.EntrySize`(로컬 박스, 0이면 진입으로 안 켬) + `Checkpoint.FindEnteredAfter`. 호스트가 산 플레이어 위치로 지금보다 큰 번호의 입구를 찾아 `ServerActivateCheckpoint` → 쓰러진 동료 복귀(12-5). 물리 트리거를 쓰지 않는다(클라이언트 플레이어는 호스트에서 NetworkTransform으로만 움직여 트리거가 믿을 수 없음, 체크포인트 6개 × 2명 비교).
- **배치 (`LV_Game_Gyeongbokgung`)** — 입구 박스 14×8×6m, 앞(+Z) = 진행 방향:

| 번호 | 이름 | 위치 | 회전 Y | 게이트 |
|---|---|---|---|---|
| 0 | Checkpoint_0_Start | 그대로 | — | 시작(진입 영역 없음) |
| 1 | Checkpoint_1_Z02 | (0.6, 1.25, 61) | 0 | G01 안쪽 |
| 2 | Checkpoint_2_Z03 | (-68, 0.16, 108), 부활 자리는 따로(§11) | 270 | G02 안쪽 |
| 3 | Checkpoint_3_Z04 | (-120.3, 0.08, 153) | 0 | G03 안쪽 |
| 4 | Checkpoint_4_Z05 | (-89, 0.14, 241) | 90 | G04 안쪽, 미니보스2 구역(-82부터) 밖 |
| 5 | Checkpoint_5_Z06 | (-20, 3.16, 241) | 90 | 최종보스 문(-15.4) 앞, 구역 밖 |

  두 번째 슬롯(오른쪽 2.5m)까지 NavMesh 위인지 확인함. 기존 1·2번(옛 "미니보스 뒤")은 이름·위치를 바꿔 재사용, 3~5번은 복제. 미니보스2의 `CheckpointIndexOnDeath` 2 → -1(미니보스1·최종보스는 원래 -1).
- **위험:** 예전 이어하기 저장의 체크포인트 번호 뜻이 바뀐다(1 = 미니보스1 뒤 → Z02 입구). 이어하기가 1번 이상이면 튜토리얼·보스 안내를 건너뛴다(`MaxStartCheckpointIndex` 0) — Z02·Z03 입구에서 이어하면 미니보스1 안내도 안 나온다.

- **Play 2인 검증 (2026-12-10, 개발자 지시 "너가 테스트해줘", MPPM 클론 게스트, 호스트 권한으로 HP·위치 조작, `LV_DEV_Gyeongbokgung`):**

| 항목 | 결과 | 근거 |
|---|---|---|
| 3m 안 4초 → 그 자리 HP 50 부활 | PASS | 1.5m에서 0.5초마다 12→25→37→49%, 6m로 벗어나자 0, 2.5m로 돌아와 4초 뒤 HP 50, 시신 자리 (1.3, 0.2, -42) 그대로 |
| 벗어나면 게이지 0 | PASS | 위 49% → 0 |
| 물약 수 그대로 | PASS | 부활 전후 인벤토리 (슬롯1·2 각 10×2, 11×2, 2×5) 같음 |
| 부활 뒤 게스트 상태 | PASS | 호스트에서 본 게스트 `Idle`, 애니메이터 Locomotion |
| 살리는 쪽 화면 문구 | PASS | 호스트 `ReviveText` "동료를 깨우는 중 50%" |
| 쓰러진 쪽(게스트) 화면 문구 | NOT RUN | 클론 화면은 AI가 못 봄 |
| 입구 진입 0→1→3→4→5, 한 명만 들어가도 | PASS | 호스트만 G01 안쪽 박스 → `cp=1`, Z04 → 3, Z05 → 4, Z06 → 5 (Z03 2번은 건너뛰고 3번으로 들어가도 켜짐) |
| 입구 진입 시 쓰러진 동료 복귀 | PASS | 시작점에 쓰러진 게스트가 `cp=1` 순간 (3.0, 1.3, 61.1) HP 100 |
| 뒤로 안 감 | PASS | `cp=3`에서 Z02 박스로 돌아가도 3 유지 |
| 전멸 → 마지막 입구에서 재시작, 둘째 슬롯 2.5m | PASS | `cp=3` 전멸 → (-120.3, 0.1, 153)·(-117.8, 0.1, 153); `cp=5` 전멸 → (-20, 3.15, 241)·(-20, 3.15, 238.5) |
| 둘 다 쓰러지면 게이지 없이 전멸 흐름 | PASS | `wipe=True` → 3초 뒤 `wipeShown`, 둘 다 준비 → 재시작 |
| 보스 처치로 체크포인트 안 바뀜 | 데이터만 PASS | 보스 3종 `CheckpointIndexOnDeath` -1(씬 값). 실제 보스 처치는 NOT RUN |

  콘솔 게임 Error 0(테스트 주입 스크립트 자체 NullReference 1건 — 게임 코드 아님), Play 종료 뒤 씬 3개 더티 없음, Player 2 비활성화.

## 11. 경회루 부활 자리·연못 경사 (DEC-215, 2026-12-13)
- `Checkpoint_2_Z03.SpawnPoints` = (-110.5, 0.1, 141.5)·(-110.5, 0.1, 144). 켜지는 영역은 그대로 (-68, 108).
- `Z03_PondRamps`: 연못 네 변 × (바닥→턱 0.4m, 턱→둑 0.6m) 경사 `BoxCollider` 8개(약 31~34°, 이동 한계 45°).
- `Z03_PathLanterns`: 유화문 → 다리 길 등롱 4개.

| 항목 (편집 모드, 임시 `CharacterController`: 걸음 높이 0.3·경사 45°) | 결과 |
|---|---|
| 넣기 전: 동·북쪽 물가에서 걸어 나오기 | 못 나옴 (y −0.92에서 멈춤) |
| 넣은 뒤: 동·북·서·남·북동 모서리 | PASS (모두 둑 y 0.08) |
| 부활 자리에서 다리로 걸어 오르기 | PASS |
| 1인 Play: 동·북쪽 물에서 W만 눌러 나오기 | PASS (둑 y 0.08) |
| 1인 Play: 전멸 → 부활하기 | PASS (-110.5, 0.08, 141.5), 보스 12.5m 앞까지 5.1초 (전에는 누각까지 약 26초) |
| 2인 | NOT RUN |

## 변경 이력
- 2026-12-10: 부활 범위 원(URP 데칼 — `PC_Renderer`에 Decal 기능 Screen Space 추가)과 부활 중·완료 연출 (DEC-186). Gameplay `ReviveZoneVisual` + Networking `ReviveZoneDriver`, 데이터 `DA_ReviveVisual`. 컴파일 Error 0, `ReviveVisualDataTests` 3·`ReviveRulesTests` PASS, Play·2인 NOT RUN.
- 2026-12-10: 동료 근접 부활 복원, 구역 입구 체크포인트 0~5, 보스 처치로 체크포인트를 켜지 않음 (DEC-176). 같은 날 2인 Play 검증 PASS(게스트 화면·실제 보스 처치 NOT RUN).
- 2026-12-05: 전멸 리셋 직후 보스가 바로 다시 시작하던 문제 수정 (DEC-146). EditMode 958/958, 2인 Play PASS.
- 2026-11-07: 부활 시 애니메이터가 Death에 머무는 문제 수정 — `PlayRevive`(Rebind)로 바로 선 상태. 컴파일·EditMode PASS, Play NOT RUN (개발자 확인 대기).
- 2026-11-01: 최초 구현 (DEC-018). EditMode PASS.
- 2026-11-01: 2인 스모크 PASS(동료 부활·반경 이탈 리셋·전멸 재시작·보스 처치 체크포인트 1). 게스트 화면 표시 NOT RUN.
