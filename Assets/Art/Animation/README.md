# Animation 폴더 안내

전체 규칙은 `Assets/Art/README.md`를 따릅니다.

---

## 1. 구조

```
Animation/
├─ <리그 또는 캐릭터>/      예: Hero, MiniBoss_01, MiniBoss_02, Mob_01
│  ├─ Clips/         애니메이션 클립, 애니메이션 FBX
│  ├─ Controllers/   애니메이터 컨트롤러, 오버라이드 컨트롤러
│  └─ Masks/         아바타 마스크
└─ Shared/           여러 리그가 같이 쓰는 클립 (공용 휴머노이드 모션 등)
```

- **같은 리그를 여러 캐릭터가 쓰면** 리그 이름으로 폴더를 만듭니다 (예: `Humanoid/`).
- **한 캐릭터만 쓰는 애니메이션이면** 캐릭터 이름으로 만듭니다 (예: `MiniBoss_01/`).
- 캐릭터 모델(메쉬, 재질, 텍스처)은 `Characters/<이름>/`에 둡니다. 이 폴더에는 움직임 데이터만 둡니다.

---

## 2. 이름 규칙

| 종류 | 형식 | 예 |
|---|---|---|
| 클립 / 애니메이션 FBX | `A_<대상>_<동작>_<번호>` | `A_Player_Attack_01` |
| 애니메이터 컨트롤러 | `AC_<대상>` | `AC_Player` |
| 오버라이드 컨트롤러 | `AOC_<대상>_<변형>` | `AOC_Player_Sword` |
| 아바타 마스크 | `AM_<대상>_<부위>` | `AM_Player_UpperBody` |

동작 이름 예: `Idle`, `Walk`, `Run`, `Dodge`, `Attack`, `Hit`, `Death`, `Revive`

- 루프 클립은 끝에 `_Loop`를 붙입니다: `A_Player_Idle_Loop`
- 2인 협동 연출용(동기화 모션)은 `_Coop`를 붙입니다: `A_Player_Revive_Coop`

---

## 3. 임포트 기준

- FBX 하나에 동작 하나를 기본으로 합니다.
- 휴머노이드는 Rig → Animation Type `Humanoid`, 같은 리그는 같은 Avatar를 씁니다.
- 루트 모션 사용 여부는 개발 쪽과 맞춘 뒤 이 문서에 적습니다.

---

## 변경 기록

| 날짜 | 내용 | 작성 |
|---|---|---|
| 2026-11-06 | 최초 작성 | 레벨 아트 |
| 2026-11-17 | 언리얼 애니메이션 세트 배치: `Hero/Clips/DualBlade`·`Hero/Clips/Archer`(플레이어), `Mob_01/Clips/Sword`(금군), `Hero/Masks/AM_Archer_WithProps`. 세트별 하위 폴더 안에 `<분류>/`(Attack·Locomotion 등)와 공용 아바타 `AV_<세트>_Humanoid`. 파일 이름은 기존 `A_Hero_<세트>_<동작>` 유지(게임 연결 보호) | 아트 (AI 작업) |
