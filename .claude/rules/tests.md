---
paths:
  - "Assets/Tests/**"
---

# 테스트 규칙 (Assets/Tests)

- EditMode 테스트는 `Assets/Tests/EditMode/` (asmdef `ProjectEXO.Tests.EditMode`, Editor 전용, `UNITY_INCLUDE_TESTS`).
- 테스트 대상은 `ProjectEXO.Combat.Core`·`ProjectEXO.Combat.Data`가 우선이다. Core는 순수 C#이므로 NUnit으로 규칙을 직접 검증한다. `ProjectEXO.Gameplay`도 참조하지만(2026-10-30, DEC-014) 그 안의 순수 C# 클래스(무기 전략 등)만 가짜 호스트로 검증하고, MonoBehaviour 동작은 Play 체크리스트에 남긴다.
- [2026-11-03, DEC-027] 데이터 ↔ 에셋 어긋남(애니메이션 세트 클립 ↔ 컨트롤러 상태, 프리팹 필수 참조)은 `AssetDatabase`로 에셋을 읽는 EditMode 검증 테스트로 막는다 (예: `AnimationSetDataTests`). 새 데이터 종류를 추가하면 같은 방식의 검증을 붙인다.
- 실행 수단: Unity MCP `run_tests(mode="EditMode")` → `get_test_job(job_id, wait_timeout=60)`. 결과는 `PASS / FAIL / BLOCKED / NOT RUN`으로 기록한다.
- Play Mode 진입(1인 호스트 단독 포함)과 2인 연결 테스트는 **매번 진입 직전에** 개발자에게 직접 테스트할지 AI가 실행할지 질문하고 답을 받은 뒤에만 실행한다. 이전 승인은 재사용하지 않는다. 승인이 없으면 `NOT RUN`으로 기록하고 체크리스트를 보고한다.
- 테스트를 삭제·비활성화해 통과시키지 않는다. 같은 실패 2회면 중단하고 보고한다.
- 네이밍은 `Assets/Scripts` 규칙과 같다. 테스트 메서드는 `대상_조건_기대결과` 형식의 PascalCase.
- 규칙 코어 테스트 항목은 `Docs/AI/Design/Gameplay/Combat_Player.md` §11을 따른다.
- [2026-11-06, DEC-046] 테스트 asmdef는 네트워크 전송량 벤치마크(`ChargeSyncBandwidthBenchmarkTests`)를 위해 `ProjectEXO.Networking`·`Unity.Netcode.Runtime`·`Unity.Collections`도 참조한다. NGO 직렬화기로 페이로드 크기만 재고, 네트워크 세션은 띄우지 않는다.
