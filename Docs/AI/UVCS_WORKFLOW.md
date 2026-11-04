# Unity Version Control 워크플로

상태: `proposed`

## 기본 원칙
- Git 전제 명령을 사용하지 않는다. 설치된 `cm` CLI와 Unity Version Control GUI의 실제 기능·옵션을 확인한다.
- 승인 없이 Checkin하지 않는다.
- 기존 Pending Changes, 팀원 작업 및 잠금을 덮어쓰거나 폐기하지 않는다.
- 위험 작업 전 현재 상태와 복구 가능성을 확인한다.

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
- 권장 영문 Changeset 설명

## 체크인 제외 — 로컬 전용 변경 (2026-11-04, 개발자 지시, DEC-036)
Checkin할 항목을 고를 때 아래는 **포함하지 않는다**. Pending Changes에 남아 있어도 정상이며, 되돌리거나 폐기하지 않는다(로컬 환경용).

| 경로 | 이유 | 판단 기준 |
|---|---|---|
| `Packages/manifest.json`, `Packages/packages-lock.json` | VARCO Sound 플러그인(`com.nc-ai.varcosound`, Asset Store UPM, 에디터 전용)은 **설치한 사람의 Unity 계정에만** 권한이 있다. 체크인하면 에셋을 내 에셋에 추가하지 않은 팀원은 프로젝트를 열 때 패키지를 받지 못한다 | 두 파일의 변경이 `com.nc-ai.varcosound` 추가·변경뿐이면 제외. **다른 패키지 변경과 섞여 있으면** 체크인 전에 개발자에게 알리고 결정을 받는다(파일 일부만 체크인할 수 없으므로) |

- VARCO Sound로 만든 **결과물(`.wav`와 `.meta`)은 체크인한다** — 플러그인 없이도 재생된다.
- [2026-11-04 변경] 플러그인은 개발자가 제거했다(두 파일 cs:20과 동일). 다시 설치하는 경우를 위해 규칙은 유지한다. Unity가 줄바꿈·시각만 바꿔 Pending Changes에 "변경됨"으로 남을 수 있으나 내용이 같으면 그대로 제외한다.
- 체크인 명령은 파일 목록을 명시하는 `cm checkin <경로…>`를 쓰고, 디렉터리 전체(`cm ci .`)나 `--all`을 Packages에 걸지 않는다.
- 체크인 전 `cm status --short Packages`로 위 파일이 목록에 없는지 확인하고, 보고에 "제외한 로컬 전용 변경"으로 적는다.

## 사전 승인 필수
Checkin, 위험한 Branch 전환·Update·Merge, Pending Changes 폐기, 타인의 잠금 해제 등은 실행 전에 승인받는다.

## 보고
작업 전후 Pending Changes, 충돌·잠금 위험, 변경 파일, 권장 Changeset 설명 및 Checkin 수행 여부를 보고한다. 승인받지 않은 Checkin은 수행하지 않는다.
