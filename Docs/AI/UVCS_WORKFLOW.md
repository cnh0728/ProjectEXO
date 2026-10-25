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

## 사전 승인 필수
Checkin, 위험한 Branch 전환·Update·Merge, Pending Changes 폐기, 타인의 잠금 해제 등은 실행 전에 승인받는다.

## 보고
작업 전후 Pending Changes, 충돌·잠금 위험, 변경 파일, 권장 Changeset 설명 및 Checkin 수행 여부를 보고한다. 승인받지 않은 Checkin은 수행하지 않는다.
