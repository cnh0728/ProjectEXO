# 경복궁 (Gyeongbokgung) 배경

레벨 아트 작업 폴더입니다. 전체 규칙은 `Assets/Art/README.md`를 따릅니다.

> 이 폴더 밖의 파일은 수정하지 않습니다. 예외는 아트 확인용 씬 하나입니다 (아래 2번).
> 팀 공용 설정(`Assets/Settings/`의 RP 에셋, 렌더러, 기본 볼륨)과 Player 설정은 건드리지 않습니다.

---

## 1. 폴더 용도

| 폴더 | 내용 |
|---|---|
| `_Blockout/` | 구역별 블록아웃 FBX (`SM_BO_Z01~Z06`). 최종 에셋 아님. 디테일 모델로 교체 예정 |
| `_Blockout/Colliders/` | 문 충돌 대체 메시 (`COL_*`). 아래 3번 "임시 통로" 참고 |
| `Tools/` | 에디터 전용 도구 (`ArtWalkCamera`, 아래 10번). 빌드에 안 들어감 |
| `Models/Architecture/` | 전각, 문, 담장, 계단, 다리 |
| `Models/Props/` | 등롱, 석물, 잔해, 소품 |
| `Models/Foliage/` | 나무, 덤불, 덩굴 |
| `Materials/` | 경복궁 전용 재질. `Z01/`(블록아웃 공용 LV 재질 포함), `Gwanghwamun/` |
| `Textures/` | 경복궁 전용 텍스처. `Z01/`, `Gwanghwamun/` (블록아웃 단계는 최대 1024) |
| `Shaders/` | 경복궁 전용 셰이더 (아래 5번) |
| `Prefabs/` | 배치용 프리팹 (모델 + 재질 + 콜라이더) |
| `Scenes/` | 아트 작업 씬 (현재 비어 있음, 2번 참고) |
| `Settings/` | Volume 프로필, 라이팅 설정 |

---

## 2. 작업 씬

| 씬 | 용도 |
|---|---|
| `Assets/Scenes/LV_ART_Gyeongbokgung.unity` | 전체 블록아웃 + Z01~Z06 라이팅·아트 확인용. 팀 요청으로 `Assets/Scenes/`에 둠. `LV_DEV_Gyeongbokgung`·`LV_Game_Gyeongbokgung`이 이 씬을 additive로 불러오므로 여기서 바꾸면 두 씬에도 그대로 보임 |
| `Assets/Scenes/LV_ART_Gyeongbokgung/` | 위 씬의 라이트 베이크 결과 (LightingData, 라이트맵). 다시 베이크하면 덮어써짐 |

### 씬 구성 (Hierarchy)

| 오브젝트 | 내용 |
|---|---|
| `BO_Gyeongbokgung` | 블록아웃 FBX 6개(`SM_BO_Z01~Z06`)의 부모. **Rotation (0, 180, 0)**, 자식은 모두 위치·회전 0, 스케일 1 |
| `BO_HorizonGround` | 지도 밖 3 km 바닥판 (포그에 묻혀 지평선을 채움). 콜라이더·그림자·베이크 없음 |
| `LT_Z01` ~ `LT_Z06` | 구역별 조명. 라이트, 라이트 프로브(`Zxx_LightProbes`), 반사 프로브(`Zxx_CourtReflection`, `Z03_PondReflection`) |
| `FX_Z01` ~ `FX_Z05` | 구역별 안개·연기·불티 파티클 (Z05 아래에 Z06 내부 붉은 안개 포함) |
| `Z01_Mood_Volume` | 전역 포스트 볼륨 (prio 10) |
| `Z01_Local_Volume`, `Z02~Z06_Mood_Volume` | 구역별 로컬 포스트 볼륨 (prio 11). 프로필은 `Settings/VP_LV_Zxx_*` |
| `Main Camera` | Z01 스폰 기준 게임 카메라 (높이 31 m, 아래로 55도, 40 mm) |

### 좌표

- 블렌더 원본은 1 unit = 1 m, 블록아웃 FBX는 월드 원점 기준 그대로입니다.
- 루트를 Y 180도 돌려서 **Unity (X, Y, Z) = 블렌더 (X, Z, Y)** 입니다. 블렌더에서 잰 좌표를 그대로 쓰면 됩니다 (블렌더 Y = Unity Z).
- 구역 FBX를 교체할 때는 같은 이름으로 덮어써서 씬의 참조를 유지합니다.

