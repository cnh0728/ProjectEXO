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
