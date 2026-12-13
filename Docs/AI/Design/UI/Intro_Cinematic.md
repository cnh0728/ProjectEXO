# 인트로 시네마틱 — 침전 세트·컷·같이 보기 (DEC-183), 장면 E 근정전 (DEC-204), 시선·끄덕임 (DEC-207)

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
| 대사 | `DA_IntroDialogue` 8줄(상궁, 8번째는 C08 보따리 대사 DEC-204), 줄마다 컷 ID. 같은 컷의 대사는 붙어 있어야 한다 |
| 컷 규칙 | `IntroCutRules`(Core): 대사 컷은 대사가 넘어갈 때까지 멈춰 있고(기획안 9장), 대사 없는 컷은 길이만큼. 대사를 빨리 넘기면 다음 대사의 컷으로 끊는다. 모두 스킵하면 `bPlayAfterSkip`(C09)만 남는다 |
| 같이 보기 | `NetworkPlayer.IntroLineValue`·`IntroSkipValue`(byte, 소유자 쓰기). 넘기기 = "지금 보이는 대사 + 1"을 요청 → 모두의 요청 중 최댓값을 본다(둘이 같은 줄에서 눌러도 한 줄). 스킵 값 = 스킵을 원하는 장면 번호(A=1, D=2), 다시 누르면 취소. 먼저 누른 사람은 ESC 안내가 "동료를 기다리는 중"으로 바뀐다 |
| 흐름 | `Dialogue`(장면 A) → `DialogueWaiting` → `SajuCheck`(1.0초 연결 무빙으로 내 얼굴) → `ReadyWaiting` → `Outro`(1.0초 연결 무빙 → C08 → C09) → `OutroWaiting` → `MindScene`(장면 E) → `MindWaiting` → `Done`. 연결 무빙 중 입력은 받지 않는다 |
| 얼굴 | 호스트 = 형(머리 쪽), 참가자 = 아우(발 쪽). 사주 확인 얼굴 컷은 대역의 머리 뼈 앞 0.95m, 내 얼굴 왼쪽·동료 얼굴 오른쪽(기존 `CloseUp` 데이터) |
| 끝 | C09 마지막 1.0초에 검은 화면이 덮이고(`IntroFadeView`, 다이얼로그보다 1 위, 색 `DA_IntroCuts.FadeColor`) 전환음. 이어서 장면 E(§3-1)로 간다. 장면 E가 끝나고 모두 도착하면 검은 화면이 1.0초에 걷히며 게임이 시작된다. 2026-12-11 개발자 지시: 어두운 톤이 맞겠다는 피드백으로 하얀색 → 검정 (DEC-183의 "하얀 번짐"을 대체) |
| 소리 | 풀벌레 `AMB_Crickets_Distant` 1.0 + 촛불 `AMB_CandleFlame` 0.7(촛불 밝기를 따라 줄어듦), 반복, 장면 A~D. 1.5초 페이드 인, 검은 페이드와 함께 `WhiteFadeSeconds` 동안 0. 세트가 먼저 지워지면 `AudioFadeOut`이 0.3초에 줄인다 (DEC-213, `AMB_Chimjeon`은 연결 해제). `SFX_EnterMind`(C09) — VARCO 임시본 |

데이터가 비면: `Cuts`가 없으면 세트 없이 대사 전체를 넓은 구도 하나로 보이고, 장면 D는 건너뛴다.

### 3-1. 장면 E: 근정전 어좌의 왕 (DEC-204)
| 항목 | 내용 |
|---|---|
| 배치 | 게임 씬 루트의 `PF_Intro_Mind`(원점). `IntroMindStage` + 평소 꺼진 `Content`(푸른 조명 4개, `StageMoodOverride`, 전역 볼륨 우선순위 20, 굿 소리) + 방울용 `Sfx`(여운이 게임까지 남아 `Content` 밖) |
| 숨기기 | `HideRoots`(최종보스, 임시 왕)와 `HallBox` 안 반투명·파티클의 `forceRenderingOff`. 켜기/끄기(`SetActive`)는 쓰지 않는다 |
| 붉은 창호 | 창호·등 재질은 자체 발광이 붉다(`_EmissionColor` 1.0, 0.1, 0.035). `HallBox` 안 발광 재질만 `MaterialPropertyBlock`으로 `ColdEmission` 색을 덮고 끝나면 지운다. 아트 재질은 고치지 않는다 |
| 시간 | C10 3초(검은 화면에서 페이드 인 1.0초 포함) → 0.5초 전환 → C11 3초 → 0.5초 → C12 3초 → 페이드 아웃 1.0초 → 검은 화면 0.5초. 약 11초 |
| 소리 | 굿 소리 `AMB_Gut_Distant`(VARCO 임시본) C10~C12, C12에서 30%까지 작아지다 끊김. 페이드 아웃과 함께 방울 `SFX_FB_BellLong`(최종보스 것 재사용, 스킵 때도) |
| 동기화 | `EIntroProgress.OutroDone`(장면 D 끝)·`Finished`(장면 E 끝)를 모두 기다린다. 먼저 끝난 사람은 검은 화면. 늦게 들어온 사람은 바로 `Finished` |
| 스킵 | 장면 번호 3. 둘 다 ESC. 대사창 없이 안내만 `DialogueScreenView.ShowSkipHintOnly` |
| 빠질 때 | `SceneE`가 비었거나 씬에 `IntroMindStage`가 없으면 장면 E를 건너뛴다 |

