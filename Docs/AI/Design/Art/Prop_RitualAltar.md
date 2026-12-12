---
id: DESIGN-ART-006
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-08
read_when:
  - "굿판 제사상 소품(PF_RitualAltar)을 배치하거나 크기를 바꿀 때"
  - "미니보스 2 전장 가장자리 소품(MiniBoss02_Props) 위치를 바꿀 때"
---

# 굿판 제사상 소품 (미니보스 2 장식)

## 목적
미니보스 2(상모 화랭이) 전장 가장자리에 놓는 장식 소품이다. 오래 방치된 굿판 상으로, 촛대 2개, 향로, 그릇, 음식, 시든 꽃 2다발이 올라가 있다. 기획 문서(Art_Concept)에는 없는 소품이고 개발자가 준 참고 이미지로 만들었다 (2026-12-08). 꽃은 개발자 지시로 시든 꽃이다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_RitualAltar.prefab` | 모델 인스턴스 + 박스 콜라이더 1개 (4.50 × 2.50 × 1.25m) |
| 모델 | `Models/Props/RitualAltar/SM_RitualAltar.fbx` | 5,544 삼각형 (중간 소품 예산 3천~1만) |
| 텍스처 | `Textures/Props/RitualAltar/T_RitualAltar_BC`, `_N`, `_MASK` | 1024 |
| 재질 | `Materials/Props/RitualAltar/M_RitualAltar` (URP Lit, `M_Tightrope_Post` 복사 후 텍스처 교체) | — |

- 프리팹에 조명과 촛불이 들어 있다 (2026-12-08, 개발자 지시 "제사상이 잘 안 보인다"). 화톳불은 양옆에서만 비춰 정면이 어두웠다.
  - `AltarLight`: 로컬 (0, 2.2, 1.5) = 정면 앞 1.5m 위. Point, `#FFB070`, range 6, intensity 5, 그림자 없음, Realtime.
  - `FX_Candle_L`·`FX_Candle_R`: 촛대 끝(로컬 x −2.03 / +2.01, y 약 2.5). 각 최대 파티클 4개, 재질은 화톳불과 같은 `M_FX_Brazier_Flame`. 조명은 없다.
- 피벗은 바닥 가운데, 정면(앞줄 그릇이 보이는 쪽)이 +Z다.
- LOD 없음 (가이드 §2).

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 상 길이 | 4.5m (깊이 1.25m, 촛대 끝 높이 2.50m). 실제 크기(2.2m)로는 줄타기·보스(3.5m) 옆에서 너무 작아 개발자 지적으로 키웠다 | `build_altar.py` `LENGTH` |
| 면 수 상한 | 6,000 | 힉스필드 Tripo P2 `face_limit` |
| 정면 조명 | range 6, intensity 5, `#FFB070` | 프리팹 `AltarLight` |
| 촛불 | 크기 0.16~0.22, 초당 7개, 최대 4개 | 프리팹 `FX_Candle_L`·`_R`. 모델을 다시 뽑으면 촛대 끝 위치를 다시 맞춘다 |

## 만드는 방법
1. 참고 이미지(개발자 제공)의 꽃만 시든 꽃으로 고친다: 힉스필드 GPT Image 2.6, 프롬프트는 [AI_Asset_Sources.md](AI_Asset_Sources.md) P38.
2. 고친 이미지로 Tripo P2 이미지→3D (`face_limit` 6000, PBR, standard).
3. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/altar_wilted/build_altar.py`를 Blender 헤드리스로 실행한다: 크기·피벗·정면 방향, 텍스처 2K→1K, ORM→MASK, FBX.
4. FBX·텍스처를 같은 이름으로 덮어쓴다 (GUID 유지).

- Tripo 결과는 정면이 +X다. 이 프로젝트의 FBX 내보내기 설정(`axis_forward -Z`, `bake_space_transform`)에서는 Blender +Y가 Unity +Z로 들어간다. 처음에 반대로 돌려 뒷면이 전투 구역을 봤고, 스크립트에서 고쳤다.

## 씬 배치 (2026-12-08, 개발자 지시 "전투 구역이랑 딱 겹치게")
`LV_Game_Gyeongbokgung`의 루트 `MiniBoss02_Props` 아래에 놓았다. 아트 씬은 건드리지 않았다.

| 물체 | 위치 | 비고 |
|---|---|---|
| `PF_Tightrope` | (-63, 0, 221.2), 회전 0 | 줄이 `MiniBoss02_Arena` 남쪽 변 바로 위, 동서 방향 |
| `PF_RitualAltar` | (-63, 0, 221.2), 회전 0 | 줄 아래 가운데, 전투 구역(북쪽)을 본다 |

- 위 좌표는 처음 놓은 값이다. 같은 날 개발자가 에디터에서 직접 옮겼고, 지금 좌표와 화톳불 배치는 [Prop_Brazier.md](Prop_Brazier.md) "씬 배치"에 있다.
- 남쪽 변 z = 아레나 중심 z 241.2 − `BossArena.Size.z` 40 ÷ 2. 아레나 크기를 바꾸면 이 위치도 같이 옮긴다 (자동으로 따라가지 않는다).
- 입구(서쪽 G04)에서 보면 오른쪽 앞이다.

## 검증 (2026-12-08)
| 항목 | 결과 |
|---|---|
| 삼각형 수 (Unity 메시) | PASS: 5,544 |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| 텍스처 크기 | PASS: 1024 × 3장 |
| MASK 채널 평균 (메탈 0.03, AO 1.0, 스무스니스 0.25) | PASS |
| 프리팹 재질·텍스처 참조 | PASS |
| 씬 배치 모습 (에디터 캡처, Play 아님) | PASS |
| 콘솔 Error | 에셋 관련 0건 (캡처 중 "Destroy may not be called from edit mode" 4건, 원인 미확인) |
| EditMode 전체 | 1184/1185. 실패 1건은 `CameraOcclusionFadeTests.VariantKeepers_CoverEveryEnvironmentHoleVariant` — 같은 날 20:33에 바뀐 Z04 나무 재질(이 작업과 무관)의 셰이더 조합이 원인으로 보인다 |
| 게임 중 충돌·보스 이동 | NOT RUN |

## 남은 일·위험
- 기둥 박스 콜라이더(깊이 4.13m)가 전투 구역 안으로 약 2.1m 들어온다 (x −68.6 ~ −67.4, −58.6 ~ −57.4). 보스·플레이어가 기둥에 막힐 수 있다. Play 미확인.
- 제사상 콜라이더도 구역 안으로 약 0.6m 들어온다.
- 텍스처는 1024 그대로라 4.5m 크기에서는 가까이 보면 흐릴 수 있다.
- 힉스필드 생성물 라이선스와 참고 이미지 출처는 "미확인"이다.
- 뒷면·바닥면은 생성기가 지어낸 부분이다. Blender 렌더로는 깨진 곳이 보이지 않았다.
- 멍석(굿판 깔개) 텍스처는 아직 만들지 않았다.
