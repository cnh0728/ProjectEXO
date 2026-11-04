---
id: DESIGN-SAVE-001
area: save
type: feature
status: implemented (EditMode PASS 18/18, Play 1인 저장·이어하기 PASS 2026-11-01), 2인 사본 NOT RUN
owner: unassigned
related_code:
  - Assets/Scripts/Save/FCheckpointSnapshot.cs
  - Assets/Scripts/Save/SnapshotSerializer.cs
  - Assets/Scripts/Save/ISnapshotStore.cs
  - Assets/Scripts/Save/FileSnapshotStore.cs
  - Assets/Scripts/Networking/CheckpointSaveService.cs
  - Assets/Scripts/Networking/PartyRespawnManager.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/CombatDebugHud.cs
  - Assets/Scenes/LV_NetSpike.unity
  - Assets/Tests/EditMode/SnapshotSerializerTests.cs
  - Assets/Tests/EditMode/FileSnapshotStoreTests.cs
related_decisions: [DEC-003, DEC-004, DEC-006, DEC-007, DEC-019]
last_verified: 2026-11-01
read_when:
  - "체크포인트 스냅샷의 형식·저장 위치·항목을 바꿀 때 (Version 올리기)"
  - "세이브 코드(Assets/Scripts/Save)나 이어하기 흐름을 바꿀 때"
  - "호스트 이탈 후 재개(게스트 사본) 정책을 설계할 때"
---

# 체크포인트 스냅샷 저장·복원 (Phase F)

## 1. 목적
체크포인트(게임 시작, 중간보스 처치)에 도달한 순간의 진행 상태를 파일로 남겨, 세션을 끝내거나 호스트가 나간 뒤에도 마지막 체크포인트에서 이어할 수 있게 한다 (DEC-006, DEC-007 ③). `InitialSetup_Handoff.md` §6의 단계 F. 2026-11-01 개발자가 §6 권장안을 승인("권장안으로 F 시작")해 DEC-019로 구현했다.

## 2. 규칙 (구현됨)
| 항목 | 동작 |
|---|---|
| 저장 시점 | ① 2명 게이트가 시작되고 `InitialSaveDelay`(1초) 뒤 1회(체크포인트 0, 새 게임 = 기존 파일 덮어씀). ② 활성 체크포인트가 올라갈 때마다(`PartyRespawnManager.CheckpointActivated`). 전멸 재시작·아이템 획득 때는 저장하지 않는다(체크포인트 사이 획득은 다음 체크포인트에서 확정). 디버그 HUD "지금 저장" 버튼도 같은 함수 |
| 형식 | **버전 필드가 있는 JSON** (`JsonUtility`, 설치된 `com.unity.modules.jsonserialize`). 쓸 때 `Version = 1`, 읽을 때 더 새 버전은 거부하고 빠진 필드는 기본값으로 채운다. 예외는 밖으로 나가지 않는다 |
| 위치 | `Application.persistentDataPath/Saves/slot{N}.json` (슬롯 0 하나로 시작). `.tmp`에 쓴 뒤 `File.Replace`로 교체 → 쓰는 도중 꺼져도 이전 파일이 남는다 |
| **[2026-11-04 변경] Version 2** | 공유 인벤토리 도입(DEC-023)으로 `Party.Items[]`(`{ItemId, Count}`: 엽전·검·활 …, **회복약 제외**) 추가. 플레이어별 `UnlockedWeaponMask`·`Currency`·`ConsumableHealAmount`는 **V1 읽기 전용 레거시**(쓸 때 항상 0). V1 읽기 시 `Migrate`가 검 기본 보유 + 누군가 활(bit1)이면 활 + 엽전 합산으로 변환하고 레거시 필드를 비운다(`Version ≥ 2`는 재변환하지 않아 중복 합산 없음). 장착 슬롯은 플레이어별 유지. 테스트: `SnapshotSerializerTests`(V1 실제 예시 파일 포함). 구현: `Save/FPartySnapshot.cs`, `SnapshotSerializer.cs` |
| 담는 항목 (Version 1) | `CheckpointIndex`, `SavedAtUtcTicks`, `Players[]`(슬롯 순서 0 = 호스트, 1 = 게스트): `Element`(오행 값, 생년월일 아님 DEC-004), `EquippedSlot`, `UnlockedWeaponMask`, `Currency`, `ConsumableHealAmount`. **제외:** HP·물약 개수(재시작 규칙이 최대로 채움), 위치(체크포인트 스폰), 적 상태(리셋), 표식·쿨타임 |
| 게스트 사본 | 호스트가 저장한 JSON을 `ReceiveSnapshotCopyRpc`(SendTo.NotServer)로 보내 게스트도 같은 경로에 저장. 호스트가 사라져도 같은 체크포인트에서 재개할 수 있게 하는 전제(`Networking/README.md` §6). 문자열 할당은 체크포인트마다 1회 |
| 이어하기 | `CheckpointSaveService.bResumeFromSnapshot`(인스펙터, 정식 UI 전 임시)이 켜진 호스트가 시작하면 파일을 읽어 활성 체크포인트를 올리고, 플레이어가 스폰될 때 슬롯별 값을 적용. 호스트 소유 값(해금 무기·재화·물약 회복량)은 바로 쓰고, 소유자 소유 값(오행·장착 슬롯)은 `ApplySnapshotOwnerValuesRpc`(SendTo.Owner)로 보내 소유자가 쓴다. **저장된 오행이 생년월일 재계산보다 우선**(DEC-019 ④). 해금되지 않은 슬롯이 저장돼 있으면 0번. 파일이 없거나 못 읽으면 로그만 남기고 새로 시작 |
| 첫 스폰 위치 | `NetworkPlayer.GetSpawnPosition`이 체크포인트 0 고정이 아니라 **활성 체크포인트**의 슬롯 위치를 쓴다(이어하기면 저장된 인덱스) |

