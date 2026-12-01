# 카메라 벽 투명화 (DEC-117)

## 1. 목적
3인칭 카메라와 캐릭터 사이에 벽이 끼면 캐릭터가 안 보인다. 가리는 벽을 반투명하게 만들어 캐릭터를 계속 보이게 한다.

## 2. 기존 동작
`ThirdPersonFollowCamera`에는 벽 판정이 없었다. 카메라는 벽을 그대로 뚫고 들어가 벽 뒤나 벽 속에서 화면을 그렸다.

## 3. 설계 (구현됨)
- `CameraOcclusionFader`(일반 C# 클래스, `Assets/Scripts/Gameplay/Camera/`)를 `ThirdPersonFollowCamera`가 가지고 `LateUpdate`에서 `Tick`한다. 컴포넌트가 아니라서 씬·프리팹 변경은 없다.
- 매 프레임 피벗(캐릭터 머리 높이, 조준 중이면 어깨 쪽) → 추적 카메라 위치로 `SphereCastNonAlloc`(버퍼 16, 트리거 무시)을 쏜다.
- 가리는 물체에서 빼는 것: 트리거, `CharacterController`(플레이어·적), Rigidbody가 붙은 것, `Hurtbox`, 자기 캐릭터 아래, **법선 y > `MaxUpNormal`인 면**(바닥. 카메라가 땅 아래로 내려가도 땅은 흐리지 않는다).
- 맞은 충돌체와 **같은 오브젝트의 렌더러**만 흐린다. 지금 맵(`SM_BO_Z0*.fbx`)은 FBX 임포트 MeshCollider라 렌더러와 같은 오브젝트에 있다.
- 렌더러를 처음 흐릴 때 원본 머티리얼마다 투명 복제본을 만들어 캐시한다(렌더러별, 세션 동안 유지). 가리는 동안 알파를 `FadeAlpha`까지, 안 가리면 1까지 `FadeSpeed`/s로 바꾸고, 1이 되면 원본 `sharedMaterials`로 되돌린다.
- 대상 머티리얼: `_Surface`·`_BaseColor`가 있는 **불투명** 머티리얼(URP Lit/SimpleLit/Unlit). 하나라도 아니면(`SH_LV_*` 같은 자체 셰이더, 이미 투명) 그 렌더러는 건드리지 않는다.
- 투명 복제본 설정은 URP 머티리얼 검증이 저장하는 값과 같다: Surface Transparent, Blend Alpha + 반사광 유지(premultiply, `_ALPHAPREMULTIPLY_ON`), ZWrite 끔, DepthOnly·MotionVectors 패스 끔, 큐 3000. 그림자는 계속 드리운다.
- 컷씬(`bCinematicActive`, DEC-073) 동안은 판정을 멈춰 흐린 벽이 돌아온다. `ClearTarget`·파괴 시 즉시 원래대로 되돌린다.
- 로컬 카메라 전용이라 네트워크 동기화는 없다.

## 4. 데이터
`Assets/Data/Camera/DA_PlayerCamera.asset`
- `Values.OcclusionFade`: `bEnabled` true, `FadeAlpha` 0.1(2026-12-01 개발자 "좀 더 투명하게", 0.25에서 낮춤), `FadeSpeed` 4, `ProbeRadius` 0.25, `MaxUpNormal` 0.7 (임시값, 체감 조정 필요)
- `FadeVariantKeepers`: `Assets/Art/Shaders/CameraFade/M_CameraFade_Keep_*.mat` 8개(2026-12-01 최종보스 문 머티리얼의 메탈·노멀·AO 조합으로 1개 추가, DEC-118). 실행 중에는 쓰지 않는다. 투명 Lit 키워드 조합(`_SURFACE_TYPE_TRANSPARENT`는 shader_feature)이 빌드 셰이더 스트리핑에서 빠지지 않게 붙잡아 두는 용도다. 환경 머티리얼의 키워드 조합 7종(기본·AlphaTest·Normal·Emission 조합)에 하나씩 대응한다.

## 5. 변경 파일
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

### Play 체크리스트
1. 건물 벽에 등을 대고 카메라를 벽 쪽으로 돌린다 → 벽이 0.1 정도로 흐려지고 캐릭터가 보인다.
2. 카메라를 다시 돌린다 → 벽이 약 0.2초에 걸쳐 원래대로 돌아온다.
3. 카메라를 아래로 내려 땅에 박히게 한다 → 땅은 흐려지지 않는다(이건 의도된 한계, §7).
4. 활 조준(어깨 시점) 중 벽 옆 → 정상 동작.
5. 보스 컷씬 진입 → 흐린 벽이 돌아오고 컷씬 카메라에 영향 없다.

## 7. 미해결·위험
- 카메라 충돌(당기기)은 없다(DEC-117 1항). 카메라가 땅 아래로 내려가면 땅 밑이 보인다. 필요하면 B안(카메라 당기기)을 따로 추가한다.
- 안이 빈 한옥 메시는 투명해지면 내부가 비어 보인다. 메시가 크게 합쳐져 있으면 건물 전체가 흐려진다.
- shortcut: 충돌체와 같은 오브젝트의 렌더러만 찾는다. 루트 박스 콜라이더 + 자식 메시 프리팹(아트 규칙의 새 방식)을 맵에 쓰면 자식 렌더러까지 찾게 고친다.
- 새 환경 머티리얼이 새 키워드 조합을 쓰면 keeper가 필요하다 → 테스트가 실패하며 조합을 알려 준다. `Assets/Art/Environment` 밖 머티리얼은 검사하지 않는다.
- 투명 복제본은 렌더러별로 세션 동안 남는다(흐려진 적 있는 렌더러 수 × 머티리얼 수).
