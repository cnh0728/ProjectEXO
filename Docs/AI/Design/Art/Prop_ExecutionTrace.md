---
id: DESIGN-ART-013
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-09
read_when:
  - "처형 흔적 소품(PF_ExecutionTrace)을 배치하거나 모양을 바꿀 때"
---

# 처형 흔적 소품 (미니보스 2 굿판)

## 목적
미니보스 2는 "왕 앞에서 권신을 풍자하다 처형된 재인"이다 (Art_Concept). 그 처형을 사람·피 없이 간접적으로 암시하는 바닥 소품. 개발자 지시("단두대나 형틀 등 처형흔적 간접적 암시, 500폴리곤 이내", 2026-12-09)로 만들었다. 단두대는 서양 형구라 조선 형구인 **목칼**(죄인 목에 씌우던 긴 나무판)로 바꿨다 (계획 승인).

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_ExecutionTrace.prefab` | 자식 `ExecutionTrace`(모델), 콜라이더 없음 |
| 모델 | `Models/Props/ExecutionTrace/SM_ExecutionTrace.fbx` | 360 삼각형 (상한 500): 목칼 48, 거적 80, 새끼줄 2토막 232 |
| 텍스처 | `Textures/Props/ExecutionTrace/T_ExecutionTrace_BC`, `_N` | 아틀라스 1024 (왼쪽 나무, 오른쪽 짚), 임포트 Max Size 512 |
| 재질 | `Materials/Props/ExecutionTrace/M_ExecutionTrace` (URP Lit, 노멀 맵, 스무스니스 0.12) | — |

- 빈 목칼이 거적 위에 비스듬히 놓이고, 끊어진 새끼줄 두 토막이 흩어져 있다. 피 얼룩 없음 (계획 기본값).
- 피벗은 바닥 가운데. 크기 2.29 × 1.15 × 0.19m (새끼줄 한 토막이 거적 밖으로 뻗어 계획 1.6 × 1.0보다 길다).
- 콜라이더 없음: 바닥에 낮게 깔려 길을 막지 않고 NavMesh에도 영향이 없다.
- 거적 짚 결은 멍석 텍스처(`T_Meongseok_BC`, P40) 가운데를 잘라 다시 썼다.
- 씬 견본 (2026-12-09): `LV_Game_Gyeongbokgung` `MiniBoss02_Props/PF_ExecutionTrace`, (−71.6, 0, 232.6), 회전 Y 25. 전장 남서쪽 구석, 화톳불 `PF_Brazier_B (1)` 남쪽 3.6m. 화톳불 빛이 조금만 닿아 어둡게 보인다 (간접 암시라 일부러 두었다). 위치는 개발자가 옮긴다. 이어서 개발자 지시로 화톳불 `PF_Brazier_B (2)`를 복사해 바로 옆 (−72.85, 0, 230.93)에 두었다. 같은 카메라 밝기: 거적 0.016 → 0.067, 목칼 윗면 0.014 (나무색이 어둡고 빛이 판 뒤쪽에서 와서 거의 그대로). 렌더 시간 (그 쪽 카메라, 60회 × 8 중앙값, 2회): 전 3.551·3.260 → 후 3.454·3.571 ms, 반복 오차 안. 캡처 `execution_near_before.png`, `execution_near_after.png`.

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 (`build_execution.py`) |
|---|---|---|
| 목칼 | 1.63 × 0.42 × 0.08m, 목 구멍 반지름 0.11m(8각), 한쪽 끝에서 0.39m. 실제(약 1.25 × 0.32m)의 1.3배 | `SCALE`, `CANGUE_*`, `HOLE_*` |
| 거적 | 1.9 × 1.15m, 8 × 5 격자, 한쪽 끝이 말려 올라감 | `MAT_*` |
| 새끼줄 | 지름 5cm, 5각 단면 | `ROPE_R`, `ROPE_SIDES` |

## 만드는 방법
1. 나무 텍스처: 힉스필드 GPT Image 2.6 (job `6ca1e4e6…`), 프롬프트 [AI_Asset_Sources.md](AI_Asset_Sources.md) P44.
2. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/execution/build_execution.py`를 Blender 헤드리스로 실행: 나무+짚 아틀라스, 노멀은 밝기에서 계산, 목칼·거적·새끼줄을 bmesh로 직접 만들어 삼각형 수를 정확히 쥔다 (500 넘으면 스크립트가 멈춤), FBX.
3. 500 삼각형으로 메시를 생성하면 모양이 뭉개져서 형태는 직접 만들고 그림은 텍스처로만 썼다 (지전 줄과 같은 방식).

## 검증 (2026-12-09)
| 항목 | 결과 |
|---|---|
| 삼각형 수 (Unity 메시) | PASS: 360 |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| EditMode `MiniBoss02GutPropsTests` | PASS (8/8 중) |
| 씬 캡처 `Docs/AI/Captures/MB2_Props_20261209/execution_near.png` | 확인: 어둡지만 판·구멍·새끼줄 윤곽이 보임 |
| 콘솔 Error | PASS: 0건 |
| 게임 중 모습 | NOT RUN |

측정은 [Prop_PungmulPile.md](Prop_PungmulPile.md) "측정"과 같다 (두 소품을 함께 놓고 쟀다).

## 남은 일·위험
- 화톳불을 옆에 두었지만 목칼 판은 여전히 어둡다. 거적과 새끼줄 윤곽으로 알아보게 된다.
- 옆 화톳불에 박스 콜라이더가 있다. 배치가 끝나면 NavMesh를 다시 굽는다.
- 목칼 구멍이 8각이라 가까이서 각져 보인다.
- 거적 한 면만 있어 아래에서는 안 보인다 (바닥에 붙어 있어 문제없음).
- 힉스필드 생성물 라이선스는 "미확인"이다.

- 2026-12-09 개발자 Play 확인: 보스가 이 소품 위를 지나간다(콜라이더 없음 → NavMesh에 안 잡힘). 지나가도 되는 소품이라 그대로 두기로 함.
