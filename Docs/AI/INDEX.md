# AI 문서 인덱스

이 인덱스는 문서 카탈로그다. 모든 문서를 매 작업마다 읽지 말고, 요청과 관련된 문서만 연다.

| 문서 | 영역 | 상태 | 읽어야 하는 경우 |
|---|---|---|---|
| `PROJECT_CONTEXT.md` | 프로젝트 개요 | 초기 초안 | 프로젝트 환경 조사, 작업 범위 파악 |
| `NAMING_CONVENTION.md` | 네이밍 | 제안 | 새 코드·에셋 작성 또는 이름 변경 |
| `UVCS_WORKFLOW.md` | 형상관리 | 제안 | Pending Changes, 충돌, Checkin 관련 작업 |
| `QA_STRATEGY.md` | 검증 | 제안 | 테스트 계획·실행·결과 기록 |
| `DOCUMENTATION_GUIDE.md` | 문서화 | 제안 | 설계 문서 작성·갱신 |
| `REPORT_TEMPLATE.md` | 보고 | 템플릿 | 복잡하거나 위험한 작업의 상세 보고 |
| `DECISIONS.md` | 승인 결정 | 초기화 | 설계 결정 확인·기록 |
| `RISKS.md` | 위험·개선 | 초기화 | 알려진 위험 확인·새 위험 제안 |
| `HARNESS_BOOTSTRAP_PLAN.md` | 초기 구축 | 계획 | 하네스 초기 세팅만 수행할 때 |
| `Design/Networking/README.md` | 네트워크 | 미확정 | 네트워크 구조 조사·설계 시 |
| `Design/Gameplay/README.md` | 게임플레이 | 미확정 | 전투 규칙·게임플레이 설계 시 |

## 운영 규칙
- 문서 상태는 `proposed`, `approved`, `implemented`, `deprecated`를 사용한다.
- 제안 문서를 승인된 규칙으로 취급하지 않는다.
- 문서 내용이 실제 코드·테스트·승인 결정과 충돌하면 근거를 비교하고, 결정이 필요하면 개발자에게 질문한다.
- 새 문서는 기존 문서로 해결할 수 없을 때만 만든다.
- 관련 코드 경로는 실제 저장소에서 확인한 경로만 기록한다.
