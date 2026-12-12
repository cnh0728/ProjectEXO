---
id: DESIGN-ART-009
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-08
read_when:
  - "멍석 소품(PF_Meongseok)을 깔거나 크기·색을 바꿀 때"
---

# 멍석 소품 (미니보스 2 굿판 깔개)

## 목적
미니보스 2(상모 화랭이) 굿판 바닥에 까는 낡은 짚 멍석이다. 개발자 지시("멍석 텍스처 제작", 2026-12-08)로 만들었다. 낱장 프리팹이고 배치는 개발자가 직접 한다 ("낱개로 주세요, 내가 알아서 할게요"). 기획 문서(Art_Concept)에는 없는 소품이다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_Meongseok.prefab` | 자식 `Mat`(평면, 바닥에서 1.2cm 띄움). 콜라이더 없음, 그림자 드리우기 끔 |
| 모델 | `Models/Props/Meongseok/SM_Meongseok.fbx` | 평면 1장, 2 삼각형, 7.0 × 4.5m |
| 텍스처 | `Textures/Props/Meongseok/T_Meongseok_BC`(알파 포함), `_N` | 1024. `_MASK`는 없다 |
| 재질 | `Materials/Props/Meongseok/M_Meongseok` (URP Lit, Alpha Clip 0.5, 메탈 0, 스무스니스 0.08) | 셰이더 키워드 `_ALPHATEST_ON _NORMALMAP` |

- 피벗은 가운데 바닥, 긴 변이 로컬 X다.
- 텍스처는 멍석 한 장(가로 1.554 : 세로 1)을 정사각형에 눌러 담았다. 평면이 그 비율이라 원래 모양으로 펴진다. 프리팹 크기를 한 축만 바꾸면 짚 결이 늘어난다.
- 여러 장을 겹쳐 깔 때는 장마다 높이를 2mm쯤 다르게 해야 겹친 곳이 깜빡이지 않는다.
- 씬에는 견본 1장을 제사상 아래에 놓았다: `MiniBoss02_Props/PF_Meongseok`, (-62.32, 0, 248.67), 회전 Y 235.8.

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 한 장 크기 | 7.0 × 4.5m | `build_plane.py` `LENGTH` |
| 채도·밝기 배율 | 0.7 / 0.85 (원본 짚 색이 궁 바닥에서 너무 노랗다) | `build_meongseok.py` `SAT`, `BRIGHT` |
| 노멀 세기 | 3.0 | `build_meongseok.py` `NORMAL_STRENGTH` |

## 만드는 방법
1. 위에서 내려다본 멍석 이미지: 힉스필드 GPT Image 2.6, 파란 배경. 프롬프트는 [AI_Asset_Sources.md](AI_Asset_Sources.md) P40.
2. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/meongseok/build_meongseok.py`: 파란 배경 제거(알파), 멍석 영역만 잘라 1024로, 채도·밝기 보정, 밝기에서 노멀 계산.
3. `build_plane.py`: 평면 FBX.

## 쓰지 않는 에셋
`Prefabs/Props/PF_MeongseokField.prefab`, `Models/Props/Meongseok/SM_MeongseokField.fbx`(멍석 20장을 이어 붙인 30.8 × 21.8m 메시 1개, 40 삼각형, `build_field.py`)는 먼저 만들었다가 개발자가 낱장을 원해 씬에서 뺐다. 어디에서도 참조하지 않는다. 지울지는 개발자가 정한다.

## 검증 (2026-12-08)
| 항목 | 결과 |
|---|---|
| 메시 크기·삼각형 수 | PASS: 7.00 × 4.50m, 2 삼각형 |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| 재질·텍스처 참조, 알파로 가장자리 잘림 (큰 판 캡처에서 확인) | PASS |
| 낱장 프리팹 씬 캡처 | NOT RUN |
| 구멍 셰이더 조합 테스트(`CameraOcclusionFadeTests.VariantKeepers_CoverEveryEnvironmentHoleVariant`)에 이 재질 조합이 걸리는지 | NOT RUN (실행 중 중단됨) |
| 콘솔 Error | NOT RUN |

## 남은 일·위험
- 가운데 돌길(어도)은 바닥보다 높아서 멍석이 그 밑으로 들어간다. 길을 넘겨 깔 수 없다.
- 재질의 셰이더 키워드 조합이 카메라 가림 구멍 셰이더 변형 목록에 없으면 위 테스트가 실패할 수 있다. 확인하지 못했다.
- 노멀은 밝기에서 계산한 것이라 굴곡이 얕다.
- 힉스필드 생성물 라이선스는 "미확인"이다.
