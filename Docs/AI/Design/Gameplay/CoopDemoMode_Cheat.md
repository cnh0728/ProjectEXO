# 협동공격 모드 치트 (F3, 발표용) — `BossAttackPauseCheat`

- 상태: implemented (2026-11-23, DEC-095 + DEC-096 화면 정지). 컴파일 Error 0, EditMode 717/717 PASS, 개발자 직접 Play + AI 2인 Play(호스트 관찰) PASS, 클라이언트에서 누르기·참가자 화면 NOT RUN
- 관련: `Enemy_MiniBoss01.md`, `UI/QuickSlot.md`(화면 표시), DEC-001(호스트 중심)

## 1. 목적
발표에서 2인 협동 공격을 보여 주기 위해, 키 하나로 미니보스 1을 일시정지처럼 세운다(공격·추적 정지 + 애니메이션 굳힘, DEC-096). 피격·HP 감소·피 이펙트·피격 동작·그로기는 그대로다.

## 2. 요청서와 다른 점 (개발자 승인, 2026-11-23)
- 키 **2 → F3**: 2는 무기 슬롯 2, F1은 보스 HP 10% 감소 디버그(`BossFinisherDebugKeys`)라 비어 있는 F3. 키는 프리팹 인스펙터 `ToggleKey`로 바꿀 수 있다.

## 3. 구조 (구현된 사실)
- `Assets/Scripts/Networking/BossAttackPauseCheat.cs`: `NetworkBehaviour`, `PF_Enemy_MiniBoss01` 루트에 추가(서버 소유 NetworkObject).
  - 상태 `NetworkVariable<bool> Paused` (읽기 모두, **쓰기 서버**).
  - 키 입력(`Keyboard.current[ToggleKey]`)은 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 안에서만 읽는다. 누르면 `[Rpc(SendTo.Server, RequireOwnership = false)] ToggleRpc` → 호스트가 값 반전 → 모든 피어에 전파. 클라이언트에서 눌러도 같다.
  - 일반 빌드: 상수 `bCheatAvailable = false`라 `bAttacksPaused`·`bAnyPaused`가 항상 false, RPC가 와도 무시. 컴포넌트·NetworkVariable 선언은 두 빌드에서 같게 남겨 프리팹·네트워크 레이아웃이 어긋나지 않게 했다.
  - 켜지는 순간 각 피어가 재생 중인 보스 공격(`EnemyAttackPlayback.Cancel`)을 끊는다 — 맞은 쪽 판정이 이 재생을 보고 일어나므로 바로 멈춘다.
  - 정적 `AnyStateChanged`·`bAnyPaused`: HUD 표시(`QuickSlotView`)가 이벤트로 읽는다.
- `NetworkEnemy.cs` (보스 전용 분기 2곳, 이 컴포넌트가 붙은 적에만):
  - `:341` 켜져 있으면 `Brain.Tick`에 타겟 null → 보스 규칙이 공격 후보를 못 고르고 이동도 0 (추적·공격 정지). 타겟 선택(`ServerSelectBossTarget`)도 건너뛴다.
  - `:778` 켜져 있으면 들어온 피격 보고(`ServerResolveIncomingAttack`)를 무시 → 이미 날아가던 공격도 피해 0.
- **화면 정지 (DEC-096)**: 각 피어가 같은 `Paused` 값을 보고 보스 Animator `speed`를 0으로 굳힌다(직전 값 저장 후 복원). 굳은 동안 경련(`BossTwitch`)을 끈다. 머리카락·천(`SpringChain`·Cloth)은 물리라 계속 흔들린다.
  - 굳히는 조건 `ShouldFreeze` (`BossAttackPauseCheat.cs:79`): 켜짐 && 상태 `Normal` && 컷씬 잠금(`GameplayInputLock`) 아님 && 피격 재생 창이 끝남. 그래서 그로기·페이즈 전환·사망(막타 컷씬)·등장 컷씬은 정상 재생된다.
  - 피격: 보스 HP가 줄면(모든 피어의 `Health` 변경) `HitPlaySeconds`(0.7초, 인스펙터) 동안 다시 재생해 피격 동작(클립 0.40초)을 보여 준 뒤 다시 굳는다.
  - 피 이펙트·타격 지점 피·피격 사운드는 Animator와 별개(`EnemyFeedbackPlayer`가 월드 위치에 생성)라 정지 중에도 나온다.
  - 다시 F3: 원래 속도로 재생, AI는 새로 판단한다(하던 공격을 이어 하지 않음 — 켤 때 취소됨).
  - 넉백 이동은 그대로라 맞으면 굳은 자세로 밀릴 수 있다.
  - 공용 파일 변경 없음 (치트 컴포넌트 안에서만 처리).
- 그대로인 것: 플레이어 공격 판정·HP·태세·표식·그로기·피격 연출·페이즈 전환(HP 기준)·등장 컷씬·전투 시작 조건.

