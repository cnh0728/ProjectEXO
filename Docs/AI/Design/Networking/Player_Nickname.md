---
id: DESIGN-NET-003
area: networking
type: design-rationale
status: implemented
owner: unassigned
related_code:
  - Assets/Scripts/Gameplay/Player/PlayerIdentityRules.cs
  - Assets/Scripts/Gameplay/Player/LocalPlayerProfile.cs
  - Assets/Scripts/Networking/NetworkPlayer.cs
  - Assets/Scripts/Networking/Hud/CombatHud.cs
  - Assets/Scripts/Networking/Hud/WorldNameplate.cs
  - Assets/Tests/EditMode/PlayerIdentityRulesTests.cs
related_decisions: [DEC-022]
last_verified: 2026-11-02
read_when:
  - "플레이어 닉네임·참가 순서(슬롯)를 바꾸거나 로비 닉네임 입력 UI를 추가할 때"
  - "플레이어 식별 정보를 HUD·이름표·저장 데이터에서 쓸 때"
---

# 플레이어 닉네임 자동 지정·동기화

## 1. 목적
세션에 참가한 플레이어에게 호스트가 `Player 1`, `Player 2` 닉네임을 자동으로 주고 모든 피어에 동기화한다. 닉네임은 NGO 클라이언트 ID와 별개다. 로비 UI는 아직 없지만, 나중에 사용자가 입력한 닉네임을 같은 경로(요청 → 호스트 검증·확정 → 동기화)로 넣을 수 있게 분리해 둔다. HUD·이름표는 확정 닉네임만 읽으므로 로비 추가 시 바뀌지 않는다.

## 2. 변경 전 동작
플레이어 식별은 `OwnerClientId`뿐이었다. 디버그 HUD는 표식 소유자를 `P{clientId}`로 표시한다(그대로 둠).

## 3. 채택한 설계 (DEC-022, 2026-11-02 개발자 승인 "권장안대로 진행")
| # | 결정 | 대안·기각 이유 |
|---|---|---|
| ① 데이터 | `NetworkPlayer`에 **호스트 쓰기** NetworkVariable 2개: `PlayerSlot`(byte, 1부터, 0=미배정), `Nickname`(`FixedString64Bytes`). Networking asmdef에 `Unity.Collections` 참조 추가 | 슬롯만 동기화하고 이름을 로컬 조합하면 사용자 입력 닉네임을 실을 수 없음. 32바이트 FixedString은 한글 16자(48바이트)가 안 들어감 |
| ② 슬롯 배정 | 호스트가 `OnNetworkSpawn`에서 `SpawnManager.PlayerObjects`의 **다른** 플레이어가 쓰는 슬롯을 빼고 가장 작은 번호(`PlayerIdentityRules.FindLowestFreeSlot`) | 별도 Dictionary·매니저는 세션 종료 리셋이 필요. 이 방식은 상태가 없어 퇴장한 슬롯이 자연히 비고 재접속 시 재사용된다 |
| ③ 확정 경로 | 호스트 전용 `PlayerIdentityRules.ResolveNickname(요청, 슬롯)` 한 곳. 요청이 비거나 규칙 위반이면 `Player {슬롯}`. 소유자는 스폰 시 `LocalPlayerProfile.RequestedNickname`이 규칙을 만족할 때만 `RequestNicknameRpc`로 보낸다(지금은 빈 값이라 보내지 않음) | RPC·규칙을 빼면 로비 때 `NetworkPlayer`를 다시 열어야 함 |
| ④ 규칙 위치 | 순수 C# `PlayerIdentityRules`·`LocalPlayerProfile`을 `Gameplay/Player`에 둠 (네트워크·엔진 무관, EditMode 테스트) | Combat.Core는 전투 규칙 전용. 새 asmdef는 승인·비용 대비 이점 없음 |

### 규칙 (`PlayerIdentityRules`)
- 슬롯: 1부터, 사용 중이 아닌 최소값.
- 닉네임: 앞뒤 공백 제거 → 1~16자, 제어 문자 없음, UTF-8 61바이트 이하(FixedString64Bytes 용량)면 그대로, 아니면 자동 이름.

