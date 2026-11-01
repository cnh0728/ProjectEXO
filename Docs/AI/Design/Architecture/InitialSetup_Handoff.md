---
id: DESIGN-ARCH-001
area: architecture
type: handoff
status: approved
owner: unassigned
related_code:
  - Assets/Scripts/Combat/Core/ProjectEXO.Combat.Core.asmdef
  - Assets/Scripts/Combat/Core/EFiveElement.cs
  - Assets/Scripts/Combat/Data/ProjectEXO.Combat.Data.asmdef
  - Assets/Scripts/Gameplay/ProjectEXO.Gameplay.asmdef
  - Assets/Scripts/Save/ProjectEXO.Save.asmdef
  - Assets/Tests/EditMode/ProjectEXO.Tests.EditMode.asmdef
  - Assets/Tests/EditMode/AssemblyLayoutTests.cs
  - .claude/rules/unity-csharp.md
  - .claude/rules/tests.md
  - .claude/rules/networking.md
related_decisions: [DEC-001, DEC-002, DEC-003, DEC-004, DEC-005, DEC-006, DEC-007, DEC-008]
last_verified: 2026-10-30
read_when:
  - "프로젝트의 첫 코드 구조, 폴더, 어셈블리(asmdef), 테스트 세팅을 만들 때"
  - "전투 규칙 코어나 네트워크 스파이크를 처음 구현할 때"
---

# 초기 코드 구조·세팅 인계 문서

## 0. 이 문서의 목적과 성격
- 코드의 **처음 구조 잡기와 세팅**은 이 문서를 읽는 **다른 세션**이 진행한다. 이 문서만 읽어도 시작할 수 있도록 현재 상태, 확정 사항, 승인이 필요한 항목, 제안 순서를 한곳에 모았다.
- **§4의 승인 항목은 2026-10-30에 모두 승인되었다(DEC-008).** §5 구조는 승인되어 Phase A로 구현됐다. §7~§8의 코어 스케치·스냅샷 형식은 아직 제안(`proposed`)이다. 추가 폴더·asmdef·패키지는 여전히 개발자 승인 후 만든다.
- 확정된 사실은 `DECISIONS.md`의 결정 ID로 표시했다. 승인되지 않은 것을 확정처럼 쓰지 않는다.

## 1. 먼저 읽을 문서 (이 순서)
| 순서 | 문서 | 이유 |
|---|---|---|
| 1 | `CLAUDE.md` | 작업·승인·검증·보고 규칙 |
| 2 | `Docs/AI/INDEX.md` | 문서 카탈로그 |
| 3 | `Docs/AI/PROJECT_CONTEXT.md` | 확정/미확정 요약 |
| 4 | `Docs/AI/DECISIONS.md` | 승인된 결정 DEC-001~007 |
| 5 | `Docs/AI/Design/Gameplay/Combat_Player.md` | 전투 규칙 전체 (§4 표식, §7 계산식, §9 임시 수치, §11 구현 가이드) |
| 6 | `Docs/AI/Design/Networking/README.md` | 구조 확정 사항, 판정 분리안, NGO 검토, Steam 대비 |
| 7 | `Docs/AI/NAMING_CONVENTION.md` | 네이밍 **제안** (승인 전, §4 참조) |
| 8 | `Docs/AI/QA_STRATEGY.md`, `UVCS_WORKFLOW.md` | 검증, UVCS 절차 |

## 2. 현재 프로젝트 상태 (2026-10-30 확인)
| 항목 | 값 | 근거 |
|---|---|---|
| Unity | `6000.3.27f1` | `ProjectSettings/ProjectVersion.txt` |
| 렌더 파이프라인 | URP `17.3.0` | `Packages/manifest.json` |
| 입력 | Input System `1.20.1`, **새 Input System만 사용** (`activeInputHandler: 1`) | manifest, `ProjectSettings/ProjectSettings.asset` |
| 테스트 | Test Framework `1.6.0` 설치됨 | manifest |
| 네트워크 패키지 | **없음** (`com.unity.multiplayer.center`만 있음, 이것은 안내 도구) | manifest |
| 코드 | `Assets/Scripts`는 **비어 있음**. asmdef 없음. 테스트 폴더 없음 | 폴더 조사 |
| 씬 | `Assets/Scenes/SampleScene.unity`만 있음 | 폴더 조사 |
| URP 설정 | `Assets/Settings`에 PC·Mobile 에셋 존재 (템플릿 기본값) | 폴더 조사 |
| 형상관리 | UVCS (`.plastic` 존재) | 폴더 조사 |
| 제외 폴더 | `ignore.conf`에 `/Assets/_Test`가 이미 등록되어 UVCS에서 제외됨 | `ignore.conf` |
| Unity MCP | `MCP for Unity 10.3.0` 연결됨, 인스턴스 `ProjectEXO@1c932660` | MCP 호출 결과 |

