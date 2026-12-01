# 최종보스 6단계 — 정식 후보 모델·무기 교체 (천 물리 준비)

상태: implemented (2026-11-30), 콘솔 Error 0, 깨진 참조 0, EditMode 786/788 (실패 2건은 기존 — 아래 검증), **1인 Play PASS (외형·무기·클립), 2인 NOT RUN**. 결정: DEC-114 (제작 경로), DEC-107 (범위).

## 목적
4단계 임시 모델(마네킹 + 프리미티브 고깔·부채·방울)을 원화 기반 3D 모델로 바꾼다. 다음 단계 천 물리(MagicaCloth2)와 재질 분리에 쓸 수 있게 부위를 나눠 둔다.

## 제작 경로 (DEC-114)
1. 원화(정면·뒷모습·액션 3포즈)를 참조로 힉스필드 Seedream 5.5에서 **무기·나비 없는 T포즈 3면도**(정면·왼쪽·뒷면) 생성 → 3장으로 잘라 씀
2. 힉스필드 **Tripo H3.1 멀티뷰**로 본체 3D (61,912 tri, 텍스처 4K)
3. Blender에서 정면을 -Y로 돌리고 높이 2.5m(고깔 끝)로 맞춘 뒤 힉스필드 **Meshy 자동 리깅** (24뼈, 손가락 없음)
4. Blender 스크립트로 부위 분리·구멍 메우기·소매 웨이트·텍스처 변환·FBX (스크립트는 저장소 밖, 출처 기록에 경로만)
5. 부채·방울은 VARCO(이미지 1장 → 3D, PRIVATE)

A/B 비교(같은 T포즈 이미지): VARCO 단일 이미지는 뒷면 자수 띠가 사라지고 고깔이 판처럼 납작해짐. 멀티뷰는 뒷면·측면·고깔이 원화와 맞음 → 본체는 멀티뷰 채택.

## 부위 분리 (천 물리·재질용)
멀티뷰 결과는 닫힌 한 덩어리이고 넓은 소매 안쪽이 겉옷 옆면과 녹아 붙어 있어, 위치·웨이트 기준 자동 분리와 수동 선택이 모두 안 됐다.
- **소매**: 바깥 소매(|x| > 0.47m 또는 팔 뼈 웨이트)를 소매 씨앗, 몸통 중앙(|x| < 0.22m)과 바닥 근처를 몸통 씨앗으로 두고 면 인접 그래프에서 **최소 절단**(경계 길이 최소)으로 나눔. 잘린 경계 317개 모서리, 양쪽을 막아 구멍 22곳(메운 면 590개, UV는 이웃 면 값)
- **소매 웨이트**: Meshy가 소매 아랫부분을 몸통·엉덩이에 묶어 둠 → 소매 정점을 x 위치에 따라 어깨→위팔→아래팔→손으로 다시 넣음 (관절 ±0.08m 혼합)
- **머리**: 목 위에서 텍스처 색으로 머리카락(어두움)·피부·고깔 분류 + 입술·얼굴 정면은 피부, 이웃 다수결 3회
- **치마**: 엉덩이 뼈 - 0.05m 아래 전부 (늘어진 띠 포함)

| SkinnedMeshRenderer | 삼각형 | 재질 |
|---|---|---|
| `SK_FinalBoss_Body` (상의·손) | 7,012 | Cloth, 손은 Skin |
| `SK_FinalBoss_Head` (얼굴·머리카락) | 2,937 | Skin, Hair |
| `SK_FinalBoss_Hat` (고깔·끈) | 4,176 | Cloth |
| `SK_FinalBoss_Skirt` | 29,154 | Cloth |
| `SK_FinalBoss_Sleeve_L` / `_R` | 10,138 / 9,085 | Cloth |
| 합계 | 약 62,500 (보스 예산 5~8만) | |

