# 구역 사이 문 자동 여닫기

개발자 지시 (2026-12-09): "각 맵을 나누는 문 분리해서 근처에 가면 자연스럽게 열리고 멀어지면 자연스럽게 닫히게". 계획 승인은 "권장안대로 진행"이었다(G05 제외, 문은 `LV_Game`에 배치, 임시 소리 포함). `LV_ART`는 "같이 저장"으로 승인받았다.

## 1. 기존 동작
- 구역 경계 문짝은 블록아웃 FBX(`SM_BO_Z03/Z04/Z05.fbx`)의 자식 메시다. 열린 채(문틀과 직각으로) 모델링되어 있었고, 충돌체는 꺼져 있었다. 피벗은 경첩 위치다.
- 대상: G02 유화문(Z02↔Z03), G03(Z03↔Z04), Z04 내부문(Z04 남↔북), G04(Z04↔Z05).
- 제외: G05 근정전. 최종보스 컷씬 문(`FinalBoss_Door_Closed` + `SwingCloseOnEnable`)과 자리가 같아서다.
- G01 흥례문(Z01↔Z02)은 2차로 추가했다(개발자 "흥례문해야지", 2026-12-09) → §3.1.

## 2. 구조
- `Assets/Scripts/Combat/Core/ProximityDoorRules.cs`: 순수 규칙 두 가지.
  - `ShouldBeOpen`: 닫혀 있으면 열림 반경으로, 열려 있으면 더 큰 닫힘 반경으로 판정한다(경계에서 떨림 방지).
  - `StepProgress`: 0~1 진행도를 여닫는 시간에 맞춰 움직인다.
- `Assets/Scripts/Combat/Data/ProximityDoorData.cs`(`FProximityDoorConfig`) → `Assets/Data/Environment/DA_ProximityDoor_Gate.asset`: 열림 6m, 닫힘 8m, 열기 1.2초, 닫기 1.5초, 확인 간격 0.2초, 열림·닫힘 소리.
- `Assets/Scripts/Gameplay/Environment/ProximityDoor.cs`: 문 루트에 붙인다.
  - 0.2초마다 `OverlapSphereNonAlloc`(닫힘 반경, 트리거 무시)로 `PlayerMotor`가 붙은 CharacterController 중 가장 가까운 거리를 구한다.
  - 문짝 회전은 `Slerp(닫힘, 닫힘 × OpenEuler, SmoothStep(진행도))`다. 여닫는 도중 방향이 바뀌어도 지금 진행도에서 이어진다.
  - 상태가 바뀌면 `AudioSource.PlayOneShot`으로 소리를 낸다.
  - `ForceCloseWhile` 오브젝트가 켜져 있으면 강제로 닫는다.
- **네트워크 없음.** 각 피어가 동기화된 두 플레이어 위치로 각자 계산한다. 다른 쪽 플레이어 캐릭터도 CharacterController가 켜져 있어 감지된다.

## 3. 씬
- `LV_Game_Gyeongbokgung` `Gates_Proximity/Gate_{G02,G03,Z04Inner,G04}`
  - 루트 = 문틀 중심(y 0), `ProximityDoor`, AudioSource(3D, 선형 3~35m)
  - 자식 `Gate_*_Leaf_L/R` = 원래 FBX 메시·머티리얼, 경첩 위치, **닫힌 각도**(원래에서 ±90°). `OpenEulers` = 원래 열린 각도로 돌아가는 값. 충돌체·Static 없음.
  - `Gate_G04.ForceCloseWhile` = `MiniBoss02_Door_G04`(미니보스 2 전투 잠금)
- `LV_ART_Gyeongbokgung`: FBX 인스턴스의 원래 문짝 8개 비활성화(프리팹 오버라이드). FBX 원본은 그대로다.

### 3.1 G01 흥례문 (2차)
- **기존 상태:** 흥례문은 `SM_BO_Z02.fbx/HNM_Heungnyemun` 통메시다(정점 45만 개, 서브메시 41개). 문짝 6개(가운데 2짝 2.23m, 양옆 2짝씩 1.99m)는 **닫힌 채로** `M_HNM_Door.001` 서브메시에 합쳐져 있었다. 충돌체는 별도 메시 `COL_HNM_Heungnyemun`이라 닫힌 문을 그대로 통과했다.
- **분리 방식(개발자 선택: 문짝만 추출 + 원본 숨김):**
  - 문 서브메시(삼각형 2533개)를 정점 연결 섬 396개로 나눴다. 큰 판 6개의 범위(x, 높이, z 56.5~57.15)로 섬을 문짝에 배정했다.
  - 문짝마다 경첩 피벗(바깥 모서리, y 0)을 원점으로 한 메시를 만들었다: `Assets/Art/Environment/Gyeongbokgung/Models/Architecture/HNM_Doors/SM_HNM_Door_{W_L,W_R,C_L,C_R,E_L,E_R}.asset`.
  - 배정되지 않은 섬 15개(x 8.3, 높이 5m 근처의 작은 판)는 `SM_HNM_Door_Misc.asset`으로 그대로 놓았다(움직이지 않음).
  - 삼각형 합계는 원본 2533개와 같다.
  - 건물 렌더러의 문 재질 칸(3번)은 `Materials/Z02/M_HNM_Door_Hidden.mat`으로 바꿨다. 원본 복제본에 알파 0, 컷오프 1을 줘서 모든 픽셀이 버려진다. 키워드가 원본과 같아(`_ALPHATEST_ON _NORMALMAP`) 셰이더 변형은 늘지 않는다. `LV_ART` 프리팹 인스턴스 오버라이드이고, FBX와 건물 메시는 그대로다.
