# 미니보스 2 §13. 흥 넣기 1단계 — 고개·상체 따라가기, 장단 들썩임

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md)

상태: **A·B implemented** (2026-12-08, 개발자 승인 "계획대로 진행"). C(P01·대기·걷기 클립)와 전투 전 소고 동작은 **계획 단계**. Play NOT RUN. DEC 번호는 서버 최신 번호 확인 뒤 기록한다(새 데이터 필드·새 데이터 에셋).

## 1. 목적
개발자 피드백(2026-12-08): "너무 정적이야, 흥이 안나 이거 소리꾼인데", "상모 돌릴 때 고개도 같이 돌고 몸도 숙여져야". 기획 키워드는 장단(`Art_Concept.md:159`), 페이즈 2는 "빨라지는 굿 장단".
이전에는 끈만 데이터 곡선으로 돌고 몸은 클립 그대로였다(P01은 주인공 대기 클립).

## 2. A — 끈 따라 도는 고개·상체
- 끈 뿌리 방향(적 기준)에서 고개 기울기·돌림과 상체 기울기를 계산한다: `ChainBodyFollowRules.Compute` (`Assets/Scripts/Combat/Core/ChainBodyFollowRules.cs`).
- `BoneChainMotion.Apply`가 끈 방향을 정하기 **전에** `BoneChainBodyFollow.Apply`를 부른다. 끈이 머리 본의 자식이라 몸을 먼저 움직여야 끈 뿌리가 따라온다.
- 끈과 같은 시간값·같은 섞기 비율을 써서 피어마다 같은 자세가 된다(끈 뿌리 위치 = 판정 위치).
- 크기는 움직임 데이터마다 `BoneChainMotionData.Follow`에 둔다. 0이면 몸은 클립 그대로.

### 임시값 (기획에 없음 — AI 제안값, Play 뒤 조정)
| 에셋 | 고개 기울기 | 고개 돌림 | 고개 앞섬 | 상체 기울기 | 낮을 때 추가 | 상체 앞섬 |
|---|---|---|---|---|---|---|
| `DA_ChainMotion_MB2_P01` | 20 | 20 | 35 | 12 | 15 | 20 |
| `DA_ChainMotion_MB2_P02` | 12 | 15 | 35 | 3 | 0 | 20 |
| `DA_ChainMotion_MB2_P03` | 14 | 0 | 30 | 10 | 8 | 20 |
| `DA_ChainMotion_MB2_P04` | 16 | 0 | 30 | 8 | 10 | 20 |
| `DA_ChainMotion_MB2_Idle` | 10 | 8 | 30 | 5 | 0 | 20 |
| `DA_ChainMotion_MB2_Walk` | 0 | 0 | 0 | 0 | 0 | 0 |

P02는 처음 18/10/10으로 넣었더니 끈이 지면을 뚫어(최저 −0.13m) 줄였다 — 앉은 자세는 앵커가 1.3m다.

### 판정 전·후 (EditMode `MiniBoss02HitMatch`, 268칸, 60Hz, 에디터)
| 공격 | 닿는 칸 전 → 후 | 안 닿는데 맞음 전 → 후 | 끈 최저 높이 전 → 후 |
|---|---|---|---|
| P01 | 101 → 130 | 25 → 15 | 0.55 → 0.27m |
| P02 | 232 → 223 | 6 → 13 | 0.44 → 0.19m |
| P03 | 128 → 151 | 20 → 21 | 0.70 → 0.77m |
| P04 | 84 → 94 | 20 → 18 | 0.87 → 0.53m |

지면 기준은 0.1m. 계산 비용은 본 5개 회전(척추 3 + 목·머리 2)이며 시간 측정은 NOT RUN.

## 3. B — 장단 들썩임
- 컨트롤러에 덧입힘 층 `Beat`(Additive)와 `BeatSpeed` 파라미터를 추가했다. 클립 `A_MB2_BeatBounce`(2박 = 1.2초, 100 BPM 기준)는 Blender로 만든 어깨 들썩임 + 팔·상체 흔들림만 담는다(다리·골반 없음).
- 골반 들썩임은 코드가 한다: `EnemyBeatBounce.LateUpdate`가 박자(덧입힘 층 상태의 진행도 × 2)에 맞춰 골반을 내리고 좌우로 싣고, 두 뼈 계산(`EnemyBeatRules.SolveKnee`)으로 무릎을 굽혀 발목을 애니메이션이 둔 자리에 그대로 둔다. 발 회전도 되돌린다.
- 처음에는 다리 굽힘을 덧입힘 클립에 넣었으나 폐기했다(2026-12-08 개발자 Play: "다리 밑으로 다리가 들썩이는 느낌"). 이미 무릎을 140°로 굽힌 대기 자세에 굽힘이 더해져 골반은 7cm만 내려가고 발이 최대 29cm 들렸다.
- `EnemyBeatBounce`(보스 프리팹 루트)가 층 세기와 빠르기를 정한다. `bGroggy`가 켜지거나 기본 층 상태 태그가 `BeatStop`(그로기·사망)이면 0.25초에 멈춘다(기획 "장단이 멈추고").
- 페이즈 2: 피드백 데이터의 유지 연출 줄(`PhaseTwoLook`, `PF_FX_MB2_BeatTempo`)에 달린 `EnemyBeatTempoSustain`이 빠르기를 올린다. 유지 연출은 피어마다 같은 조건으로 켜진다.
- 판정과 무관한 보이는 용도라 박자 위상은 동기화하지 않는다.

