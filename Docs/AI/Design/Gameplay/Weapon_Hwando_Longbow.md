# 금군 환도 · 주인공 나무 장궁 — 무기 메시

상태: implemented (2026-12-04). **Play NOT RUN**. 결정: DEC-138 (장궁), DEC-100 (제작 경로·옵션), DEC-135 (금군 모델).

## 목적
- 금군(`PF_Enemy_Mob01`) 오른손에 환도 메시를 쥐여 준다. 지금까지는 칼 궤적만 있고 칼이 보이지 않았다.
- 주인공 활을 나무 장궁으로 만든다. 기존 아처 활처럼 시위를 당기면 날개가 휘어야 하고, 코드·클립 수정 없이 바꿔 끼울 수 있어야 한다.

## 제작 경로 (VARCO 3D, 플로우 `09c5103c…`, license PRIVATE)
| 무기 | 이미지 | 3D | 옵션 |
|---|---|---|---|
| 환도 | GenerateImage `b87dfd1d…` (16:9, 옆에서 본 가로 칼) | Generate3D `74becf09…` (task `b4f305b7…`) | tri 6000, 텍스처 1024, PBR, tPose 0 |
| 장궁 | GenerateImage `1d31f291…` (옆에서 본 휜 활) → EditImage `fa04b167…`(nano-banana-2, "곧은 활대, 정면") | Generate3D `c31bc060…` (task `ee90fe6d…`) | 같음 |

