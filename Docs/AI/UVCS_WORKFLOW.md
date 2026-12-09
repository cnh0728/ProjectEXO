# Unity Version Control 워크플로

상태: `proposed`

## 기본 원칙
- Git 전제 명령을 사용하지 않는다. 설치된 `cm` CLI와 Unity Version Control GUI의 실제 기능·옵션을 확인한다.
- **Update·충돌 병합·Checkin은 개발자가 직접 한다** (아래 "역할 분담", DEC-038).
- 기존 Pending Changes, 팀원 작업 및 잠금을 덮어쓰거나 폐기하지 않는다.
- 위험 작업 전 현재 상태와 복구 가능성을 확인한다.

## 역할 분담 (2026-11-04, 개발자 지시, DEC-038)
| 작업 | AI | 개발자 |
|---|---|---|
| 상태 조회 (`cm status`·`diff`·`cat`·`ls`·`history`·`find`, `cm wi`) | 한다 (읽기 전용) | — |
| Update (서버 최신 받기), Merge·충돌 해결 | **하지 않는다.** 서버에 새 변경세트가 있으면 알리고, 겹치는 파일과 양쪽 변경 요약을 보고 | GUI 또는 `cm`으로 직접 |
| 체크인 항목 고르기 | 권장 목록(경로)·제외 목록과 이유·**한글** Changeset 설명 초안을 보고 ([2026-11-11] 개발자 지시: 설명은 항상 한글) | 확인 후 직접 Checkin |
| `cm add`·`cm undo`·잠금·Pending Changes 정리 | **하지 않는다.** 필요하면 대상과 이유를 보고 | 직접 |
| 손으로 하는 3-way 병합(`git merge-file` 등으로 파일 덮어쓰기) | **하지 않는다** | GUI 병합 도구로 직접 |

- 개발자가 채팅에서 특정 명령을 **명시적으로** 실행하라고 하면 그 1회에 한해 실행한다. "체크인 해줘"처럼 넓은 요청도 이 규칙이 생긴 뒤에는 목록·설명 초안을 보고하고 개발자 확인을 받는다.
- AI가 파일을 수정하는 중 개발자가 Update를 했다면, AI는 다음 작업 전 `cm status --header`로 기준 변경세트를 다시 확인하고 자기 변경이 덮이지 않았는지 본다.

## 작업 전 확인
- Workspace, Repository, Branch, Changeset
- Pending Changes와 작업 시작 시점부터 존재한 변경
- 파일 잠금 및 팀원 수정 중인 파일
- 씬·프리팹 충돌 가능성
- `ignore.conf` 등 실제 무시 규칙
- `.meta` 파일 및 GUID 참조에 미칠 영향

## 작업 후 확인
- 요청 범위를 벗어난 변경 파일
- 새 `.meta`, GUID 및 추적되지 않는 파일
- 씬·프리팹·직렬화 참조의 변경과 충돌 위험
- 작업 전부터 있던 변경과 이번 작업에서 발생한 변경의 구분
- 권장 한글 Changeset 설명 ([2026-11-11 변경] 영문 → 한글, 개발자 지시)
- 새 결정 파일이 있으면 아래 "체크인 직전 — 결정 번호 확인"

## 체크인 직전 — 결정 번호 확인 (2026-12-06, 개발자 지시)
결정 파일은 기능별 폴더에 있어(`Decisions/<기능>/DEC-NNN.md`) 두 사람이 같은 번호를 써도 경로가 달라 UVCS 충돌로 잡히지 않고, 색인 `DECISIONS.md`도 서로 다른 섹션이면 자동 병합된다. 12-05(DEC-140·141)와 12-06(DEC-142~145)에 이렇게 번호가 겹쳤다.