---

## 3. 구역 목록

| 코드 | 구역 | 블록아웃 FBX | 상태 |
|---|---|---|---|
| Z01 | 광화문 마당 (스폰, 신목) | `SM_BO_Z01` | 광화문·행각 포함. 라이팅·재질 완료 (2026-11-10 회색 톤으로 다시 잡음) |
| Z02 | 흥례문 마당 (잡몹 1) | `SM_BO_Z02` | 흥례문·협생문·근정문·행각 포함. 라이팅·재질 완료 |
| Z03 | 경회루 (미니보스 1) | `SM_BO_Z03` | 경회루 포함. 라이팅·재질·물 셰이더 완료 |
| Z04 | 수정전 일대 (잡몹 2) | `SM_BO_Z04` | 수정전 포함. 라이팅·재질 완료 |
| Z05 | 근정전 마당 (미니보스 2) | `SM_BO_Z05` | 근정전·행각 포함. 라이팅·재질 완료 |
| Z06 | 근정전 내부 (최종보스) | `SM_BO_Z06` | 내부 블록아웃 (대기 상태만). 라이팅 완료 |

- 2026-11-11 (cs:36) 기준입니다. 모든 구역이 아직 블록아웃 단계이고, 모델은 디테일 모델로 바뀔 수 있습니다.
- **나무(Foliage) 에셋은 아직 배치하지 않았습니다.** 지금 보이는 나무·덤불은 블록아웃용입니다.
- 노랑(볼륨)·주황노랑(체크포인트)·청록(세이프존) 상자는 게임플레이 표시용입니다. Unity에서 투명 트리거가 될 예정이라 에셋으로 바꾸지 않습니다. Z01에서는 렌더러만 꺼 두었습니다.

### 임시 통로 (확인용, 2026-11-11)

구역을 잇는 구간 중 문이 닫혀 있는 곳은 걸어서 이어지는지 확인하려고 **충돌을 임시로 없앴습니다.** 게임에서 막아야 하는 곳이면 개발에서 따로 막아야 합니다.

| 문 | 바꾼 것 |
|---|---|
| 흥례문 (Z01 → Z02) | 충돌 메시를 문짝 없는 `_Blockout/Colliders/COL_HNM_Heungnyemun` 으로 교체 |
| 근정문 (Z02 → Z05 쪽) | 충돌 메시를 문짝 없는 `_Blockout/Colliders/COL_GJM_Haenggak_South` 로 교체 |
| 근정전 G05 (Z05 → Z06) | 문짝 `SM_LV_G05_Door_L/R` 을 안쪽으로 90도 열고, G05 차단 박스의 MeshCollider를 끔 |

- 모두 씬 오버라이드입니다. 블록아웃 FBX를 다시 내보내도 씬에 남아 있는지 확인해야 합니다.

---

## 4. 라이팅 (Z01~Z06)

| 항목 | 위치 | 내용 |
|---|---|---|
| 라이트 베이크 설정 | `Settings/LS_LV_Z01_Blockout.lighting` | Baked Indirect (직접광은 실시간, 간접광만 베이크), Progressive GPU, 2 texel/m. 씬 전체에 하나 |
| 전역 포스트 볼륨 | `Settings/VP_LV_Z01_Mood.asset` | ACES, 노출 +0.35, 대비 +18, 채도 -25, 블룸, 비네트 |
| 구역 포스트 볼륨 | `Settings/VP_LV_Z01_Local`, `VP_LV_Z02~Z06_Mood` | 구역마다 색 보정이 다름 (로컬 볼륨, prio 11) |
| 주변광·포그·하늘 지정 | 씬 (Lighting 창 → Environment) | 주변광 Flat, 포그 Linear 8~105 m, 색 (0.24, 0.40, 0.44) |
| 하늘 | `Materials/Z01/M_LV_Sky_Z01Fog.mat` | 블렌더에서 렌더한 360도 하늘 (`Textures/Z01/T_LV_Sky_Z01_4K.exr`) |

### 꼭 알아둘 것

