---
id: DESIGN-ART-003
area: art
type: production-guide
status: approved
owner: unassigned
related_code: []
related_decisions: [DEC-100]
last_verified: 2026-11-27
read_when:
  - "3D 에셋(배경·소품·캐릭터·몬스터·무기)을 만들거나 생성 프롬프트를 쓰기 전"
  - "VARCO 3D 등으로 이미지·메시를 생성하기 전"
  - "외부·생성 FBX를 Assets/Art에 들여오기 전"
---

# 3D 에셋 제작 가이드 + 프롬프트 템플릿

3D 에셋을 만들 때 이 문서 하나만 보면 된다. 근거와 결정 이력은 [3D_Production_Decisions.md](3D_Production_Decisions.md)(DEC-100), 캐릭터·몬스터별 외형과 색 코드는 [Art_Concept.md](Art_Concept.md) §4~§8에 있다.

## 1. 방향 (톤앤매너)
- 렌더링: **실사** (URP Lit PBR)
- 무드: "안개 낀 기억 속 경복궁. 바랜 회색 세계에 오행의 색만 빛난다"
- 채도: 기준은 **조명까지 합친 최종 화면**이다. 에셋 텍스처는 자연스러운 실물 색으로 만들고, 저채도는 조명과 후처리로 맞춘다.
- 배경 상태: 오래 비운 궁. 먼지, 이끼, 깨진 기와, 잔해 조금. 무너진 폐허는 아니다. 단청은 바래고 군데군데 벗겨진 상태다.
- 공포 수위: 기괴·음산. 피는 검붉은 색으로 제한하고 내장 표현은 하지 않는다.
- 고증: 조선 고증을 바탕으로 각색한다. 실제 의례복·유물을 그대로 재현하지 않는다.
- 구역 화면 톤: 경회루를 뺀 구역은 어둡고 차가운 회색빛, 경회루는 달빛 반사가 많은 몽환적 공간, 근정전은 화려하고 붉은 굿판 같은 공간
- 시간대: 밤·새벽 (저녁 없음). 보스전 조명은 주홍
- 빨강은 최종보스 메인 색이다. 다른 에셋은 피와 처형 흔적에만 쓴다 (Art_Concept §2).

## 2. 기술 규칙
| 항목 | 규칙 |
|---|---|
| 단위·크기 | 1u = 1m, 실제 크기. 플레이어 키 1.8m가 기준. 월드는 축소하지 않는다 |
| 피벗 | 소품은 바닥 중앙, 캐릭터는 두 발 사이 바닥, 문은 경첩 쪽 |
| 축·변환 | FBX 내보낼 때 Apply Transform. Unity에서 회전 0, 스케일 1로 들어와야 한다 |
| 머티리얼 | URP Lit. 텍스처 `_BC`(알베도), `_N`(노멀), `_MASK`(R 메탈, G AO, B 디테일, A 스무스니스), 필요하면 `_E`, `_O` |
| 해상도 | 플레이어·보스 2K, 일반몹 1~2K, 큰 소품 1K, 작은 소품 512. **4K 금지** |
| 알파 | 술, 머리카락, 종이는 Alpha Clip. 반투명(Blend)은 이펙트와 물만 |
| 충돌체 | 프리팹에 박스·캡슐 같은 단순 콜라이더. 메시 콜라이더는 쓰지 않는다 |
| 라이트맵 | Z01은 라이트맵, Z02~06은 라이트 프로브 (지금 구성). 정적 큰 소품만 UV2를 넣는다 |
| 리깅 | 캐릭터는 Humanoid. 천은 MagicaCloth2 또는 SpringChain. 손가락이 필요하면 humanoid-fingers |
| 이름·폴더 | `Assets/Art/README.md` 규칙 (`SM_`, `SK_`, `M_`, `T_`, `PF_` 접두어, `Characters/<이름>/`, `Environment/<맵>/` 등). 폴더 이동과 이름 변경은 Unity 안에서 한다 |

