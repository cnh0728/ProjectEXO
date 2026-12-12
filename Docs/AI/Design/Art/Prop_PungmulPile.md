---
id: DESIGN-ART-012
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-09
read_when:
  - "풍물 악기 더미(PF_PungmulPile)를 배치하거나 다시 만들 때"
---

# 풍물 악기 더미 (미니보스 2 굿판)

## 목적
미니보스 2(상모 화랭이, 풍물패 재인) 굿판에 풍물패가 악기를 내려놓고 사라진 느낌을 주는 장식 소품. 장구만 있던 풍물 느낌을 채운다. 개발자 지시("풍물악기 더미 최대 2천 폴리곤", 2026-12-09)로 만들었다. 기획 문서(Art_Concept)에는 없는 소품이다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_PungmulPile.prefab` | 자식 `PungmulPile`(모델) + 루트 박스 콜라이더 중심 (0, 0.62, 0), 크기 1.40 × 1.23 × 1.15m |
| 모델 | `Models/Props/PungmulPile/SM_PungmulPile.fbx` | 1,920 삼각형 (상한 2,000) |
| 텍스처 | `Textures/Props/PungmulPile/T_PungmulPile_BC`, `_N`, `_MASK` | 파일 1024, 임포트 Max Size 512 |
| 재질 | `Materials/Props/PungmulPile/M_PungmulPile` (URP Lit, `M_Janggu` 복사 후 텍스처 교체, MASK를 메탈릭·AO 맵으로) | — |

- 징(세워 둠), 북(옆으로 누움), 꽹과리(바닥), 소고 2개(위), 소고에 바랜 청·황·백 천 조각.
- 피벗은 바닥 가운데, 정면(징 쪽)이 로컬 +Z.
- LOD 없음 (가이드 §2 작은 소품). 조명 없음.
- 색: 바랜 놋쇠·나무색. 빨강은 가이드상 피·처형 흔적 전용이라 북통을 붉은 옻칠로 하지 않았다.
- 씬 견본 (2026-12-09, 개발자 승인 계획): `LV_Game_Gyeongbokgung` `MiniBoss02_Props/PF_PungmulPile`, (−66.9, 0, 254.2), 회전 Y 152(정면이 전장 가운데 쪽). 처음엔 장구 뒤 (−68.6, 0, 251.6)에 놓았는데 화톳불 빛이 안 닿아 거의 안 보여 화톳불 `PF_Brazier_B` 뒤쪽으로 옮겼다. 위치는 개발자가 옮긴다. 콜라이더가 있어 배치가 끝나면 NavMesh를 다시 굽는다 (안 구움).

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 가로 폭 | 1.4m (높이 1.23m, 깊이 1.15m). 실제의 약 1.5배, 보스(3.5m) 옆에서 묻히지 않게. 징이 커서 높이가 계획(0.8m)보다 높다 | `build_pungmul.py` `WIDTH` |
| 면 수 상한 | 2,000 | Tripo P2 `face_limit` |

## 만드는 방법
1. 참고 이미지: 힉스필드 GPT Image 2.6 (job `db6165cd…`), 프롬프트 [AI_Asset_Sources.md](AI_Asset_Sources.md) P43.
2. Tripo P2 이미지→3D (job `00a4a34a…`, `face_limit` 2000, PBR, standard).
3. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/pungmul/build_pungmul.py`(장구 스크립트에서 주축 정렬을 빼고 가로 폭 기준 크기)를 Blender 헤드리스로 실행: 크기·피벗, 텍스처 2K→1K, ORM→MASK, FBX.
4. FBX·텍스처를 같은 이름으로 덮어쓰면 GUID가 유지된다.

## 검증 (2026-12-09)
| 항목 | 결과 |
|---|---|
| 삼각형 수 (Unity 메시) | PASS: 1,920 |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| MASK 채널 평균 (메탈 0.17, AO 1.0, 스무스니스 0.16) | 확인 |
| EditMode `MiniBoss02GutPropsTests` 3개 (+ 기존 `MiniBoss02ClothPropsTests` 5개) | PASS 8/8 |
| 씬 캡처 `Docs/AI/Captures/MB2_Props_20261209/pungmul_near.png` | 확인: 화톳불 빛에 징·북이 보임 |
| 콘솔 Error | PASS: 0건 |
| 게임 중 모습·충돌 | NOT RUN |

### 측정 (새 소품, 놓기 전·후)
조건: 에디터, `LV_Game_Gyeongbokgung` 실제 조명, 전투 밖, 후처리 켬, 1280 × 720, 60회 렌더 + 1픽셀 읽기로 GPU 대기, 8회 중앙값, 2회 반복 (ms).

| 시점 | 전 | 후 |
|---|---|---|
| 악기 더미 쪽 카메라 (−64.5, 1.8, 246.5) | 2.628 · 2.318 | 2.266 · 2.236 |
| 처형 흔적 쪽 카메라 (−68.5, 1.8, 233.5) | 3.563 · 3.554 | 3.377 · 3.419 |

놓은 뒤가 오히려 조금 빠르다. 반복 차이(약 0.3 ms) 안이라 에디터 측정으로는 차이가 없다고 본다. 같은 카메라 방향은 처음 놓은 자리를 보고 있어, 옮긴 뒤의 자리도 화면 안에 있지만 화면 가운데는 아니다. 빌드·GPU 프로파일러 시간과 드로우콜 수는 NOT RUN. 늘어난 것: 렌더러 2개, 재질 2개, 삼각형 2,280.

## 남은 일·위험
- 소고 천 조각이 얇은 면이라 뒤에서 보면 한쪽 면만 보일 수 있다 (생성 메시는 단면).
- 2,000 삼각형이라 조임줄·끈이 각지다 (장구와 같은 한계).
- 박스 콜라이더가 징과 북 사이 빈 곳까지 막는다.
- 힉스필드 생성물 라이선스는 "미확인"이다.