- 2026-11-10에 **전 구역 라이팅을 넣고 라이트맵을 다시 구웠습니다.** Z01은 라이트맵, Z02~Z06은 라이트 프로브로 간접광을 받습니다 (블록아웃 렌더러 ContributeGI 켬, ReceiveGI = LightProbes).
- 정적 메쉬나 조명을 바꾸면 Lighting 창에서 **Generate Lighting** 을 다시 눌러야 합니다. 결과는 `Assets/Scenes/LV_ART_Gyeongbokgung/` 에 덮어써집니다.
- 포그·주변광은 씬 전체 설정이라 한 구역만 바꿀 수 없습니다. 구역별 차이는 로컬 볼륨과 안개 파티클로 냅니다.
- 포그 색을 크게 바꾸면 하늘 지평선에 띠가 생깁니다. 하늘 텍스처의 지평선 색이 지금 포그 색 기준으로 렌더되어 있기 때문입니다. 레벨 아트에 알려 주세요.
- 포그 강도는 Lighting 창 → Environment → Other Settings 의 Fog Start / End 로 조절합니다.

---

## 5. 전용 셰이더

| 셰이더 | 쓰는 곳 | 내용 |
|---|---|---|
| `EXO/LV/SkyPanoramicFog` | 하늘 재질 | 360도 HDR 하늘 + 지평선 근처를 씬 포그 색으로 섞음 (Unity 포그는 하늘에 안 걸려서) |
| `EXO/LV/GroundMaskBlend` | `Z01_Floor` (`M_LV_Bakseok_Z01Ruin`) | 박석 위에 흙 얼룩·물웅덩이·불탄 자국을 마스크로 섞음. 마스크는 월드 좌표 기준 |
| `EXO/LV/WaterInteractive` | 경회루 연못 물 `SM_BO_Z03/Z03_Pond` (`Materials/Z03/M_LV_Z03_Water.mat`) | 반투명 물. 깊이 색·잔물결·굴절·바닥 물빛 무늬·하늘 반사·가장자리 거품 + **발자국(상호작용) 텍스처** 를 받아 물결·거품. 셰이더 그래프가 아니라 코드(HLSL). URP Depth·Opaque Texture 필요 |
| `EXO/LV/GlowNoFog` | 불 헤일로, 광선 카드, Z05 하늘 빛, Z06 배경 | 씬 포그를 안 받는 발광 카드. 가산/알파, 빌보드, 거리·측면 페이드 |

- `GroundMaskBlend`의 그림자·깊이·베이크 패스는 URP Lit 것을 그대로 씁니다. SRP Batcher 묶음에서는 빠집니다.

### 물 셰이더 발자국 연결 (개발)

| 값 | 내용 |
|---|---|
| `_InteractionTex` | 연못을 위에서 본 텍스처 (RenderTexture 권장, 256~512). **R = 물결 높이 0~1** (0 = 잔잔), **G = 거품 0~1** (선택). 퍼지는 물결을 시뮬레이션해서 써도 되고, 발자국 자리만 칠해도 됨 |
| `_InteractionRect` | 텍스처가 덮는 월드 범위 (xMin, zMin, 가로, 세로). 경회루 연못: (-168.51, 28.31, 97.82, 108.21) |
| `_InteractionStrength` | 물결 세기 (기본 1.5) |

```
var mat = pondRenderer.sharedMaterial;   // M_LV_Z03_Water
mat.SetTexture("_InteractionTex", footprintRT);
mat.SetVector("_InteractionRect", new Vector4(-168.51f, 28.31f, 97.82f, 108.21f));
```