### 3-2. 시선·끄덕임 (DEC-207)
| 항목 | 내용 |
|---|---|
| 컴포넌트 | `IntroGaze`(세트 루트): 듣는 인물(형·아우의 몸·목·머리), 상궁 머리, 왕 얼굴(`Gaze_KingFace`). 애니메이터 뒤(`LateUpdate`)에 목·머리만 덮는다 |
| 보는 곳 | 대사 없음 = 왕, 대사 중·C08 연결 무빙 = 상궁, 사주 확인 = 정면. 대사 컷 바로 앞 컷(C01)에서는 끝나기 `LeadSeconds` 전에 상궁으로 돌린다 |
| 끄덕임 | `DA_IntroDialogue`의 `bNod`(5·7번). 끄덕이는 중에 대사를 넘겨도 끝까지 한다 |
| 수치 | `DA_IntroCuts.Gaze`: 돌리는 시간 0.7초, 목 비율 0.4, 끄덕임 18°·0.6초·2번, 시작 0.9초 뒤, 아우 0.25초 늦게 |
| 한계 | 말하는 사람은 상궁 하나. 상궁 자신의 시선은 움직이지 않는다 |

## 4. 컷 초깃값 (세트 기준 좌표, 미리보기 렌더로 확인)
| 컷 | 위치 → 보는 점 | 화각 | 움직임 | 길이 |
|---|---|---|---|---|
| C01 | (−7.7,3.4,−4.87) → (−11.6,3.1,−4.87) | 50 | 3초 동안 0.6m 다가감 | 3초 |
| C02 | (−11.4,3.3,−3.95) → (−11.25,2.8,−4.87) | 42 | 고정 | 대사 1·2 |
| C03 | (−10.95,3.4,−4.2) → (−10.95,3.2,−6.0) | 40 | 고정 | 대사 3·4 |
| C04 | (−10.7,3.85,−6.65) → (−10.62,3.2,−3.85) | 38 | 고정 | 대사 5·6 |
| C05 | (−7.9,4.8,−4.87) → (−11.0,3.0,−4.87) | 50 | 고정 → 얼굴로 1.0초 | 3초 |
| C08 | (−10.62,3.75,−3.1) → (−10.9,3.15,−6.0) | 42 | 얼굴에서 1.0초 들어옴 | 대사 7 |
| C09 | C05와 같음 | 50 | 3초 동안 0.35m 다가감, 촛불 꺼짐, 검게 덮임 | 3초 |

장면 E (월드 좌표, 바닥 y 3, 어좌 +X 쪽):
| 컷 | 위치 → 보는 점 | 화각 | 움직임 | 길이 |
|---|---|---|---|---|
| C10 | (−13.8,7,241.38) → (10.4,6.2,241.38) | 34 | 0.8m 다가감 | 3초 |
| C11 | (−6,11.6,252) → (6,4.6,250.3) | 50 | 오른쪽 5° | 3초 |
| C12 | (−4.6,4.6,241.38) → (10.4,6,241.38) | 27 | 0.8m 물러남 | 3초 |

