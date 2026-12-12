---
id: DESIGN-ART-005
area: art
type: asset-note
status: implemented
related_decisions: [DEC-100, DEC-101]
last_verified: 2026-12-08
read_when:
  - "줄타기 소품(PF_Tightrope)을 배치하거나 길이·높이를 바꿀 때"
---

# 줄타기 소품 (미니보스 2 장식)

## 목적
미니보스 2(상모 화랭이, 재인) 전장에 놓는 장식 소품이다. 플레이어와 상호작용하지 않는다 (2026-12-08 개발자 확인). 같은 날 개발자 지시로 보스 등장 연출(줄 위 등장)에 쓸 수 있게 줄을 높이고 뼈를 넣었다 — 연출 자체는 아직 계획 승인 전이다. 기획 문서(Art_Concept §7)에는 아직 없는 소품이고, 개발자가 준 줄타기 공연 사진을 예시로 만들었다.

## 구성
| 에셋 | 경로 (`Assets/Art/Environment/Gyeongbokgung/` 아래) | 삼각형 | 텍스처 |
|---|---|---|---|
| 프리팹 | `Prefabs/Props/PF_Tightrope.prefab` | 합계 3,490 | — |
| 줄 | `Models/Props/Tightrope/SM_Tightrope_Rope.fbx` | 216 | `T_Tightrope_Rope_BC`, `_N` (512) |
| X자 기둥 (2개 배치) | `Models/Props/Tightrope/SM_Tightrope_Post.fbx` | 1,637 | `T_Tightrope_Post_BC`, `_N`, `_MASK` (1024) |
| 재질 | `Materials/Props/Tightrope/M_Tightrope_Rope`, `M_Tightrope_Post` (URP Lit) | — | — |

- 프리팹 피벗은 두 기둥 사이 바닥 가운데다. 줄은 로컬 X축 방향이다.
- 줄은 기둥 사이 구간 + 양쪽 기둥에서 바닥 말뚝 자리까지 내려가는 구간이 한 메시다. 말뚝 모델은 없다.
- 줄은 스킨 메시다 (`SkinnedMeshRenderer`, 임포트 Animation Type = Generic, 아바타 없음). 뼈는 `Tightrope_Rig/Rope_Root` 아래 `Rope_01`~`Rope_07` 7개가 기둥 사이에 1.25m 간격(x −3.75 ~ +3.75)으로 놓이고 서로 부모·자식이 아니다. 뼈 하나의 로컬 위치를 내리면 그 자리만 처지고 이웃 뼈까지 직선으로 이어진다. 기둥에 묶인 곳과 바닥으로 내려가는 구간은 `Rope_Root`에 붙어 움직이지 않는다.
- 뼈를 움직이는 컴포넌트·애니메이션은 아직 없다. 지금은 가만히 있는 줄이다.
- 콜라이더는 기둥마다 박스 1개(1.16 × 7.33 × 4.13m)다. 줄에는 없다.
- LOD는 없다 (가이드 §2: 큰 소품만 LOD). 그림자·정적 플래그는 기본값이다.

## 임시 수치 (기획 값 없음)
| 항목 | 값 | 바꾸는 곳 |
|---|---|---|
| 기둥 간격 | 10m | `build_rope.py` `SPAN`, 프리팹 기둥 위치 ±5 |
| 줄 높이 | 5.5m (가운데 처짐 0.25m). 보스 머리 3.47m보다 위 | `build_rope.py` `HEIGHT`, `SAG` |
| 줄 굵기 | 지름 3cm | `build_rope.py` `RADIUS` |
| 바닥 고정점 | 기둥 밖 6.4m (전체 폭 22.8m) | `build_rope.py` `TAIL_RUN` |
| 줄 조절 뼈 | 7개 | `build_rope.py` `CONTROLS` |
| 기둥 높이 | 7.33m (묶음 중심 4.91m) | `build_post.py` `CROSS_HEIGHT` |

