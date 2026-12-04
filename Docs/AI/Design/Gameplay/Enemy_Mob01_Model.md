# 일반몹 금군 — 모델·천 물리

상태: implemented (2026-12-04). 콘솔 Error 0(금군 테스트·재컴파일 뒤), 깨진 참조 0, EditMode 940개 중 939 PASS(실패 1건은 이번 변경과 무관), 새 테스트 2개 PASS. **Play NOT RUN**. 환도는 같은 날 VARCO 3D로 만들어 오른손에 붙임 → [Weapon_Hwando_Longbow.md](Weapon_Hwando_Longbow.md). 결정: DEC-135 (천 구성), DEC-114 (제작 경로).

## 목적
`PF_Enemy_Mob01`의 마네킹을 원화 기반 금군 모델로 바꾸고, 철릭 자락·반소매와 죽립 꿩 깃이 자연스럽게 흔들리게 한다.

## 제작 경로 (DEC-114)
1. 개발자 원화(정면·뒷면·액션)를 참조로 Seedream 5.5에서 정면·왼쪽·뒷면 T포즈 시트 생성(검 제거, 허리 술은 빨강 대신 바랜 갈색) → 3장으로 잘라 정사각형으로 만듦
2. Tripo H3.1 멀티뷰 (face_limit 20000, PBR, detailed) → 19,554 tri, 텍스처 4K
3. Blender에서 정면을 -Y로 돌리고 죽립 꼭대기를 1.92m로 맞춤(정수리 약 1.8m, 깃털 끝 2.27m) → Meshy 리깅(24뼈, 손가락 없음)
4. Blender 스크립트 `process_mob01.py`(저장소 밖): 깃털 뼈 추가·치마 웨이트·천 마스크·2K 텍스처·ORM→MASK·FBX

## 구성
| 항목 | 내용 |
|---|---|
| 모델 | `SK_Mob01.fbx` 메시 1개 `SK_Mob01_Body` (19,554 tri, 일반몹 예산 1.5~2.5만 안), 뼈 32개(Meshy 24 + 깃털 8), Humanoid, Read/Write 켬 |
| 재질 | `M_Mob01` (URP Lit, 국무 `M_FinalBoss_Cloth` 설정 복사). BC·N·MASK 2K |
| 깃털 뼈 | `Head` 아래 `Feather_L_01~04`, `Feather_R_01~04`. 01~03은 깃털 높이를 3등분해 웨이트, 04는 끝점(웨이트 없음) |
| 치마 웨이트 | 허리띠(1.05m) 아래 치마 정점을 Hips + 같은 쪽 허벅지로 다시 넣음. 아래로 갈수록 허벅지 비율 0 → 0.7 (Meshy는 다리 뼈에 묶어 걸을 때 다리 사이가 늘어남) |

### 천 물리 (`SK_Mob01` 아래)
| 오브젝트 | 종류 | 대상 | 설정 |
|---|---|---|---|
| `Cloth_Body` | MeshCloth, 페인트 `Texture_Fixed_Move` | `SK_Mob01_Body` | 국무 `Cloth_Skirt` 값 복사 후: 커스텀 스키닝 끔(웨이트를 Blender에서 고침), 리덕션 0.035 / 0.04, 거리 컬링 25m 켬, 최대 거리 0.25m, 콜라이더 5개 |
| `Cloth_Feathers` | BoneSpring, 프리셋 `MC2_Preset_MiddleSpring` | 루트 `Feather_L_01`, `Feather_R_01` | 업데이트 애니메이터 연동, 카메라 컬링은 `Cloth_Body`와 같음, 거리 컬링 25m |

- 국무와 달리 **메시를 부위별로 나누지 않았다**. 마스크에서 칠하지 않은(검정) 정점은 시뮬레이션에서 빠지고 원래 스키닝을 따른다.
- 콜라이더 `MagicaCapsuleCollider`: 허벅지 L/R 0.09/0.07, 종아리 L/R 0.065/0.05, 몸통(Spine02→Spine) 0.13. 키 1.8m·마른 체형 기준 추정값이다.

### 마스크 `T_Mob01_ClothMask.png`
1024, RG16 무압축, 밉맵 없음, Point, Read/Write. 정점마다 자기 UV 픽셀 한 칸만 칠한다(국무와 같은 방식). 같은 픽셀에서 값이 다르면 고정 > 안 움직임 > 움직임 순으로 정한다.
- 치마: 1.00~1.08m(허리띠) 고정, 그 아래 움직임. 장화(바닥 0.2m 아래, 0.42m 아래에서 다리 뼈선 0.095m 안)와 치마 안 다리 표면(다리 뼈선 0.075m 안)은 제외
- 반소매: 몸 중심에서 0.25~0.56m, 높이 1.15m 위에서 팔 뼈선 0.09m 안은 고정, 밖은 움직임
- 결과: 고정 873, 움직임 4,973, 제외 7,962 정점. 픽셀 충돌 0. Blender에서 MC2와 같은 규칙으로 마스크를 읽어 정점 색으로 찍어 확인함