체크인 권장 목록을 보고하기 직전, 그리고 개발자가 Update·Merge를 한 직후에 AI가 확인한다(읽기 전용).
1. 이번 체크인에 들어갈 새 결정 파일 번호를 모은다 (Pending Changes의 `Docs/AI/Decisions/**/DEC-*.md` 중 추가·이동된 것).
2. 서버 최신 색인을 받아 같은 번호가 있는지 본다: `cm cat "serverpath:/Docs/AI/DECISIONS.md#br:/main" --file=<임시 경로>` 뒤 `DEC-NNN` 검색. 로컬 기준 변경세트 뒤에 올라온 체크인이 있으면(`cm find changeset "where branch='/main' and changesetid > <기준>"`) 그 설명의 DEC 번호도 본다.
3. 로컬 전체에서 같은 번호 파일이 둘 이상인지 본다: `Docs/AI/Decisions/` 아래 파일 이름을 번호로 모아 중복을 찾는다.
4. 겹치면 **나중에 체크인하는 쪽**이 서버 최대 번호 다음부터 재번호한다. 결정 파일 이름·본문·색인 줄·설계 문서·코드/테스트 주석의 참조를 함께 고치고, 다른 기능의 같은 번호 참조는 건드리지 않는다. 결정 파일 끝에 "번호 변경 (날짜): 원래 DEC-NNN, 이유" 한 줄을 남긴다. 이미 서버에 올라간 쪽을 바꿔야 하면 개발자에게 묻는다.
5. 보고에 "결정 번호 확인: 겹침 없음 / 겹침 → 재번호 내역"을 적는다. 이름 바꾸기는 `cm move`를 쓰지 않으므로 Pending Changes에서 이동으로 묶어 체크인하도록 안내한다.

## 체크인 제외 — 로컬 전용 변경 (2026-11-04, 개발자 지시, DEC-036)
Checkin할 항목을 고를 때 아래는 **포함하지 않는다**. Pending Changes에 남아 있어도 정상이며, 되돌리거나 폐기하지 않는다(로컬 환경용).

| 경로 | 이유 | 판단 기준 |
|---|---|---|
| `Packages/manifest.json`, `Packages/packages-lock.json` | VARCO Sound 플러그인(`com.nc-ai.varcosound`, Asset Store UPM, 에디터 전용)은 **설치한 사람의 Unity 계정에만** 권한이 있다. 체크인하면 에셋을 내 에셋에 추가하지 않은 팀원은 프로젝트를 열 때 패키지를 받지 못한다 | 두 파일의 변경이 `com.nc-ai.varcosound` 추가·변경뿐이면 제외. **다른 패키지 변경과 섞여 있으면** 체크인 전에 개발자에게 알리고 결정을 받는다(파일 일부만 체크인할 수 없으므로) |

