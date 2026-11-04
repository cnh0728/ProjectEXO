# 결정 로그 — 네트워크·세션

[2026-11-04 분리] `../DECISIONS.md`(색인)에서 카테고리별로 나눈 파일이다. 승인된 결정만 기록한다. 새 결정은 `../DECISIONS.md`의 "기록 절차"를 따른다.

**범위:** 세션·릴레이·호스트 구조, Steam 대비, 플레이어 식별·동기화

| ID | 날짜 | 영역 | 결정 | 근거 | 상태 | 영향 문서/코드 |
|---|---|---|---|---|---|---|
| DEC-001 | 2026-10-30 | 네트워크 | 2인 협동, 릴레이를 통한 연결, 호스트 중심 구조(전용 서버 없음). 초대코드로 방을 만들고 접속하며, 2명이 모였을 때만 시작할 수 있다 | 개발자 확정 (대화 기록). 라이브러리와 전투 판정 방식은 미확정 | approved | `Design/Networking/README.md` |
| DEC-005 | 2026-10-30 | 네트워크 | 빌드 타깃은 PC 단독이지만 최종적으로 Steam 출시를 염두에 두므로, 세션·전송 계층을 교체할 수 있는 길을 열어 둔다 | 개발자 요구 (대화 기록). 구체 설계는 제안 상태 | approved (요구사항) | `Design/Networking/README.md` §5 |
| DEC-022 | 2026-11-02 | 플레이어 식별·HUD | 닉네임 자동 지정·동기화 방식. ① `NetworkPlayer`에 호스트 쓰기 `PlayerSlot`(byte)·`Nickname`(FixedString64Bytes) NetworkVariable, Networking asmdef에 `Unity.Collections` 참조. ② 슬롯은 호스트가 스폰 시 다른 플레이어가 쓰는 번호를 뺀 최소값(상태 없음, 재접속 시 빈 번호 재사용). ③ 확정은 호스트 전용 `PlayerIdentityRules.ResolveNickname` 한 곳. 소유자는 `LocalPlayerProfile.RequestedNickname`이 있을 때만 `RequestNicknameRpc`(지금은 비어 있음, 로비 확장 지점). 규칙은 순수 C#(`Gameplay/Player`) + EditMode 테스트. ④ 동료 머리 위 이름표는 스크린 캔버스 투영(`WorldNameplate`), 자기 자신 제외, 프리팹 무변경. ⑤ HUD 좌상단: 내 닉네임 → HP → 기력 → 동료 닉네임 → 동료 HP, 동료 퇴장 시 숨김. ⑥ HUD 보강: `EnsureBuilt`, TMP 확인을 `Resources.Load`로, 로컬 바인딩 Info 로그 1회. Player 2 클론 HUD 미표시는 클론 미갱신(환경)으로 판정, 변경 후 Player 2 재활성화 절차 기록 | 개발자 승인("권장안대로 진행", AI 권장안 6항목) | approved | `Design/Networking/Player_Nickname.md`, `Design/UI/Combat_HUD.md` |