- 텍스처가 비어 있으면 잔물결만 보입니다. 2026-11-10 시험 텍스처로 물결·거품이 나오는 것을 확인했습니다.
- 물 표면 `Z03_Pond` 는 충돌 없음(물속으로 걸어 들어감), 바닥 `Z03_PondBed` 가 걷는 면입니다.
- [2026-11-17 변경] 물이 너무 깊어서(1.62 m) **무릎이 살짝 잠기는 깊이**로 맞췄습니다. `LV_ART_Gyeongbokgung` 씬에서 `Z03_PondBed`를 **Y +1.02 m** 올림(FBX는 그대로, 씬 오버라이드). 바닥 윗면 -2.02 → **-1.00 m**, 물 깊이 0.60 m. 캐릭터 충돌체가 바닥에서 약 8 cm 떠서 실제로는 발바닥 위 약 0.52 m, 무릎보다 약 8 cm 위까지 옵니다. (+1.12 m일 때 Play 측정: 발바닥 위 0.42 m, 무릎 2 cm 아래 → 너무 얕다는 의견으로 0.10 m 내림.) 기준 수면은 실제로 보이는 물 `Z03_LakeWater`(-0.40 m)입니다 — FBX의 `Z03_Pond`(-0.652 m)는 렌더러가 꺼져 있어 기준이 아닙니다. 무릎 높이는 `PF_Player` 기준(발바닥→무릎 0.50 m). 연못 안에서 새 바닥에 묻히는 물체 없음, 경회루·섬 석축 아래 끝(-2.0 m)은 바닥 속이라 뜨지 않습니다. 블렌더 원본을 다시 내보내 `SM_BO_Z03.fbx`를 교체할 때 원본에서 바닥을 올렸다면 씬의 Y 오버라이드를 0으로 되돌리세요(안 그러면 두 번 올라감).
- 지평선 바닥판 `BO_HorizonGround` 는 -5 m 로 내림 (전에는 -0.6 m 라 연못·금천 물을 덮고 있었음).
- `Z01_Floor`의 재질은 FBX가 아니라 씬에서 바꿔 끼운 것입니다 (어도 연석과 같은 FBX 재질을 쓰기 때문).

---

## 6. 성능 메모 (2026-11-06, RTX 3060, 에디터 플레이 모드)

| 조건 | 프레임 시간 |
|---|---|
| 1080p, Z01 스폰 카메라 | 약 4.0 ms |
| 1440p | 약 5.0 ms |

- 캐릭터·적·이펙트·UI가 없는 렌더만의 값입니다. 보류한 행각·근정전도 없습니다.
- 비용이 큰 곳: 모닥불 포인트 라이트 그림자 3개(2026-12-12 화톳불로 바꾸며 끔), 바닥 흩뿌리기 한 덩어리 메쉬(11.5만 삼각형).
- 블록아웃 FBX는 **Generate Colliders(메쉬 콜라이더)** 로 들어와 있습니다. 이동 테스트용이고, 실제 게임플레이 충돌은 단순 콜라이더로 바꿔야 합니다.

---

## 7. 스케일 기준

- 블렌더 원본: 1 unit = 1 m, 실제 경복궁 크기
- 플레이어: 키 1.8 m (CharacterController height 1.8, radius 0.35)
- 현재 캐릭터에 비해 월드가 크게 느껴져 축소를 검토 중입니다.
  - 테스트 방법: `BO_Gyeongbokgung` 스케일만 바꿈 (예: 0.7). 자식 FBX는 건드리지 않음
  - 부모를 줄이면 블렌더 좌표에도 같은 비율을 곱해야 합니다
  - 확정 비율: **미정** (정해지면 여기에 기록)

---

## 8. 원본 파일 (블렌더, 팀 저장소 밖 `D:\Work\Unity\Blender\`)

| 파일 | 내용 |
|---|---|
| `EXO_BLOCKOUT.blend` | 메인 블록아웃 (여러 명 작업, 읽기 전용으로 다룸) |
| `EXO_Z01_Mood.blend` | Z01 무드 (씬 `Scene`), Z03 경회루 무드 (씬 `Z03_Mood`) |
| `EXO_Sky_Z01.blend` | Z01 하늘 파노라마 |
| `LV_ExportZonesFBX.py` | 메인 블록아웃 → `SM_BO_Zxx.fbx` (구역별) |
| `LV_ExportZ01MoodFBX.py` | Z01 무드 소품 → `SM_BO_Z01_Mood.fbx` |
| `LV_Z01_SkyPanorama.py` | 하늘 360도 EXR 렌더 |

블렌더 Fog, 라이팅, 볼륨은 Unity로 넘어오지 않습니다. Unity에서는 `Settings/`의 프로필과 4번 설정으로 다시 만든 것입니다.

### 출처 표시 (필수)

광화문·경회루·협생문 등 경복궁 문화유산 3D 원본(메쉬·텍스처)의 출처는 **국가유산청** 입니다.

