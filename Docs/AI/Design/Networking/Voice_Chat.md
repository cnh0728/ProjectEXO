# 보이스챗 (거리별 볼륨) — DEC-069

상태: implemented (2026-11-17), 컴파일 Error 0, EditMode 486/486 PASS, **Play·2인 음성 NOT RUN**

## 목적
2인 협동 중 음성 대화. 거리가 멀수록 작게, 좌우 방향감 있게 들린다. 말하기는 기본 항상 켜짐, 설정에서 "누르고 말하기"로 바꿀 수 있다 (개발자 지시 2026-11-17).

## 기술 선택
Vivox (`com.unity.services.vivox` 16.13.0) 3D 위치 채널. 거리 감쇠·패닝은 Vivox 서버/SDK가 각 참가자 위치로 계산한다 — 음성 데이터는 NGO·Relay를 거치지 않는다.
- 비용: 월 최대 동시 접속(PCU) 5,000까지 무료 (조직 합산), 초과 시 5,000 PCU당 $2,000부터 (2026-11-17 Unity 요금 페이지).
- 대안(NGO + Opus 직접 구현)은 코덱 플러그인·코드량·호스트 대역폭 부담으로 제외.

## 구조·데이터 흐름
| 위치 | 책임 |
|---|---|
| `Session/VivoxVoiceChat.cs` | Vivox 호출 전부 (UGS 초기화·익명 로그인·Vivox 로그인, 3D 채널 참가·나가기, 위치 전달, 마이크 막기). Vivox 타입은 Session 밖으로 나가지 않는다 (DEC-005) |
| `Session/VoiceChatData.cs` → `Assets/Data/Audio/DA_VoiceChat.asset` | 들리는 최대 거리 60m, 최대 볼륨 거리 10m, 감쇠 세기 1, 곡선 InverseByDistance, 받는 소리 크기(`OutputVolume`, Vivox 출력 볼륨 -50~50) +20, 위치 갱신 0.1초, 입 높이 1.6m (2026-12-10 개발자 요청: 30m/3m/0에서 키움) |
| `Networking/Flow/VoiceChatController.cs` | LV_MainMenu `GameFlow` 오브젝트(DontDestroyOnLoad). 세션 중이면 `EXO_<초대코드>` 채널에 들어가고 끝나면 나온다. 0.1초마다 내 플레이어 위치(+입 높이)를 말하는·듣는 위치로, 카메라 방향을 듣는 방향으로 보낸다. 누르고 말하기면 키(기본 V, 인스펙터 바인딩)를 누르는 동안만 마이크를 연다 |
| `GameFlowController`·`GameFlowView` | 설정 패널 `PushToTalkToggle` ↔ PlayerPrefs `Settings.PushToTalk`(기본 0 = 항상 켜짐) → `VoiceChatController.bPushToTalk` |

- 듣는 위치를 카메라가 아니라 캐릭터에 둔 이유: 3인칭 카메라가 뒤로 빠져도 "캐릭터 사이 거리"로 볼륨이 정해지게. 방향(패닝)만 카메라를 따른다.
- 관전 중(`NetworkPlayer.bSpectating`)에는 듣는 위치를 보고 있는 동료(`SpectateTarget`)의 머리 높이로 옮긴다. 말하는 위치는 그대로 내 캐릭터다 (2026-12-10 개발자 요청).
- 로비·로딩 중에는 플레이어 오브젝트가 없어 위치를 보내지 않는다 → 둘 다 원점 = 최대 볼륨.
- 참가 실패(대시보드에서 Vivox 미활성 등)는 Error 로그 1회, 같은 채널은 세션이 바뀔 때까지 재시도하지 않는다.
- 에디터에서는 UGS 프로필을 프로세스마다 달리 한다 — MPPM 가상 플레이어가 같은 익명 ID로 Vivox에 들어가는 것을 막기 위해. 단, **UGS 백엔드에서는 세션 서비스(`UgsSessionService`)가 먼저 UGS를 초기화하므로 이 프로필이 적용되지 않는다** (MPPM + UGS 백엔드 조합은 기존과 같은 제약).

## 변경 파일
`Packages/manifest.json`(Vivox 한 줄만 cs:54로 체크인 2026-11-17 — 로컬의 collab-proxy 2.14.0은 hidden 로컬 변경으로 남김), `packages-lock.json`(체크인 안 함, Unity가 다시 만든다), `ProjectEXO.Session.asmdef`(+`Unity.Services.Vivox`), 위 스크립트, `DA_VoiceChat.asset`, `LV_MainMenu.unity`(설정 패널에 토글 복제 추가 + `VoiceChatController` 컴포넌트), `VoiceChatDataTests.cs`.

## 검증
- 컴파일 PASS, EditMode 486/486 PASS (`VoiceChatDataTests`: 에셋 존재·Vivox 거리 규칙).
- Play / 2인 음성: NOT RUN. 체크리스트:
  1. UGS 대시보드 → Vivox 활성화 (개발자 계정).
  2. LV_MainMenu에서 2인(빌드 2개 또는 MPPM + Direct) 방 생성·참가 → 콘솔에 `[VoiceChat]` Error 없음, 로비에서 서로 들림.
  3. 게임 안에서 멀어지면 작아지고 60m 밖에서 안 들림, 좌우 방향이 맞음.
  4. 설정 "보이스챗 누르고 말하기 (V)" 켜면 V를 누를 때만 상대에게 들림, 재시작 후 유지.

## 미해결 위험
- 설정의 소리 크기 슬라이더(`AudioListener.volume`)는 Vivox 음성에 적용되지 않는다 (Vivox는 Unity 오디오 밖에서 재생). 필요하면 `SetOutputDeviceVolume` 연결.
- Direct 백엔드 채널 이름은 늘 `EXO_LOCAL` — 같은 UGS 프로젝트로 동시에 Direct 테스트하는 팀원끼리 서로 들린다.
- 개발 씬(`LV_DEV_*`, NetworkSpikeBootstrap)에는 보이스챗이 없다 — 정식 흐름(LV_MainMenu)에서만 동작.
- 말하는 사람 표시 UI 없음.
