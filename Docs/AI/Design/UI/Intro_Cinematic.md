# 인트로 시네마틱 — 침전 세트·컷·같이 보기 (DEC-183)

## 1. 목적
인트로 기획안(2026-12-06)의 장면 A~D를 게임 엔진 안 카메라 연출로 만든다. 씬을 따로 불러오지 않고, 게임 씬의 플레이 구역에서 먼 곳에 침전 세트를 두고 카메라만 옮긴다.

## 2. 기존 동작
로딩 → 대화창(대사 비어 있어 생략, DEC-177 ④) → 사주 확인(실제 플레이어 얼굴) → 게임. 대화는 각자 진행, 카메라는 플레이어 둘을 넓게 잡았다. 침전 연출은 아트 씬 `LV_ART_Gangnyeongjeon`에만 있었다.

## 3. 구현 (구현된 사실)
| 항목 | 내용 |
|---|---|
| 세트 | `PF_Intro_Chimjeon`(`Assets/Prefabs/Intro/`). 메뉴 `ProjectEXO/Intro/침전 인트로 세트 프리팹 굽기`(`IntroStagePrefabBuilder`)가 아트 씬을 Additive로 열어 해(방향광)를 뺀 루트 전부를 한 루트로 옮겨 저장하고, 씬은 저장 없이 닫는다. 세트 카메라·AudioListener는 지운다. 좌표 = 아트 씬 좌표(북 −X, 남 +X, 동 +Z, 서 −Z, 바닥 y 2.73) |
| 배치 | 인트로가 실제로 시작될 때(`TryStartIntro`) `DA_IntroCuts.StagePosition`(0,−400,0)에 만들고 `FinishIntro`에서 지운다. 게임 씬 파일은 고치지 않는다 |
| 세트 컴포넌트 | `IntroStage`(Gameplay): 형·아우 대역 몸·머리, 촛불 조명 4개(촛대 2·좌등·채움광), 불꽃 2개, 분위기, 소리 2개. 촛불은 펄린 잡음으로 조명마다 따로 흔들린다 |
| 분위기 | 세트 자식 `Mood`(`StageMoodOverride` + `DA_StageMood_IntroChimjeon`): 반경 30m 안 다른 점광 0, 앰비언트 ×0.12 호박색, 안개 60~200m, 후처리 `PP_Intro_Volume` 가중치. 처음 꺼져 있다가 `Begin`에서 켜지고, 세트를 지우면 `OnDisable`이 되돌린다 |
| 컷 데이터 | `IntroCutData` → `DA_IntroCuts`: 장면 A C01~C05, 장면 D C08~C09. 컷마다 위치·보는 점(세트 기준), 화각, 다가가기 거리, 길이, 스킵 뒤 재생, 촛불 끄기 |
| 대사 | `DA_IntroDialogue` 7줄(상궁), 줄마다 컷 ID. 같은 컷의 대사는 붙어 있어야 한다 |
| 컷 규칙 | `IntroCutRules`(Core): 대사 컷은 대사가 넘어갈 때까지 멈춰 있고(기획안 9장), 대사 없는 컷은 길이만큼. 대사를 빨리 넘기면 다음 대사의 컷으로 끊는다. 모두 스킵하면 `bPlayAfterSkip`(C09)만 남는다 |
| 같이 보기 | `NetworkPlayer.IntroLineValue`·`IntroSkipValue`(byte, 소유자 쓰기). 넘기기 = "지금 보이는 대사 + 1"을 요청 → 모두의 요청 중 최댓값을 본다(둘이 같은 줄에서 눌러도 한 줄). 스킵 값 = 스킵을 원하는 장면 번호(A=1, D=2), 다시 누르면 취소. 먼저 누른 사람은 ESC 안내가 "동료를 기다리는 중"으로 바뀐다 |
| 흐름 | `Dialogue`(장면 A) → `DialogueWaiting` → `SajuCheck`(1.0초 연결 무빙으로 내 얼굴) → `ReadyWaiting` → `Outro`(1.0초 연결 무빙 → C08 → C09) → `Done`. 연결 무빙 중 입력은 받지 않는다 |
| 얼굴 | 호스트 = 형(머리 쪽), 참가자 = 아우(발 쪽). 사주 확인 얼굴 컷은 대역의 머리 뼈 앞 0.95m, 내 얼굴 왼쪽·동료 얼굴 오른쪽(기존 `CloseUp` 데이터) |
| 끝 | C09 마지막 1.0초에 검은 화면이 덮이고(`IntroFadeView`, 다이얼로그보다 1 위, 색 `DA_IntroCuts.FadeColor`) 전환음. 끝나면 카메라가 플레이어 시점으로 바로 돌아가고 검은 화면이 0.6초에 걷힌다(로딩 화면 없음). 2026-12-11 개발자 지시: 어두운 톤이 맞겠다는 피드백으로 하얀색 → 검정 (DEC-183의 "하얀 번짐"을 대체) |
| 소리 | `AMB_Chimjeon`(반복, 장면 A~D), `SFX_EnterMind`(C09) — VARCO 임시본 |

데이터가 비면: `Cuts`가 없으면 세트 없이 대사 전체를 넓은 구도 하나로 보이고, 장면 D는 건너뛴다.

