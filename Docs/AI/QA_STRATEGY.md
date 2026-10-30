# QA 및 검증 전략

상태: `proposed`

## 기본 원칙
- 변경 영향에 맞는 검증을 선택한다. 관련 없는 모든 테스트를 기계적으로 요구하지 않는다.
- 코드 변경과 기능 동작 입증은 별개다.
- 실제 실행하지 않은 검증을 성공으로 기록하지 않는다.
- 테스트를 삭제·비활성화하거나 오류를 무시해 통과 처리하지 않는다.
- 동일 실패가 반복되거나 원인이 불명확하면 수정 루프를 멈추고 재현 조건·로그·가설을 보고한다.

## 검증 단계
해당하는 항목을 수행한다.
1. 정적 검사 및 코드 리뷰
2. Unity 컴파일
3. EditMode / PlayMode 테스트
4. 실제 Game View 또는 씬에서 동작 확인
5. 필요한 경우 호스트/클라이언트 2인 테스트
6. 빌드 검증

상태는 `PASS / FAIL / BLOCKED / NOT RUN`으로 기록한다. Game View를 실제로 확인하지 않았다면 시각 검증은 `NOT RUN`으로 기록한다.

## EditMode 테스트 실행 수단 (2026-10-30 확인됨)
Unity MCP로 AI가 직접 실행한다. 첫 실행(Phase A, `ProjectEXO.Tests.EditMode` 2개)에서 동작을 확인했다.
1. `run_tests(mode="EditMode", assembly_names=["ProjectEXO.Tests.EditMode"], include_details=true)` → `job_id` 반환 (비동기).
2. `get_test_job(job_id, include_details=true, wait_timeout=60)` → `data.status`가 `succeeded`이면 `data.result.summary.{total,passed,failed,skipped,resultState}`와 테스트별 `state`를 읽는다.
3. 실행 전 `refresh_unity(compile="request")` 후 `read_console(types=["error"])`로 컴파일 에러 0을 먼저 확인한다.
4. 도메인 리로드로 잡이 유실되면 `run_tests(clear_stuck=true)`로 정리한 뒤 재실행한다.

기록 예 (Phase A): `EditMode | AssemblyLayoutTests | 컴파일 성공 | run_tests → get_test_job | 2 PASS | 2 passed, 0 failed, 0.35s | PASS | get_test_job 결과 JSON`

## 네트워크 스파이크 2인 테스트 절차
Multiplayer Play Mode(가상 플레이어)로 한 PC에서 수행한다. 절차와 기대 결과는 `Design/Networking/NetSpike_SessionMovement.md` §6. 개발자 승인 전에는 `NOT RUN`.

## 네트워크 기능에서 확인할 항목
- 호스트·참가자 스폰
- 위치·회전 및 게임 상태 동기화
- HP·기력 등 관련 상태의 일치
- 권한과 판정의 단일 출처
- 중복 이벤트, 지연·순서 역전
- 동시 행동, 연결 종료 및 호스트 종료

기획이나 네트워크 구성이 미확정인 항목은 완료로 표시하지 않는다.

## QA 기록 양식
`Test ID | Feature | Preconditions | Steps | Expected | Actual | Status | Evidence`

시각 검증은 씬·해상도·상태·스크린샷을, 멀티 검증은 호스트/클라이언트 환경·재현 절차·양측 로그를 근거로 남긴다.
