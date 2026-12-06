# 최종보스 12단계 (3차) — 굿 춤을 Blender에서 다듬기

상위: [12단계 — 굿 춤 모캡](12_Stage12_IntroGutMocap.md) · 상태: implemented (2026-12-04), 콘솔 Error 0, EditMode 신규 PASS, **Play NOT RUN**. 결정: DEC-139 5항.

## 목적
2차 클립은 팔이 원본과 달랐다. 원본은 소매에 팔이 가려 Kling이 팔 동작을 지어냈기 때문이다. 개발자 지시(2026-12-04): 팔을 다시 만들고, 프레임별로 직접 다듬을 수 있게 한다. **3차부터 굿 춤 클립의 원본은 Blender 파일**이다.

## 흐름
| 단계 | 내용 |
|---|---|
| 1 | 2차 클립을 국무 뼈에 입혀 프레임별 뼈 회전을 뽑음 → `Tools/Mocap/GutDance/unity_pose.json` (Unity 미리보기 씬, 255프레임 × 뼈 23개) |
| 2 | `Tools/Mocap/GutDance/build_blend.py`가 `FinalBoss_IntroGut.blend`를 만든다: 국무 FBX + 몸통·다리·머리·손 키(3프레임 간격) + 팔 IK + 원본 영상 판 + 정면 카메라 |
| 3 | 팔은 IK 조절점 `IK_Hand.L/R`(손 위치)·`IK_Elbow.L/R`(팔꿈치 방향)에 키 18개(0.5초 간격). 원본 영상 프레임을 보고 춤추는 사람 기준 (바깥, 위, 앞) 방향으로 잡았다 (`build_blend.py` `ARM_KEYS`). 조절점은 윗가슴(`Spine`)에 붙어 몸을 따라간다 |
| 4 | Blender 텍스트 `Export_To_Unity.py` 실행 → `Assets/Art/Animation/FinalBoss/Mocap/gut_dance_edit.bonepose.json` (프레임별 뼈 위치·쉬는 자세 대비 회전, Unity 축) |
| 5 | Unity가 JSON을 가져오면 `BonePoseJsonToHumanoidClip`이 국무 원래 아바타로 `A_FinalBoss_IntroGut.anim`을 다시 굽는다 (GUID 유지). 손으로: 메뉴 `ProjectEXO/Animation/Bake Selected Bone Pose JSON` |

## 설계 근거
- **FBX가 아니라 JSON으로 넘긴다.** Blender를 거친 FBX는 뼈 로컬 축이 바뀌어 Unity가 만든 아바타가 국무 아바타와 달라졌다. 그 결과 2차 대비 몸 ±9° 회전, 몸·발 평균 13cm 차이, 발 3~12cm 뜸. JSON은 모델 공간 회전만 넘기고 Unity가 **같은 아바타**로 근육을 계산하므로 오차가 없다 (아래 검증).
- **팔꿈치는 한 축으로만 굽는다.** 소매 메시가 위팔·아래팔 뼈에 90% 넘게 붙어 있어 소매 자락 방향 = 위팔 비틀림이다. IK가 아무 축으로나 굽으면 Unity 근육과 비틀림이 달라져 소매가 뒤집힌다. Unity `Forearm Stretch` 근육을 움직여 잰 굽힘 축(`ELBOW_HINGE`)에 아래팔 뼈 회전 기준(roll)을 맞추고 IK를 그 축으로만 묶었다. 팔꿈치 방향 보정 오차 왼쪽 0.006·오른쪽 0.051 rad.
- 축: Blender (x, y, z) = Unity (x, z, y) (쉬는 자세 뼈 위치로 확인). 캐릭터는 Blender에서 +Y를 본다.

