# 카메라 벽 투명화 (DEC-117, DEC-136)

## 1. 목적
3인칭 카메라와 캐릭터 사이에 벽이 끼면 캐릭터가 안 보인다. 가리는 벽에서 캐릭터 주변 부분만 뚫고 그 자리를 90% 투명하게 다시 그려 캐릭터를 계속 보이게 한다.

## 2. 기존 동작
`ThirdPersonFollowCamera`에는 벽 판정이 없었다. 카메라는 벽을 그대로 뚫고 들어가 벽 뒤나 벽 속에서 화면을 그렸다.

## 3. 설계 (구현됨)
- `CameraOcclusionFader`(일반 C# 클래스, `Assets/Scripts/Gameplay/Camera/`)를 `ThirdPersonFollowCamera`가 가지고 `LateUpdate`에서 `Tick`한다. 컴포넌트가 아니라서 씬·프리팹 변경은 없다.
- 매 프레임 피벗(캐릭터 머리 높이, 조준 중이면 어깨 쪽) → 추적 카메라 위치로 `SphereCastNonAlloc`(버퍼 16, 트리거 무시)을 쏜다.
- 가리는 물체에서 빼는 것: 트리거, `CharacterController`(플레이어·적), Rigidbody가 붙은 것, `Hurtbox`, 자기 캐릭터 아래, **법선 y > `MaxUpNormal`인 면**(바닥. 카메라가 땅 아래로 내려가도 땅은 흐리지 않는다).
- (2026-12-06) 맞은 충돌체 오브젝트와 **그 아래 켜진 자식 렌더러 전부**가 대상이다(꺼진 렌더러는 건너뜀). 맵(`SM_BO_Z0*.fbx`)은 MeshCollider가 렌더러와 같은 오브젝트에 있고, 최종보스 문(`FinalBoss_Door_Closed`)은 부모 BoxCollider + 꺼진 부모 메시 + 충돌체 없는 자식 문짝(`Door_Leaf_L/R`) 구조라 이전(같은 오브젝트만)에는 문이 뚫리지 않았다.
- (DEC-136) 렌더러를 처음 잡을 때 원본 머티리얼마다 **구멍 셰이더 복제본**(`CreateHoleMaterial`: 셰이더만 `SH_LitOcclusionHole`로 바꾸고 속성·키워드·큐는 원본 그대로)을 만들어 캐시한다(렌더러별, 세션 동안 유지). 가리는 동안 머티리얼의 `_ExoHoleStrength`를 1까지, 안 가리면 0까지 `FadeSpeed`/s로 바꾸고, 0이 되면 원본 `sharedMaterials`로 되돌린다.
- 구멍 판정(`Assets/Art/Shaders/CameraFade/ExoOcclusionHole.hlsl`): Fader가 매 프레임 전역 `_ExoOcclusionHole`(피벗 월드 위치, `HoleRadius`)·`_ExoOcclusionHoleEdge`를 넣는다. 셰이더는 픽셀 월드 위치를 깊이에서 되살려 뷰 공간에서 **피벗보다 앞(카메라 쪽)이고**, 피벗 깊이로 투영했을 때 피벗과의 거리가 `HoleRadius × 세기` 안이면 4×4 Bayer 디더로 버린다(가장자리 `HoleEdge`만큼 점점). ForwardLit·GBuffer·DepthOnly·DepthNormals 패스에 넣고 그림자 패스에는 넣지 않는다(건물 그림자 유지). 불투명 그대로라 정렬 문제가 없고, 합친 메시도 가리는 부분만 뚫린다.
- (DEC-136 6항) 반투명 덧그리기: 구멍 셰이더의 `ExoHoleGhost` 패스(ForwardLit 복사, ZWrite 끔, `Blend SrcAlpha OneMinusSrcAlpha`, 렌더링 레이어 출력 없음)가 불투명 패스가 **버린 픽셀에만**(`ExoOcclusionHoleCut` = 1) 벽을 조명 그대로 그리고 알파를 전역 `_ExoOcclusionHoleOpacity`(= `HoleOpacity`)로 둔다. 이 패스는 `PC_Renderer`·`Mobile_Renderer`의 Render Objects 기능 `ExoHoleGhost`(불투명 큐, 모든 레이어, AfterRenderingSkybox)가 그린다 — 뒤 배경이 다 그려진 뒤 위에 섞이고, 투명 물체(물·파티클)는 그 다음에 그려진다. 가장자리는 디더라 100%↔10% 점무늬로 이어진다. 합친 메시의 여러 겹(앞벽·안쪽 기둥)이 겹치면 겹친 만큼 조금 더 진해진다.
- `SH_LitOcclusionHole.shader`는 URP 17.3.0 `Lit.shader` 복사본에 위 4개 패스의 프래그먼트를 감싸는 함수만 더한 것이다. 이 셰이더는 SRP Batcher에서 빠진다(`_ExoHoleStrength`가 URP의 UnityPerMaterial 밖) — 구멍 낸 렌더러에만 쓰여 비용은 작다.
- 대상 머티리얼: `_Surface`가 불투명인 **URP Lit**(`CameraOcclusionFader.LitShaderName`). 하나라도 아니면(SimpleLit·Unlit, `SH_LV_*` 같은 자체 셰이더, 이미 투명) 그 렌더러는 건드리지 않는다.
- 이전 방식(DEC-117, 2026-12-01~02): 렌더러 머티리얼을 통째로 투명(premultiply) 복제본으로 바꿨다. 합친 메시 하나인 근정전이 통째로 반투명해져서 바꿨다.
- 컷씬(`bCinematicActive`, DEC-073) 동안은 판정을 멈춰 흐린 벽이 돌아온다. `ClearTarget`·파괴 시 즉시 원래대로 되돌린다.
- 로컬 카메라 전용이라 네트워크 동기화는 없다.

## 4. 데이터
`Assets/Data/Camera/DA_PlayerCamera.asset`
- `Values.OcclusionFade`: `bEnabled` true, `HoleShader` = `SH_LitOcclusionHole`, `HoleRadius` 4.5m(일반 시점 거리 5m·FOV 60에서 화면 약 90%, 조준 시점에서는 화면 전체), `HoleEdge` 0.8m, `HoleOpacity` 0.1(90% 투명) (처음 1.2m·0.3m·완전 뚫림 → 2026-12-02 개발자 "원이 너무 좁아, 90퍼 투명"), `FadeSpeed` 4(구멍 세기/s), `ProbeRadius` 0.25, `MaxUpNormal` 0.7 (임시값, 체감 조정 필요). `HoleShader`가 비면 구멍을 내지 않고 Error 로그를 한 번 낸다.
- `FadeVariantKeepers`: `Assets/Art/Shaders/CameraFade/M_CameraFade_Keep_*.mat` 8개. 2026-12-02부터 **구멍 셰이더 머티리얼**이다(환경 머티리얼 하나씩을 `CreateHoleMaterial`로 만든 내용으로 덮어씀, GUID 유지). 실행 중에는 쓰지 않는다. 구멍 셰이더의 키워드 조합(shader_feature)이 빌드 셰이더 스트리핑에서 빠지지 않게 붙잡아 두는 용도다. 환경 머티리얼의 키워드 조합 8종(기본·AlphaTest·Normal·Emission·Metallic+AO 조합)에 하나씩 대응한다.

## 5. 변경 파일
2026-12-06 (문 투시):
- `Assets/Scripts/Gameplay/Camera/CameraOcclusionFader.cs`: `MarkOccluders`가 충돌체 아래 자식 렌더러까지 `GetComponentsInChildren(List)`(재사용 리스트, 할당 없음)로 찾고 꺼진 렌더러는 건너뜀, 표시 로직을 `MarkOccluding`으로 분리, `shortcut:` 주석 제거
- `Assets/Tests/EditMode/CameraOcclusionFadeTests.cs`: `Tick_DoorWithParentColliderAndChildLeaf_FadesLeafThenRestores` 추가

DEC-136 (2026-12-02):
- `Assets/Art/Shaders/CameraFade/SH_LitOcclusionHole.shader`·`ExoOcclusionHole.hlsl` (새 파일, `ExoHoleGhost` 패스 포함)
- `Assets/Settings/PC_Renderer.asset`·`Mobile_Renderer.asset`: Render Objects 기능 `ExoHoleGhost` 추가 (렌더러 설정 변경)
- `Assets/Art/Shaders/CameraFade/M_CameraFade_Keep_*.mat` 8개: 셰이더를 구멍 셰이더로, 투명 설정 제거
- `Assets/Scripts/Gameplay/Camera/CameraOcclusionFader.cs`: 투명 복제 → 구멍 복제(`CreateHoleMaterial`), 알파 → 세기, 전역 구멍 값 설정
- `Assets/Scripts/Combat/Data/PlayerCameraData.cs`: `FadeAlpha` 제거, `HoleShader`·`HoleRadius`·`HoleEdge`·`HoleOpacity` 추가
- `Assets/Data/Camera/DA_PlayerCamera.asset`: 위 값
- `Assets/Tests/EditMode/CameraOcclusionFadeTests.cs`: 구멍 기준으로 수정, Lit 속성 비교·렌더러 덧그리기 등록 테스트 추가

DEC-117 (2026-12-01):
- `Assets/Scripts/Gameplay/Camera/CameraOcclusionFader.cs` (새 파일)
- `Assets/Scripts/Gameplay/Camera/ThirdPersonFollowCamera.cs`: Fader 보유·Tick·복구, 피벗 계산을 `ComputePivot`으로 분리(결과 같음), DEC-106 주석 정리
- `Assets/Scripts/Combat/Data/PlayerCameraData.cs`: `FCameraOcclusionFadeConfig`, `FadeVariantKeepers`, `///` 주석을 `[Tooltip]`으로
- `Assets/Data/Camera/DA_PlayerCamera.asset`: keeper 7개 참조 (`OcclusionFade`는 새 필드라 코드 기본값으로 채워지고 저장 시 기록)
- `Assets/Art/Shaders/CameraFade/` (새 폴더, 머티리얼 7개)
- `Assets/Tests/EditMode/CameraOcclusionFadeTests.cs` (새 파일)

## 6. 검증
| 항목 | 결과 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 (2026-12-01) |
| `CameraOcclusionFadeTests` 6개 | PASS | 투명 복제 설정, 대상 판정, 벽 흐림→복구, 바닥 제외, 컷씬 중 복구, keeper가 환경 변형 전부 덮음 |
| EditMode 전체 | 807/809 | 실패 2개(`EnemyFeedbackTests.MiniBoss01Feedback_AttackCueCount_MatchesCombatData`, `FinalBossDataTests.ActionClips_StayNearGround`)는 보스 작업 중인 pending 변경 쪽으로 이 기능과 무관 |
| 1인 Play (2026-12-02) — 동작 | PASS | 근정전 정면 벽 바깥(−17.3, 235.3)에서 카메라를 벽 안쪽으로 돌리자 `GJJ_Geunjeongjeon` 투명(알파 0.1), 돌려 빼자 원래 머티리얼로 복구 |
| 1인 Play — 보기 | **문제** | `GJJ_Geunjeongjeon`이 근정전 전체를 합친 메시 하나(머티리얼 113개)라 **건물 전체가 반투명**해진다(§7 위험이 실제로 일어남). 캡처: 기둥·지붕까지 유령처럼 보이고 창살문만 불투명 |
| 빌드에서 분홍 머티리얼 없음 | NOT RUN | 빌드 필요 |
| (DEC-136) 컴파일·셰이더 | PASS | 콘솔 Error 0, `SH_LitOcclusionHole` 에러 0, keeper 8개의 ForwardLit·ExoHoleGhost·GBuffer·DepthOnly·DepthNormals 패스 40개 동기 컴파일 에러 0 (2026-12-02) |
| (DEC-136) `CameraOcclusionFadeTests` 9개 | PASS | 구멍 복제 설정, 대상 판정, Lit 속성 비교, PC·Mobile 렌더러 덧그리기 등록, 벽 구멍→복구, 바닥 제외, 컷씬 중 복구, keeper가 환경 변형 전부 덮음 |
| (DEC-136) EditMode 전체 | 910/911 | 실패 1개 `FinalBossDataTests.ActionClips_StayNearGround`는 보스 클립 쪽으로 무관 |
| (DEC-136) 1인 Play — 구멍 크기·90% 반투명 | NOT RUN | 개발자 확인 필요 |
| (2026-12-06) 컴파일 | PASS | 콘솔 Error 0 |
| (2026-12-06) `CameraOcclusionFadeTests` 10개 | PASS | 부모 충돌체 + 자식 문짝 구조에서 문짝 구멍→복구, 꺼진 부모 렌더러 미변경 포함 |
| (2026-12-06) 문 머티리얼 빌드 변형 | PASS | `M_FB_DoorLeaf`·`M_FinalBoss_Temp_Door` 키워드 조합이 keeper에 있음 |
| (2026-12-06) 영향 범위 | 확인 | 프로젝트 프리팹 127개·열린 씬 3개에 "충돌체 아래 자식 렌더러" 구조는 최종보스 문뿐 |
| (2026-12-06) 1인 Play — 최종보스 문 투시 (AI 실행, 개발자 승인) | PASS (동작) | `LV_DEV_Gyeongbokgung` 1인 호스트. 문(`FinalBoss_Door_Closed`)이 카메라와 피벗 사이에 있을 때 3회 모두 `Door_Leaf_L/R`가 `M_FB_DoorLeaf_CameraHole`(`_ExoHoleStrength`=1)로 바뀜(바깥→안 2회, 안→바깥 1회). 꺼진 부모 메시는 그대로. 방 안에서 찍은 캡처에서 문 너머 바깥의 플레이어가 보임 |
| (2026-12-06) 같은 시점 변경 전·후 화면 비교 | NOT RUN | 비교 캡처 직전에 세션이 끊겨(NetworkManager 리스닝 중단, 원인 미조사) 못 찍음 |

### Play 체크리스트
1. 근정전 벽에 등을 대고 카메라를 벽 쪽으로 돌린다 → 화면 약 90% 범위에서 캐릭터보다 앞에 있는 벽이 90% 투명(옅은 윤곽)으로 보이고, 원 바깥과 캐릭터 뒤 건물은 불투명 그대로다.
2. 카메라를 다시 돌린다 → 구멍이 약 0.25초에 걸쳐 닫힌다.
3. 카메라를 아래로 내려 땅에 박히게 한다 → 땅은 흐려지지 않는다(이건 의도된 한계, §7).
4. 활 조준(어깨 시점) 중 벽 옆 → 정상 동작.
5. 보스 컷씬 진입 → 흐린 벽이 돌아오고 컷씬 카메라에 영향 없다.
6. (2026-12-06) 최종보스 방 닫힌 문(`FinalBoss_Door_Closed`)에 등을 대고 카메라를 문 쪽으로 돌린다 → 양쪽 문짝이 벽과 같이 뚫려 보인다.

## 7. 미해결·위험
- 카메라 충돌(당기기)은 없다(DEC-117 1항). 카메라가 땅 아래로 내려가면 땅 밑이 보인다. 필요하면 B안(카메라 당기기)을 따로 추가한다.
- 안이 빈 한옥 메시는 구멍으로 내부의 빈 공간이 보일 수 있다.
- URP를 올리면 `SH_LitOcclusionHole`을 새 `Lit.shader`로 다시 만들어야 한다(속성이 바뀌면 `HoleShader_HasEveryLitProperty`가 실패).
- 구멍 셰이더 복제본은 SRP Batcher에서 빠진다(구멍 낸 렌더러만). 구멍 낸 렌더러는 덧그리기 패스로 한 번 더 그려진다(구멍 픽셀만 남고 나머지는 버려짐).
- 새 URP 렌더러 에셋을 만들면 `ExoHoleGhost` Render Objects를 넣어야 한다(`Renderer_DrawsHoleGhostPass`는 PC·Mobile 두 개만 검사).
- 덧그리기 패스도 Lit 조명 변형을 전부 가져서 빌드 셰이더 변형 수가 그만큼 늘어난다.
- (2026-12-06) 충돌체 아래 자식 렌더러까지 뚫으므로, 큰 부모 충돌체 하나 아래 건물 여러 채를 묶으면 그 충돌체에 걸릴 때 묶인 건물이 전부 같이 뚫린다. 충돌체는 실제로 가리는 메시 단위로 둔다.
- 새 환경 머티리얼이 새 키워드 조합을 쓰면 keeper가 필요하다 → 테스트가 실패하며 조합을 알려 준다. `Assets/Art/Environment` 밖 머티리얼은 검사하지 않는다.
- 투명 복제본은 렌더러별로 세션 동안 남는다(흐려진 적 있는 렌더러 수 × 머티리얼 수).