재질 3개는 같은 텍스처 한 벌을 쓴다. 나눠 둔 이유는 나중에 피부·머리카락 셰이더 설정을 따로 바꾸기 위해서다 (지금 값은 같음).

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss.fbx` | 신규. Humanoid(이 모델로 아바타), 애니메이션 없음, `bakeAxisConversion`, 재질 리맵 3개 |
| `Assets/Art/Characters/FinalBoss/Textures/T_FinalBoss_BC·_N·_MASK.png` | 신규. 2K. MASK = R 메탈, G AO, B 0, A 스무스니스 (ORM에서 변환) |
| `Assets/Art/Characters/FinalBoss/Materials/M_FinalBoss_Cloth·Skin·Hair.mat` | 신규. URP Lit, MASK를 `_MetallicGlossMap`·`_OcclusionMap`에 (장신구 패와 같은 방식) |
| `Assets/Art/Weapons/Fan/{Models,Materials,Textures}` | 신규. `SM_Fan_FinalBoss` 폭 0.55m 6,000 tri, 피벗 = 리벳, 텍스처 1K |
| `Assets/Art/Weapons/Bell/{Models,Materials,Textures}` | 신규. `SM_Bell_FinalBoss` 높이 0.26m 2,270 tri, 피벗 = 손잡이 아래 20%, 텍스처 512 |
| `Assets/Prefabs/PF_Enemy_FinalBoss.prefab` | `SK_Mannequin` 제거(베리언트 제거 오버라이드), `SK_FinalBoss` 추가(배율 1, 애니메이터 `AC_Enemy_FinalBoss`·루트모션 등 옛 값 복사, `FootWaterEmitter` 값 복사). `Prop_Gokkal` 삭제(모델에 고깔 포함). `Prop_Fan`(RightHand)·`Prop_Bell`(LeftHand) 새 메시 |
| (참조 재연결) | `NetworkAnimator.m_Animator`, `EnemyAnimatorDriver.TargetAnimator`, `EnemyWeakPoint.BodyAnimator` → 새 Animator / `WeaponTrace.BladeBase` → RightHand, `BladeDirectionReference` → RightForeArm / `EnemyWeakPoint.GlowTargets` → 6개 렌더러 |

`PF_Enemy` 원본·다른 적 프리팹은 바뀌지 않았다.

### 무기 장착
- 손 뼈 원점에서 팔 방향(아래팔→손)으로 0.08m, 무기 위쪽(+Y)이 팔 방향, 앞면이 캐릭터 정면. `WeaponTrace`가 같은 방향을 칼날로 본다.
- 부채는 펼친 상태 고정 (접기 동작 없음).

## 크기
- 새 모델은 실제 크기(배율 1): 머리 뼈 1.97m, 정수리 약 2.15m, 고깔 끝 2.5m. 임시본(정수리 2.1m, 고깔 끝 2.59m)과 비슷하다.
- `BodyHeight` 2.1, 이동 캡슐(높이 2.07)·피격 캡슐은 **그대로**.
- shortcut: `몸 크기 맞추기`(`EnemyBodyScaleTool.MeasureAuthoredHeight`)는 스킨 메시 맨 위를 키로 재므로 이제 고깔 끝(2.5m)을 잰다 → **국무 프리팹에서는 돌리지 않는다**. 돌리면 고깔까지 2.1m로 줄어든다. 고칠 때: 도구가 Head 뼈 기준으로 재게 바꾸거나 `BodyHeight` 의미를 고깔 포함으로 바꾼다 (99 열린 문제).

## 검증 (2026-11-30)
| 항목 | 결과 |
|---|---|
| 콘솔 (Error 필터) | PASS 0건 |
| 아바타 | PASS `isValid`·`isHuman`, Hips~Toes 15개 본 매핑 |
| 정면 방향 | PASS `headfront` 본 = +Z, 왼손 -X |
| 프리팹 깨진 참조 | PASS 0 |
| `PF_Enemy` 원본 | PASS 마네킹·`AC_Enemy` 그대로 |
| EditMode 전체 | 786/788. 실패 2건은 이번 변경과 무관: `FinalBossDataTests.ActionClips_StayNearGround`(P02b 임시 클립 0.96m, 99에 기록된 기존 실패, 새 모델로도 같은 값), `EnemyFeedbackTests.MiniBoss01Feedback_AttackCueCount_MatchesCombatData`(미니보스 1 연출 칸 8 ≠ 공격 10, 해당 파일 변경 없음) |
| 편집 모드 자세 렌더 (AnimationMode 샘플 → BakeMesh) | PASS 대기·공격 클립에서 부채·방울이 손을 따라감, 소매가 찢어지지 않음 |
| 실제 게임 화면·애니메이션·조명 | 아래 1인 Play |

### 1인 Play (2026-11-30, 개발자 승인 1회 "AI가 실행")
`LV_DEV_Gyeongbokgung` 1인 호스트(`LV_Game`·`LV_ART`는 실행 전에 닫고 실행 중 Additive 로드, 끝난 뒤 다시 열었다). 플레이어를 근정전 안으로 순간이동, HP는 매 프레임 100으로 채움, 입력 없음. 임시 카메라로 촬영(AI 임시 폴더 `gukmu/play/`).

| 항목 | 결과 | 근거 |
|---|---|---|
| 전투 전: 국무 숨김(렌더러 0/14), 아바타 `SK_FinalBossAvatar` Humanoid | PASS | 상태 조회 |
| 구역 진입 → `Normal`, 국무 표시, 붉은 조명 아래 대기 클립 | PASS | 상태 조회·화면 |
| 부채·방울이 손을 따라감 (손 뼈와 거리 0.080m 유지) | PASS | 조회 |
| 공격 클립 재생 중 외형: 연격 1·4·6-3, 휘두르기(Wave), 찌르기(StingDown), 물러나기 | PASS (임시 클립) | 자동 촬영 8장 |
| 가드 불가 예고 아이콘이 새 모델 머리 위에 뜸 | PASS | 화면 |
| 소매 찢어짐 없음 / 치마는 다리를 따라 늘어남·크게 벌어짐 | 관찰 (천 물리 단계 과제) | 화면 |
| 콘솔 Error / 종료 후 씬 dirty | 0 / 변경 없음 | |
| 첫 촬영 시도는 카메라가 입구 벽 안에 들어가 가려짐 → 구역 중심 쪽 카메라로 다시 찍음 (도구 문제, 게임 결함 아님) | — | |
| 패링·가드·피격 반응·사망, 2인 | NOT RUN | |

## 남은 위험
- 천 물리 전이라 소매가 팔에 판처럼 붙어 움직인다. 대기 자세에서 소매가 몸 쪽으로 꺾여 겹친다. → 7단계에서 MeshCloth 추가 (Play 확인 전) [07](07_Stage7_Cloth.md)
- 치마는 Meshy 웨이트(다리 따라감) 그대로다. 걸을 때 다리 사이가 늘어날 수 있다 → 7단계에서 커스텀 스키닝(Hips·허벅지) + MeshCloth (Play 확인 전)
- 손가락 뼈가 없어 부채·방울을 쥔 손 모양이 펴진 상태다.
- 무기 각도는 계산값이다. 화면에서 손에 덜 맞으면 `Prop_Fan`·`Prop_Bell` 로컬 회전만 고친다.
- 힉스필드 생성물 라이선스·공개 여부 미확인 (DEC-114).

## 임시 아트 (DEC-101)
| 항목 | 지금 | 정식본 |
|---|---|---|
| 국무 모델 | 이번 모델 (정식 후보, 천 물리 없음) | 천 물리 붙인 뒤 개발자 확인 |
| 부채·방울 | 이번 모델 (정적) | 확인 후 확정 |
| 불나비 공격 이펙트 | 4단계 임시 파티클 그대로 | 별도 작업 |
