---
id: DESIGN-ART-011
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-09
read_when:
  - "지전·종이꽃 줄(PF_JijeonLine)을 걸거나 길이·개수를 바꿀 때"
---

# 지전·종이꽃 줄 (미니보스 2 굿판)

## 목적
미니보스 2 굿판에 거는 줄이다. 처진 줄에 엽전 모양으로 오린 지전 14장과 흰 종이꽃 6송이가 달려 있다. 기획서 [Art_Concept.md §7](Art_Concept.md)의 굿판 무구(지전, 종이꽃)이고, 색은 기획서 색표의 바랜 흰색(#D9D2C3)이다. 개발자 지시(2026-12-09, "지전·종이꽃을 매단 줄 … 힉스필드로 만들고")로 만들었다. 낱개 프리팹이고 거는 곳은 개발자가 정한다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_JijeonLine.prefab` | 자식 `JijeonLine`(모델). 콜라이더 없음 |
| 모델 | `Models/Props/JijeonLine/SM_JijeonLine.fbx` | 424 삼각형 (줄 288 + 지전 112 + 종이꽃 24) |
| 텍스처 | `Textures/Props/JijeonLine/T_JijeonLine_BC`(알파 포함), `_N` | 파일 1024, 임포트 Max Size 512. 왼쪽 절반 지전 1장, 오른쪽 위 종이꽃 머리 |
| 재질 | `Materials/Props/JijeonLine/M_JijeonLine` | 셰이더 `SH_ENV_ClothSway`, Alpha Clip 0.5, 양면, 큐 2450 |

- 피벗은 줄 왼쪽 끝. 줄은 로컬 +X로 6m 뻗고 가운데가 0.4m 처진다. 양 끝을 기둥·처마 등에 맞춰 건다.
- 흔들림: 줄·종이꽃·지전 윗변은 가중치 0(고정), 지전은 아래로 갈수록 1. 셰이더 설명은 [Prop_ObangFlag.md](Prop_ObangFlag.md) "천 흔들림 셰이더".
- 지전 카드는 ±25° 무작위로 돌려 달았다 (시드 7, 다시 만들어도 같은 모양).
- 카메라 가림 구멍 페이드 대상이 아니다 (URP Lit이 아님).
- 씬 견본 (2026-12-09): `LV_Game_Gyeongbokgung` `MiniBoss02_Props/PF_JijeonLine`, (−58.5, 2.3, 251.5) 회전 0. 오방기 견본 백기 장대에서 청기 장대까지 6m를 깃발 아래로 건너간다. 밤 역광은 천 투과광(`_Translucency` 0.7)과 오방기 뒤 조명 `ObangBackLight`로 밝혔다 ([Prop_ObangFlag.md](Prop_ObangFlag.md) "측정: 천 투과광").

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 (`build_jijeon.py`) |
|---|---|---|
| 줄 길이 / 처짐 / 굵기 | 6.0m / 0.4m / 지름 2.4cm | `LENGTH`, `SAG`, `ROPE_R` |
| 지전 | 14장, 길이 0.9m(장마다 0.85~1.05배), 폭은 그림 비율(약 0.15m) | `JIJEON_N`, `JIJEON_H` |
| 종이꽃 | 6송이, 지름 0.32m, 십자 카드 2장 | `FLOWER_N`, `FLOWER_D` |
| 흔들림 | 폭 0.06m, 속도 2.6, 파동 0.5, 잔떨림 0.4 | 재질 `_Sway*` |
| 투과광 | 0.7 (종이가 천보다 얇음), 각도 wrap 0.5 | 재질 `_Translucency`, `_TranslucencyWrap` |

## 만드는 방법
1. 그림: 힉스필드 GPT Image 2.6 (job `32a5a7ec…`), 파란 배경 위 지전 1장 + 종이꽃 1송이. 프롬프트는 [AI_Asset_Sources.md](AI_Asset_Sources.md) P42. 결과가 1024 × 688이라 지전은 약 1.5배 늘려 담았다.
2. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/jijeon/build_jijeon.py`를 Blender 헤드리스로 실행한다: 파란 배경 제거(알파)·파란 기 빼기, 종이꽃 줄기 잘라 냄, 아틀라스, 투명한 곳은 종이 평균색으로 채움(밉맵 파란 테 방지), 노멀은 밝기에서 계산, 메시·정점 색, FBX.

## 검증 (2026-12-09)
| 항목 | 결과 |
|---|---|
| EditMode `MiniBoss02ClothPropsTests.JijeonLine_Prefab_AlphaClipSwayWithoutCollider`, 텍스처 크기 | PASS |
| 고정 확인 (흔들림 0 vs 0.5 렌더 비교) | PASS: 가중치 0 정점 위치 픽셀 0/166 변화, 지전 3/4 높이 5×5 창 167/350 변화 |
| 캡처 | `Docs/AI/Captures/MB2_Props_20261209/obang_jijeon_frontlit.png` |
| Play | NOT RUN |
| 측정 | [Prop_ObangFlag.md](Prop_ObangFlag.md) "측정" (오방기와 함께 잼) |

## Play 체크리스트 (개발자)
1. 건 위치에서 줄 양 끝이 붙을 곳에 닿는지 (길이 6m 고정, 다른 길이는 프리팹 X 스케일로 늘리면 지전도 넓어진다).
2. 지전 아래쪽만 살랑이고 줄·꽃은 가만히 있는지.
3. 가까이서 종이 가장자리에 파란 테가 보이지 않는지.

## 남은 일·위험
- 종이꽃 가장자리에 아주 옅은 보라 기가 남아 있다 (파란 배경 번짐).
- 길이가 다른 줄이 필요하면 `LENGTH`를 바꿔 다른 이름의 FBX로 만든다 (스케일로 늘리면 카드도 늘어난다).
- 힉스필드 생성물 라이선스는 "미확인"이다.