## 4. 검증
| 항목 | 상태 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | PASS (717/717) |
| 보스 프리팹에 컴포넌트·Playback 참조·기본 키 F3 | PASS (`QuickSlotTests.MiniBoss01Prefab_HasAttackPauseCheat_WithPlaybackAndF3`) |
| `LV_Game`의 보스 인스턴스에도 적용 (프리팹 변경 전파) | PASS (편집 모드 조회: 보스 1, 컴포넌트 1) |
| 정지 조건(켜짐·Normal·컷씬 아님·피격 창 끝) | PASS (`QuickSlotTests.AttackPauseCheat_ShouldFreeze_*`) |
| 보스 프리팹의 Enemy·AnimatorDriver·Twitch 참조 | PASS |
| Play 2인(호스트 관찰): 정지·피격·피 이펙트·해제·공격 도중 취소 | PASS (§4.1) |
| 실제 F3 키 입력 | 개발자 직접 테스트 (AI는 같은 `ToggleRpc`를 호출) |
| 클라이언트에서 F3 → 호스트 반영, 참가자 화면 표시·정지 | NOT RUN (클론 에디터가 MCP에 연결되지 않음, 클론 로그 예외 없음) |
| 개발 빌드 아님(Release)에서 F3 무반응 | NOT RUN (전처리기 분기만 확인) |

### 4.1 2인 Play 확인 (2026-11-23, MPPM 2인, 개발자 "직접테스트했는데 혹시모르니까 ai가 멀티로 실행해주요" — AI 실행 1회)
`LV_DEV`, Player 2 재활성화 후 자동 참가(clients=2). 토글은 호스트에서 `ToggleRpc`를 호출, 참가자 타격은 `NetworkEnemy.ServerApplyMeleeHit(참가자, 메시지)`로 넣었다. 프레임 단위 값은 에디터 갱신 콜백으로 기록.
| 항목 | 관찰 (호스트) | 판정 |
|---|---|---|
| 등장 컷씬(Intro, 조작 잠금) 중 ON | 표시 켜짐, Animator 속도 1 그대로(안 굳음) | PASS |
| 컷씬이 끝나 Normal | 바로 굳음: 속도 0, 경련 꺼짐, 공격 없음 | PASS |
| 정지 유지 9초 | 위치 (-119.90, 1.94, 114.20)·진행도 0.524·머리 뼈 위치 동일, 플레이어 HP 변화 없음 | PASS |
| 참가자 타격 | 보스 HP 10000 → 9916.72, `PF_FX_MB1_HitBlood`가 타격 지점 0.00m에 활성, 0.65초까지 재생 → 0.76초에 다시 굳음 | PASS |
| OFF | 속도 1·경련 복원·표시 꺼짐, 6초 안에 4.9m 이동·공격 재개, 두 플레이어 피해 받음 | PASS |
| 공격 준비(Windup) 중 ON | 다음 프레임(0.02초)에 공격 취소, 3초간 두 플레이어 HP 100 유지 | PASS |
| 전멸 재시작 뒤 | 치트 상태 유지, 재시작 컷씬 끝나자 다시 굳음 | PASS |
| 콘솔 Error / 클론 로그 예외 / 종료 후 씬 더티·이펙트 잔여 | 0 / 없음 / 없음·없음, Player 2 비활성화 | PASS |

- 관찰: OFF 확인 구간에서 서 있던 두 플레이어가 맞아 전멸 → 재시작(보스 HP 10000·시작 지점)이 일어났다. 정상 게임 흐름이고 치트와 무관하다.

## 5. Play 체크리스트
1. 보스 전투 중 F3 → 보스가 그 자세로 굳고(경련 없음, 머리카락·천만 흔들림) 공격 안 함, 우측 하단 "협동공격 모드 ON".
2. 두 플레이어가 때리면 HP 감소·피 이펙트·피격 동작(0.7초) 뒤 다시 굳음, 그로기 들어가면 그로기 동작 재생.
3. 공격 도중 F3 → 그 공격이 끊기고 피해 없음.
4. F3 다시 → 표시 사라지고 원래 AI로 추적·공격.
5. 2인: P2(클라이언트)가 F3 → P1·P2 화면 모두 표시 ON, 보스 정지.

## 6. 위험·참고
- 정지 중 보스는 타겟을 보지 않아 돌아서지 않는다.
- 다른 코드가 정지 중에 보스 Animator 속도를 바꾸면 F3 해제 때 정지 직전 값으로 되돌린다(지금 속도를 바꾸는 곳은 등장 컷씬뿐이고, 컷씬 중에는 굳히지 않는다).
- 켠 채로 전투 구역에 들어가면 등장 컷씬은 그대로 나오고, 그 뒤 보스가 서 있다.
- 미니보스 1 외의 보스에도 컴포넌트만 붙이면 같은 동작을 한다. 여러 보스에 붙어 있으면 F3 한 번에 모두 토글된다.

## 변경 이력
- 2026-11-23 (DEC-096): 화면 정지(Animator 속도 0·경련 끔·피격 때 0.7초 재생) 추가. EditMode 717/717 PASS.
- 2026-11-23 (DEC-095): 최초 구현.