### 폴리곤 예산 (삼각형) · LOD
| 종류 | LOD0 | LOD1 (50%) | LOD2 (25%) |
|---|---|---|---|
| 플레이어 | 3~5만 | 1.5~2.5만 | 0.75~1.25만 |
| 일반몹 (금군, 여러 마리 등장) | 1.5~2.5만 | 0.75~1.25만 | 0.4~0.6만 |
| 보스 | 5~8만 | 2.5~4만 | 1.25~2만 |
| 큰 소품 | 1~3만 | 0.5~1.5만 | 0.25~0.75만 |
| 중간 소품 | 3천~1만 | LOD 없음, 컬링만 | — |
| 작은 소품 | 0.5~3천 | LOD 없음, 컬링만 | — |

- 중간 소품은 회의에서 따로 정하지 않았다. "큰 소품만 LOD" 규칙에 따라 LOD 없음으로 둔다.

## 3. 프롬프트 템플릿 (VARCO: 텍스트 → 이미지 → 3D)
메시는 **이미지 1장**으로 만들어진다. 그래서 이미지 프롬프트가 곧 모델링 지시다. 아래 블록을 그대로 이어 붙이고, `[ ]` 칸만 채운다.

### 3-1. 공통 스타일 (C1, 고정)
```
photorealistic PBR game asset, Joseon dynasty Korea, historically grounded but adapted for a game,
long-abandoned royal palace, weathered surfaces, dust, moss, chipped roof tiles,
faded and partially peeled dancheong paint, natural realistic materials
```
- 캐릭터와 몬스터는 아래 한 줄을 덧붙인다: `eerie and grotesque but not gory, dark red blood only, no exposed organs`
- 안개·어둠·조명 분위기 단어는 넣지 않는다. 화면 분위기는 Unity 조명이 만든다 (텍스처에 조명이 구워지면 안 된다).

### 3-2. 공통 금지 (C2, 고정)
```
no baked lighting, no cast shadows on the texture, no text, no logos, no modern objects,
no Chinese architecture or clothing, no Japanese architecture or clothing,
no ground plane, single object only
```

### 3-3. 구도 (C3, 고정)
```
isolated on a plain neutral gray background, single object centered, three-quarter front view,
flat even studio lighting, no shadows
```
- 캐릭터는 덧붙인다: `full body, T-pose, arms straight out horizontally, feet slightly apart`

### 3-4. 대상별 슬롯 (C4)
```
[name]: [what it is and where it is used (background / prop / character)],
approx. [W x D x H] meters, materials: [wood / stone / roof tile / hemp cloth / iron ...],
condition: [how worn and damaged], colors: [main colors + hex],
key silhouette: [the 1~2 shapes that identify it from far away]
```
- 캐릭터·몬스터의 색 hex와 실루엣 요소는 Art_Concept §4~§8에서 그대로 가져온다.
- 가늘고 휜 물건(활 등)은 옆모습 이미지로 만들면 3D 깊이가 깨진다. 곧게 편 정면 이미지로 만들고 휨은 Blender에서 넣는다 (2026-12-04 장궁, [Weapon_Hwando_Longbow.md](../Gameplay/Weapon_Hwando_Longbow.md)).

### 3-5. Generate3D 옵션 (C5)
| 종류 | polygonCount | textureSize | tPose | 나머지 |
|---|---|---|---|---|
| 플레이어 | 40000 | 2048 | 1 | 공통: `topology` tri, `usePbrTexture` 1, `license` **PRIVATE** |
| 일반몹 | 20000 | 2048 | 1 | |
| 보스 | 65000 | 2048 | 1 | |
| 큰 소품 | 20000 | 1024 | 0 | |
| 중간 소품 | 6000 | 1024 | 0 | |
| 작은 소품 | 2000 | 1024 | 0 | Unity 임포트에서 Max Size 512 |

- 표의 값은 §2 예산의 가운데 값이다. VARCO `textureSize` 최소가 1024라서, 작은 소품은 1024로 만든 뒤 임포트할 때 512로 줄인다.
- `license`는 반드시 PRIVATE로 한다. CC_BY_4_0이면 모델이 공개될 수 있다.
- PBR 텍스처는 무료 등급에서 나오지 않는다.
- 리깅은 VARCO `Rig` 노드(humanoid / humanoid-fingers)를 쓴다.