### 지우지 말고 알아 둘 것: `Assets/_Test/SwordTest/`
- Varco 3D MCP와 Unity MCP 연동 시험용 **폐기 예정 산출물**이다 (용사 모델, 애니메이터, 테스트 씬, 임시 스크립트, 약 149MB).
- 게임 구조에 포함하지 않는다. 참조하지 않는다. **삭제는 개발자 승인 후**에만 한다.
- 새 코드가 이 폴더의 스크립트·에셋에 의존하면 안 된다.

### 입력 주의
`activeInputHandler: 1`이므로 `UnityEngine.Input`(구 Input Manager) 호출은 런타임 예외가 난다. 입력은 `UnityEngine.InputSystem`만 쓴다. 기존 `Assets/InputSystem_Actions.inputactions`는 템플릿 기본값이므로 전투 입력용으로 쓸지 개발자에게 확인한다.

## 3. 확정된 결정 요약 (자세한 내용은 `DECISIONS.md`)
| ID | 요약 |
|---|---|
| DEC-001 | 2인 협동, 릴레이 연결, 호스트 중심, 초대코드 방, 2명일 때만 시작 |
| DEC-002 | 장비 교체로 근거리/원거리 로직 전환, 반격은 방어 없이 패링만 (표식 모델은 DEC-004가 대체) |
| DEC-003 | 방어력 제외, 생년월일 입력으로 일간 계산, 수치는 `[임시]` |
| DEC-004 | 적당 표식 1개, 완성 시 제거, 원거리 장비에서도 반격·회피, 패링 불가 공격 지원, 일간은 임시로 양력, 오행만 동기화 |
| DEC-005 | Steam 출시를 염두에 두고 세션·전송 계층을 교체 가능하게 설계 |
| DEC-006 | 쿨타임은 표식을 새기는 순간 시작, 패링 불가 공격 규칙, 체크포인트=게임 시작+중간보스 처치 |
| DEC-007 | 쿨타임은 완성·리셋과 무관, 회피 불가 공격 없음, 체크포인트=스냅샷, 구조 세팅은 별도 세션 |

아직 **승인되지 않은** 항목: NGO·Multiplayer Services 패키지 설치와 최종 채택, 판정 분리안(`Networking/README.md` §3) 채택, 보스 공격 시작 시차 처리, 접속자 이탈 정책, 코드 네이밍, 폴더·asmdef 구조.

## 4. 시작 전에 개발자에게 승인받을 항목 (블로커)
다음을 **먼저 질문하고 답을 받은 뒤** 해당 작업을 한다. 답이 없으면 그 작업은 보류하고, 독립적인 읽기·분석만 진행한다.

| # | 항목 | 이유 | 제안 |
|---|---|---|---|
| 1 | **코드 네이밍 규칙** | `NAMING_CONVENTION.md`는 `proposed`다. `b` 접두사 bool, `E`/`F`/`I` 접두사, 변수 PascalCase는 일반적인 C#·Unity 관행과 다르다. 팀 승인 전에는 대규모 이름을 만들지 않는다 | 승인된 규칙으로 확정하거나 C# 관행으로 바꾸는 것을 개발자가 정한다. 확정 후 `NAMING_CONVENTION.md` 상태를 `approved`로 바꾸고 `DECISIONS.md`에 기록한다 |
| 2 | **폴더·어셈블리 구조 (§5)** | 아키텍처 결정이다 | §5안을 그대로 또는 수정해 승인받는다 |
| 3 | **루트 네임스페이스** | 프로젝트 이름은 `ProjectEXO`다. 네임스페이스 이름이 정해져 있지 않다 | `EXO`를 제안하지만 개발자가 정한다 |
| 4 | **패키지 설치** (NGO 2.x, Multiplayer Services) | 패키지 설치는 승인 필요 (CLAUDE.md §3). 설치 전 Phase D 이전에는 불필요 | Phase D 직전에 승인 요청 |
| 5 | **`.claude/rules/` 경로 규칙** | 경로가 확정되기 전에는 만들지 않는다 (`.claude/rules/README.md`) | 구조 확정 후 실제 경로로 규칙을 만든다 |