## 만드는 방법
- 줄 텍스처와 기둥 참조 이미지는 힉스필드 GPT Image 2.6, 기둥 메시는 Tripo P2 이미지→3D다. 출처와 프롬프트는 [AI_Asset_Sources.md](AI_Asset_Sources.md) P36, P37.
- 줄 메시는 생성 3D가 아니라 Blender 스크립트로 만든 6각 원통이다 (가늘고 긴 물건은 이미지→3D가 깨진다, 가이드 §3-4). 텍스처는 원통 둘레에 꼬임 3가닥이 한 바퀴 돌도록 자른 타일링이다.
- 작업 파일은 저장소 밖 `C:\Users\namyo\wkspaces\ProjectEXO_BlenderWork\Tightrope\`에 있다. `build_rope.py`(텍스처 보정 + 줄 메시) → `build_post.py`(기둥 크기·피벗·텍스처 변환 + 미리보기) 순서로 Blender 헤드리스 실행한다.
- 길이·높이를 바꾸면 줄 FBX를 다시 내보내 덮어쓰고(같은 파일명이면 GUID 유지) 프리팹의 기둥 위치·박스 콜라이더를 맞춘다. `build_rope.py`의 텍스처 원본 인자는 절대 경로로 준다. 3.0m 판 스크립트는 `*.bak_3m`으로 남겼다.

## 검증 (2026-12-08)
| 항목 | 결과 |
|---|---|
| 삼각형 수 (Unity 메시) | PASS: 줄 216, 기둥 1,637 |
| 줄 스킨 (뼈 8개, 정점 133개 중 56개가 두 뼈에 걸침) | PASS |
| 뼈를 내렸을 때 줄이 휘는가 (가운데 −0.6m → 줄 최저 5.23 → 4.63m, 구운 메시로 캡처) | PASS |
| 임포트 회전·스케일 | PASS: 회전 0, 스케일 1 |
| 프리팹 재질·텍스처 참조 누락 | PASS: 0건 |
| MASK 채널 (평균 R 0.01, G 1.0, A 0.27) | PASS |
| 콘솔 Error | PASS: 0건 |
| 보스 프리팹 옆 크기 비교 (에디터 미리보기 캡처) | PASS: 줄이 보스 머리 위 약 1.8m |
| 씬 배치 모습 | PASS: 에디터 캡처로 확인 (Play 아님) |

## 남은 일·위험
- **배치 (2026-12-08):** 처음 원칙은 "전투 가능 지역 밖, 울타리 역할"이었고, 같은 날 개발자 지시("전투 구역이랑 딱 겹치게")로 줄을 `MiniBoss02_Arena` 남쪽 변 바로 위(-63, 0, 221.2)에 놓았다. 위치·콜라이더 위험은 [Prop_RitualAltar.md](Prop_RitualAltar.md) "씬 배치".
- 줄을 스킨 메시로 바꾸면서 줄 FBX의 임포트 설정(Animation Type None → Generic)과 프리팹 안 줄 오브젝트 구조가 바뀌었다. 프리팹에서 줄 재질을 다시 연결했다.
- 에디터 미리보기에서는 스킨 변형이 그려지지 않아 구운 메시로 확인했다. 실행 중 변형은 NOT RUN.
- 힉스필드 생성물 라이선스는 "미확인"이다.
- 줄이 기둥에서 꺾이는 곳은 각이 진다. 가까이서 보면 눈에 띌 수 있다.
- 기둥 박스 콜라이더는 X자 빈 공간까지 막는다 (폭 4.1m). 통로에 놓으면 길을 막는다.

## 등장 컷씬에서의 쓰임 (2026-12-09)
미니보스 2 등장 컷씬에서 보스가 이 줄 위를 걷는다. 프리팹에 `RopeSagUnderFeet`(발밑 처짐)가 붙었고 씬 인스턴스의 `Walker`가 보스를 가리킨다. 씬 인스턴스의 자식 `IntroStagePoint`가 컷씬 때 보스가 옮겨지는 자리다(줄을 옮기면 같이 간다). **줄 길이·높이를 바꾸면 컷씬 클립을 다시 구워야 한다** — `Design/Gameplay/MiniBoss02/19_Intro_RopeCutscene.md` §8.
