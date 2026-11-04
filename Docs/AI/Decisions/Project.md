# 결정 로그 — 프로젝트·개발 원칙

[2026-11-04 분리] `../DECISIONS.md`(색인)에서 카테고리별로 나눈 파일이다. 승인된 결정만 기록한다. 새 결정은 `../DECISIONS.md`의 "기록 절차"를 따른다.

**범위:** 코드 구조·네이밍·패키지, 테스트 자동화, 하드코딩 지양 등 개발 원칙

| ID | 날짜 | 영역 | 결정 | 근거 | 상태 | 영향 문서/코드 |
|---|---|---|---|---|---|---|
| DEC-008 | 2026-10-30 | 코드 구조·네이밍·패키지 | ① 코드 네이밍은 `NAMING_CONVENTION.md`의 Unreal 스타일 제안을 그대로 채택한다(변수 PascalCase, `b`/`E`/`F`/`I` 접두사, 에셋 접두사). ② 폴더·어셈블리 구조는 `InitialSetup_Handoff.md` §5안을 채택한다(`Combat/Core`는 `noEngineReferences`, 의존 방향 Core ← Data ← Gameplay, Networking/Session은 패키지 설치 직후 추가). ③ 루트 네임스페이스와 asmdef 접두사는 `ProjectEXO`. ④ 네트워크 패키지는 NGO 2.x + Unity Multiplayer Services + Multiplayer Play Mode를 채택하며 설치는 Phase A 완료 후 호환 버전 확인 뒤 진행한다. ⑤ `.claude/rules/`에 실제 경로 규칙(`Assets/Scripts/**`, `Assets/Tests/**`, `Networking|Session/**`)을 둔다. ⑥ 이동·애니메이션 동기화 스파이크는 임시 캡슐 + 최소 Animator로 시작하고 리깅 모델은 개발자가 제공하면 교체한다(`Assets/_Test` 모델 사용 안 함). 입력은 기존 `Assets/InputSystem_Actions.inputactions`를 사용한다. ⑦ 구현 순서는 개발자 첫 목표에 따라 A(구조) → D(세션·이동·애니메이션 동기화) → B/C(규칙 코어·수치) 순으로 조정한다 | 개발자 답변 (이 세션 질문 §4-1~5 및 추가 2문항) | approved | `NAMING_CONVENTION.md`, `Design/Architecture/InitialSetup_Handoff.md`, `Design/Networking/README.md`, `.claude/rules/*` |
| DEC-016 | 2026-10-31 | 테스트 자동화 | ① `NetworkSpikeBootstrap`에 MPPM 플레이어 태그 `AutoHost`/`AutoJoin` 자동 접속(개발용, 태그 없으면 기존 버튼 동작). ② 전투 스모크 절차·주입 스크립트·기대값을 `/combat-smoke` 스킬로, 에셋 교체 절차를 `/hero-asset-swap` 스킬로 기록. ③ 개발자가 이 명령을 호출하면 그 1회 실행의 Play 진입은 승인된 것으로 본다(CLAUDE.md §5 예외). ④ 2인 스모크에서 게스트 적중은 호스트 수신 경로를 직접 호출해 넣고, 게스트 화면은 NOT RUN으로 남긴다 | 개발자 지시("명령어 한번으로 테스트") | approved | `.claude/skills/combat-smoke/SKILL.md`, `Combat_Spike.md` §7 10-0 |
| DEC-027 | 2026-11-03 | 개발 원칙 | **하드코딩 지양·데이터 주도 확장**: 수치·에셋 참조·클립·이름 매핑을 코드에 쓰지 않고 데이터(DA_*·프리팹 참조)로 뺀다. 새 무기·적·애니메이션 세트·캐릭터는 코드 수정 없이 데이터·프리팹 추가로 붙는 형태를 기본으로 한다. 이름 매칭보다 에셋 직접 참조, 본은 `HumanBodyBones`, 데이터↔에셋 어긋남은 EditMode 검증 테스트로 막는다 | 개발자 지시("하드코딩은 지양, 유동적으로 확장성이 있는 형태로") | approved | `CLAUDE.md` §2, `.claude/rules/unity-csharp.md` "데이터 주도·확장성", `Tests/EditMode/AnimationSetDataTests.cs` |