- 이용 조건: 자료 출처 표시는 반드시 **"국가유산청"** 으로 표기합니다.
- 게임 크레딧, 트레일러·스크린샷 등 외부 공개물에 표기가 들어가야 합니다 (`Docs/AI/RISKS.md` R-002).
- 해당 에셋: `_Blockout/SM_BO_Z01`(광화문 `SM_GHM_*`), `SM_BO_Z02`(협생문), `SM_BO_Z03`(경회루), `Textures/Gwanghwamun/`, `Materials/Gwanghwamun/`. 2026-11-11 (cs:36)에 들어간 흥례문·행각·근정문·근정전·수정전(`SM_BO_Z02`, `SM_BO_Z04`, `SM_BO_Z05`)도 같은 출처입니다. 무너진 경회루 `Ruin/SM_ENV_Z03_PavilionRuin.fbx`(2026-12-05, DEC-152)는 `SM_BO_Z03` 경회루를 나눠 변형한 것이라 같은 출처 표시가 필요합니다. 섬 앞 경계 잔해 `Ruin/SM_ENV_Z03_BoundaryRubble.asset`(2026-12-06)도 정자 잔해(`RuinRubble`)와 같은 붕괴 조각 메시·`MI_KHL_*` 재질을 써서 같은 취급입니다.

외부 무료 에셋:

| 에셋 | 출처 | 라이선스 |
|---|---|---|
| `Models/Foliage/SM_LV_Z03_CherryTree.fbx`, `Textures/Z03/T_LV_Z03_Cherry*`, `Prefabs/Foliage/PF_LV_Z03_CherryTree.prefab` | tevy.dev "Cherry Blossom Tree" v1 (https://tevy.dev/models/cherry-blossom-tree) | CC0 1.0 (표기 의무 없음, 기록용) |
| `Models/Foliage/SM_LV_Z03_HillTree.fbx`, `Textures/Z03/T_LV_Z03_HillTree*`, `Prefabs/Foliage/PF_LV_Z03_HillTree.prefab` | Sketchfab "Hill Top Tree" by **Kadota** (https://sketchfab.com/3d-models/hill-top-tree-25f7a45343724eab93520a966f8c7843) | **CC BY 4.0 — 표기 필수.** 게임 크레딧에 "Hill Top Tree by Kadota (CC BY 4.0)"를 넣는다. 원본을 합치고 크기를 줄여 수정했음을 함께 적는다 |
| `Models/Props/Brazier/SM_Brazier.fbx`, `Textures/Props/Brazier/T_Brazier_*`, `Prefabs/Props/PF_Brazier.prefab` | Sketchfab "Brazier" by **국가유산청 (Korea Heritage Service)** (https://sketchfab.com/3d-models/brazier-eb94faecea934a4b9401dcfe150895da) | **CC BY — 표기 필수.** 크레딧에 "국가유산청" 출처를 넣는다. 크기를 2.5 m로 키우고 텍스처를 합쳐 수정했음을 함께 적는다 |
| `Models/Foliage/SM_LV_Z04_Oak0{1,2,3,5,7}_LOD0~4.fbx`, `SM_LV_Z04_Bush0{2,3}.fbx`, `Textures/Z04/T_LV_Z04_{Oak,Bush}_*`, `Materials/Z04/M_LV_Z04_{Oak,Bush}_*`, `Prefabs/Foliage/PF_LV_Z04_{Oak01,Oak02,Oak03,Oak05,Oak07,Bush02,Bush03}.prefab` | Unity Asset Store "Trees Bundle B" (IL.ranch, 2020) | 에셋 스토어 EULA로 추정, 확인 필요 (원본 ReadMe에 라이선스 문구 없음) |

### 경회루 벚꽃나무 (2026-12-05)

- 임시 벚꽃나무 `SM_BO_Z03/Z03_Cherry_01~17`(줄기+꽃, 텍스처 없음)을 `PF_LV_Z03_CherryTree` 17그루로 바꿨습니다. FBX는 그대로이고 `LV_ART_Gyeongbokgung` 씬에서 기존 렌더러 34개와 줄기 메시 콜라이더 17개를 끈 오버라이드입니다. 새 나무는 씬 루트 `LV_Z03_CherryTrees` 아래, 기존 줄기 밑동 자리·높이에 놓았습니다(회전은 그루마다 137.5°씩).
- 원본 GLB(meshopt·KTX2 압축)를 Blender에서 FBX로 바꿨습니다. 작업 파일: `ProjectEXO_BlenderWork/CherryTree/SM_LV_Z03_CherryTree.blend`.
- LOD: 삼각형 25,036 / 6,780 / 1,920, 전환 높이 0.6 / 0.25 / 0.015 (`LODBias` 2 기준 약 35 m / 83 m에서 바뀜). 머티리얼 `M_LV_Z03_CherryBlossom`(Alpha Clip 0.5, 양면), `M_LV_Z03_CherryTreeBark`, `M_LV_Z03_CherryTwig`(나무껍질 텍스처 + 색 0.8/0.72/0.7)를 세 LOD가 같이 씁니다. 텍스처 꽃 1024, 나무껍질 512.
- 충돌: 프리팹 루트 캡슐(반지름 0.35 m, 높이 3.6 m). 원본의 바람 데이터(`_WIND`)는 쓰는 셰이더가 없어 뺐습니다.
- 기획은 수양벚나무인데 이 모델은 가지가 늘어지지 않는 벚나무입니다.
- 공중에 고정된 꽃잎 메시 `SM_BO_Z03/Z03_Petals_Air`(꽃잎 약 1,190장, 구역 전체)도 같은 씬에서 렌더러를 껐습니다(콜라이더는 원래 꺼져 있음). 블록아웃 원본 `EXO_BLOCKOUT.blend`가 없어 FBX에서는 지우지 않았습니다. 원본을 찾아 다시 내보낼 때 `Z03_Cherry_*`·`Z03_Petals_Air`를 원본에서 지우면 씬 오버라이드는 필요 없어집니다.

### 경회루 연못 섬 나무 (2026-12-06)

- 동·서 섬의 블록아웃 소나무 `SM_BO_Z03/Z03_Pine_E_01`·`Z03_Pine_W_01`(줄기+수관, 각 140 삼각형)을 `PF_LV_Z03_HillTree` 2그루로 바꿨습니다. 개발자가 고른 활엽수 모델이라 소나무가 아닙니다. 벚꽃과 같은 방식으로 FBX는 그대로이고 `LV_ART_Gyeongbokgung` 씬에서 렌더러 4개와 줄기 메시 콜라이더 2개를 끈 오버라이드입니다.
- 새 나무는 씬 루트 `LV_Z03_IslandTrees` 아래 원래 밑동 자리에 있습니다. 동 (−114.05, 0.6, 56.4) 회전 135°·크기 1.0, 서 (−130.25, 0.6, 56.4) 회전 45°·크기 0.95 — 두 나무가 가운데 길에서 바깥(북동·북서)으로 기울어 길을 액자처럼 감쌉니다. 높이 0.6은 섬 흙 윗면입니다.
- 원본 FBX(메시 38개, 2,920 삼각형, 높이 11.1 m)를 Blender에서 메시 1개로 합치고 8.4 m(블록아웃 소나무 높이)로 줄였습니다. 피벗은 줄기 밑동 바닥 중앙입니다. 작업 파일과 재생성 스크립트: `ProjectEXO_BlenderWork/HillTopTree/SM_LV_Z03_HillTree.blend`, `build_hilltree.py`(원본 zip은 `source/`).
- 머티리얼 `M_LV_Z03_HillTreeLeaf`(Alpha Clip 0.5, 양면, 스무스니스 0.2), `M_LV_Z03_HillTreeBark`(0.15). 잎 컬러에 원본 불투명도 맵을 알파로 합쳤고, 노멀맵 두 장은 DirectX 방식이라 G를 뒤집었습니다. 텍스처 잎 1024, 줄기 512. 원본 스펙큘러 맵은 `_MASK` 규칙과 달라 쓰지 않고, `Twig_Lighting`은 조명이 구워진 맵이라 뺐습니다.
- LOD: 2,920 삼각형이라 줄이지 않고 1단계, 화면 높이 1.5% 아래에서 컬링(벚꽃 마지막 단계와 같음). 충돌: 프리팹 루트 캡슐(반지름 0.3 m, 높이 2.5 m).
- 검증: `Assets/Tests/EditMode/Z03IslandTreeTests.cs`(프리팹 참조·삼각형·텍스처 크기·LOD·콜라이더, 씬 배치 2그루·블록아웃 소나무 렌더러 꺼짐).

---

## 9. 분위기 메모

- 전체: 회색 톤 + 안개. 색은 이펙트로 줍니다.
- 시간대: 저녁 → 새벽
- 주홍 조명은 보스전 시작 시에만 사용
- Z03 경회루: 화사한 구역. 어두운 청록 안개 + 따뜻한 줄조명, 등롱, 유등, 수양벚나무

---

## 10. 걷기 확인 도구 (`Tools/ArtWalkCamera.cs`)

- 아트씬(`LV_ART_*`)에서 Play Mode에 들어가면 저절로 생깁니다. 씬에 플레이어가 있으면 안 생기고, 씬 파일은 바꾸지 않습니다.
- 에디터 전용(`#if UNITY_EDITOR`)이라 빌드에 안 들어갑니다. 개발 씬에는 끼어들지 않습니다.
- 몸체는 플레이어 마네킹(`SK_Mannequin`, `AC_Player`)을 읽어서 씁니다. 없으면 1.8 m 캡슐.

| 키 | 동작 |
|---|---|
| WASD, 마우스 | 이동, 시점 (왼쪽 클릭으로 커서 잠금, Esc로 풀기) |
| Shift | 달리기 |
| Space | 점프 (공중 점프 1회) |
| V | 삼인칭 / 일인칭 |
| F | 비행 (충돌 무시). 비행 중 E/Q 위아래 |
| R | 시작 지점으로 복귀 (-20 m 아래로 떨어져도 자동 복귀) |

---

## 변경 기록

| 날짜 | 내용 | 작성 |
|---|---|---|
| 2026-11-06 | 폴더 생성, 최초 작성 | 레벨 아트 |
| 2026-11-06 | 씬 위치 정정(`Assets/Scenes/LV_ART_Gyeongbokgung`), 구역 표·좌표·Z01 라이팅·전용 셰이더·성능 메모·원본 파일 추가, 광화문 텍스처 1024로 축소 | 레벨 아트 |
| 2026-11-06 | 8번에 출처 표시(국가유산청) 추가 | 레벨 아트 |
| 2026-11-11 | cs:36 기준으로 갱신: 구역 상태(건물 포함, 전 구역 라이팅), 임시 통로(문 충돌 제거), 나무 미배치, 씬 구성·라이팅·포그 값, GlowNoFog 셰이더, 걷기 확인 도구(10번). `SM_BO_Z01_Mood`·임시 담장 삭제 반영 | 레벨 아트 |
| 2026-12-05 | 경회루 임시 벚꽃나무 17그루를 tevy CC0 모델(LOD 3단계)로 교체, 외부 에셋 출처 표 추가 | AI (개발자 승인) |
| 2026-12-06 | 연못 섬 블록아웃 소나무 2그루를 "Hill Top Tree"(Kadota, CC BY 4.0, 크레딧 표기 필수)로 교체 | AI (개발자 승인) |
| 2026-12-06 | 미니보스 1 페이즈 2 섬 앞 경계 잔해 `Ruin/SM_ENV_Z03_BoundaryRubble`(임시, 절차 생성)를 무너진 경회루 프리팹에 추가 | AI (개발자 승인) |
| 2026-12-08 | 멈춘 행렬 엄폐물(가마 `PF_Cover_Palanquin_01` 길이 3.6 m 높이 1.2 m, 짐수레 `PF_Cover_Cart_01` 3.0 m, 1.37 m, 궤짝 더미 `PF_Cover_ChestPile_01` 3.0 m, 1.52 m)과 Z01 당산나무 `PF_LV_Z01_DangsanTree`(8 m) 추가. VARCO 3D 생성 후 Blender에서 정리(각 8,000 / 9,646 삼각형). 피벗은 바닥 중앙, 긴 쪽이 X축. 텍스처 2048, `_MASK`는 R 메탈, G AO, A 스무스니스. 씬 배치 전 | 기획 (AI 작업) |
| 2026-12-08 | 줄타기 소품 추가(미니보스 2 장식, 씬 미배치): `Prefabs/Props/PF_Tightrope`(줄 1 + X자 기둥 2, 기둥에 박스 콜라이더), `Models/Props/Tightrope/`, `Textures/Props/Tightrope/`, `Materials/Props/Tightrope/`. 설명은 `Docs/AI/Design/Art/Prop_Tightrope.md` | AI (개발자 승인) |
| 2026-12-08 | Z04 수정전 일대 식생: 외부 에셋 "Trees Bundle B"에서 `LV_Game_Gyeongbokgung` 씬에 쓰는 것만 남김. 프리팹 7개(`Prefabs/Foliage/PF_LV_Z04_*`), FBX 27개(`Models/Foliage/SM_LV_Z04_*`, oak는 LOD0~4), 재질 7개(`Materials/Z04/M_LV_Z04_*`, URP Lit), 텍스처 17개(`Textures/Z04/T_LV_Z04_*`, PSD, `_Gloss`는 메탈릭 글로스 맵). 파일과 .meta를 함께 옮겨 GUID 유지. 재질의 HDRP 전용 칸(투과 등)은 비움. 나머지 `Assets/TreesBundleB/`(데모 씬, 다른 나무, 지형, 스크립트, 파이프라인 에셋)는 삭제. 씬 배치는 `LV_Z04_Foliage`(Trees `TR_Z04_01~24`, Bushes `BU_Z04_01~08`), 같은 자리의 블록아웃 나무 `SM_BO_Z04/Z04_Tree_*`는 `LV_ART_Gyeongbokgung` 씬에서 끔 | 기획 (AI 작업) |
| 2026-12-15 | Z01 광화문 마당 프롭 교체(VARCO 3D 「Z01 에셋」 플로우에서 생성, Blender 스크립트로 정리). `LV_ART_Gyeongbokgung` 씬에서 `SM_BO_Z01`의 기존 프롭 19개(`Z01_Spears_1~3`, `Z01_Spears_1~3_Tips`, `Z01_Palisade_1~4`, `Z01_Banner_1~4_Cloth`, `Z01_Banner_1~4_Pole`, `Z01_Scatter`)는 렌더러만 끄고(씬 오버라이드, 메시 콜라이더는 그대로) 씬 루트 `LV_Z01_Props` 아래에 새 프리팹 31개를 같은 자리, 같은 기울기로 놓음. 창 `PF_LV_Z01_Spear_01~03`(2.3 / 2.4 / 2.0 m, 약 2,400~2,900 삼각형, 창날 포함, 피벗은 자루 아래 끝, 17개 배치), 목책 `PF_LV_Z01_Palisade_01~04`(길이 8.4 / 7.6 / 6.2 / 7.4 m, 4,700~7,000 삼각형, 피벗 바닥 중앙, 긴 쪽 X축, 02는 무너진 형태), 깃발 천 `PF_LV_Z01_BannerCloth`(0.72 x 2.18 m, 3,046 삼각형, 피벗 위쪽 가운데), 깃대 `PF_LV_Z01_BannerPole`(4.5 m, 2,681 삼각형), 바닥 잔해 `PF_LV_Z01_Scatter`(돌, 석재 조각, 기와 조각 12종을 2,050곳에 놓아 30 m 칸 17덩어리로 합침, 72,812 삼각형, 기존 115,470). 텍스처는 목책과 바닥 잔해 2048, 나머지 1024, `_MASK`는 R 메탈, G AO, A 스무스니스. 새 프롭은 콜라이더 없음, 라이트 프로브로 간접광을 받음(라이트맵 다시 굽지 않음). 바닥 마른 풀 `PF_LV_Z01_ScatterGrass`: VARCO 3D로 만든 풀 포기 모델(15,444 삼각형)을 두 방향에서 찍어 교차 평면 2장(포기당 4 삼각형)에 입힌 것. 기존 풀 자리의 24%(3,041곳), 12,164 삼각형, 텍스처 `T_LV_Z01_ScatterGrass_BC`(1024 x 512, 알파 포함), 재질은 Alpha Clip 0.45, 양면, 그림자 끔, 노멀은 위쪽 고정. 깃발 천은 깃대 축에 나란히, 옆 가장자리가 깃대에 닿게 배치(기존 블록아웃의 천 위치와 다름). 교체 전 씬은 `Claude outputs/LV_ART_Gyeongbokgung_Z01프롭교체전_백업_2026-12-15.unity.bak` | 기획 (AI 작업) |
