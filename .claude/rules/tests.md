---
paths:
  - "Assets/Tests/**"
---

# 테스트 규칙 (Assets/Tests)

- EditMode 테스트는 `Assets/Tests/EditMode/` (asmdef `ProjectEXO.Tests.EditMode`, Editor 전용, `UNITY_INCLUDE_TESTS`).
- 테스트 대상은 `ProjectEXO.Combat.Core`·`ProjectEXO.Combat.Data`가 우선이다. Core는 순수 C#이므로 NUnit으로 규칙을 직접 검증한다.
- 실행 수단: Unity MCP `run_tests(mode="EditMode")` → `get_test_job(job_id, wait_timeout=60)`. 결과는 `PASS / FAIL / BLOCKED / NOT RUN`으로 기록한다.
- PlayMode·2인 연결 테스트는 개발자 승인 없이 실행하지 않는다. `NOT RUN`으로 기록하고 체크리스트를 보고한다.
- 테스트를 삭제·비활성화해 통과시키지 않는다. 같은 실패 2회면 중단하고 보고한다.
- 네이밍은 `Assets/Scripts` 규칙과 같다. 테스트 메서드는 `대상_조건_기대결과` 형식의 PascalCase.
- 규칙 코어 테스트 항목은 `Docs/AI/Design/Gameplay/Combat_Player.md` §11을 따른다.