## 3. 구조·책임 (의존 방향: Save → Core, Networking → Save)
```
Save (ProjectEXO.Save, 순수 데이터·IO)                 Networking (호스트 소유)
 FCheckpointSnapshot / FPlayerSnapshot  [Serializable]  CheckpointSaveService (PartyRespawnManager와 같은 오브젝트, NetworkBehaviour)
 SnapshotSerializer   ToJson / TryFromJson(Version 검사·Migrate)   OnNetworkSpawn(호스트): 이어하기면 파일 읽기(bHasLoaded)
 ISnapshotStore       Exists/TryLoad/TrySave/Delete(슬롯)          EnsureCheckpointApplied: 첫 플레이어 스폰 또는 첫 Update에서 Party.ServerActivateCheckpoint(저장은 억제)
 FileSnapshotStore    persistentDataPath 파일, tmp→Replace          ServerApplyToPlayer(NetworkPlayer): 슬롯 값 → NetworkPlayer.ServerApplySnapshot
                                                                    Update: 게이트 시작 + 지연 → ServerSaveSnapshot("게임 시작")
                                                                    OnCheckpointActivated → ServerSaveSnapshot("체크포인트 N") → 파일 + 게스트 사본 RPC
                                                       PartyRespawnManager  CheckpointActivated 이벤트 (ServerActivateCheckpoint에서 인덱스가 올라갈 때)
                                                       NetworkPlayer        OnNetworkSpawn(호스트) → ServerApplyToPlayer, ServerApplySnapshot, ApplySnapshotOwnerValuesRpc, bElementFromSnapshot 가드, GetSpawnPosition(활성 체크포인트)
                                                       CombatDebugHud       StatusLine(마지막 저장 사유·체크포인트·경과) + "지금 저장 (디버그)" 버튼(호스트)
```
- **순서 문제 처리 (1인 스모크 1차에서 발견·수정):** NGO는 **호스트 플레이어를 씬 오브젝트보다 먼저 스폰한다** (`NetworkManager.HostServerInitialize`: `HandleConnectionApproval(ServerClientId)` → `ServerSpawnSceneObjectsOnStartSweep()`). 그래서 호스트 플레이어의 `OnNetworkSpawn` 시점에는 `CheckpointSaveService`·`PartyRespawnManager`가 아직 없고, 스폰 경로(`ServerApplyToPlayer`)는 게스트에게만 듣는다. 호스트 플레이어는 서비스의 **첫 Update**에서 `ServerApplyToAlreadySpawnedPlayers`가 값을 적용하고 `ServerRespawnPlayerAtCheckpoint`로 활성 체크포인트에 옮긴다(스폰 때는 체크포인트 0에 놓였음). 두 경로가 겹치지 않게 `AppliedPlayers`(NetworkObjectId)로 1회만 적용한다. 체크포인트 인덱스는 `EnsureCheckpointApplied`가 첫 플레이어 스폰 또는 첫 Update에서 한 번 올리며, 그때는 `bApplyingResume`으로 저장을 막는다(플레이어가 없어 빈 스냅샷으로 덮어쓰는 것 방지).
- **오행 덮어쓰기 방지:** 호스트 소유자에게는 RPC가 즉시 실행돼 `OnNetworkSpawn`의 생년월일 계산보다 먼저 올 수 있다. `bElementFromSnapshot`이 켜져 있으면 재계산하지 않는다. 게스트는 RPC가 스폰 뒤에 도착하므로 그대로 덮어쓴다.
- **슬롯 규칙:** 호스트 0, 그 외 1 (`PartyRespawnManager.ResolveSlot`의 접속 순서 규칙과 2인에서 동일).
- **MPPM 주의:** 메인 에디터와 클론은 `persistentDataPath`가 같다. 게스트 사본이 호스트 파일과 같은 경로에 같은 내용을 다시 쓴다(해롭지 않음). 실제 두 PC에서는 각자 경로.