## 4. 컷 초깃값 (세트 기준 좌표, 미리보기 렌더로 확인)
| 컷 | 위치 → 보는 점 | 화각 | 움직임 | 길이 |
|---|---|---|---|---|
| C01 | (−8.45,3.4,−4.87) → (−11.6,3.05,−4.87) | 50 | 3초 동안 0.6m 다가감 | 3초 |
| C02 | (−11.4,3.3,−3.95) → (−11.25,2.8,−4.87) | 42 | 고정 | 대사 1·2 |
| C03 | (−10.95,3.4,−4.2) → (−10.95,3.2,−6.0) | 40 | 고정 | 대사 3·4 |
| C04 | (−10.7,3.85,−6.65) → (−10.62,3.2,−3.85) | 38 | 고정 | 대사 5·6 |
| C05 | (−7.9,4.8,−4.87) → (−11.0,3.0,−4.87) | 50 | 고정 → 얼굴로 1.0초 | 3초 |
| C08 | (−10.62,3.75,−3.1) → (−10.9,3.15,−6.0) | 42 | 얼굴에서 1.0초 들어옴 | 대사 7 |
| C09 | C05와 같음 | 50 | 3초 동안 0.35m 다가감, 촛불 꺼짐, 검게 덮임 | 3초 |

## 5. 변경 파일
- 코드: `Combat/Core/IntroCutRules.cs`(신규), `IntroFlowRules.cs`(Outro 추가, 쓰지 않게 된 대사 커서 삭제), `Combat/Data/IntroCutData.cs`(신규), `IntroDialogueData.cs`(`Cut`), `IntroUiData.cs`(`Cuts`, `SkipWaitingText`), `Gameplay/Feedback/IntroStage.cs`(신규), `Networking/Flow/GameFlowController.Intro.cs`(다시 씀), `IntroCameraDirector.cs`(고정 컷·대역 얼굴), `DialogueScreenView.cs`(대사를 흐름이 정함, 스킵 대기 안내), `IntroFadeView.cs`(신규), `GameFlowView.cs`(페이드), `NetworkPlayer.Intro.cs`(같이 보기 값), `Editor/IntroStagePrefabBuilder.cs`(신규)
- 데이터·에셋: `DA_IntroCuts`(신규), `DA_IntroDialogue`(7줄), `DA_IntroUi`(`Cuts`, `EnterSeconds` 0.8 → 1.0 기획안 4-5), `DA_StageMood_IntroChimjeon`(신규), `PF_Intro_Chimjeon`(신규), `Audio/Environment/Intro/AMB_Chimjeon.wav`·`SFX_EnterMind.wav`(신규), `M_GNJ_KingBedding01.mat`(복구 — 아래 7)
- 테스트: `IntroCutDataTests`(신규 3), `IntroFlowTests`(대사 커서 3개 → 같이 보기·컷·스킵 규칙 3개, Outro 전이)

## 6. 검증
- 컴파일 PASS. EditMode(IntroFlow·IntroCutData·GameMenu·InventoryScreen·AccessoryItemData·VoiceChatData) 36개 중 35 PASS, 1 FAIL = `InventoryScreenTests.Scenes_LootCapacityMatchesStorageCells`(LV_NetSpike, 이번 변경 전부터 실패).
- 컷 구도: 세트 프리팹을 에디터에서 임시로 만들어 컷마다 렌더해 확인(C01~C09, 얼굴 4종).
- Play Mode·2인 연결: NOT RUN. 체크리스트: ① 로딩 뒤 C01 다가감 → C02~C04 대사, 한쪽이 넘기면 두 화면 같이 ② 한쪽만 ESC → "동료를 기다리는 중", 다시 누르면 취소, 둘 다 누르면 사주 확인으로 ③ 사주 확인 얼굴이 대역(호스트=형) ④ 둘 다 준비 → C08 대사 → C09 촛불 꺼짐·하얀 번짐 → 게임, HUD·조작 복귀 ⑤ 게임 중 앰비언트·안개가 원래대로 ⑥ 이어하기는 인트로 없음.

## 7. 미해결·위험
- 게임 씬의 해(방향광)는 덮어쓰지 않는다. 세트는 벽·천장으로 닫혀 있어 대부분 가려지지만 창호지 틈으로 빛이 들 수 있다 — Play에서 확인.
- 대역 옷 색은 세트 그대로(형 파랑·아우 빨강)다. 실제 플레이어 주스킬 색을 따르지 않는다(기획안 "실제 색은 주스킬에 따른다").
- C03의 초점 이동(상궁 → 왕), C05·C09의 "주변 소리가 점점 작아짐", 대사창 0.3초 페이드 아웃, 왕 숨소리(확장)는 넣지 않았다.
- 동료 얼굴 컷 왼쪽(사주 패널 쪽)에 다른 대역 어깨가 조금 보인다. `DA_IntroUi.CloseUp.ScreenYawDegrees`로 조정.
- `M_GNJ_KingBedding01.mat`는 아트 씬이 참조하지만 저장소에 없었다(왕 이불이 분홍). 같은 GUID로 텍스처(BC·N)에서 URP Lit 머티리얼을 만들어 복구했다. 원본(마스크 맵 등)이 있으면 그것으로 바꾼다.
- 같이 보기 값은 한 세션에 한 번만 쓰는 전제다(대사 번호는 올라가기만 한다).