## 5. 변경 파일
- 코드: `Combat/Core/IntroCutRules.cs`(신규), `IntroFlowRules.cs`(Outro 추가, 쓰지 않게 된 대사 커서 삭제), `Combat/Data/IntroCutData.cs`(신규), `IntroDialogueData.cs`(`Cut`), `IntroUiData.cs`(`Cuts`, `SkipWaitingText`), `Gameplay/Feedback/IntroStage.cs`(신규), `Networking/Flow/GameFlowController.Intro.cs`(다시 씀), `IntroCameraDirector.cs`(고정 컷·대역 얼굴), `DialogueScreenView.cs`(대사를 흐름이 정함, 스킵 대기 안내), `IntroFadeView.cs`(신규), `GameFlowView.cs`(페이드), `NetworkPlayer.Intro.cs`(같이 보기 값), `Editor/IntroStagePrefabBuilder.cs`(신규)
- 데이터·에셋: `DA_IntroCuts`(신규), `DA_IntroDialogue`(7줄), `DA_IntroUi`(`Cuts`, `EnterSeconds` 0.8 → 1.0 기획안 4-5), `DA_StageMood_IntroChimjeon`(신규), `PF_Intro_Chimjeon`(신규), `Audio/Environment/Intro/AMB_Chimjeon.wav`·`SFX_EnterMind.wav`(신규), `M_GNJ_KingBedding01.mat`(복구 — 아래 7)
- 테스트: `IntroCutDataTests`(신규 3), `IntroFlowTests`(대사 커서 3개 → 같이 보기·컷·스킵 규칙 3개, Outro 전이)
- 장면 E (DEC-204): `GameFlowController.IntroMind.cs`·`IntroMindStage.cs`(신규), `GameFlowController.Intro.cs`, `IntroFlowRules.cs`, `IntroCutData.cs`, `NetworkPlayer.Intro.cs`, `DialogueScreenView.cs`, `PF_Intro_Mind`·`DA_StageMood_IntroMind`·`VP_IntroMind`·`AMB_Gut_Distant.wav`(신규), `DA_IntroCuts`, `DA_IntroDialogue`, `LV_Game_Gyeongbokgung`(프리팹 1개 추가), `IntroCutDataTests`(+2), `IntroFlowTests`

## 6. 검증
- 컴파일 PASS. EditMode(IntroFlow·IntroCutData·GameMenu·InventoryScreen·AccessoryItemData·VoiceChatData) 36개 중 35 PASS, 1 FAIL = `InventoryScreenTests.Scenes_LootCapacityMatchesStorageCells`(LV_NetSpike, 이번 변경 전부터 실패).
- 컷 구도: 세트 프리팹을 에디터에서 임시로 만들어 컷마다 렌더해 확인(C01~C09, 얼굴 4종).
- Play Mode·2인 연결: NOT RUN. 체크리스트: ① 로딩 뒤 C01 다가감 → C02~C04 대사, 한쪽이 넘기면 두 화면 같이 ② 한쪽만 ESC → "동료를 기다리는 중", 다시 누르면 취소, 둘 다 누르면 사주 확인으로 ③ 사주 확인 얼굴이 대역(호스트=형) ④ 둘 다 준비 → C08 대사 → C09 촛불 꺼짐·검은 페이드 → 장면 E → 게임, HUD·조작 복귀 ⑤ 게임 중 앰비언트·안개가 원래대로 ⑥ 이어하기는 인트로 없음.
- 장면 E (2026-12-13): 컴파일 PASS, EditMode 결과 전체 1,335개 중 1,329 PASS, 6 FAIL(이번 변경과 무관: MiniBoss01 체력 수치, 카메라 구멍 셰이더 변형, LV_NetSpike 글꼴·보관함 칸, 체크포인트 이름, NavMesh 데이터). 장면 E·인트로 테스트는 모두 PASS. C10~C12를 에디터에서 조명·안개·숨기기를 흉내 내 렌더해 콘티와 비교했다. 끝난 뒤 발광 덮기·숨기기가 남지 않는 것을 확인했다. **Play Mode 1인 호스트 PASS**(2026-12-13, LV_MainMenu에서 로컬 호스트로 시작, 로비·명식 작성은 건너뜀): 장면 A→사주 확인→C08 대사 2줄→C09→C10~C12→게임 순서, 장면 E 약 12초, 중간 스킵, 검은 페이드, 게임 시작 뒤 안개·앰비언트·숨김·입력 잠금 복원, 콘솔 Error 0. 대사 넘기기·스킵은 실제 키가 아니라 내부 값으로 넣었다. 소리는 듣지 못했다. **2인: NOT RUN.**
- 시선·끄덕임 (2026-12-13, DEC-207): 컴파일 PASS, EditMode 관련 4개 묶음 63개 모두 PASS. 미리보기 씬에서 C01·C04·C08과 정면 얼굴을 렌더해 시선·끄덕임·목 주변 메시를 확인했다(끄덕임은 14° 기준, 이후 18°로 키움). **Play Mode 1인 호스트 PASS**(2026-12-13, LV_MainMenu에서 로컬 호스트로 시작, 로비 건너뜀, 대사 넘기기·준비는 실제 키가 아니라 내부 값): C01 끝나기 약 1.2초 전 왕 → 상궁(0.7초, 최대 약 98°/초), 대사 중 상궁과의 각도 0°, 대사 5·7에서 18° 두 번·아우 0.25초 늦음, 사주 확인 정면 0°, C08 전 상궁으로 복귀, 몸 회전 180° 고정, 콘솔 Error 0. NOT RUN: 2인, 대사 빨리 넘기기, ESC 스킵 중 고개 움직임. C01 끝에 아우의 머리가 잘리던 것은 카메라를 0.75m 뒤로 빼 고쳤다(16:9 미리보기 렌더로 시작·끝 확인, 고친 뒤 Play 1인에서도 확인). 
- C01 앞부분 잘림 (2026-12-13): 프로파일러(에디터 Play 1인 호스트)로 원인 확인 — 아트 씬 로드 마무리 1.32초(메시 충돌체 계산 400개 1.22초)가 끝난 같은 프레임에 인트로가 시작돼, 프레임 시작 시각으로 재는 C01이 약 1.5초 지난 상태로 나왔다(수정 전 첫 프레임 1.56초). `GameFlowController.TickLoading`이 레벨 준비를 확인한 다음 프레임에 로딩 화면을 닫게 고쳤다. 수정 후: 컴파일 PASS, 로딩·인트로 관련 EditMode 58개 PASS, **Play 1인 호스트 PASS**: C01이 경과 0.00초부터 시작해 2.98초 보임(수정 전 약 1.5초), 로딩 화면이 닫히는 프레임에 바로 C01이 나와 게임 화면이 끼지 않음, 콘솔 Error 0. 충돌체 계산 자체는 로딩 시간에 남는다(`Prebake Collision Meshes` 꺼짐, 빌드 미측정).