## 4. 데이터 흐름
```
[호스트] NetworkPlayer.OnNetworkSpawn(IsServer)
   ServerAssignIdentity(): used = 다른 PlayerObjects의 PlayerSlot → slot = FindLowestFreeSlot(used)
                            PlayerSlot = slot, Nickname = ResolveNickname("", slot)   // "Player N"
[소유자] NetworkPlayer.OnNetworkSpawn(IsOwner)
   LocalPlayerProfile.RequestedNickname이 규칙 통과 → RequestNicknameRpc(FixedString64Bytes)   // 지금은 비어 있어 미전송
[호스트] RequestNicknameRpc → Nickname = ResolveNickname(요청, PlayerSlot)
[모든 피어] NetworkVariable 동기화 → CombatHud가 Nickname.OnValueChanged로 좌상단 라벨·동료 머리 위 이름표 갱신
```
- 호스트 이점·권한: 슬롯·닉네임은 호스트만 쓴다(Networking/README §3 "호스트 소유 상태"). 클라이언트는 요청만 보낸다.
- 재접속: 게스트가 나가면 그 플레이어 오브젝트가 디스폰되어 슬롯 2가 빈다. 다시 들어오면 새 오브젝트가 슬롯 2·`Player 2`를 받는다. 호스트는 항상 먼저 스폰되므로 슬롯 1.
- 체크포인트 스냅샷(DEC-019)에는 닉네임을 넣지 않았다. 자동 이름은 재계산되고, 사용자 입력 닉네임은 로비 결정 때 저장 항목 여부를 정한다.

## 5. 향후 로비 닉네임 입력 (미구현, 확장 지점)
1. 로비 UI가 세션 참가 **전에** `LocalPlayerProfile.RequestedNickname`을 채운다.
2. 나머지는 이미 있다: 소유자 스폰 시 RPC 전송 → 호스트 `ResolveNickname` 검증·확정 → 동기화 → HUD·이름표 자동 갱신.
3. 결정이 필요한 것: 중복 닉네임 처리(현재는 허용), 세션 중 변경 허용 여부(RPC는 언제든 호출 가능하지만 UI가 없음), 스냅샷 저장 여부.

## 6. 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Scripts/Gameplay/Player/PlayerIdentityRules.cs` (신규) | 슬롯·닉네임 규칙 (순수 C#) |
| `Assets/Scripts/Gameplay/Player/LocalPlayerProfile.cs` (신규) | 로컬 요청 닉네임 보관 (로비 확장 지점) |
| `Assets/Scripts/Networking/NetworkPlayer.cs` | `PlayerSlot`·`Nickname` NetworkVariable, `Slot` 접근자, `ServerAssignIdentity()`, `RequestNicknameRpc`, 소유자 스폰 시 요청 전송 |
| `Assets/Scripts/Networking/ProjectEXO.Networking.asmdef` | 참조 `Unity.Collections` 추가 |
| `Assets/Tests/EditMode/PlayerIdentityRulesTests.cs` (신규) | 규칙 7케이스 |
| HUD 표시 | `Design/UI/Combat_HUD.md` 참조 |

## 7. 검증 (2026-11-02)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 (Gameplay·Networking·Tests.EditMode) | PASS | Unity `.rsp` + 에디터 내장 Roslyn, 에러 0 |
| 규칙 단정 (EditMode 테스트와 같은 7케이스·15단정) | PASS (대체 실행) | Unity MCP 부재로 NUnit 러너 대신 같은 소스를 독립 하네스로 컴파일·실행. Unity Test Runner 실행은 NOT RUN |
| 2인 Play (호스트 `Player 1`, 게스트 `Player 2`, 양쪽 동일, 재접속) | NOT RUN | 개발자 수행. 체크리스트는 `Design/UI/Combat_HUD.md` §7 |

## 8. 불변 조건·위험
- 슬롯·닉네임은 호스트만 쓴다. 클라이언트 코드에서 `PlayerSlot`/`Nickname`에 쓰지 않는다.
- `PlayerObjects` 순서에 의존하지 않는다(사용 중 슬롯 집합만 본다).
- 3명 이상이 들어오면 슬롯 3 이상이 나온다. 2인 제한은 `NetworkSessionGate`가 아니라 세션 계층이 막는다(변경 없음).
- `FixedString64Bytes.ToString()`은 할당이 있으므로 변경 콜백에서만 호출한다(HUD 규칙).

## 변경 이력
- 2026-11-02: 최초 구현 (DEC-022).
