---
id: DESIGN-ART-008
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-08
read_when:
  - "장구 소품(PF_Janggu)을 배치하거나 크기를 바꿀 때"
---

# 장구 소품 (미니보스 2 장식)

## 목적
미니보스 2(상모 화랭이) 굿판에 놓는 장식 소품이다. 옆으로 눕힌 낡은 장구로, 붉은 옻칠 통·가죽 북면 2개·조임줄·가죽 조이개가 있다. 개발자 지시("장구 2천 폴리곤 이하로 생성 힉스필드", 2026-12-08)로 만들었다. 기획 문서(Art_Concept)에는 없는 소품이다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 값 |
|---|---|---|
| 프리팹 | `Prefabs/Props/PF_Janggu.prefab` | 자식 `Janggu`(모델) + 박스 콜라이더 1.40 × 1.21 × 1.14m |
| 모델 | `Models/Props/Janggu/SM_Janggu.fbx` | 1,920 삼각형 (작은 소품 예산 0.5~3천) |
| 텍스처 | `Textures/Props/Janggu/T_Janggu_BC`, `_N`, `_MASK` | 파일 1024, 임포트 Max Size 512 (가이드 §3-5 작은 소품) |
| 재질 | `Materials/Props/Janggu/M_Janggu` (URP Lit, `M_RitualAltar` 복사 후 텍스처 교체) | — |

- 피벗은 바닥 가운데다. 통의 축이 로컬 X이고 옆으로 누운 자세다.
- LOD 없음 (가이드 §2). 조명·파티클 없음.
- 씬 배치 (2026-12-08, 개발자 지시 "제사상 앞에 놓아"): `LV_Game_Gyeongbokgung` `MiniBoss02_Props/PF_Janggu`, 위치 (-54.18, 0, 232.07), 회전 Y 60. 제사상 정면 2.2m 앞, 오른쪽으로 0.9m, 제사상 기준 150° 돌린 자리다. 제사상을 따라가지 않는다.

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 길이 | 1.4m (북면 지름 약 1.2m). 실제 크기(약 0.7m)의 2배 — 보스(3.5m)·제사상(4.5m) 옆에서 묻히지 않게 | `build_janggu.py` `LENGTH` |
| 면 수 상한 | 2,000 | 힉스필드 Tripo P2 `face_limit` |

## 만드는 방법
1. 참고 이미지: 힉스필드 GPT Image 2.6, 프롬프트는 [AI_Asset_Sources.md](AI_Asset_Sources.md) P39.
2. Tripo P2 이미지→3D (`face_limit` 2000, PBR, standard).
3. 저장소 밖 `ProjectEXO_BlenderWork/MB2_Props/janggu/build_janggu.py`를 Blender 헤드리스로 실행한다: 축 정렬, 크기·피벗, 텍스처 2K→1K, ORM→MASK, FBX.
4. FBX·텍스처를 같은 이름으로 덮어쓴다 (GUID 유지).

- 참고 이미지가 비스듬한 구도라 생성 메시의 통 축이 기울어 나온다. 스크립트가 정점의 가장 긴 주축을 X에 맞춘다. 길이와 지름이 비슷해지면 이 방법은 틀릴 수 있으니 다시 뽑으면 미리보기로 확인한다.

## 검증 (2026-12-08)
| 항목 | 결과 |
|---|---|
| 삼각형 수 (Unity 메시) | PASS: 1,920 |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| 텍스처 크기 (임포트 후) | PASS: 512 × 3장 |
| MASK 채널 평균 (메탈 0.02, AO 1.0, 스무스니스 0.21) | PASS |
| 프리팹 재질·텍스처 참조 | PASS |
| 제사상 앞에 임시로 세워 본 모습 (에디터 캡처, 임시 물체는 삭제) | PASS |
| 콘솔 Error | PASS: 0건 |
| 게임 중 모습·충돌 | NOT RUN |

## 남은 일·위험
- 조임줄이 면 수가 적어 각진 막대처럼 보인다. 가까이 잡는 컷에서는 눈에 띌 수 있다.
- 박스 콜라이더는 통의 잘록한 허리 빈 공간까지 막는다.
- 힉스필드 생성물 라이선스는 "미확인"이다.
- 콜라이더가 전투 구역 안에 있다. 보스·플레이어가 걸릴 수 있다. Play 미확인.