### 임시값 (`DA_Beat_MiniBoss02`, 기획에 없음 — 개발자 승인한 제안값)
| 항목 | 값 |
|---|---|
| 평소 / 페이즈 2 | 100 / 130 BPM |
| 세기 | 1.0 |
| 멈춤·살아남 | 0.25초 |
| 빠르기 바뀜 | 1초 |
| 앉는 깊이 `Dip` (다리 길이 대비) | 0.16 — 화면 확인용 시험값 |
| 좌우 실림 `Sway` (다리 길이 대비) | 0.05 — 화면 확인용 시험값 |

### 들썩임 방식 전·후 (에디터 미리보기 장면, 대기 자세, 0.05초 간격 2박, 보스 키 약 3.4m)
| 항목 | 덧입힘 다리 굽힘 (폐기) | 골반 내림 + 발 고정 |
|---|---|---|
| 골반 내려감 | 7cm | 최대 24cm (Dip 0.16) / 13.6cm (Dip 0.09) |
| 발이 뜸 | 최대 29cm | 0 (어긋남 0.0000m) |
| 머리 높이 범위 | 재지 않음 | 2.72~3.10m (끔 2.94~3.10m) |

클립 제작: `ProjectEXO_BlenderWork\MiniBoss02_Anim\scripts\build_bounce.py` — T포즈 기준 척추 흔들림 4°, 어깨 9°, 팔 7°, 머리 3°. 다리 굽힘·골반 이동은 0(코드로 옮김). 임포트: Humanoid, 2~38프레임 반복, 덧입힘 기준 자세 1프레임.

## 4. 변경 파일
- 새 코드: `Combat/Core/ChainBodyFollowRules.cs`, `Combat/Data/EnemyBeatData.cs`, `Gameplay/Enemy/BoneChainBodyFollow.cs`, `Gameplay/Enemy/EnemyBeatBounce.cs`, `Gameplay/Enemy/EnemyBeatRules.cs`, `Gameplay/Feedback/EnemyBeatTempoSustain.cs`
- 고친 코드: `Combat/Data/BoneChainMotionData.cs`(Follow 필드), `Gameplay/Enemy/BoneChainMotion.cs`(몸 따라가기 호출)
- 도구: `Editor/MiniBoss02Builder.Data.cs`(Follow 값), `Editor/SangmoRopeBuilder.cs`(따라가기 컴포넌트 연결·대기 값)
- 에셋: `DA_ChainMotion_MB2_{Idle,P01~P04}`, `DA_Beat_MiniBoss02`(새), `A_MB2_BeatBounce.fbx`(새), `AC_Enemy_MiniBoss02.controller`, `PF_Enemy_MiniBoss02.prefab`, `PF_FX_MB2_BeatTempo.prefab`(새), `DA_EnemyFeedback_MiniBoss02`
- 테스트: `BoneChainBodyFollowTests`(7), `EnemyBeatBounceTests`(6 — 박자 식·무릎 계산 3개 추가), `MiniBoss02HitMatch`가 몸 따라가기를 포함해 자세를 잡도록 수정

## 5. 검증
| 항목 | 결과 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | **PASS 1169/1169** (발 고정 방식으로 바꾼 뒤 재실행, 2026-12-08) |
| 들썩임 화면 모습 (에디터 미리보기 렌더 24장, 끔·켬 비교) | PASS — 발 고정, 몸이 내려앉는 것이 보임. 공격 중·끈 포함 모습은 NOT RUN |
| Play 1인·2인 | NOT RUN |

## 6. 위험·남은 것
- 대기 자세가 주인공 쌍검의 넓은 전투 자세라 들썩여도 소리꾼처럼 보이지 않는다. 대기·전투 전 동작 교체가 필요하다(계획 단계).
- 미리보기 캡처 주의: 프리뷰 장면에서 `cam.Render()`는 스킨 메시를 다시 계산하지 않아 뼈를 옮겨도 그림이 그대로다. `BakeMesh(Mesh, false)` 결과를 크기 1인 MeshRenderer로 그려야 한다.
- 값이 전부 제안값이다. 화면으로 봐야 과한지 모자란지 판단된다.
- 들썩임은 공격 중에도 얹힌다. P07 공중이나 P05 내려치기에서 어색하면 공격 상태에도 `BeatStop` 태그를 달거나 세기를 낮춘다.
- 생성 도구로 컨트롤러·피드백 데이터를 다시 만들면 `Beat` 층, `BeatStop` 태그, `PF_FX_MB2_BeatTempo` 줄, `EnemyBeatBounce` 컴포넌트는 사라진다(도구에 아직 반영하지 않음).
- 점프 회피 측정([11](11_JumpAvoid_Measure.md))은 이전 자세 기준이다.

## 7. Play 체크리스트 (개발자)
1. 서 있을 때·걸을 때 무릎과 어깨가 박자에 맞춰 들썩인다. 발이 땅에 묻히거나 뜨지 않는다.
2. P01·P03에서 고개가 끈을 끌고 가듯 기울고 상체가 따라 숙여진다. 목이 꺾여 보이지 않는다.
3. P02(앉아 상모)에서 끈이 땅을 뚫지 않는다.
4. 그로기·사망에서 들썩임이 멈춘다.
5. 페이즈 2에서 들썩임이 빨라진다.
