---
paths:
  - "Assets/Scripts/Networking/**"
  - "Assets/Scripts/Session/**"
---

# 네트워크·세션 규칙 (Assets/Scripts/Networking, Session)

승인 스택 (DEC-008): Netcode for GameObjects 2.x + Unity Multiplayer Services + Multiplayer Play Mode. 구조는 DEC-001 (릴레이, 호스트 중심, 초대코드, 2명일 때만 시작).

- NGO·UGS 타입은 `ProjectEXO.Networking`·`ProjectEXO.Session` 밖으로 내보내지 않는다 (DEC-005, Steam 전환 대비). 전투·플레이어 코드는 `NetworkBehaviour`까지만 의존한다.
- 세션 계층은 `ISessionService`(방 생성→코드, 코드로 참가, 나가기)로 추상화한다. 구현은 `UgsSessionService`(출시, Relay)와 `DirectSessionService`(로컬 검증). "2명이 모였는가"는 세션이 아니라 `NetworkSessionGate`(호스트의 NGO 연결 수)가 단일 출처다.
- 플레이어 프리팹 `PF_Player`: NetworkTransform/NetworkAnimator `AuthorityMode=Owner`. 적 프리팹 `PF_Enemy`: Server 권한, HP·태세·상태는 호스트만 쓴다. 바꾸려면 개발자 승인.
- 전투 판정 분리(구현됨): 공격자는 `FMeleeHitReportMessage`(인스턴스 ID·스킬·타 번호·표식 조건), 피해자는 `FIncomingAttackReportMessage`(인스턴스 ID·결과)만 보낸다. 피해량·배율은 호스트 설정으로만 계산하고, 같은 (보고자, 인스턴스)는 한 번만 처리한다. 설계·절차: `Docs/AI/Design/Gameplay/Combat_Spike.md`.
- 스파이크 씬 `Assets/Scenes/LV_NetSpike.unity`, 설계·테스트 절차는 `Docs/AI/Design/Networking/NetSpike_SessionMovement.md`.
- 플레이어 이동·애니메이션 동기화는 **소유자 권한(owner authority)** 으로 설정한다. 설정 전 설치된 NGO 버전의 공식 문서로 옵션 이름을 확인한다.
- HP·태세·표식·쿨타임 상태는 호스트가 소유한다. 클라이언트는 "공격 인스턴스 ID + 결과"만 보고하고 피해량을 보내지 않는다 (`Docs/AI/Design/Networking/README.md` §3).
- RPC·NetworkVariable 페이로드는 `struct` + `INetworkSerializable`. 문자열·배열 할당을 피한다.
- 패키지 설치·삭제·버전 변경, Authority 변경은 개발자 승인 후.
- 실제 2인 연결 테스트는 개발자 승인 후 실행한다. 그 전에는 `NOT RUN`.
- [2026-11-07, DEC-049] 실제 레벨은 시스템 씬(`LV_DEV_*`/정식 레벨) + 아트 씬(`LV_ART_*`) Additive. 아트 씬은 각 피어가 `LevelSceneLoader`로 로컬 로드하고, 로더가 있는 레벨은 호스트가 `SetClientSynchronizationMode(Additive)`를 쓴다. 로드 완료(`bIsReady`) 전 Host/Join 금지. 아트 씬 파일은 아트 담당 소유 — 코드에서 수정·저장하지 않는다.
- [2026-11-08, DEC-057] 정식 흐름에서 `NetworkManager`는 `LV_MainMenu`에만 있고 DontDestroyOnLoad로 살아남는다. 레벨 씬(`LV_Game_*`)에는 NetworkManager·부트스트랩·EventSystem을 두지 않는다. 플레이어는 `GameFlowController`가 레벨 로드 완료 후 스폰한다(NetworkManager.PlayerPrefab 비움). 게임 종료 조건은 `LevelEndTrigger` 한 곳. 설계·체크리스트: `Docs/AI/Design/UI/Game_Flow.md`.
- [2026-11-14, DEC-065] 게임플레이 오브젝트(게이트·적·아이템·체크포인트·HUD·카메라)는 `LV_Game_*`에만 둔다. `LV_DEV_*`는 개발용 부트스트랩만 갖고 LV_Game을 Additive로 부른다(아트 씬은 LV_Game의 로더가 부른다 — 부르는 곳 하나). 세션 시작 조건은 `LevelSceneLoader.bAllReady`. 1인 테스트는 `NetworkSpikeBootstrap.bAllowSoloForDebug`가 런타임에 게이트를 켠다 — LV_Game의 게이트 값은 0으로 둔다. `Build Game Flow Scenes`로 LV_Game을 다시 만들지 않는다.