## 7. 미해결·위험
- 장면 E 렌더는 에디터 흉내라 실제 Play의 밝기와 조금 다를 수 있다. 밝기는 `PF_Intro_Mind`의 조명과 `DA_StageMood_IntroMind`에서 맞춘다.
- [ESC] 스킵 안내가 16:9보다 가로로 긴 화면에서 아래로 잘리던 문제는 고쳤다(2026-12-13, DEC-194 추가). 대사창도 함께 고쳤다: 이름·구분선·글자는 가로 왼쪽 기준을 그대로 두고 세로만 바닥에서 재며(`DialogueScreenView.PlaceFromBottom`), 배경은 바닥에 붙여 화면 폭을 채운다. 개발자가 글자를 가운데 기준으로 옮기지 않기로 했으므로, 16:9가 아닌 화면에서는 글자가 화면 가운데에 오지 않는다. 위치 테스트 `IntroFlowTests.Dialogue_KeepsLeftPosition_AndStaysOnScreen`(16:9, 2.39:1, 4:3) PASS, Play 화면 확인은 NOT RUN.
- 굿 소리는 7.7초 반복이라 장면 E(약 10초) 중 한 번 이음매가 있다. 왕의 고개 숙인 자세·콘티의 검은 연기는 레벨 모델 그대로이고 새로 만들지 않았다.
- 게임 씬의 해(방향광)는 덮어쓰지 않는다. 세트는 벽·천장으로 닫혀 있어 대부분 가려지지만 창호지 틈으로 빛이 들 수 있다 — Play에서 확인.
- 대역 옷 색은 세트 그대로(형 파랑·아우 빨강)다. 실제 플레이어 주스킬 색을 따르지 않는다(기획안 "실제 색은 주스킬에 따른다").
- C03의 초점 이동(상궁 → 왕), C05·C09의 "주변 소리가 점점 작아짐", 대사창 0.3초 페이드 아웃, 왕 숨소리(확장)는 넣지 않았다.
- 동료 얼굴 컷 왼쪽(사주 패널 쪽)에 다른 대역 어깨가 조금 보인다. `DA_IntroUi.CloseUp.ScreenYawDegrees`로 조정.
- `M_GNJ_KingBedding01.mat`는 아트 씬이 참조하지만 저장소에 없었다(왕 이불이 분홍). 같은 GUID로 텍스처(BC·N)에서 URP Lit 머티리얼을 만들어 복구했다. 원본(마스크 맵 등)이 있으면 그것으로 바꾼다.
- 같이 보기 값은 한 세션에 한 번만 쓰는 전제다(대사 번호는 올라가기만 한다).