- `LV_Game` `Gates_Proximity/Gate_G01`(0.62, 0, 56.74): 문짝 `HNM_Door_*` 6개(`M_HNM_Door.001`)와 `HNM_Door_Misc`. 모두 북쪽(+z, 궁 안쪽)으로 90° 열린다.
- 일회성 편집기 코드로 만들었고 도구로 남기지 않았다. 다시 만들 일이 생기면 `BuildingPartSplitter`처럼 도구로 만든다.
- 편집 모드 렌더(`Temp/AiShots/screenshot-20261209-010258.png` 닫힘, `-010308.png` 열림 미리보기): 닫힌 모습은 원래와 같고, 열면 원래 문짝이 남지 않는다.

## 4. 아트 (임시)
- 소리: VARCO Sound 임시본. 듣지 않고 길이만 보고 골랐다.
  - `Assets/Audio/Environment/SFX_Gate_Open.wav`(후보 3번, 2.37초)
  - `SFX_Gate_Close.wav`(후보 1번, 4.25초)
  - 후보 6개는 `Audio_Candidates/Gate_Open_1~3.wav`·`Gate_Close_1~3.wav`(체크인 제외), fileId는 `Audio_Candidates/fileIds.txt`.
- 문짝 모델: 블록아웃 판자 그대로. 정식 문은 G05 문(`SM_FB_DoorLeaf`)처럼 만들어 `Gate_*_Leaf_*` 메시만 바꾸면 된다. 피벗은 경첩 기준이다.

## 5. 검증
| 항목 | 결과 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| `ProximityDoorTests` 4개 | PASS | 반경 판정·떨림 방지, 진행도, DA 값·소리 연결 |
| 씬 연결 | PASS | `LV_Game` `ProximityDoor` 4개 모두 Data·Leaves 2개·Audio 연결, G04만 `ForceCloseWhile` |
| 닫힌 문짝 위치 | PASS (편집 모드 계산) | 두 문짝이 문틀 면에서 가운데로 만난다(예: G02 z 106.03 / 110.05, 문틀 중심 108.04) |
| 1인·2인 Play | NOT RUN | 진입 전 질문 필요 |
| 소리 청취 | NOT RUN | 개발자 청취 |

### Play 체크리스트
1. 유화문(G02)에 다가가면 약 6m에서 문이 부드럽게 열리고 삐걱 소리가 난다.
2. 문을 지나 약 8m 넘게 멀어지면 천천히 닫히고 소리가 난다.
3. 6~8m 사이에서 서성여도 문이 떨지 않는다.
4. 한 명은 문 앞, 한 명은 멀리 있으면 두 화면 모두에서 문이 열려 있다.
5. G04: 미니보스 2 전투가 시작되면(잠금 상자가 켜지면) 플레이어가 가까이 있어도 문이 닫힌다. 전투가 끝나면 다시 열린다.
6. G03·Z04 내부문도 같은지 본다.
7. 흥례문(G01): 남쪽에서 다가가면 문 세 칸 6짝이 모두 북쪽(궁 안)으로 열린다. 닫혔을 때 원래 문 자리와 어긋나거나 겹쳐 보이지 않는다. 문짝에 그림자가 있다.

## 6. 위험
- 문짝에 충돌체가 없다. 닫힌 문은 막지 않고, 다가가면 열리는 연출만 한다.
- 두 화면의 위치 보간 차이로 여닫는 시점이 조금 다를 수 있다.
- 문 주변 충돌체가 64개를 넘으면 플레이어를 놓칠 수 있다(코드 `shortcut:`). 그때는 플레이어 레이어를 만든다.
- G04는 잠금 상자가 켜지면 문이 플레이어 쪽으로 닫힌다. 문짝을 통과해 보이는 것은 연출상 어색할 수 있다.
