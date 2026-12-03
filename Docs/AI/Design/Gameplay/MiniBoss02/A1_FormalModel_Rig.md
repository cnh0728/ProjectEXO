# 미니보스 2 정식 모델 — 연희 원혼 리깅·얼굴 셰이프 키·페이즈 텍스처

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 출처 기록: [AI_Asset_Sources](../../Art/AI_Asset_Sources.md) P10

상태: **모델·리그·프리팹 교체 implemented** (2026-12-03). `PF_Enemy_MiniBoss02`가 정식 모델을 쓴다 (§6).

## 1. 결과물
| 에셋 | 내용 |
|---|---|
| `Assets/Art/Characters/MiniBoss_02/Models/SK_MB2_Yeonhui.fbx` | 리깅본. 2.4m, 정면 +Z, 삼각형 64,551 (본체 63,951 + 입 주머니 6개). 서브메시 2개(본체·입 안). Humanoid 아바타 유효 |
| `…/Models/SM_MB2_Yeonhui.fbx` | 리깅 전 정적 메시. 삭제 후보 (개발자 확인 전 유지) |
| `…/Textures/T_MB2_Yeonhui_BC·N·MASK.png` | 2K 임포트. MASK = Tripo ORM 변환 (R 메탈, G AO, A 스무스니스) |
| `…/Textures/T_MB2_Yeonhui_BC_P2.png` | 페이즈 2 기본색: 몸통 얼굴 눈 뜸·피눈물, 배 얼굴 꿰맨 실 끊김. 바뀐 얼굴 부분만 원본에 합침(전체의 4.3%) |
| `…/Materials/M_MB2_Yeonhui.mat`, `M_MB2_MouthInner.mat` | URP Lit. 본체 스무스니스 0.45 |
| Blender 작업 파일 | `ProjectEXO_BlenderWork\MiniBoss_Yeonhui\` — `SK_MB2_Yeonhui_rig_v4.blend`(v3 + 소켓 뼈), 스크립트 `prep_v1`·`rig_v1`·`bind_v2`·`faces_v1`·`sockets_v1`·`export_rig_v1.py` |

## 2. 뼈
- 휴머노이드 22개: `pelvis`(Hips)·`spine_02/03/04`·`neck_01`·`head`·쇄골·팔·다리·`ball`(Toes). 이름은 여령 리그와 같다. Hips는 자동 매핑이 `Root`로 잡아 `pelvis`로 고쳤다.
- 추가 팔 3개 (아바타 밖 일반 뼈): `ExtraArmUpper_r_*`·`ExtraArmUpper_l_*`(부모 `spine_04`), `ExtraArmLower_l_*`(부모 `spine_03`), 각 Upper·Lower·Hand.
- **메시에는 팔이 5개다.** 원화의 어깨 너머 6번째 팔은 3D 생성에서 어깨 얼굴과 합쳐져 사라졌다.
- 메시는 원래 자세(팔 내림)를 그대로 쓴다. T포즈는 아바타 `humanDescription.skeleton`의 위·아래팔 회전만 바꿔 맞췄다. 메시를 T포즈로 바꾸면 기본 팔이 가슴 얼굴·추가 팔을 끌고 가서 쓰지 않았다.
- 소품(북·막대 3개)은 면 중심 범위로 골라 경계를 가르고(면은 지우지 않음) 잡은 손에 100% 묶었다.

## 3. 얼굴 셰이프 키 (13개)
| 얼굴 | 위치 | 키 |
|---|---|---|
| Face1~3 | 가슴 왼쪽·가운데·오른쪽 위 | `_Writhe`, `_MouthOpen` |
| Face4 | 배 (꿰맨 입) | `_Writhe`만 |
| Face5 | 왼쪽 어깨 (위를 봄) | `_Writhe`, `_MouthOpen` |
| Face6·7 | 등 위·아래 | `_Writhe`, `_MouthOpen` |
- `_Writhe`: 얼굴이 2.5cm 튀어나오며 18% 늘어나고 물결처럼 일그러진다.
- `_MouthOpen`: 입술선을 갈라 아래 입술·턱을 2.2cm 내린다. 입 뒤에 어두운 입 주머니(별도 머티리얼)가 있어 벌어진 틈으로 보인다.
- 맨 위 진짜 머리는 키가 없다.

## 4. 검증
| 항목 | 결과 |
|---|---|
| Blender 자세 시험 렌더 (팔·다리·척추 회전) | PASS — 추가 팔·소품이 뼈를 따라감 |
| 셰이프 키 0/1 렌더 | PASS — 0일 때 입 주머니 안 비침 |
| 페이즈 텍스처 UV 정렬 (원본과 픽셀 차) | PASS — 차이 블록 15/4096, 얼굴만 |
| Unity 임포트·아바타 | PASS — isValid·isHuman, 블렌드셰이프 13 |
| Unity 주인공 대기 클립 샘플 렌더 (미리보기 장면) | PASS |
| Unity 콘솔 Error | 0 |
| Play Mode | NOT RUN |

## 5. 남은 일·위험
- 페이즈 전환 때 텍스처·셰이프 키를 바꾸는 연결 — 별도 계획.
- 추가 팔 애니메이션 없음 (지금은 몸통을 따라만 감).
- 북을 떼어 낸 자리 바지에 작은 틈이 있고, 북에 바지 조각이 조금 붙어 있다. 북을 크게 흔들 때 보일 수 있다.
- 입 벌림은 얼굴 메시가 성겨(얼굴당 약 200 정점) 입술 가장자리가 각져 보일 수 있다.

## 6. 프리팹 교체 (2026-12-03, 권장안 A 승인)
- 메뉴 `ProjectEXO/Enemy/미니보스 2 정식 모델로 교체` = `Assets/Editor/MiniBoss02ModelSwap.cs`. 프리팹을 지우지 않고 열어서 바꾸므로 GUID·두뇌·체력바·데이터 연결이 남는다. 다시 실행해도 같은 결과(소켓·끈·발 체인만 다시 만듦).
- `PF_Enemy`에서 물려받은 `SK_Mannequin`은 변형 프리팹에서 지울 수 없어 **꺼 둔다**. 그 뼈에 붙였던 추가 오브젝트(임시 전립·채·소고·옛 소켓·끈·발 체인)는 지웠다.
- 새 몸 `SK_MB2_Yeonhui`: 배율 1(키 2.400m, `EnemyBodyScaleTool` "이미 맞습니다"), 재질 `M_MB2_Yeonhui`·`M_MB2_MouthInner`. 컨트롤러·루트모션·컬링 설정은 옛 몸에서 옮겼다.
- 다시 연결한 참조: `EnemyAnimatorDriver.TargetAnimator`, `NetworkAnimator.m_Animator`, `EnemyWeakPoint.BodyAnimator`·`GlowTargets[0]`, `WeaponTrace` 칼날 4점·`BladeDirectionReference`(`lowerarm_r`).
- 소켓은 Blender에서 소품 메시 끝에 붙인 비변형 뼈 4개다(`sockets_v1.py`, 메시 주성분 축으로 막대 끝·북 지름 끝을 계산): `Socket_Chae_Base/Tip`(`hand_r`), `Socket_Sogo_EdgeA/B`(`hand_l`). 코드는 이름으로 찾기만 한다.
- `WeaponTrace.BladeLength` = 소켓 사이 거리 0.457m (전 임시 0.6m). 칼끝 마커가 있어 판정에는 마커가 쓰인다.
- 북 지름은 0.286m (전 임시 원판 0.4m).
- 상모 끈 앵커 높이: 메시에서 몸 중심축 6cm 안 가장 높은 점(전립 꼭대기 2.22m)을 재서 머리 뼈 위 0.38m로 둔다. 기본값 0.3m면 모자 속(2.14m)에 묻혔다.
- 피격 캡슐(반지름 0.59, 높이 2.36)·이동 캡슐은 키가 같아 그대로 둔다.
- 생성 도구 `MiniBoss02Builder`는 임시 소품·임시 재질 생성을 빼고, 프리팹을 처음 만들 때 이 교체 함수를 부른다. `M_MB2_White/Yellow/Ink/Brass` 재질 파일은 지우지 않았다(삭제는 개발자 확인 후).

| 검증 | 결과 |
|---|---|
| 컴파일 Error | 0 |
| 프리팹 직렬화 참조 깨짐 | 0, 꺼진 오브젝트를 가리키는 참조 0 |
| EditMode 전체 | 908/911 — 실패 3건은 미니보스 1·최종보스 테스트(이번 변경과 무관: `MiniBoss01Data_MultiHitAttacks_HitWindowsMatchClipSwings`, `MiniBoss01Mask_SizeAndPlace_FitFace`, 기존 `FinalBossDataTests.ActionClips_StayNearGround`) |
| `MiniBoss02DataTests` (새 `Prefab_UsesFormalModelWithSocketsOnHands` 포함) | PASS |
| 미리보기 렌더 (정면·사선) | PASS — 소켓이 막대 끝·북 테두리, 끈 앵커가 전립 꼭대기 |
| Play Mode | NOT RUN (진입 전 질문) |

남은 위험: 주인공 클립이 쥔 손 모양과 맞지 않아 채가 몸쪽으로 꺾여 보일 수 있다. 추가 팔은 계속 몸통만 따른다.

### 6-1. 발소리 이벤트 받는 컴포넌트 (2026-12-03, 개발자 Play에서 발견)
- 증상: `'SK_MB2_Yeonhui' AnimationEvent 'Footstep' ... has no receiver!` — 주인공 걷기·달리기 클립의 `Footstep` 이벤트를 받는 `FootWaterEmitter`가 옛 몸 `SK_Mannequin`에만 있었다.
- 수정: `MiniBoss02ModelSwap.CopyBodyComponents` — 꺼 둔 옛 몸의 Transform·Animator 외 컴포넌트를 새 몸에 복사(값 포함, 이름 하드코딩 없음). 프리팹에 다시 적용해 `FootWaterEmitter`(Data = `DA_FootWater`)가 새 몸에 붙은 것을 확인.
- 테스트: `Prefab_UsesFormalModelWithSocketsOnHands`에 `FootWaterEmitter` 검사 추가. 컴파일 Error 0. EditMode는 에디터가 Play 중이라 NOT RUN.

### 6-2. 키 4.5m (2026-12-03, 개발자 지시 "그러면 4.5" → 권장안 승인)
- `DA_Enemy_MiniBoss02.BodyHeight` 2.4 → **4.5** (생성 도구 값 `MiniBoss02Builder.Data.cs`도 같이). **기획 키 2.4m와 다르다** (개발자 지시 우선, 미니보스 1의 3.6m보다 크게).
- `EnemyBodyScaleTool` ×1.875: 모델 배율 1.875, 이동 캡슐 r 0.861·h 4.427, 피격 캡슐 r 1.107·h 4.427, 락온 높이 2.951, 반격 불가 경고 높이 7.133, 연출 위치 2개. 걷기 재생 속도는 클립이 앞으로 가지 않아 그대로.
- **기획 수치는 그대로** (권장안): 공격 거리·거리 구간, 상모 끈 길이 3m·굵기, 발 판정 반지름 0.15m는 미터 그대로다. 몸에 비해 끈·판정이 짧아 보일 수 있다.
- 교체 코드 순서 변경: 모델·참조 교체 → 키 맞춤 → `RebuildAttachments`(소켓·칼날 길이·끈·발 체인). 끈 앵커가 머리 배율을 되돌려 만들어지므로 키를 맞춘 뒤여야 끈 길이가 미터로 남는다. 모델 배율 1로 되돌리는 것은 처음 교체할 때만.
- 전립 높이 측정 버그 수정: `BakeMesh`가 렌더러 배율까지 구워 주는데 `TransformPoint`로 한 번 더 곱해 앵커가 7.71m로 잡혔다 → 회전·위치만 더함. 결과 앵커 4.15m(머리 위 0.70m), 칼날 길이 0.856m.
- 테스트: "배율 = 1" → "몸 키 = BodyHeight" 검사로 바꿈. EditMode 909/912 (실패 3은 미니보스 1·최종보스, 무관). 컴파일 Error 0. 전투 구역 44 × 40m는 그대로. Play NOT RUN.
