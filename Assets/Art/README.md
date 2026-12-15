# Art 폴더 안내

화수목토(ProjectEXO) 아트 에셋 폴더 규칙입니다.
Unity 6000.3 / URP 17.3 기준.

> 폴더 이동, 이름 변경은 반드시 **Unity 에디터 안에서** 하세요.
> 탐색기에서 옮기면 .meta(GUID)가 끊겨 참조가 깨집니다.

---

## 1. 큰 구조

정리 순서: **에셋 종류 → 대상 이름 → 파일 종류**

```
Assets/Art/
├─ Characters/      캐릭터 모델, 재질, 텍스처
│  └─ <이름>/ Models · Materials · Textures
├─ Animation/       애니메이션 클립, 애니메이터 (→ Animation/README.md)
│  └─ <리그 또는 캐릭터>/ Clips · Controllers · Masks
├─ Environment/     배경 (맵, 건물, 소품, 식생)
│  ├─ <맵 이름>/ _Blockout · Models · Materials · Textures · Prefabs · Scenes · Settings
│  └─ Shared/       여러 맵에서 같이 쓰는 배경 재질/텍스처 (*)
├─ VFX/             이펙트
│  ├─ Combat/       타격, 스킬, 보스 패턴
│  ├─ Blood/        피 튐 (프리팹 · Materials · Textures)
│  ├─ Environment/  꽃잎, 먼지, 불씨, 안개 파티클
│  ├─ UI/           UI 연출
│  └─ Shared/       공용 노이즈 텍스처, 플립북, 이펙트 셰이더
├─ Weapons/         무기
├─ Items/           줍는 아이템 드랍 모델 (<이름>/ Models · Materials · Textures) — 2026-11-27 장신구 패·주머니
├─ UI/              UI 아트
└─ Shared/          모든 분야 공용 (셰이더, 공용 재질, 노이즈) (*)
```

(*) 아직 만들지 않은 폴더입니다. 4번 Shared 규칙에 따라 두 곳 이상에서 실제로 쓰일 때 Unity 안에서 만듭니다.

- `Characters`, `Weapons`, `UI`는 기존 구조를 그대로 유지합니다.
- 캐릭터 폴더: `Hero`(주인공, 기존), `MiniBoss_01`, `MiniBoss_02`, `Mob_01`(잡몹).
  번호 이름은 임시이며, 이름이 정해지면 Unity 안에서 이름을 바꿉니다. 잡몹 종류가 늘면 `Mob_02`, `Mob_03`으로 추가합니다.
- 기존 `Archer`, `Mannequin`은 개발/테스트용으로 보이며 그대로 둡니다.
- 맨 위 `Materials/` 폴더는 기존 폴더입니다. 정리 여부는 팀 합의 후 결정합니다.

---

## 2. 이름 규칙

| 종류 | 접두어 | 예 |
|---|---|---|
| 스태틱 메쉬 (FBX) | `SM_` | `SM_Gyeonghoeru_Base` |
| 스켈레탈 메쉬 (FBX) | `SK_` | `SK_Player_Body` |
| 재질 | `M_` | `M_Stone_Bakseok` |
| 텍스처 | `T_` + 용도 접미어 | `T_Stone_Bakseok_BC` |
| 프리팹 | `PF_` | `PF_Lantern_Eave` |
| 씬 | `LV_` | `LV_ART_Gyeongbokgung` |
| 볼륨 프로필 | `VP_` | `VP_Z03_Gyeonghoeru` |
| 애니메이션 클립 | `A_` | `A_Player_Attack01` |
| 애니메이터 컨트롤러 | `AC_` | `AC_Player` |
| 오버라이드 컨트롤러 | `AOC_` | `AOC_Player_Sword` |
| 아바타 마스크 | `AM_` | `AM_Player_UpperBody` |
| 이펙트 프리팹 | `FX_` | `FX_Hit_Slash01` |
| 셰이더 / 셰이더 그래프 | `SH_` | `SH_Water_Pond` |

텍스처 접미어

| 접미어 | 내용 |
|---|---|
| `_BC` | Base Color (알베도) |
| `_N` | Normal |
| `_MASK` | 마스크 맵 (R 메탈, G AO, B 디테일, A 스무스니스) |
| `_E` | Emission |
| `_O` | Opacity / Alpha |

- 단어는 `_`로 구분하고 영어 PascalCase를 씁니다. 한글, 공백은 쓰지 않습니다.
- 변형은 끝에 두 자리 숫자를 붙입니다: `_01`, `_02`

---

