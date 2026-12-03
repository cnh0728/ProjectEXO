# 미니보스 1 §5.35 정식 모델 — Killer Doll 몸 → 여령 모델 + MagicaCloth2 한삼·치마 (2026-12-03)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-128](../../../Decisions/EnemyMiniBoss01/DEC-128.md) · 이전 임시 모델: [§5.18](18_TempModel_KillerDoll.md)

개발자 원화(앞·뒤 2장)로 만든 여령 모델을 `PF_Enemy_MiniBoss01`에 넣었다. 애니메이션은 구입한 Killer Doll 클립을 Humanoid 리타겟으로 그대로 쓴다. 한삼과 치마는 MagicaCloth2 MeshCloth로 흔든다.

## 1. 모델 만들기 (저장소 밖)
| 단계 | 내용 |
|---|---|
| 3면도 | 힉스필드 Seedream 5.5, 6장(v1~v6). v6 = 한삼을 1.5~2배 넓히고 손은 불투명 소매·한삼 안에 완전히 숨김 (개발자 "알파값없이 손이 아예 안보이게") |
| 3D | Tripo H3.1 멀티뷰(정면·왼쪽·뒷면), face_limit 65000, PBR, detailed |
| 리깅 | Blender 5.3에서 Killer Doll과 같은 UE 이름 뼈 23개(Root·pelvis·spine_02~04·neck_01·head·팔·다리)를 새로 세움. Tripo 메시는 UV 이음매 정점이 갈라져 자동 웨이트가 실패하므로, 정점을 합친 대리 메시에 웨이트를 넣고 가까운 정점 기준으로 원본에 옮겼다. 한삼 = 팔 뼈만, 치마 = 골반 비율을 높이며 허벅지·종아리로 |
| 키 | 1.862m (Killer Doll과 같음) → 모델 배율 1.9337로 3.6m (`BodyHeight` 그대로) |
| 작업 파일 | `ProjectEXO_BlenderWork\Yeoryeong\` (`.blend`, 리깅 스크립트, 원본 GLB) — UVCS 대상 아님 |

## 2. 들여온 에셋 (`Assets/Art/Characters/MiniBoss_01/`)
| 파일 | 설정 |
|---|---|
| `Models/SK_MiniBoss01_Yeoryeong.fbx` | Humanoid, Create From This Model, `bakeAxisConversion` 켬, 머티리얼 임포트 끔, 애니메이션 임포트 끔. Hips는 자동 매핑이 `Root`를 골라 `pelvis`로 직접 지정 |
| `Textures/T_MiniBoss01_Yeoryeong_BC.png` | sRGB, 2048 |
| `Textures/T_MiniBoss01_Yeoryeong_N.png` | Normal map, 2048 |
| `Textures/T_MiniBoss01_Yeoryeong_MASK.png` | Linear, 2048. Tripo ORM을 Blender로 옮김: R = 메탈(ORM.B), G = AO(ORM.R), B = 0.5, A = 1 − 거칠기(ORM.G) |
| `Textures/T_MiniBoss01_Yeoryeong_ClothPaint.png` | MagicaCloth 칠하기 맵, 1024, Read/Write 켬, 압축 없음, Point. 빨강 = 고정, 초록 = 움직임, 검정 = 무시 |
| `Materials/M_MiniBoss01_Yeoryeong.mat` | URP Lit, 불투명, 양면(Cull Off). `_MetallicGlossMap`·`_OcclusionMap` 둘 다 MASK |

## 3. 프리팹 변경 (`PF_Enemy_MiniBoss01`)
- `Yeoryeong_Body`(FBX 인스턴스)를 추가하고 `KillerDoll_BaseBody`는 **끄기만** 했다(지우지 않음, 되돌리기 쉬움).
- 새 Animator에 같은 컨트롤러(`AC_Enemy_MiniBoss01`)·컬링 `AlwaysAnimate`·루트 모션 끔·`Normal` 갱신을 넣었다. `FootWaterEmitter`(`DA_FootWater`)도 같은 값으로 새 모델에 붙였다.
- 참조 옮김: `NetworkAnimator.m_Animator`, `EnemyAnimatorDriver.TargetAnimator`, `EnemyWeakPoint.BodyAnimator`, `BossIntroCameraDirector.BodyAnimator`, `BossIntroBodyDirector.BodyAnimator`, `EnemyWeakPoint.GlowTargets`(2개 → 새 메시 1개). `WeaponTrace.BladeBase`는 루트 마커라 그대로.
- 렌더러: 렌더링 레이어 129(이전 몸·머리와 같음, 얼굴 보조 조명 포함), 그림자 On, 화면 범위는 `SkinnedBoundsTool.Fit`으로 반 길이 1.87.
- 몸 크기 도구: 3.601 → 3.600m, "이미 맞습니다"(배율 1.9337 유지).

## 4. MagicaCloth2 (`Yeoryeong_Body/Cloth_HansamSkirt`)
> **2026-12-03 바뀜 (§9, DEC-129):** 메시를 몸·치마·한삼 렌더러로 나누고 천을 `Cloth_Skirt`·`Cloth_Hansam` 2개로 나눴다. 아래 표는 나누기 전 기록이다. 지금 값은 §9.

한 렌더러에 한삼·치마가 같이 있어 MeshCloth 컴포넌트 1개로 둘 다 돌린다. 값은 최종보스 천(`PF_Enemy_FinalBoss`)에 맞췄다.

| 항목 | 값 |
|---|---|
| 종류 / 칠하기 | MeshCloth / `Texture_Fixed_Move` (UV0, `T_..._ClothPaint`) |
| 줄이기 | simple 0.03, shape 0.035 (최종보스와 같음) |
| 중력 / 감쇠 / 입자 반지름 | 6 (최종보스 치마 5·소매 7의 중간) / 0.15 / 0.02 |
| 충돌 | Point, 캡슐 5개: `MC_Col_Thigh_L/R`(반지름 0.085→0.07), `MC_Col_Calf_L/R`(0.065→0.05), `MC_Col_Torso`(0.15, spine_02~spine_04). 모델 단위, 뼈 방향 Y |
| 갱신 | AnimatorLinkage |

칠하기 규칙 (모델 좌표, 배율 전, 정점의 주 뼈 기준):
- **한삼:** 주 뼈가 팔(upperarm·lowerarm·hand)이고 |x| > 0.30 — y ≥ 1.34이고 |x| > 0.40이면 고정(아래팔 소매 띠), y < 1.34면 움직임. 고정 2,490 / 움직임 13,573 정점.
- **치마:** 팔이 아니고 |x| < 0.33 — 허리띠(y 0.80~0.95, 중심에서 0.10m 이상) 고정, 겉 치마(y 0.12~0.80, 중심에서 0.15m 이상) 움직임. 치마 안쪽 다리(중심에서 0.04~0.12m)와 발은 무시. 고정 1,897 / 움직임 15,390 정점.
- 정점 UV 위치에서 다시 읽어 맞는지 확인: 57,592개 중 3개만 다름(UV 이음매 겹침).

## 5. 전·후
| 항목 (프리팹 모델, 에디터 에셋 기준) | 이전 Killer Doll | 지금 여령 |
|---|---|---|
| SkinnedMeshRenderer | 3 | 1 |
| 삼각형 | 31,220 | 63,923 (보스 예산 5~8만 안) |
| 정점 | 17,625 | 57,592 |
| 모델 아래 Transform | 154 | 32 (뼈 23 + 콜라이더 5 + 천 1 등) |
| 스킨 뼈 (렌더러 합) | 77 | 23 |
| 머티리얼 | 3 | 1 |
| 천 시뮬레이션 | 없음 | MeshCloth 1개 (줄인 뒤 입자 수는 Play에서만 보임 — NOT RUN) |

프레임 비용(스키닝·천)은 Play Mode 측정이 필요해 NOT RUN.

## 6. 테스트 변경
모델이 메시 하나로 바뀌어 이름으로 메시를 찾던 검사 3개를 "머리 뼈를 쓰는 렌더러"로 찾게 바꿨다. 검사 내용(머리·팔 거리, 얼굴 폭, 얼굴 조명 레이어)은 그대로다.
- `Tests/EditMode/BossIntroBeatTests.cs` `MiniBoss01Snaps_HeadDoesNotSinkIntoArms`
- `Tests/EditMode/EnemyCueAnchorTests.cs` `MiniBoss01Mask_SizeAndPlace_FitFace`
- `Tests/EditMode/MiniBoss01RevealTests.cs` `MiniBoss01FaceKeyLight_OnlyDuringIntro_NoShadows_FollowsHead`

## 7. 검증 (2026-12-03)
- 콘솔 Error 0 (작업 중 Unity 내부 "PlayerLoop internal function has been called recursively" 1건이 한 번 떴고, 다시 확인했을 때는 0).
- EditMode: 작업 전 908/909 → 작업 뒤 906/909. 실패 3건:
  - `FinalBossDataTests.ActionClips_StayNearGround` — 작업 전부터 실패(최종보스, 무관).
  - `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace` — 새 얼굴 앞면 폭 0.301m, 임시 가면(`PF_FX_Temp_Mask`) 폭 0.226m(25% 작음). **개발자 결정 필요** (§8).
  - `BossRulesTests.MiniBoss01Data_MultiHitAttacks_HitWindowsMatchClipSwings` — `MB1_P01` 3타 피해 순간과 손 휘두름 꼭짓점 차이 0.1215초(허용 0.12초). 팔 길이가 달라진 리타겟 결과. **개발자 결정 필요** (§8).
- 편집 모드 캡처(임시 인스턴스, 씬 더티 없음): 대기·걷기·공격·뒤틀림·춤 자세가 새 모델에서 나온다. 편집 모드에서는 천이 돌지 않아 한삼이 팔 옆으로 뻣뻣하게 뻗어 보인다.
- **Play NOT RUN:** 한삼·치마 천 움직임(늘어짐, 다리·몸 관통), 줄인 입자 수와 프레임 비용, 걷기 미끄러짐, 가면 위치, 2인.

## 8. 남은 결정·위험
1. 임시 가면: 새 얼굴에 맞게 키울지(×1.33), 원화 얼굴을 살리려 가면을 뺄지.
2. `MB1_P01` 3타 타이밍: 데이터(준비·간격 시간)를 0.002초 옮길지, 검사 허용을 넓힐지. 기획 수치라 임의로 바꾸지 않았다.
   → [2026-12-03 해결, 개발자 "3타 0.01초 당기기" · "2타도 당겨"] `HitStartTimes` 0.4 / 0.83 / 0.98 → **0.4 / 0.82 / 0.97**, `Recovery` 0.537 → **0.547**(전체 1.667초 유지). 판정 중심 ↔ 손 휘두름: 2타 0.895 ↔ 0.900, 3타 1.045 ↔ 0.934(0.111초, 허용 0.12). 2타만 당기지 않으면 2타 판정(0.15초)과 겹쳐 `NoOverlap` 검사 FAIL. EditMode 910/912(남은 FAIL = 가면 크기 §8-1, 최종보스). Play NOT RUN.
   → [2026-12-04 정정] 위 해결은 잘못이었다: 3타가 2타 손 휘두름(0.934)에 짝지어져 검사만 통과했다. P01은 발차기 공격이라 손이 아니라 발로 재야 한다(개발자 발견). 판정 시각·부위는 §5.37·DEC-131로 다시 맞췄다.
3. 한삼·치마가 컴포넌트 하나라 중력·감쇠를 따로 못 준다. 따로 조정이 필요하면 FBX를 한삼·치마·몸 렌더러로 나눠야 한다(Blender 작업).
4. LOD1·LOD2 없음(보스 예산 표는 LOD 권장). 요청 시 만든다.
5. 라이선스: 힉스필드 결과물 PRIVATE 옵션 없음 → "미확인" ([AI_Asset_Sources.md](../../Art/AI_Asset_Sources.md)).
6. (§8-3 해결, §9) 치마·한삼을 렌더러로 나눴다.

## 9. 치마·한삼 분리와 천 값 조정 (2026-12-03, DEC-129)
**목적:** 치마는 무겁게 처지고 걸음·회전에 따라 좌우로 흔들리게, 한삼은 가벼운 비단처럼 팔을 늦게 따라오다 처지게 한다. 끝부분은 뿌리보다 자유롭게 움직인다. 형태·색·길이·실루엣은 바꾸지 않고, 과한 펄럭임과 고무처럼 늘어나는 움직임은 막는다.

### 9.1 Blender 분리 (저장소 밖 `ProjectEXO_BlenderWork\Yeoryeong\`)
- 원본 백업: `backup_before_clothsplit\` (`.blend`, FBX, FBX `.meta`, 프리팹).
- 나누는 규칙: 칠하기 텍스처에서 정점이 고정·움직임으로 칠해졌는지 읽고, 그런 정점이 하나라도 있는 면을 천으로 보낸다. 정점의 주 뼈가 팔(clavicle·upperarm·lowerarm·hand)이면 한삼, 아니면 치마다. 치마·한삼이 섞인 면은 0개였다.
- 결과: 몸 24,718 / 치마 19,959 / 한삼 19,246 삼각형 (합 63,923, 원본과 같음). 경계 정점 551개가 렌더러 사이에 복제됐다. 이 정점들은 고정이거나 무시(검정)라서 몸과 똑같이 스키닝되므로 틈이 생기지 않는다.
- 노멀: 원본 커스텀 노멀을 그대로 가져갔다(모든 코너에서 원본과 내적 ≥ 0.99995).
- 내보내기: 작업 파일 `SK_MiniBoss01_Yeoryeong_ClothSplit.blend`. 원본 FBX는 뼈대·메시가 수직축으로 180° 돌아간 상태로 내보내져 있었다. 그래서 같은 결과가 나오도록 리그를 Z 180°로 돌려 적용한 뒤, 단위 `FBX_SCALE_UNITS`, 리프 뼈 없음, 애니메이션 없음으로 내보냈다. 열려 있던 Blender 세션(저장 안 한 포즈 변경 포함)은 원래대로 되돌려 두었다.
- Unity 확인: 뼈 23개의 로컬 위치·회전이 교체 전과 같다. 몸 렌더러 fileID(`5782886685847017367`)가 그대로라 프리팹 덮어쓰기값(레이어·머티리얼·범위)도 유지된다. 세 렌더러를 합친 범위도 교체 전과 같다. FBX Read/Write를 켰다(빌드에서 MeshCloth가 메시를 읽는 데 필요, 최종보스와 같음).

### 9.2 프리팹 (`PF_Enemy_MiniBoss01`)
- 새 렌더러 2개: 몸과 같은 머티리얼, 렌더링 레이어 129, 그림자, 프로브 설정을 썼다. 화면 범위는 `SkinnedBoundsTool.Fit`(반 길이 1.87)으로 맞췄다.
- `Cloth_HansamSkirt` → `Cloth_Skirt`(소스 = 치마 렌더러). `Cloth_Hansam`을 새로 만들었다(기존 설정 복사, 소스 = 한삼 렌더러). 두 천의 MC2 초기화 캐시는 프리팹 모드에서 만들어 저장했다(`HasData` 둘 다 true).
- `EnemyWeakPoint.GlowTargets`는 몸 렌더러 1개 그대로다(DEC-115: 천 렌더러는 빼므로 치마·한삼은 이제 빛나지 않는다).

### 9.3 값 (커브 = 고정점 0 → 끝 1에서 값에 곱하는 배율)
| 항목 | 이전(공용) | 치마 | 한삼 |
|---|---|---|---|
| 중력 | 6 | 9 | 6.5 |
| 감쇠 | 0.15 | 0.12, 커브 1→0.7 | 0.08, 커브 1→0.6 |
| 모양 복원 강도 | 0.2, 커브 1→0.2 | 0.15, 커브 1→0.15 | 0.08, 커브 1→0.1 |
| 삼각형 굽힘 강도 | 1.0 | 0.8 | 0.6 |
| 깊이 관성 | 0 | 0.2 | 0.4 |
| 이동 관성 완화 | 0.4 | 0.5 | 0.7 |
| 길이 유지 / 압축 / 속도 감쇠 / 입자 속도 상한 | 1 / 0.4 / 0.8 / 4 | 그대로 | 그대로 |
| 꺾임 제한 | 끔 | 끔 | 끔 (Play로 펄럭임이 과하면 70°로 켤 후보) |

### 9.4 테스트
- 새 검사 `Tests/EditMode/MiniBoss01ClothTests.cs` `ClothParts_SkirtAndHansamSeparate_ReadableAndNotGlowing`: 천 2개가 각각 렌더러 1개를 쓰는지, 메시·칠하기 맵이 읽히는지, 콜라이더가 있는지, 치마 중력이 한삼보다 큰지, 발광 대상에 천이 없는지 본다.
- 머리 근처 메시를 쓰는 기존 검사 3개(§6)는 고치지 않았다. 세 렌더러 모두 뼈 23개를 다 가지고 있어 "머리 뼈를 쓰는 렌더러"에 한삼도 계속 들어가기 때문이다.

### 9.5 비용
| 항목 | 이전 | 지금 |
|---|---|---|
| SkinnedMeshRenderer | 1 | 3 (머티리얼 같음) |
| 정점 (Unity) | 57,592 | 58,143 (몸 24,157 · 치마 17,721 · 한삼 16,265) |
| MeshCloth | 1 | 2 (움직이는 정점 수는 같음) |
프레임 비용(스키닝·천)은 Play Mode 측정이 필요해 NOT RUN.

### 9.6 검증
- 컴파일·콘솔 Error 0.
- EditMode: 907/910. 새 `MiniBoss01ClothTests` 통과. 실패 3건은 작업 전과 같다(§7: 가면 크기·`MB1_P01` 3타 결정 대기, 최종보스 클립).
- 1인 Play PASS (2026-12-03): 개발자가 직접 보고 "괜찮아보임". AI는 개발자가 켠 Play에서 확인했다. 천 2개 모두 Success·Running, 콘솔 Error 0. 춤(PreFight) 중 앞·옆 캡처에서 치마가 처지고, 한삼이 팔 뒤로 늦게 따라오며, 경계 틈은 보이지 않았다.
- 체크인 cs:112.
- 아직 못 본 항목: 걷기·회전 후 치마가 늦게 따라와 좌우로 흔들리다 가라앉는지 / 공격 휘두르기에서 한삼이 팔을 늦게 따라가고 끝이 더 자유로운지 / 멈춘 뒤 잠깐 흔들리다 가라앉는지 / 고무처럼 늘어나거나 물결처럼 출렁이지 않는지 / 다리·몸 관통 / 몸과 천 경계에 틈이나 음영 선이 없는지 / 약점 발광이 몸에만 나오는지 / 2인에서 두 피어 모두 천이 움직이는지.