- **옆에서 본 휜 활은 3D가 깨진다.** 첫 장궁(Generate3D `16498d3a…`)은 정면은 멀쩡하지만 옆에서 보면 손잡이가 옆으로 튀어나오고 두 날개가 다른 깊이로 갈라졌다. 곧은 활대를 정면에서 본 이미지로 다시 만들고, 휨은 Blender에서 넣었다.
- 텍스트 이미지 생성이 서버에서 세 번 실패(502 포함)해 편집 노드로 돌렸다. 버린 노드: `ccc1f594…`(곧은 활 텍스트 → 결과는 나왔으나 안 씀), `a49039ef…`(실행 안 됨), `16498d3a…`(깨진 활).
- Blender 스크립트 `process_weapons.py`(저장소 밖 `C:\Users\User\Downloads\workspace\unity\ArtSource\Weapons\scripts\`): 크기·피벗·방향, 텍스처 1K, ORM→MASK(R 금속, G AO, A 매끄러움), FBX.

## 환도
| 항목 | 내용 |
|---|---|
| 메시 | `SM_Sword_Hwando` 6,000 tri, 전체 0.75m (날 0.57m, 코등이에서 손잡이 가운데까지 0.09m). 붉은 끈 고리가 자루 끝에 달림 |
| 축 | 피벗 = 손잡이 가운데, 날 +Y, 날 선(볼록한 쪽) -Z, 칼등 +Z |
| 붙인 곳 | `SK_Mob01/…/RightHand/Prop_Hwando` (빈 Transform) 아래 FBX 인스턴스, 재질 `M_Sword_Hwando` (국무 부채 재질 복사 + 텍스처 교체) |
| 손 위치 | 국무 부채와 같은 방식: 손목에서 팔 방향으로 0.08m. 회전은 T포즈에서 날이 엄지 쪽(앞 +Z), 날 선이 손가락 마디 쪽(팔 바깥)으로 계산 |

- 확인: 지금 쓰는 클립(영웅 쌍검 클립)을 에디터에서 샘플링해 보면 대기에서 날이 앞위로 서고, 콤보에서 아래·앞으로 휘두른다. 몸을 뚫는 방향은 아니었다. 화면 확인은 안 했다.
- 칼 궤적 `WeaponTrace`는 바꾸지 않았다(`BladeBase` = RightHand, 방향 = 팔뚝→손, 길이 1.1m, `BladeTip` 없음). 궤적이 칼날이 아니라 팔 연장선을 따른다. 칼날에 맞추려면 `BladeTip`을 `Prop_Hwando` 아래 끝점으로 주는 방법이 있다(판정이 바뀌므로 개발자 결정).

## 나무 장궁
| 항목 | 내용 |
|---|---|
| 프리팹 | `Assets/Prefabs/Weapons/PF_Weapon_Bow_Longbow.prefab` = `PF_Weapon_Bow_Archer` **베리언트** |
| 덮은 값 | `SK_Bow` 메시 `SK_Bow_Longbow`·본 7개·재질 `M_Bow_Longbow`, 날개 본 휴지 회전 `Bone013/017` z 5°, `Bone014·015/018·019` z 10° (아처 활 5°, 25°, 20°) |
| 메시 | `Assets/Art/Weapons/Bow/Models/SK_Bow_Longbow.asset` (6,000 tri, 4,303 정점). 원본 `SM_Bow_Longbow.fbx`(휜 상태, 프리팹 공간 좌표)에서 Unity로 만든 스킨 메시 |
| 크기 | 끝-끝 1.72m (아처 활 휴지 1.55m), 손잡이 두께 약 4.4cm, 끝은 손잡이보다 14.5cm 앞(시위 쪽) |
| 스킨 | 본 `Bow_Root`(손잡이), 위 `Bone013→014→015`, 아래 `Bone017→018→019`. 높이(y)로 구간을 나누고 마디마다 ±3cm 섞음. 바인드포즈 = 베리언트 휴지 자세 |
| 시위 | 그대로 `LineRenderer`, 마커 `StringTop`·`StringBottom`. 메시 끝과 마커 거리 3mm 이하 |

### 바꾸지 않아도 되는 이유
아처 클립 67개가 활 본의 위치·회전·크기를 매 프레임 쓴다. 그러나 `BowRig`가 Animator 뒤에 ① `Bow_Root` 크기를 `VisualScale`(0.6)로, ② 날개 회전을 프리팹 휴지값으로(`bIgnoreClipLimbBend`) 되돌린 뒤 시위 당김만큼 굽힌다. 그래서 휴지 회전을 덮은 베리언트는 클립·코드 그대로 장궁 모양을 유지한다. 본 위치는 클립이 덮으므로 바꾸지 않았다(메시를 기존 본 위치에 맞춤).

### 다시 만들기
1. `process_weapons.py`의 `BOW_PATH`는 위 휴지 회전에서 잰 본 마디·마커 위치(프리팹 공간 y, z)다. 회전을 바꾸면 Unity에서 다시 재서 고친다.
2. Blender: `blender -b -P process_weapons.py -- - <longbow.glb> <out> <blend>` → FBX·텍스처를 `Assets/Art/Weapons/Bow/`로 복사
3. Unity: `build_longbow_unity.cs.txt` 본문을 MCP `execute_code`로 실행 → 스킨 메시·베리언트 갱신

## 무사 활 (2026-12-04, 개발자 지시 "플레이어 활을 무사활로 교체")
| 항목 | 내용 |
|---|---|
| 프리팹 | `Assets/Prefabs/Weapons/PF_Weapon_Bow_Musa.prefab` = `PF_Weapon_Bow_Archer` **베리언트** |
| 메시 | `Assets/Art/Weapons/Bow/Models/SK_Bow_Musa.fbx` 안의 `Bow_Musa` (기획 제작, 2,212 tri, 1,483 정점). FBX에 스킨이 들어 있다: 본 7개 이름·위치·휴지 회전이 아처 활과 같고, 바인드포즈 = FBX 휴지 자세(`Bow_Root` 크기 1) |
| 덮은 값 | `SK_Bow` 메시·본 7개·재질 `M_Bow_Musa`, `StringTop`·`StringBottom` 로컬 위치(FBX 값). 날개 휴지 회전은 아처 활과 같아 덮지 않았다. 경계 상자는 아처 활 값(1.5m 정육면체) 유지 — 당길 때 날개가 휘어도 잘리지 않게 |
| 크기 | 끝-끝 1.59m (프리팹 `Bow_Root` 크기 0.6 적용 뒤) |
| 시위 | 마커는 활 끝보다 약 2cm 안쪽의 시위 홈에 있다(메시와 4.5mm·7.4mm) |
| 재질 | `M_Bow_Musa.mat` = `M_Bow_Longbow` 복사 + 텍스처 3장 교체. `T_Bow_Musa_N` 가져오기를 노멀맵으로, `T_Bow_Musa_MASK`를 sRGB 끔으로 고침(장궁 텍스처와 같은 설정) |

시작 때 지급되는 활은 `PF_Player`의 활 칸 프리팹이 손에 붙는다(줍기 없음). 그래서 그 칸 하나만 바꿨다. `DA_Item_Bow.DropPrefab`(`PF_Item_Bow`, 안은 장궁)은 그대로다.

## 쓰는 곳 (2026-12-04 무사 활로 교체 — 그 전에 같은 날 장궁으로 교체, 개발자 지시 "장궁으로 교체")
- `PF_Player` `PlayerEquipment.Slots[1].Prefab` → `PF_Weapon_Bow_Musa` (이 필드만 바꿈. 그 전 값 `PF_Weapon_Bow_Longbow`)
- (장궁 교체 때, 지금도 유지) `PF_Item_Bow` 안의 활 인스턴스를 `ReplacePrefabAssetOfPrefabInstance`로 장궁 베리언트로 교체(이름 `PF_Weapon_Bow_Longbow`, 기울기 25° 오버라이드 유지)
- `PF_Weapon_Bow_Archer`는 남겨 둔다(장궁 베리언트의 원본). 되돌리려면 위 두 참조만 아처 활로 바꾼다.
- `WeaponTrailTests.PlayerBowArrow_HasRegisteredTrailsWeakerThanSword`가 읽는 활을 무사 활로 바꿈(화살은 아처 활에서 물려받은 같은 것)

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Art/Weapons/Sword/Models/SM_Sword_Hwando.fbx`, `Textures/T_Sword_Hwando_BC·N·MASK.png`, `Materials/M_Sword_Hwando.mat` | 신규 |
| `Assets/Art/Weapons/Bow/Models/SM_Bow_Longbow.fbx`, `Models/SK_Bow_Longbow.asset`, `Textures/T_Bow_Longbow_BC·N·MASK.png`, `Materials/M_Bow_Longbow.mat` | 신규 |
| `Assets/Prefabs/Weapons/PF_Weapon_Bow_Longbow.prefab` | 신규 베리언트 |
| `Assets/Prefabs/PF_Enemy_Mob01.prefab` | `RightHand/Prop_Hwando` 추가 (MC2 캐시 유지 확인) |
| `Assets/Tests/EditMode/WeaponArtTests.cs` | 신규 2개 |
| `Assets/Prefabs/PF_Player.prefab`, `Assets/Prefabs/Items/PF_Item_Bow.prefab` | 활을 장궁으로 교체 |
| `Assets/Tests/EditMode/WeaponTrailTests.cs:40` | 읽는 활 경로를 장궁으로, 다시 무사 활로 |
| `Assets/Prefabs/Weapons/PF_Weapon_Bow_Musa.prefab`, `Assets/Art/Weapons/Bow/Materials/M_Bow_Musa.mat` | 신규 (무사 활) |
| `Assets/Art/Weapons/Bow/Textures/T_Bow_Musa_N.png.meta`, `T_Bow_Musa_MASK.png.meta` | 가져오기 설정: 노멀맵 / sRGB 끔 |
| `Assets/Prefabs/PF_Player.prefab:428` | 활 칸을 무사 활로 |
| `Assets/Tests/EditMode/WeaponArtTests.cs` | `MusaBow_PlayerBowSlot_UsesSkinnedMusaMeshReachingStringAnchors` 추가 |

## 검증 (2026-12-04)
| 항목 | 결과 |
|---|---|
| 장궁 휴지 자세 스킨 | PASS 굽기(BakeMesh) 결과가 원본과 차이 0 |
| 장궁 최대 당김(날개당 40°) | PASS 메시 끝이 마커를 따라감(3mm 안) |
| 베리언트 오버라이드 | PASS 메시·본·재질·날개 회전만 |
| 깨진 참조 (`PF_Weapon_Bow_Longbow`, `PF_Enemy_Mob01`) | PASS 0 |
| 금군 MC2 캐시 (`Prop_Hwando` 추가 뒤) | PASS 두 개 모두 있음 |
| EditMode 전체 | 942/943. 실패 1건 `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`는 미니보스 1 가면 검사로 이번 변경과 무관(이전부터 실패) |
| `WeaponArtTests` 2개, `Mob01ArtTests` 2개 | PASS |
| 콘솔 Error | 전체 EditMode 실행마다 `Destroy may not be called from edit mode!` 4건(이전부터, 출처 미확정). 그 밖 0 |
| 손에 쥔 모양·휘두름·활 당김 화면 | NOT RUN (Play 필요) |
| 장궁 교체 뒤 깨진 참조 (`PF_Player`, `PF_Item_Bow`) | PASS 0, 아처 활 참조 0 |
| 장궁 교체 뒤 EditMode | 942/943 (첫 시도는 에디터가 Play Mode여서 BLOCKED, 끝난 뒤 다시 실행). 실패 1건은 위와 같은 미니보스 1 가면 검사. `WeaponTrailTests`·`WeaponArtTests` PASS |

| 무사 활 휴지 자세 스킨 | PASS 프리팹에서 구운 메시 = FBX 스킨(같은 루트 크기) 차이 0.01mm |
| 무사 활 날개당 40° 굽힘 | PASS 시위 마커가 메시를 따라감(끝 정점과 2.5~2.7cm, 휴지 3.7~3.8cm — 마커가 시위 홈이라 생기는 일정한 거리) |
| 무사 활 깨진 참조 | PASS 0 |
| 무사 활 `WeaponArtTests`·`WeaponTrailTests` | PASS 5/5 (첫 시도는 에디터가 Play Mode여서 BLOCKED). EditMode 전체 962/963, 실패 1건은 이전부터 있던 미니보스 1 가면 검사 |
| 무사 활 손에 쥔 모양·당김 화면 | NOT RUN (Play 필요) |

### Play 체크리스트
1. 금군 대기·정찰·공격에서 환도가 손에 붙어 있고 날이 몸을 뚫지 않는다. 어긋나면 `Prop_Hwando` 로컬 회전만 고친다.
2. 금군 칼 궤적(디버그)과 칼날이 얼마나 어긋나는지 본다.
3. 활을 들고 대기·조준·충전·발사에서 왼손이 손잡이를 쥐고, 시위가 활 끝에 붙고, 당길수록 날개가 휜다.
4. 장궁이 길어져(1.55 → 1.72m) 달리기·구르기에서 땅이나 몸을 뚫는지 본다. 뚫으면 `BowRig.VisualScale`을 줄인다.

## 남은 위험
- 손가락 뼈가 없어 금군 손이 펴진 채 칼을 든다(Enemy_Mob01_Model.md).
- 환도 칼날 끝 쪽에 붉은 끈 무늬가 번져 있다(생성 텍스처). 멀리서는 피처럼 보인다.
- 장궁 손잡이 위치(z -0.09)는 아처 활 손잡이 뒷면(z -0.09~-0.17)에 맞춘 값이다. 왼손이 손잡이에서 뜨면 `BOW_PATH` 손잡이 점을 고쳐 다시 만든다.
- 장궁 휨은 본 3개 마디에서 꺾이는 강체 스킨이다. 많이 당기면 마디에서 살짝 각이 보일 수 있다.
- 장궁은 Art_Concept §4의 "각궁(확정)"을 바꾼 것이다(DEC-138). 화살·동개는 그대로다.

## 임시 아트 (DEC-101)
| 항목 | 지금 | 정식본 |
|---|---|---|
| 환도 | `SM_Sword_Hwando` (정식 후보) | Play 확인 후 확정 |
| 장궁 | `SK_Bow_Longbow` (정식 후보, 줍기·버리기 활에 적용) | Play 확인 후 확정 |
| 무사 활 | `SK_Bow_Musa` (기획 제작, 플레이어 활에 적용) | Play 확인 후 확정 |