### 승인 결과 (2026-10-30, DEC-008)
| # | 결정 |
|---|---|
| 1 | 네이밍: `NAMING_CONVENTION.md` Unreal 스타일 제안 그대로 → `approved` |
| 2 | 구조: §5안 승인. Networking/Session asmdef는 패키지 설치 직후 추가 |
| 3 | 네임스페이스·asmdef 접두사: `ProjectEXO` |
| 4 | 패키지: NGO 2.x + Multiplayer Services + Multiplayer Play Mode. 설치는 Phase A 완료 후 |
| 5 | `.claude/rules/`: Phase A에서 실제 경로로 생성 완료 |
| 추가 | 스파이크 캐릭터는 임시 캡슐 + 최소 Animator, 리깅 모델은 개발자 제공 시 교체. 입력은 기존 `InputSystem_Actions.inputactions` 사용 |

## 5. 폴더·어셈블리 구조 (`approved`, Phase A 구현 완료 2026-10-30)
기존 `Assets/Scripts` 루트를 유지한다. 접두사 `EXO`는 승인 과정에서 `ProjectEXO`로 바뀌었다. 아래 트리 중 `Networking/`·`Session/`은 패키지 설치 직후 추가한다.

```
Assets/
  Scripts/
    Combat/
      Core/        (규칙 코어, 순수 C#)      asmdef: ProjectEXO.Combat.Core   noEngineReferences=true   [생성됨]
      Data/        (수치 클래스 F*Config + SO 래퍼 *Data, Phase C) asmdef: ProjectEXO.Combat.Data → Core [생성됨, 2026-11-01 채움]
    Gameplay/      (Player, Enemy MonoBehaviour)  asmdef: ProjectEXO.Gameplay  → Core, Data, Unity.InputSystem [생성됨]
    Networking/    (NGO 의존 코드, RPC)        asmdef: ProjectEXO.Networking    → Core, Data, Gameplay, Session, Unity.Netcode.Runtime, Unity.InputSystem [생성됨, 2026-11-01 Data 추가]
    Session/       (세션 추상화 + 구현)        asmdef: ProjectEXO.Session       → Unity.Netcode.Runtime, Unity.Services.{Multiplayer,Core,Authentication} (프로젝트 asmdef 참조 없음) [생성됨]
    Save/          (체크포인트 스냅샷)         asmdef: ProjectEXO.Save          → Core                    [생성됨, 2026-11-01 채움: FCheckpointSnapshot·SnapshotSerializer·ISnapshotStore·FileSnapshotStore]
  Tests/
    EditMode/      asmdef: ProjectEXO.Tests.EditMode  → Core, Data (Test Framework, Editor 전용, UNITY_INCLUDE_TESTS) [생성됨]
```

의존 방향 규칙 (핵심):
- **`Core`는 아무것도 참조하지 않는다.** `UnityEngine`, NGO, Unity Services를 쓰지 않는다. 그래야 EditMode 테스트로 규칙을 AI가 직접 검증할 수 있다.
- `Gameplay`/`Networking`은 `Core`를 호출한다. 반대 방향은 금지한다.
- 네트워크·세션 타입(NGO, UGS)은 `Networking`/`Session` 밖으로 새지 않는다 (DEC-005 Steam 대비).
- 시간은 `Time.time`이 아니라 **매개변수로 받는 시각**으로 쓴다 (테스트 가능, 서버 시간 사용 가능).

## 6. 구현 순서 (DEC-008로 순서 조정)
개발자의 첫 목표는 "구조 → 2인 세션 → 두 플레이어 이동·애니메이션 동기화"이므로 **A → D → B/C** 순으로 진행한다. B·C는 D와 독립적이라 D 대기 중에 끼워 넣을 수 있다. 각 단계는 작은 변경과 검증 후 설계 문서를 갱신하고 개발자에게 보고한다.