## 4. 설계 근거·선택 (DEC-019, 승인됨)
- JSON + Version: 외부 패키지 없음, 사람이 읽고 손으로 고칠 수 있음, 항목이 늘어도 구버전을 읽음. 바이너리는 디버그가 어렵고 Newtonsoft는 패키지 승인이 필요해 보류.
- 게스트 사본: 호스트 이탈 정책(마지막 체크포인트로 복구)의 전제. 비용은 체크포인트마다 수백 바이트 1회.
- 저장된 오행 적용: DEC-004 "오행 값만 저장"의 취지. 생일 입력이 바뀌어도 진행이 보존된다.
- 게임 시작 저장 = 새 게임: 이어하기 플래그 없이 시작하면 기존 파일을 체크포인트 0으로 덮어쓴다(다크소울류 "새 게임"). 개발 중 실수로 지우기 쉬우므로 `bSaveAtGameStart`로 끌 수 있고, 정식 UI(새 게임/이어하기)가 생기면 그 선택으로 대체한다.

## 5. 변경 파일·영향
- 추가: `Assets/Scripts/Save/FCheckpointSnapshot.cs`, `SnapshotSerializer.cs`, `ISnapshotStore.cs`, `FileSnapshotStore.cs`; `Assets/Scripts/Networking/CheckpointSaveService.cs`; `Assets/Tests/EditMode/SnapshotSerializerTests.cs`(11), `FileSnapshotStoreTests.cs`(7).
- 변경: `NetworkPlayer.cs`(스폰 시 `ServerApplyToPlayer` 호출 :103, `bElementFromSnapshot` 가드 :72·:122, `ServerApplySnapshot` :436, `ApplySnapshotOwnerValuesRpc` :449, `GetSpawnPosition` 활성 체크포인트 :498), `PartyRespawnManager.cs`(`CheckpointActivated` :28·:148), `CombatDebugHud.cs`(:95 상태 줄·디버그 저장 버튼), `ProjectEXO.Networking.asmdef`·`ProjectEXO.Tests.EditMode.asmdef`(`ProjectEXO.Save` 참조), `LV_NetSpike.unity`(`PartyRespawnManager` 오브젝트에 `CheckpointSaveService`, 기본값 저장 ON·이어하기 OFF), `.claude/rules/unity-csharp.md`(Networking → Save).
- 성능: 체크포인트 시점에만 파일 IO·문자열 1회. 매 프레임 비용은 `Update`의 플래그 검사뿐. NetworkVariable 추가 없음.
- 어셈블리 규칙 테스트(`AssemblyLayoutTests`): Save는 NGO·Gameplay·Networking을 참조하지 않는다 → 유지.