## 프리팹 변경 (`PF_Enemy_Mob01`, `PF_Enemy` 베리언트)
- `SK_Mannequin` 제거(베리언트 제거 오버라이드), `SK_Mob01` 추가. 애니메이터 컨트롤러·컬링·루트모션·업데이트 모드는 마네킹 값 복사, `FootWaterEmitter` 복사
- 참조 다시 연결(휴머노이드 뼈 대응): `NetworkAnimator.m_Animator`, `EnemyAnimatorDriver.TargetAnimator`, `EnemyWeakPoint.BodyAnimator` → 새 Animator / `WeaponTrace.BladeBase` → RightHand, `BladeDirectionReference` → RightForeArm / `EnemyWeakPoint.GlowTargets[0]` → `SK_Mob01_Body`
- MC2 초기화 캐시는 프리팹 모드에서 만들어 저장(DEC-115 규칙). 열린 씬은 dirty 아님
- `PF_Enemy` 원본은 바뀌지 않았다

## 네트워크
천·깃털은 동기화하지 않는 로컬 연출이다(DEC-115 ⑤). `Networking`·`Session` 코드 변경 없음.

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Art/Characters/Mob_01/Models/SK_Mob01.fbx` | 신규. Humanoid, 애니메이션 없음, `bakeAxisConversion`, 재질 리맵 |
| `Assets/Art/Characters/Mob_01/Textures/T_Mob01_BC·N·MASK·ClothMask.png` | 신규 |
| `Assets/Art/Characters/Mob_01/Materials/M_Mob01.mat` | 신규 |
| `Assets/Prefabs/PF_Enemy_Mob01.prefab` | 위 프리팹 변경 |
| `Assets/Tests/EditMode/Mob01ArtTests.cs` | 신규 2개 |
| `PF_Enemy_Mob01` `RightHand/Prop_Hwando` | 환도 (2026-12-04 같은 날 추가, [Weapon_Hwando_Longbow.md](Weapon_Hwando_Longbow.md)) |

Blender 원본·스크립트: 저장소 밖 `C:\Users\User\Downloads\workspace\unity\ArtSource\Mob01\` (`gen\` 시트·잘린 3면, `blend\` GLB·`.blend`, `scripts\`).

## 검증 (2026-12-04)
| 항목 | 결과 |
|---|---|
| 아바타 | PASS `isValid`·`isHuman`, 정면 +Z(`headfront`), 왼손 -X |
| Blender 자세 렌더(팔 내림·다리 앞뒤·고개 숙임) | PASS 치마가 다리 사이에서 찢어지지 않고 따라감, 깃털이 머리를 따라감 |
| 프리팹 깨진 참조 | PASS 0 |
| EditMode 전체 | 939/940. 실패 1건 `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`는 미니보스 1 가면 크기 검사이며 이번 변경 파일과 관계없다 |
| `Mob01ArtTests` 2개 | PASS |
| 콘솔 Error | 재컴파일 뒤·`Mob01ArtTests`만 실행 뒤 0건. 전체 EditMode를 돌리면 `Destroy may not be called from edit mode!` 4건이 생긴다(금군 테스트만으로는 안 생김 → 다른 테스트에서 나는 것으로 보임, 스택 없음, 출처 미확정) |
| 천·깃털 흔들림, 관통, 컬링 리셋, 비용 | NOT RUN (Play 필요) |

### Play 체크리스트
1. 정찰 걷기에서 철릭 자락이 다리 사이로 늘어나지 않고 흔들린다. 다리가 자락을 뚫는 정도를 본다.
2. 반소매가 팔을 휘두를 때 흔들리고, 팔·몸통을 크게 뚫지 않는다.
3. 깃털 두 개가 걸음·회전에 따라 휘청이고, 멈추면 제자리로 돌아온다.
4. 45초 절 동작에서 천·깃털이 크게 튀지 않는다.
5. 25m 밖 금군은 천이 멈추고, 다가가면 튀지 않고 다시 움직인다.
6. 17마리가 보이는 곳에서 프로파일러로 MagicaCloth 시간을 천 켬·끔으로 비교한다(기록만).

## 남은 위험
- 환도는 `RightHand/Prop_Hwando`에 붙였지만 칼 궤적(`WeaponTrace`)은 그대로 손 → 팔 방향 1.1m다. 궤적을 칼날에 맞출지는 정하지 않았다(Weapon_Hwando_Longbow.md).
- 국무와 달리 몸 메시 전체가 MeshCloth 렌더러라 매 프레임 메시 전체(13,808 정점)를 다시 쓴다. 17마리 동시 비용은 측정하지 않았다. 무거우면 치마만 렌더러로 분리하거나 소매 천을 끈다.
- 마스크 경계값(허리띠 높이·소매 범위·장화 거리)은 렌더로 확인한 첫 값이다.
- 치마 앞트임 안쪽 다리 표면 일부가 제외(검정)되어, 그 주변 천은 다리와 함께 움직인다.
- 손가락 뼈가 없어 검을 쥔 손 모양이 펴진 상태다.
- 힉스필드 생성물 라이선스 미확인 (DEC-114).
- Art_Concept §5의 개체 차이(찢어짐 3종)는 이번 범위가 아니다.

## 임시 아트 (DEC-101)
| 항목 | 지금 | 정식본 |
|---|---|---|
| 금군 모델 | 이번 모델 (정식 후보) | Play 확인 후 확정 |
| 환도 | `SM_Sword_Hwando` (VARCO 3D, 정식 후보) | Play 확인 후 확정 |