| 단계 | 상태 |
|---|---|
| A | **완료** (2026-10-30). 컴파일 에러 0, EditMode 테스트 2/2 PASS |
| D | **완료** (2026-10-30). 패키지 설치(NGO 2.13.3, Multiplayer Services 2.4.1, Multiplayer Play Mode 2.0.2) → Session/Networking asmdef, 세션 추상화(UGS Relay + Direct), 2명 게이트, 소유자 권한 이동·애니메이션 동기화, `PF_Player`·`LV_NetSpike` 생성. 컴파일 에러 0, EditMode 6/6 PASS, 1인 호스트 Play Mode 스모크 PASS, 2인 Multiplayer Play Mode PASS(개발자 수행). 상세: `Design/Networking/NetSpike_SessionMovement.md` |
| B | **완료** (2026-10-31, DEC-015). 규칙 코어(표식·태세·그로기·사주·발화·패링 판정)를 `Combat.Core`에 두고 호스트 `NetworkEnemy`가 호출. EditMode PASS, 1인·2인 스모크 PASS. 상세: `Design/Gameplay/Combat_Player.md` §11·§12 |
| C | **완료** (2026-11-01, DEC-017). 수치 클래스를 `Combat/Data`로 옮기고 ScriptableObject `DA_*.asset` 5개로 분리(플레이어·적·검·활·부활 규칙). 코드 상수 없음. `/combat-smoke solo` PASS |
| E | **코드 완료** (2026-10-30 전투 기반 → 2026-10-31 호스트 규칙 연결). 공격자 적중 보고·피해자 피격/패링/회피 보고 RPC, (보고자, 인스턴스) 중복 제거, 최근 16개 공격만 유효(늦은 보고 폐기), 호스트의 패링 가능 재확인(`NetworkEnemy.ServerResolveIncomingAttack`). 2인 검증: **공격자 경로 PASS**(2026-10-31 Phase B 2인), **피해자 경로(게스트가 적 공격에 피격·패링 → 호스트가 HP 감소·적 경직 반영)는 NOT RUN**. 상세: `Design/Gameplay/Combat_Spike.md` §3·§6 |
| 부활(추가) | **완료** (2026-11-01, DEC-018). 사망·동료 부활 게이지·전멸 재시작·중간보스 처치 체크포인트 활성화. 2인 스모크 PASS. 상세: `Design/Gameplay/Respawn_Checkpoint.md` |
| F | **완료 (코드·EditMode, 2026-11-01, DEC-019)**. 버전 있는 JSON 스냅샷(`Save`: 데이터·직렬화·파일 저장소) + 호스트 `CheckpointSaveService`(게임 시작·체크포인트마다 저장, 게스트 사본, 이어하기 적용). EditMode 18/18 PASS(직렬화 라운드트립 = F 완료 조건). 1인 Play 저장·이어하기 PASS(2026-11-01, 호스트 플레이어 선스폰 문제 수정 후). 2인 사본 NOT RUN. 상세: `Design/Save/Checkpoint_Snapshot.md` |

| 단계 | 내용 | 네트워크 필요 | 완료 조건 |
|---|---|---|---|
| A | 폴더·asmdef·테스트 asmdef 생성 (§5) | 아니오 | 컴파일 에러 0, 빈 EditMode 테스트 1개 실행 `PASS` |
| B | **규칙 코어** 구현 (표식, 태세, 적 상태, 피해 계산, 사주 계산) | 아니오 | `Combat_Player.md` §11의 테스트 항목이 EditMode에서 `PASS` |
| C | 수치 `ScriptableObject` (`[임시]` 값) | 아니오 | Core의 설정 구조체로 변환 가능, 값 하드코딩 없음 |
| D | **NGO 스파이크** (승인 후): 초대코드 방, 2인 접속, 2명일 때만 시작, 이동 동기화 | 예 | 실제 2인 연결 테스트는 개발자 승인 필요 (`NOT RUN` 기록) |
| E | 전투 판정 RPC 최소 경로 (`Networking/README.md` §3) | 예 | 같은 방식 |
| F | 체크포인트 스냅샷 저장·복원 (§8) | 부분 | 직렬화 라운드트립 EditMode 테스트 `PASS` |

**A와 B, C는 네트워크 결정과 무관하게 먼저 진행할 수 있다.** 네트워크 승인이 늦어져도 막히지 않는다.

## 7. 규칙 코어 설계 스케치 (`proposed`, 이름은 네이밍 승인 후 확정)
코드가 아니라 책임 목록이다. 상세 규칙은 `Combat_Player.md`를 따른다.