## 6. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 (2026-11-01) |
| EditMode `SnapshotSerializerTests` 11 (2인 라운드트립 전 필드, Version 강제·null 배열, 빈 문자열 3종, 깨진 JSON, Version 없음, 새 버전 거부, 필드 누락 기본값·음수 인덱스, 플레이어 필드 누락, 1인) + `FileSnapshotStoreTests` 7 (쓰기→읽기·폴더 생성, 두 번 쓰기 교체·tmp 없음, 없는 파일, null, 삭제, 슬롯 독립, 빈 루트 예외) | PASS 108/108 (전체) | `run_tests` EditMode |
| 씬 배치 | PASS | `LV_NetSpike`의 `PartyRespawnManager` 오브젝트에 `CheckpointSaveService` 직렬화 확인(bResumeFromSnapshot 0, bSaveAtGameStart 1, bSaveOnCheckpoint 1, bSendCopyToGuests 1, InitialSaveDelay 1) |
| Play 저장 (2026-11-01, 개발자 승인 "AI가 1인 스모크"; MPPM 클론이 떠 있어 실제로는 2인 세션이었음) | PASS | 게이트 시작 1초 뒤 `Saves/slot0.json` 생성: Version 1, CheckpointIndex 0, 플레이어 2(호스트 토 3, 게스트 금 4). 호스트 상태를 해금 3·재화 77·회복량 25·슬롯 1로 바꾸고 반격 3회(120씩) 주입 → 보스 사망 → `cp=1` → 즉시 `저장(체크포인트 1)`: 파일에 CheckpointIndex 1, 호스트 Element 3·EquippedSlot 1·UnlockedWeaponMask 3·Currency 77·ConsumableHealAmount 25 기록. HUD 상태 줄 `저장: 체크포인트 1 (체크포인트 1, 0s 전)` |
| Play 이어하기 1차 (같은 승인, 클론 비활성화 후 1인, 파일의 호스트 오행을 5(수)로 손수 고쳐 저장값 우선을 확인하려 함) | **FAIL → 수정** | 체크포인트는 1로 복원(`cp=1 loaded=True`, HUD `이어하기 적용됨`)됐지만 호스트 값은 기본(토·슬롯 0·해금 1·재화 0)이고 위치도 (0,0,0). 원인: 호스트 플레이어가 씬 오브젝트보다 먼저 스폰돼 서비스가 없던 시점에 `OnNetworkSpawn`이 지나감(§3). 수정: 첫 Update에서 이미 스폰된 플레이어에게 일괄 적용 + 체크포인트로 이동. 컴파일 Error 0. 부작용: 그 세션의 게임 시작 저장이 파일을 기본값으로 덮어써서 테스트용 파일을 다시 만들었다 |
| Play 이어하기 2차 (수정 후, 개발자 승인 "AI가 재진입", 1인) | PASS | `cp=1 loaded=True`, 호스트 `element=Water primary=DodgeAttack`(저장값이 생년월일 계산 토를 덮음), `slot=1 strat=RangedWeaponStrategy`, `mask=3 cur=77 heal=25 potions=5 hp=100`, `pos=(0.00, 0.05, 12.00)`(체크포인트 1), HUD `이어하기 적용됨`. 1초 뒤 게임 시작 저장이 같은 값을 다시 기록(파일: CheckpointIndex 1, Element 5, EquippedSlot 1, UnlockedWeaponMask 3, Currency 77, ConsumableHealAmount 25, 플레이어 1명). 콘솔 Error 0. 테스트 뒤 씬 플래그를 OFF로 되돌려 저장, 씬 더티 없음 |
| Play 2인: 게스트 사본 로그, 게스트가 호스트로 재개 | NOT RUN | 1차 저장 스모크 때 게스트가 붙어 있었지만 클론 콘솔은 볼 수 없었다. MPPM은 같은 persistentDataPath라 사본이 같은 파일 |

## 7. 개발자 테스트 체크리스트
1. 2인 접속 → 1초 뒤 콘솔 `[CheckpointSaveService] 저장(게임 시작): 체크포인트 0 …`, HUD `저장: 게임 시작 (체크포인트 0, Ns 전)`. 게스트 콘솔에 `호스트 스냅샷 사본 저장`.
2. 활을 줍고 보스를 잡는다 → `저장(체크포인트 1)`. 파일 `%USERPROFILE%\AppData\LocalLow\DefaultCompany\ProjectEXO\Saves\slot0.json`을 열면 `CheckpointIndex: 1`, 호스트 `UnlockedWeaponMask: 3`.
3. Play 종료 → `PartyRespawnManager` 오브젝트의 `CheckpointSaveService.bResumeFromSnapshot` 체크 → 다시 Play·접속 → 둘 다 (0,0,12) 부근에서 시작, HUD `체크포인트: 1`, `이어하기 적용됨`, 활 해금·재화 그대로, 오행이 저장 당시와 같음.
4. 플래그를 끄고 다시 시작하면 체크포인트 0에서 시작하고 파일이 체크포인트 0으로 덮어써진다(새 게임).
5. 콘솔 Error 0.

## 8. 미해결·다음 단계
- 스냅샷 항목 전체 목록(레벨/스탯·지름길·월드 아이템 획득 여부), 슬롯 수, 최종 보스 이후 처리 — 기획 확인 후 Version 2.
- 월드 아이템: 이어하기 때 월드 아이템이 모두 다시 놓인다(재화 중복 획득 가능). "체크포인트 사이 획득 확정" 방식이면 아이템별 ID + 획득 비트 필요.
- 새 게임/이어하기 UI. 지금은 인스펙터 플래그.
- 호스트 이탈 시 게스트가 호스트가 되는 흐름(세션 재생성·초대코드)은 `Session` 계층 작업으로 범위 밖. 여기서는 사본 파일만 남긴다.
- 2인 사본·게스트 재개 Play 검증 NOT RUN (§6).

## 변경 이력
- 2026-11-01: 최초 작성(제안) → 같은 날 개발자 승인(DEC-019) → 구현. 컴파일 Error 0, EditMode 108/108. Play NOT RUN.
- 2026-11-01 (스모크): 저장 경로 PASS, 이어하기 1차 FAIL(호스트 플레이어 선스폰) → `ServerApplyToAlreadySpawnedPlayers` 추가 → 2차 PASS(체크포인트·위치·해금·재화·회복량·장착·오행 복원). 2인 사본 NOT RUN.