### 3-6. 캐릭터 본체: 힉스필드 멀티뷰 경로 (DEC-114)
원화에 뒷모습이 있는 캐릭터는 이 경로가 VARCO 단일 이미지보다 뒷면·측면이 정확하다. 실제 적용 기록은 최종보스 [06](../Gameplay/FinalBoss/06_Stage6_FormalModel_Weapons.md).
1. 이미지: Seedream 5.5(캐릭터 시트용)에 원화를 참조로 넣고 "정면·왼쪽·뒷면 3면도, T포즈, 손 비움, 무기·이펙트 없음" + C1~C3를 붙인다. 시트를 3장으로 잘라 정사각형으로 채운다.
2. 3D: `tripo_h3_1_multiview_to_3d`, 순서 정면·왼쪽·뒷면, `face_limit` = 예산, `pbr` true. 결과는 Blender에서 **+X를 보고** 높이 약 1로 나온다. 텍스처 4K → 임포트 전 2K로 줄인다.
3. 리깅: 메시를 Z축 -90°로 돌려 정면 -Y, 실제 높이로 맞춘 GLB를 올린 뒤 `3d_rigging`. 안 돌리면 팔 뼈가 손에 닿지 않는다. 손가락 뼈는 없다. 늘어진 소매·치마 웨이트는 몸통에 묶여 나오니 다시 넣는다.
4. FBX: 뼈대를 Z축 180° 돌린 뒤 Apply Transform → `axis_forward -Z, axis_up Y`, Unity `bakeAxisConversion` 켬. Unity에서 정면이 +Z인지 확인한다.
5. 라이선스: 힉스필드에는 PRIVATE 옵션이 없다. 약관 확인 전까지는 출처 기록에 "미확인"으로 남긴다.

## 4. 생성 후 검수 (C6)
- [ ] 크기: 플레이어(1.8m) 옆에 놓고 실제 크기가 맞는지
- [ ] 삼각형 수가 §2 예산 안인지 (넘으면 VARCO `Remesh` 또는 블렌더 Decimate)
- [ ] 텍스처에 구워진 그림자·하이라이트가 없는지
- [ ] 뒷면·바닥면·겨드랑이처럼 이미지에 안 보였던 면이 깨지지 않았는지
- [ ] ORM → MASK 변환 (§5)
- [ ] 피벗·회전·스케일 (§2)
- [ ] 단순 콜라이더, LOD (§2)
- [ ] 출처 기록 (§6)

## 5. ORM → MASK 변환 (미구현)
- VARCO PBR은 ORM(R AO, G 거칠기, B 메탈)을 만든다. 레포 `_MASK`는 R 메탈, G AO, B 디테일, A 스무스니스이므로 채널을 옮기고 거칠기를 반전해야 한다 (스무스니스 = 1 − 거칠기).
- 결정은 **에디터 변환 도구 1개**로 처리하는 것이다 (B5). 도구는 아직 없다. 만들려면 구현 계획을 먼저 승인받는다 (DEC-070).
- 도구가 생기기 전에 VARCO 텍스처를 쓰려면 블렌더나 이미지 편집기에서 직접 채널을 재배치한다.

## 6. 출처 기록 (B14)
- 국가유산청 문화유산 모델: 출처 표시 필수 (`Assets/Art/Environment/Gyeongbokgung/README.md` "출처 표시")
- AI 생성물: 에셋마다 생성 도구, 날짜, 원본 이미지, 프롬프트, license 값을 [AI_Asset_Sources.md](AI_Asset_Sources.md)에 한 줄씩 기록한다.

## 7. 기존 구현과 다른 점 (손대기 전에 확인)
| 항목 | 결정 | 지금 구현 |
|---|---|---|
| 보스전 조명 색 (A9) | 주홍 | 미니보스 1은 붉은 달빛 → 붉은 전투 조명 (DEC-075) |
| 경회루 톤 (A7) | 달빛 반사가 많은 몽환적 공간 | 따뜻한 로우키, 크림색 달빛, 흑백 효과 끔 (DEC-072) |
| 시간대 (A8) | 밤·새벽 | Z03은 밤. 다른 구역은 확인하지 않음 |

구현을 결정에 맞추는 작업은 씬과 데이터를 바꾸므로 별도 계획 승인을 받는다.