| 책임 | 내용 | 근거 |
|---|---|---|
| 표식 판정 | 적당 상태 `{소유자, 새긴 시각}` 1개 + 플레이어별 `쿨타임 종료 시각`. 입력은 `(공격자, 표식 조건 충족 여부, 현재 시각)`, 결과는 `새김 / 완성 / 무시`. 한 함수에서 직렬 처리 | §4 |
| 태세 | 감소량 `기본량 × (1 + 시작자 주스킬 보너스 + 완성자 주스킬 보너스)`, 그로기 중 무시, 종료 시 완전 복구 | §2, §7.2 |
| 적 상태 | 평상시 / 그로기 / 사망. 진입·종료·사망 시 표식 리셋(쿨타임은 유지) | §4.3 |
| 피해 계산 | `공격력 × 동작 배율 × 스킬 피해 보정 × 적 상태 배율`. 같은 종류 증가율은 합산. 원거리는 직접 타격과 발화에 각각 한 번 | §7.1 |
| 받는 피해 | 방어력 없이 적 공격 피해값 그대로. **한 함수**로 두어 방어력을 나중에 추가하기 쉽게 한다 | §6 |
| 적 공격 데이터 | `공격 인스턴스 ID`, `피해값`, `패링 가능 여부`. 회피 가능 여부는 두지 않는다(전부 회피 가능) | §3 |
| 패링 결과 | 가능: 피해 무효 + 반격. 불가: 기력 소모, 후딜, 피해 그대로 | §3 |
| 사주 | 양력 날짜 → `(JDN + 9) mod 10` → 천간 → 오행 → 주스킬. 임시 | §5.1 |
| 수치 | 모든 수치는 설정 구조체로 주입 (`[임시]`는 `Combat_Player.md` §9) | §9 |

구현 원칙: `struct` 이벤트로 GC를 피한다, 코루틴·개별 타이머 대신 타임스탬프 비교를 쓴다, 판정 시간은 프레임이 아니라 초 단위로 측정한다.

## 8. 체크포인트 스냅샷 (DEC-007)
- **확정:** 체크포인트는 **게임 시작**과 **중간보스 처치** 시점이다. 스냅샷은 그 순간의 **현재 장비 상태, 오행 상태, 게임 진행도 등**을 담는다.
- **확정(`DEC-003/004` 연장):** 생년월일은 저장하지 않고 **오행 값만** 저장한다.
- **제안(승인 필요):**
  - 형식은 **버전 필드를 포함한 JSON** (`com.unity.modules.jsonserialize` 사용 가능). 버전이 있어야 이후 항목이 늘어도 구버전 저장을 읽을 수 있다.
  - 저장 위치는 호스트 로컬. 접속자도 같은 스냅샷 사본을 로컬에 두면 호스트가 바뀌어도 재개할 수 있다.
  - 호스트가 나가거나 비정상 종료되면 **마지막 체크포인트 스냅샷**으로 복구한다.
- **미확정(기획 확인 필요):** 스냅샷에 들어가는 항목의 **전체 목록**(예: 레벨/스탯, 소지품, 열린 지름길 등이 있는지), 저장 슬롯 수, 최종 보스 이후 처리.

## 9. 검증 메모 (CLAUDE.md에 없는 프로젝트 고유 사항만)
검증 상태 구분, AI 검증 범위, Play Mode·2인 테스트 승인, MCP 조회 최소화, 2회 실패 시 중단, 문서 갱신, 한국어 보고, UVCS 절차는 `CLAUDE.md` §5~§7과 `UVCS_WORKFLOW.md`를 따른다. 여기에 다시 적지 않는다.

- EditMode 테스트 실행 수단은 Unity MCP의 `run_tests(mode="EditMode", assembly_names=[...])` → `get_test_job(job_id, wait_timeout=60)`이다. **2026-10-30 첫 실행 확인:** 2개 테스트 약 0.35초, 결과 구조 `data.result.summary.{total,passed,failed}`. 절차는 `QA_STRATEGY.md`에 기록했다.
- `Assets/_Test`는 `ignore.conf`로 이미 제외되어 있다(§2).

## 10. 알려진 위험과 주의
| 항목 | 내용 |
|---|---|
| NGO 버전 | **설치됨: 2.13.3** (Unity 레지스트리가 6000.3.27f1 대상으로 반환). 종속 `com.unity.transport` 2.7.4 |
| Multiplayer Services 패키지 | **설치됨: `com.unity.services.multiplayer` 2.4.1.** Relay·Lobby·세션 API를 포함한다. 사용하려면 UGS 프로젝트 연결(개발자 계정)이 필요하다 |
| NGO 권한 기본값 | 이동·애니메이션 동기화의 기본 권한이 서버일 수 있다. 플레이어 이동은 소유자 권한으로 설정한다 (설치 후 공식 문서로 확인) |
| Steam | NGO용 Steam 전송 계층의 NGO 2.x·Unity 6000.3 호환성은 **미확인**이다. 지금 결정하지 않고 세션 추상화만 둔다 |
| 수치 | 모든 전투 수치는 `[임시]`다. 코드 상수로 넣지 않는다 |
| 일간 계산 | 임시(양력, 날짜 기준)다. 확정되면 바뀔 수 있으므로 한 곳에 격리한다 |
| 호스트 이점 | 호스트는 지연이 없다. 협동 PvE라 수용한다 |