## Blender에서 다듬는 법 (개발자용)
1. `Tools/Mocap/GutDance/FinalBoss_IntroGut.blend`를 Blender 5.0으로 연다. 왼쪽에 국무, 오른쪽에 원본 영상 판이 있다. 스페이스로 재생하면 영상도 같이 움직인다 (보이지 않으면 뷰포트 셰이딩 Solid → Color: Texture).
2. 국무 뼈(막대)를 클릭 → `Ctrl+Tab`으로 Pose 모드.
3. **팔**: 색이 다른 작은 뼈 `IK_Hand.L/R`을 `G`로 옮기면 손이 따라온다. `IK_Elbow.L/R`을 옮기면 팔꿈치(=소매 자락) 방향이 바뀐다. 팔 뼈(`LeftArm` 등)는 IK가 덮어쓰므로 직접 돌리지 않는다.
4. **몸·다리·머리**: 해당 뼈를 `R`로 돌린다. 엉덩이(`Hips`)는 `G`로 옮길 수도 있다.
5. 바꾼 뒤 `I` → 키 넣기. 아래 타임라인에서 프레임을 옮겨 가며 반복. 키는 몸 3프레임마다, 팔 0.5초마다 있다.
6. 저장(`Ctrl+S`) 후, 위쪽 **Scripting** 탭 → 텍스트 `Export_To_Unity.py` → ▶(Run Script). Unity로 돌아가면 클립이 자동으로 다시 구워진다 (콘솔에 `[BonePoseJsonToHumanoidClip] 255 frames` 로그).

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Tools/Mocap/GutDance/build_blend.py` (신규) | Blender 파일 생성 (팔 키 표·팔꿈치 축·내보내기 스크립트 포함) |
| `Tools/Mocap/GutDance/FinalBoss_IntroGut.blend` (신규, 3.5MB) | **굿 춤 원본** |
| `Tools/Mocap/GutDance/unity_pose.json` (신규) | 2차 클립 뼈 회전 — `build_blend.py` 입력 (다시 만들 때만) |
| `Tools/Mocap/GutDance/check_blender_arms.jpg`, `check_original_vs_unity.jpg` | 확인 이미지 |
| `Assets/Editor/BonePoseJsonToHumanoidClip.cs` (신규) | `*.bonepose.json` → 휴머노이드 클립, 가져올 때 자동 굽기 |
| `Assets/Editor/HumanoidClipAsset.cs` (신규) | 루트 굽기 설정·GUID 유지 저장 (두 굽기 도구 공용) |
| `Assets/Editor/MocapJsonToHumanoidClip.cs` | 위 공용 코드를 쓰도록 바꿈 (동작 같음) |
| `Assets/Art/Animation/FinalBoss/Mocap/gut_dance_edit.bonepose.json` (신규, 390KB) | Blender 내보내기 결과 |
| `Assets/Art/Animation/FinalBoss/A_FinalBoss_IntroGut.anim` | 3차로 다시 구움 (GUID 같음) |
| `Assets/Tests/EditMode/BonePoseJsonTests.cs` (신규) | JSON의 모델·클립·뼈 이름·값 개수가 맞는지 |

## 검증 (2026-12-04)
| 항목 | 결과 |
|---|---|
| Blender 손 = IK 목표 (키 6곳) | PASS — 오차 0 |
| Blender 자세 vs Unity 클립 (255프레임 × 손·발·머리·아래팔 7곳) | PASS — 평균 0.01cm, 최대 0.06cm |
| 떨림 (2차 차분 평균, 몸 근육 55개, 255프레임) | 2차 0.0073 → 3차 **0.0057**, 한 프레임 최대 튐 1.56 → 0.71 (왼 허벅지 비틀림 6.4초), 0.3 넘는 튐 58 → 35 |
| 원본 vs Unity 18장 (`check_original_vs_unity.jpg`) | 관찰 — 0초 오른팔 옆·왼팔 아래, 2.0초 오른팔 위·왼팔 옆, 4.0초 오른팔 머리 위는 원본과 같은 방향. 0~3초 몸을 크게 숙이고 다리를 벌리는 자세는 원본보다 크다 (Kling 몸통 그대로) |
| 컴파일·콘솔 Error | PASS 0건 |
| EditMode | 전체 959/960 (FAIL `MiniBoss01Mask_SizeAndPlace_FitFace` — 무관, 이전부터). 신규 `BonePoseJsonTests` PASS, `GutClip_…` PASS |
| Play | **NOT RUN** |

## 남은 위험·임시
- 팔 키는 원본 프레임을 눈으로 보고 잡은 대략값이다. 0.5초 사이는 Blender 보간이라 원본의 빠른 손짓은 없다 → 개발자 손질 대상.
- 몸통·다리는 여전히 Kling 마네킹 해석이다 (0~3초 깊은 숙임·런지).
- 소매·치마 천 물리(07단계)가 실제 Play에서 이 팔 동작을 어떻게 따라가는지 미확인.
- `.blend`가 원본이 되었으므로 2차 방식(`MocapJsonToHumanoidClip`)으로 다시 구우면 손질이 덮어써진다.
- 임시 아트(DEC-101): 클립 전체.
