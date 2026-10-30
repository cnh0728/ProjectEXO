# 승인된 설계 결정 로그

승인된 결정만 기록한다. 제안이나 미확정 선택은 이 파일에 승인된 결정처럼 기록하지 않는다.

| ID | 날짜 | 영역 | 결정 | 근거 | 상태 | 영향 문서/코드 |
|---|---|---|---|---|---|---|
| DEC-001 | 2026-10-30 | 네트워크 | 2인 협동, 릴레이를 통한 연결, 호스트 중심 구조(전용 서버 없음). 초대코드로 방을 만들고 접속하며, 2명이 모였을 때만 시작할 수 있다 | 개발자 확정 (대화 기록). 라이브러리와 전투 판정 방식은 미확정 | approved | `Design/Networking/README.md` |
| DEC-002 | 2026-10-30 | 전투 규칙 | 협동 표식은 플레이어별로 새긴다. 두 표식이 동시에 존재하면 태세가 감소한다. 표식 쿨타임이 있다. 그로기 진입·종료·적 사망 시 표식을 리셋한다. 장비 교체로 근거리/원거리 공격 로직이 바뀐다. 반격은 방어 없이 패링만 존재하고, 패링 성공 시 반격 공격이 나가며 닿을 때만 피해를 준다 | 개발자 답변 (대화 기록) | approved (표식 모델은 DEC-004로 대체) | `Design/Gameplay/Combat_Player.md` |
| DEC-003 | 2026-10-30 | 전투 규칙 | 방어력은 현재 개발에서 제외한다. 사주 일간은 플레이어가 입력한 생년월일로 계산한다. 전투 수치는 `[임시]`로 넣고 기획자가 추후 기입한다 | 개발자 답변 (대화 기록) | approved | `Design/Gameplay/Combat_Player.md` |
| DEC-004 | 2026-10-30 | 전투 규칙 | **표식은 적당 최대 1개.** 쿨타임이 끝난 플레이어가 표식 조건을 충족하면 표식을 새기고, 다른 플레이어가 표식 조건을 충족한 공격을 적중시키면 새 표식을 새기지 않고 기존 표식을 제거하며 협동이 성공해 태세가 감소한다(DEC-002의 "두 표식 동시 존재" 모델을 대체). 협동 성공 시 표식 제거. 쿨타임이 끝난 뒤 다시 새기면 유지 시간 재시작. 원거리 무기 장비 중에도 반격·회피공격 사용 가능. 패링 성공 시 기본은 적 공격 피해 무효이며 패링 불가 공격을 둘 수 있다. 일간 계산은 임시로 양력 기준, 상대에게는 계산한 오행만 동기화 | 개발자 답변 (대화 기록) | approved | `Design/Gameplay/Combat_Player.md` |
| DEC-005 | 2026-10-30 | 네트워크 | 빌드 타깃은 PC 단독이지만 최종적으로 Steam 출시를 염두에 두므로, 세션·전송 계층을 교체할 수 있는 길을 열어 둔다 | 개발자 요구 (대화 기록). 구체 설계는 제안 상태 | approved (요구사항) | `Design/Networking/README.md` §5 |
| DEC-006 | 2026-10-30 | 전투·네트워크 | ① 표식 쿨타임은 표식을 새기는 순간 시작하며 협동이 완성되지 않아도 돈다. ② 패링 불가 공격(잡기 등)은 패링 시도 시 기력 소모와 후딜이 있고 공격이 그대로 들어온다. ③ 체크포인트는 게임 시작과 중간보스 처치 시점이다(호스트 이탈 시 마지막 체크포인트까지 저장 후 방 종료 방향) | 개발자 답변 (대화 기록) | approved | `Design/Gameplay/Combat_Player.md` §3·§4, `Design/Networking/README.md` §6 |
| DEC-007 | 2026-10-30 | 전투·저장·진행 | ① 표식 쿨타임은 표식을 새긴 플레이어 본인에게만 적용되며 다른 플레이어의 완성·리셋과 무관하게 계속 진행한다. 쿨타임 중에도 다른 플레이어의 표식을 완성할 수 있고, 리셋은 표식만 제거한다. ② 회피로 피할 수 없는 적 공격은 없다(패링 불가 공격도 회피 가능). ③ 체크포인트 스냅샷은 현재 장비 상태, 오행 상태, 게임 진행도 등을 담는다. ④ 코드의 초기 구조·세팅은 별도 세션에서 진행하며, 인계 문서 `Design/Architecture/InitialSetup_Handoff.md`를 따른다 | 개발자 답변 (대화 기록) | approved | `Design/Gameplay/Combat_Player.md`, `Design/Networking/README.md` §6, `Design/Architecture/InitialSetup_Handoff.md` |
| DEC-008 | 2026-10-30 | 코드 구조·네이밍·패키지 | ① 코드 네이밍은 `NAMING_CONVENTION.md`의 Unreal 스타일 제안을 그대로 채택한다(변수 PascalCase, `b`/`E`/`F`/`I` 접두사, 에셋 접두사). ② 폴더·어셈블리 구조는 `InitialSetup_Handoff.md` §5안을 채택한다(`Combat/Core`는 `noEngineReferences`, 의존 방향 Core ← Data ← Gameplay, Networking/Session은 패키지 설치 직후 추가). ③ 루트 네임스페이스와 asmdef 접두사는 `ProjectEXO`. ④ 네트워크 패키지는 NGO 2.x + Unity Multiplayer Services + Multiplayer Play Mode를 채택하며 설치는 Phase A 완료 후 호환 버전 확인 뒤 진행한다. ⑤ `.claude/rules/`에 실제 경로 규칙(`Assets/Scripts/**`, `Assets/Tests/**`, `Networking|Session/**`)을 둔다. ⑥ 이동·애니메이션 동기화 스파이크는 임시 캡슐 + 최소 Animator로 시작하고 리깅 모델은 개발자가 제공하면 교체한다(`Assets/_Test` 모델 사용 안 함). 입력은 기존 `Assets/InputSystem_Actions.inputactions`를 사용한다. ⑦ 구현 순서는 개발자 첫 목표에 따라 A(구조) → D(세션·이동·애니메이션 동기화) → B/C(규칙 코어·수치) 순으로 조정한다 | 개발자 답변 (이 세션 질문 §4-1~5 및 추가 2문항) | approved | `NAMING_CONVENTION.md`, `Design/Architecture/InitialSetup_Handoff.md`, `Design/Networking/README.md`, `.claude/rules/*` |

## 기록 규칙
- 결정 전에는 대안과 위험을 개발자에게 제시한다.
- 승인 후 결정 ID를 부여하고 관련 설계 문서에서 참조한다.
- 결정이 변경되면 기존 기록을 지우지 말고 새 결정으로 대체 관계를 남긴다.