## 11. 인계 체크리스트 (새 세션이 확인할 것)
- [x] §1의 문서를 순서대로 읽었다. (2026-10-30)
- [x] §4의 승인 항목을 개발자에게 질문했다 (네이밍, 구조, 네임스페이스, 패키지, 규칙 파일 + 스파이크 캐릭터·입력). → DEC-008
- [x] `Assets/Scripts`가 비어 있고 UVCS Pending Changes에 예상 밖 변경이 없음을 확인했다.
- [x] 승인된 범위에서만 Phase A를 시작했다.
- [x] Phase A 완료: 컴파일 `PASS`(에러 0), EditMode 테스트 `PASS`(2/2).
- [x] `related_code`, `INDEX.md`, `PROJECT_CONTEXT.md`, `QA_STRATEGY.md`, `NAMING_CONVENTION.md`, `DECISIONS.md`를 갱신했다.

## 12. Phase A 구현 기록 (2026-10-30)
- 생성 파일: §5 트리의 `[생성됨]` 항목 + 각 어셈블리의 `AssemblyInfo.cs`(스크립트 없는 asmdef 경고 방지, Core·Data는 테스트 어셈블리에 `InternalsVisibleTo`) + `Combat/Core/EFiveElement.cs`(오행 enum, DEC-004에서 동기화 대상으로 확정된 값. `byte` 기반, 순서 고정).
- 테스트 `Tests/EditMode/AssemblyLayoutTests.cs`: ① Core 타입이 `ProjectEXO.Combat.Core` 어셈블리에 있다, ② Core가 `UnityEngine/UnityEditor/Unity.Netcode/Unity.Services`를 참조하지 않는다. 의존 방향 규칙의 회귀 가드다.
- Gameplay asmdef는 `Unity.InputSystem`을 미리 참조한다(이동 스파이크용, 패키지는 이미 설치됨).
- `.meta`는 Unity가 생성했고 UVCS에는 아직 Checkin하지 않았다(승인 필요).

## 변경 이력
- 2026-11-01 (2차): Phase F 구현(DEC-019). §5 Save 채움, §6 F 완료(코드·EditMode), Networking → Save 참조 추가.
- 2026-11-01: §6 상태표 갱신 — B·C·부활 완료, E는 코드 완료(피해자 경로 2인 검증 NOT RUN), 다음 단계 F는 `Design/Save/Checkpoint_Snapshot.md` 제안서로 승인 대기.
- 2026-10-30 (오후, 6차): 전투 기반(Combat_Spike) 구현·1인 스모크 PASS. 순서 조정 기록(DEC-009). 다음 B.
- 2026-10-30 (오후, 5차): 개발자 2인 테스트 PASS 보고 → Phase D 완료. UVCS Checkin(Phase A+D). 다음 단계 B.
- 2026-10-30 (오후, 4차): 개발자 승인으로 1인 호스트 Play Mode 스모크 실행, PASS. 2인 테스트는 개발자 체크리스트로 위임.
- 2026-10-30 (오후, 3차): Phase D 스파이크 구현 완료(코드·프리팹·씬). §5 트리 Networking/Session [생성됨], §6 D 상태 갱신. 인원 수 출처는 세션이 아니라 `NetworkSessionGate`(NGO 연결 수)로 조정.
- 2026-10-30 (오후, 2차): Phase D 시작. 네트워크 패키지 3종 설치, 설치 후 검증 결과 §6·§10 갱신.
- 2026-10-30 (오후): §4 승인 완료(DEC-008), §5 구조 Phase A 구현, §6 순서를 A→D→B/C로 조정, §9 `run_tests` 첫 실행 확인, §11 체크, §12 구현 기록 추가.
- 2026-10-30: 초기 작성. 현재 상태 조사, 확정 결정 요약, 제안 구조·순서·코어 스케치, 체크포인트 스냅샷, 검증·UVCS 주의를 정리.