| [2026-11-07] `Assets/Scenes/LV_NetSpike.unity` | `NetworkSessionGate.bAllowSoloForDebug` 0→1 (혼자 테스트용 로컬 값, 서버는 0) | 개발자 PC의 `hidden_changes.conf`로 숨김 |
| [2026-11-07] `M_Archer_Face.mat`, `M_Archer_ArrowFX.mat`, `M_Mannequin_Body.mat`, `M_Mannequin_ChestLogo.mat`, `Mobile_RPAsset.asset` | Unity 자동 재직렬화(`_EMISSION` 키워드 정리, 소수점 정밀도, URP 에셋 버전 12→13) | 개발자 PC의 `hidden_changes.conf`로 숨김 |
| [2026-11-07] `Assets/_Recovery/`(+`.meta`) | Unity 비정상 종료 시 자동 생성되는 복구 씬 | `ignore.conf`. '추가됨'은 개발자 승인으로 `cm undo`(파일은 디스크에 남음) |
| [2026-12-01] `Assets/Editor/Local.private/`(+`.meta`) — `UvcsWindowDockKeeper.cs` | [2026-12-10 개발자 지시로 폴더째 삭제 — UVCS 탭 포커스 문제. UVCS 탭 위치는 손으로 옮겨 레이아웃에 저장한다] 개발자 PC 전용 에디터 도구. [2026-12-09 다시 작성 — 12-09 00:11 무렵 폴더째 디스크에서 사라짐] 에디터를 켠 뒤 한 번만(`SessionState`, Play 진입 도메인 리로드에서는 안 돎) UVCS 탭이 Game 탭과 다른 묶음에 있을 때만 Game 탭 묶음으로 옮긴다. 탭 선택·포커스는 건드리지 않는다. `MyDevStartPoint.cs`는 다시 만들지 않았다 | `ignore.conf`의 `*.private`. Unity UVCS 플러그인이 새 파일을 자동으로 '추가됨'으로 올리므로, '추가됨'이 보이면 개발자가 `cm undo`(파일은 디스크에 남음) |
| [2026-12-02] `Assets/Editor/Local.private/MyDevStartPoint.cs`(+`.meta`) | 개발자 PC 전용 Play 시작점: LV_DEV에서 씬 로드 직후(자동 호스트 스폰 전) 개발용 시작 지점을 덮어쓴다. `Tools/Local/내 시작점/`에서 미니보스1 앞(-118.65, 0.45, 143.00, Y 180)·[2026-12-03] 최종보스 앞(-18.86, 3.38, 240.82, Y 90)·직접 지정·사용 안 함 중 선택, 선택은 EditorPrefs(내 PC). 공용 `DebugStart_GyeonghoeruEntrance`(활 옆)는 그대로 | `ignore.conf`의 `*.private`. '추가됨'이 보이면 개발자가 `cm undo`(파일은 디스크에 남음) |
| [2026-11-07] `Assets/_Test/`(+`_Test.meta`), `.archify/`, `hidden_changes.conf` | 폐기 예정 테스트 폴더 / 도구 캐시 / 개인 설정 | `ignore.conf`(체크인됨). `_Test`의 '추가됨'은 개발자 지시로 `cm undo`(파일은 디스크에 남음) |

- [2026-11-07] 숨김(`hidden_changes.conf`)은 **변경됨** 상태만 숨긴다. 체크아웃(CO) 상태면 계속 보이므로 내용을 백업 → `cm unco` → 복원해 "변경됨"으로 바꿔 숨겼다. 숨긴 파일을 서버에서 누가 바꾸면 Update 때 병합 확인이 뜬다. 다시 보이게 하려면 `hidden_changes.conf`에서 해당 줄을 지운다.
- VARCO Sound로 만든 **결과물(`.wav`와 `.meta`)은 체크인한다** — 플러그인 없이도 재생된다.
- [2026-11-04 변경] 플러그인은 개발자가 제거했다(두 파일 cs:20과 동일). 다시 설치하는 경우를 위해 규칙은 유지한다. Unity가 줄바꿈·시각만 바꿔 Pending Changes에 "변경됨"으로 남을 수 있으나 내용이 같으면 그대로 제외한다.
- [2026-11-04 변경, DEC-038] 체크인은 개발자가 한다. AI는 체크인 권장 목록을 보고할 때 위 파일을 빼고 "제외한 로컬 전용 변경"으로 따로 적는다. 개발자가 CLI로 체크인한다면 파일 목록을 명시하는 `cm checkin <경로…>`를 쓰고, 디렉터리 전체(`cm ci .`)나 `--all`을 Packages에 걸지 않는다.

## 개발자가 직접 하는 작업
Checkin, Branch 전환·Update·Merge, Pending Changes 폐기(`undo`), 항목 추가(`add`), 잠금·잠금 해제는 개발자가 한다 (DEC-038). AI는 개발자가 명시적으로 지시한 명령만 그 1회 실행한다.

## 보고
작업 전후 Pending Changes, 충돌·잠금 위험, 변경 파일, **체크인 권장 목록·제외 목록(이유 포함)**, 권장 한글 Changeset 설명, 새 결정이 있으면 결정 번호 확인 결과를 보고한다. Checkin은 "개발자 직접"으로 적는다.