## 3. 배경과 VFX 나누는 기준

| 경우 | 위치 |
|---|---|
| 움직이거나 파티클 시스템 / VFX Graph를 쓰는 것 | `VFX/` |
| 고정된 장식 모델 (흔들림 셰이더 정도는 포함) | `Environment/` |

예: 흩날리는 꽃잎은 `VFX/Environment/`, 물 위에 깔린 꽃잎 메쉬는 `Environment/<맵>/`

---

## 4. Shared 규칙

- 처음에는 각 분야 폴더 안에 둡니다.
- **두 곳 이상에서 실제로 쓰일 때만** `Shared/`로 옮깁니다.
- 옮길 때는 Unity 안에서 이동하고, 해당 README 변경 기록에 남깁니다.

---

## 5. 분야별 안내

- 애니메이션: `Animation/README.md`
- 경복궁 배경: `Environment/Gyeongbokgung/README.md`
- 강녕전 배경: `Environment/Gangnyeongjeon/` (인트로 침전 세트. 구조는 아래 변경 기록 참고)

---

## 변경 기록

| 날짜 | 내용 | 작성 |
|---|---|---|
| 2026-11-06 | 최초 작성 (Animation, Environment, VFX, Shared 추가) | 레벨 아트 |
| 2026-11-06 | 실제와 맞춤: 씬 이름 예시 `LV_ART_Gyeongbokgung`, 아직 없는 `Shared/`·`Environment/Shared/` 표시 | 레벨 아트 |
| 2026-11-20 | `VFX/Blood/` 추가: 피 이펙트를 `VFX/Combat/`에서 분리 (다른 이펙트와 공유 파일 없음, GUID 유지) | 아트 |
| 2026-12-04 | 플레이어(무사) 모델 추가: `Characters/Hero/Models/SK_Hero_Musa.fbx`(몸, 옷, 끈, 방울, 리그 73본), `Weapons/Sword/Models/SM_Sword_Musa.fbx`, `Weapons/Bow/Models/SK_Bow_Musa.fbx`(Archer 활과 같은 본 7개), `Weapons/Bow/Models/SM_Quiver_Musa.fbx`. 텍스처는 각 폴더 `Textures/`. 재질(.mat)은 아직 만들지 않음 | 기획 (AI 작업) |
| 2026-12-04 | 무사 활 재질 `Weapons/Bow/Materials/M_Bow_Musa.mat` 추가, `T_Bow_Musa_N`을 노멀맵·`T_Bow_Musa_MASK`를 sRGB 끔으로 가져오기 수정. 프리팹 `PF_Weapon_Bow_Musa`(아처 활 베리언트)로 플레이어 활 교체 (`Docs/AI/Design/Gameplay/Weapon_Hwando_Longbow.md`) | 개발 (AI 작업) |
| 2026-12-04 | 플레이어(무사) 옷 색 변형 텍스처 9장 추가: `Characters/Hero/Textures/T_Hero_Musa_Clothes_{Red, Yellow, Brown, Green, BlueDark, RedDark, YellowDark, BrownDark, GreenDark}_BC.png`. 기본(파랑)은 `T_Hero_Musa_Clothes_BC.png`. 겉옷 색 영역만 바뀌고 UV 배치는 같음 | 기획 (AI 작업) |
| 2026-12-04 | 금군(잡몹) 모델 추가: `Characters/Mob_01/Models/SK_Mob01_Geumgun.fbx`(몸, 옷, 모자, 허리끈 실 2개, 리그 79본, 무기 소켓 본 `Weapon_R` 포함, 애니메이션 없음), `Weapons/Sword/Models/SM_Sword_Geumgun.fbx`(칼 + 자식 오브젝트 술). 텍스처는 각 폴더 `Textures/`의 `T_Mob01_Geumgun_*`, `T_Sword_Geumgun_*`, `T_SwordTassel_Geumgun_*`. 기존 `SK_Mob01.fbx`는 그대로 둠. 재질(.mat)은 아직 만들지 않음 | 기획 (AI 작업) |
| 2026-12-07 | 강녕전 에셋 정리: 임포트 폴더 `GangnyeongieonComplex`를 `Environment/Gangnyeongjeon/`으로 옮김. `Models/Architecture`(구 Mesh), `Models/Props`(구 GNJ_Prop), `Materials`, `Textures`, `Prefabs`, `Shaders`. 데모 씬은 `Assets/Scenes/LV_ART_Gangnyeongjeon.unity`로 옮기고 이름 변경. .meta를 함께 옮겨 GUID 유지. 재질(`MI_`), 프리팹(`SM_`) 이름은 원본 그대로 둠 | 기획 (AI 작업) |
| 2026-12-07 | 인트로(왕의 침전) 세트 배치: 상궁 `Characters/Sanggung/`(`Models/SK_Sanggung.fbx` Generic 리그, 클립 `A_Sanggung_KneelSitIdle`, 치마 블렌드셰이프 `Seated`, 재질 `M_Sanggung_Body`, `M_Sanggung_Clothes`, 텍스처 `T_Sanggung_*`), 컨트롤러 `Animation/Sanggung/Controllers/AC_Sanggung.controller`. `LV_ART_Gangnyeongjeon` 씬에 `IntroSet` 루트(상궁, 조명 4개, 포스트 볼륨, 카메라 `CAM_Intro_C05`, 이불 임시 상자) 추가, 기존 촛대 2개, 소반, 좌등, 화로 위치 이동. 배치 값은 `Environment/Gangnyeongjeon/Settings/DA_IntroSetLayout.json`, 실행은 메뉴 `ProjectEXO/Intro/강녕전 인트로 세트 배치`(`Assets/Editor/IntroSetBuilder.cs`). 강녕전 셰이더 `MI_EJD_AngleRafter01.shader`에 `_CLUSTER_LIGHT_LOOP` 키워드 추가(Forward+에서 점광원을 받게 함) | 기획 (AI 작업) |
| 2026-12-07 | 플레이어(무사) 인트로 무릎 꿇은 동작: `Characters/Hero/Models/SK_Hero_Musa.fbx`를 같은 모델에 클립 `A_Hero_Musa_KneelIdle`(4.76초 반복)과 블렌드셰이프 `Kneel`(옷, 허리끈, 고름)을 더해 덮어씀. 메시와 본 구성은 같음. 이전 파일은 `Claude outputs/SK_Hero_Musa_백업_2026-12-07.fbx.bak`. 재질 추가 `Characters/Hero/Materials/M_Hero_Musa_{Body, Clothes, Clothes_Red, Sash, Bell, BellHanger}.mat`, 컨트롤러 `Animation/Hero/Controllers/AC_Hero_Musa_IntroKneel.controller`. `_N` 4장을 노멀맵, `_MASK`를 sRGB 끔으로 설정. `LV_ART_Gangnyeongjeon` 씬 `IntroSet`에 `PC_Hyeong`(파랑), `PC_Au`(빨강) 배치 | 기획 (AI 작업) |
| 2026-12-07 | 위 무사 항목 정정: `SK_Hero_Musa.fbx`는 다시 T 자세, 애니메이션 없음으로 되돌리고 블렌드셰이프 `Kneel`만 추가된 상태(기본값 0). 무릎 꿇은 동작은 본만 들어 있는 `Animation/Hero/Clips/Intro/A_Hero_Musa_KneelIdle.fbx`(Generic, 계층 유지)로 분리. `AC_Hero_Musa_IntroKneel`은 이 클립을 참조 | 기획 (AI 작업) |
| 2026-12-08 | 외부 에셋 `Assets/TreesBundleB/` 정리: Z04에서 쓰는 oak 5종, bush 2종의 프리팹, 모델, 재질, 텍스처만 `Environment/Gyeongbokgung/`의 `Prefabs/Foliage`, `Models/Foliage`, `Materials/Z04`, `Textures/Z04`로 옮기고 README 이름 규칙(`PF_LV_Z04_Oak01` 등)으로 바꿈(.meta 함께 이동, GUID 유지). 나머지 TreesBundleB 폴더는 삭제. 출처는 경복궁 README 외부 에셋 표 | 기획 (AI 작업) |
| 2026-12-09 | 인트로 세트에 누워 있는 왕 배치: `Environment/Gangnyeongjeon/Models/Props/SM_GNJ_KingBedding01A.fbx`(왕, 베개, 이불, 요 한 덩어리, Quad 22,936면, 1.63 x 0.32 x 0.66 m, 피벗 바닥 중앙), 텍스처 `Textures/T_GNJ_KingBedding01_{BC, N, MASK}.png`, 재질 `Materials/M_GNJ_KingBedding01.mat`. `LV_ART_Gangnyeongjeon` 씬 `IntroSet/NPC_King_Lying`(-10.94, 2.73, -4.87, Y 90도, 머리가 병풍 쪽). 임시 상자 `PH_Bedding_*` 3개는 비활성. 배치 값은 `DA_IntroSetLayout.json`의 `king` | 기획 (AI 작업) |
| 2026-12-09 | 플레이어(무사) 오행 옷 색: `Characters/Hero/Textures/T_Hero_Musa_Clothes_TintMask.png`(옷 색 영역 마스크, sRGB 끔), 셰이더 `Shaders/Character/SH_CH_LitTintMask.shader`·`SH_CH_LitTintMaskInput.hlsl`(URP Lit 복사, 마스크 영역을 `_TintColor`로 물들임), 재질 `Characters/Hero/Materials/M_Hero_Musa_Clothes_Tint.mat`. 앉기 대기·앉아 걷기 상체 45° 숙인 클립 `Animation/Stealth/A_Hero_Crouch_Idle_Lean.anim`, `A_Hero_Crouch_Walk_Lean.anim`. `SK_Hero_Musa.fbx`를 Humanoid로, `A_Hero_Bell_Ring.fbx` Root Y를 Original로 (`Docs/AI/Design/Gameplay/Player_MusaModel.md`) | 개발 (AI 작업) |
| 2026-12-09 | 미니보스 2 굿판 소품: 오방기를 색마다 장대 1개로 다시 만듦 `Environment/Gyeongbokgung/{Models,Textures,Materials}/Props/ObangFlag/`, `Prefabs/Props/PF_ObangFlag.prefab` + 변형 `PF_ObangFlag_{Blue,Red,Yellow,White,Black}`. 지전·종이꽃 줄 `.../Props/JijeonLine/`, `Prefabs/Props/PF_JijeonLine.prefab`. 천 흔들림 셰이더 `Shaders/Environment/SH_ENV_ClothSway.shader`·`SH_ENV_ClothSwayInput.hlsl`(URP Lit 패스 재사용, 정점 색 R 가중치) (`Docs/AI/Design/Art/Prop_ObangFlag.md`, `Prop_JijeonLine.md`) | 기획 (AI 작업) |
| 2026-12-09 | 천 흔들림 셰이더 `Shaders/Environment/SH_ENV_ClothSway`에 천 투과광 `_Translucency` 추가(뒤에서 온 빛이 얇은 천을 비쳐 나옴, 발광 자리에 더함). 오방기 재질 5개 0.6, `M_JijeonLine` 0.7. 이어서 투과 각도 wrap `_TranslucencyWrap` 0.5 추가(재질 6개). 씬 `LV_Game_Gyeongbokgung` `MiniBoss02_Props/ObangBackLight` 점 조명(#FF8A3D, 세기 3, 범위 8, 그림자 없음) (`Docs/AI/Design/Art/Prop_ObangFlag.md`) | 기획 (AI 작업) |
| 2026-12-09 | 미니보스 2 굿판 소품 2종: 풍물 악기 더미 `Environment/Gyeongbokgung/{Models,Textures,Materials}/Props/PungmulPile/`, `Prefabs/Props/PF_PungmulPile`(1,920 삼각형, 박스 콜라이더), 처형 흔적 `.../Props/ExecutionTrace/`, `Prefabs/Props/PF_ExecutionTrace`(목칼·거적·새끼줄 360 삼각형, 콜라이더 없음). 텍스처 임포트 512 (`Docs/AI/Design/Art/Prop_PungmulPile.md`, `Prop_ExecutionTrace.md`) | 기획 (AI 작업) |
| 2026-12-10 | 앉은 채 죽은 왕 추가: `Characters/King/Models/SM_King_SeatedDead.fbx`(왕만, 의자 없음, 정적 메쉬, 리그 없음, 사각형 16,477 + 삼각형 154, 0.72 x 1.11 x 0.65 m, 피벗 발바닥 중앙), 텍스처 `Textures/T_King_SeatedDead_{BC, N, MASK}.png`(2048)와 얼굴용 `T_King_SeatedDead_Face_BC.png`(1024), 재질 `Materials/M_King_SeatedDead_Body.mat`, `M_King_SeatedDead_Face.mat`, 프리팹 `Prefabs/PF_King_SeatedDead.prefab`(콜라이더 없음). 재질과 프리팹은 `Assets/Editor/KingSeatedBuilder.cs`가 만듦(메뉴 `ProjectEXO/Characters/앉은 왕 프리팹 생성`). 캐릭터 폴더 `King` 신설 | 기획 (AI 작업) |
| 2026-12-12 | 누워 있는 왕 교체: `Environment/Gangnyeongjeon/Models/Props/SM_GNJ_KingBedding01A.fbx`를 얼굴 형태를 고친 모델로 덮어씀(Quad 22,936면과 크기, 피벗은 같음, 서브메쉬 2개: 0 몸, 1 얼굴 앞면). 텍스처 `T_GNJ_KingBedding01_{BC, N, MASK}.png`를 4096으로 교체(가져오기 최대 크기 4096), 얼굴용 `T_GNJ_KingBedding01_Face_BC.png`, `T_GNJ_KingBedding01_Face_N.png`(2048)와 재질 `Materials/M_GNJ_KingBedding01_Face.mat` 추가. `Assets/Editor/IntroSetBuilder.cs`의 정적 모델 배치에 얼굴 재질과 텍스처 최대 크기 항목 추가, `DA_IntroSetLayout.json`의 `king`에 값 추가, 미리보기 `king_side_close` 추가. 이전 파일은 `Claude outputs/KingBedding_교체전_백업_2026-12-12/` | 기획 (AI 작업) |
| 2026-12-12 | 누워 있는 왕 머리 고해상도: `SM_GNJ_KingBedding01A.fbx`의 서브메쉬 1을 얼굴 앞면에서 머리 전체(수염, 귀, 머리카락, 관 포함 6,655면)로 넓히고 UV를 새로 폄. `T_GNJ_KingBedding01_Face_BC.png`, `T_GNJ_KingBedding01_Face_N.png`를 머리 전체용 4096 텍스처로 덮어씀(파일 이름은 그대로, 가져오기 최대 크기 4096). `IntroSetBuilder.cs`가 얼굴 텍스처에도 최대 크기를 적용하게 고침. 이전 파일은 `Claude outputs/KingBedding_머리고해상도전_백업_2026-12-12/` | 기획 (AI 작업) |
| 2026-12-12 | 플레이어(무사) 얼굴 고해상도: `Characters/Hero/Textures/T_Hero_Musa_Body_{BC, N, MASK}.png`를 4096으로 교체(가져오기 최대 크기 4096). 몸은 왼쪽 아래 1/4에 기존 그대로, 머리와 목은 위쪽 절반에 새 UV. `Models/SK_Hero_Musa.fbx`는 몸 메쉬의 UV만 바뀜(메쉬, 본, 블렌드셰이프 `Kneel` 그대로). `T_Hero_Musa_Body_E.png`는 쓰지 않아 그대로 | 기획 (AI 작업) |
| 2026-12-13 | 누워 있는 왕 목 경계 수정(텍스처만, 모델 그대로): `T_GNJ_KingBedding01_BC.png`, `_MASK.png`(2048)의 목 피부를 머리 피부 톤에 맞추고, `T_GNJ_KingBedding01_Face_BC.png`, `_Face_N.png`(4096)의 목 쪽 옛 텍스처 부분을 같은 톤으로 맞춤. 인트로 세트 프리팹 `Prefabs/Intro/PF_Intro_Chimjeon.prefab`의 왕 재질 1번 칸에 `M_GNJ_KingBedding01_Face` 연결 추가(게임 흐름에서 머리 텍스처가 빠지던 문제). `DA_IntroSetLayout.json` 미리보기에 `king_neck` 추가. 이전 파일은 `Claude outputs/KingBedding_목경계수정전_백업_2026-12-13/`, `PF_Intro_Chimjeon_백업_2026-12-13.prefab.bak` | 기획 (AI 작업) |
| 2026-12-15 | Z01 광화문 마당 프롭 교체: 블록아웃 `SM_BO_Z01` 안의 창(`Z01_Spears_1~3`, `_Tips`), 목책(`Z01_Palisade_1~4`), 깃발(`Z01_Banner_1~4_Cloth`, `_Pole`), 바닥 흩뿌리기(`Z01_Scatter`)를 VARCO 3D로 다시 만든 에셋으로 바꿈. 모델 `Environment/Gyeongbokgung/Models/Props/Z01/SM_LV_Z01_{Spear_01~03, Palisade_01~04, BannerCloth, BannerPole, Scatter}.fbx`, 텍스처 `Textures/Z01/T_LV_Z01_*_{BC, N, MASK}.png`, 재질 `Materials/Z01/M_LV_Z01_*.mat`, 프리팹 `Prefabs/Props/PF_LV_Z01_*.prefab`. 배치 값은 `Settings/DA_Z01PropLayout.json`, 실행은 메뉴 `ProjectEXO/Environment/Z01 프롭 교체 (에셋 생성 + 씬 배치)`(`Assets/Editor/Z01PropReplaceBuilder.cs`). 상세는 경복궁 README 변경 기록 | 기획 (AI 작업) |
