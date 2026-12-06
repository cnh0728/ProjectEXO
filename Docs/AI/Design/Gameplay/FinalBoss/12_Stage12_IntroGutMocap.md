# 최종보스 12단계 — 등장 굿 춤을 영상에서 따기 (모캡 파이프라인)

상위 색인: [최종보스 — 국무](../Enemy_FinalBoss.md)
상태: implemented (2026-12-04, 2차: 뒷모습 시작·떨림 줄임), 콘솔 Error 0, EditMode 942/943 (FAIL 1개는 이번 변경과 무관), **Play NOT RUN**. 결정: DEC-139.

> **3차 (2026-12-04)부터 클립의 원본은 Blender 파일이다** — 팔을 원본 영상 기준으로 다시 잡고 직접 다듬는다: [12_Stage12_IntroGutBlender.md](12_Stage12_IntroGutBlender.md). 아래 1·2차 파이프라인으로 다시 구우면 Blender 손질이 덮어써진다.

## 목적
등장 시네마틱의 굿 춤(`FB_IntroGut`)이 미니보스 1 춤을 빌려 쓰고 있어 미니보스와 겹쳐 보였다. 개발자가 준 무당 춤 영상(`Video Project 6.mp4`, 8.5초)의 동세를 따서 국무 전용 클립으로 바꾼다. 개발자 지시(2026-12-04): 힉스필드 사용, 부위별 색 구분 사람 모형으로 동세 확인 후 캐릭터에 입히기, 영상 전체 8.5초로 만들고 자르는 건 나중에.

## 흐름
| 단계 | 도구 | 결과 |
|---|---|---|
| 1 자르기 | ffmpeg (`crop=640:1020:1000:0`) | 오른쪽 무당만, 아래 재생 UI 뺌 → `Tools/Mocap/GutDance/ref_right.mp4` |
| 2 색 구분 마네킹 그림 | 힉스필드 GPT Image 2.6 | 머리 노랑(검은 눈띠), 몸통 앞 흰색·뒤 회색, 골반 보라, 왼팔 파랑, 오른팔 빨강, 왼다리 초록, 오른다리 주황 → `mannequin.png` |
| 3 마네킹에 춤 입히기 | 힉스필드 Kling 3.0 Motion Control 720p | 한 명·민무늬 배경·팔다리 보임, 8.5초 30fps → `mannequin_dance.mp4` |
| 4 관절 추출 | MediaPipe Pose Landmarker heavy, `Tools/Mocap/extract_pose.py` | 프레임마다 관절 33개 3D(Unity 좌표, m), 0~1.65초 뒷모습 다시 해석(`--flip 0-1.65 --bridge 0.15`), 신뢰도 가중 가우시안 스무딩 σ2.5 → `Assets/Art/Animation/FinalBoss/Mocap/gut_dance_pose.json` |
| 5 클립 굽기 | `MocapJsonToHumanoidClip` (메뉴 `ProjectEXO/Animation/Mocap JSON → Humanoid Clip`) | 국무 뼈대에 자세를 입히고 `HumanPoseHandler`로 근육 커브 → `A_FinalBoss_IntroGut.anim` (휴머노이드, 8.47초) |
| 6 확인 | `LV_DEV_FinalBossDanceMocap.unity` | 화면 오른쪽 국무 모델, 왼쪽 색 캡슐 마네킹(같은 뼈대). 원본 vs Unity 12장: `Tools/Mocap/GutDance/check_original_vs_unity.jpg` |

원본 영상에 바로 MediaPipe를 돌리면 넓은 소매·치마·두 사람 겹침 때문에 관절 평균 신뢰도가 0.52였고, 마네킹 영상은 0.82였다 (같은 스크립트·같은 설정).

## 클립 굽는 규칙 (`Assets/Editor/MocapJsonToHumanoidClip.cs`)
- 골반·가슴: 좌우 엉덩이/어깨 축과 몸통 위 방향으로 회전 기준을 만들어 쉬는 자세 기준과의 차이만큼 돌린다.
- 팔·다리 (굽힘 평면): 어깨-팔꿈치-손목(엉덩이-무릎-발목) 세 점이 만드는 평면의 법선으로 위팔·허벅지의 비틀림까지 정한다. 쉬는 자세에서 굽힘 근육을 ±1로 움직여 뼈 로컬의 굽힘 방향·법선을 먼저 잰다. 팔다리가 거의 펴져(sin < 0.15) 평면이 불안정하면 직전 법선을 쓰고, 0.15~0.5 사이는 섞고, 법선이 뒤집히는 건 sin > 0.5로 확실할 때만 받는다. 아래팔·종아리는 최소 회전.
- 손·발: 자식 쪽 방향만 맞춘다 (최소 회전). 발 비틀림 근육 2개는 영상으로 알 수 없어 0.
- 근육 정리: 한 프레임에 1.5 넘게 뛰는 근육은 각도가 한 바퀴 넘어간 것으로 보고 한 바퀴(근육 범위 기준 360°)만큼 되돌린 뒤 [-1, 1]로 자르고, 5프레임 중앙값을 쓴다.
- 머리: 귀 축과 어깨→귀 방향만 쓴다 (코를 쓰면 고개가 숙여짐).
- 바닥: 영상 깊이는 믿을 수 없어 매 프레임 낮은 쪽 발을 같은 높이에 고정한다. 그다음 **Standing Reference** 클립(국무 Locomotion 대기 `A_Hero_Sword_Idle_Combat`)의 발목 높이(0.173m)에 맞춰 RootT.y 전체를 옮긴다 (`:177`). 처음에는 재생 시 발목이 대기 동작보다 약 10cm 낮았다.
- 루트: 다른 국무 클립과 같게 회전·높이를 자세에 굽는다 (`:167`, `loopBlendOrientation`·`loopBlendPositionY`). 수평 이동은 기본으로 버린다(`Keep Horizontal Root` 끔). 국무는 `applyRootMotion` 꺼져 있다.
- 손가락 근육(40개)은 클립 바인딩 이름이 달라 굽지 않는다 → 기본값.
- 같은 경로에 다시 구우면 `CopySerialized`로 GUID를 유지한다 (컨트롤러 참조 유지).

## 연결
- `AC_Enemy_FinalBoss` 상태 `FB_IntroGut`의 Motion: `A_MiniBoss01_Dance` → `A_FinalBoss_IntroGut`. Any State → `FB_IntroGut` 전환 0.3초 → **0초** (대기 자세에서 섞이며 돌아서지 않고, 나비와 함께 처음부터 뒷모습으로 나타난다).
- 뷰어 `AC_FinalBossViewer_FB_IntroGut.overrideController`도 새 클립으로.
- 컷씬에서 춤은 등장(5초)부터 복귀(10.5초)까지 5.5초만 보인다 → 클립 앞 5.5초 구간(0~3.3초 뒷모습 → 3.6초부터 돌아서 옆·앞). 자를 구간은 나중에 정한다 (개발자 지시).

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Tools/Mocap/extract_pose.py` (신규) | 영상 → 관절 JSON (+ `--overlay` 확인 영상) |
| `Tools/Mocap/GutDance/` (신규) | `ref_right.mp4`, `mannequin.png`, `mannequin_dance.mp4` — 재현용 원본 |
| `Assets/Editor/MocapJsonToHumanoidClip.cs` (신규) | JSON → 휴머노이드 클립 에디터 창 + `Bake()` |
| `Assets/Art/Animation/FinalBoss/Mocap/gut_dance_pose.json` (신규) | 관절 데이터 (255프레임) |
| `Assets/Art/Animation/FinalBoss/A_FinalBoss_IntroGut.anim` (신규) | 굿 춤 클립 |
| `Assets/Art/Animation/FinalBoss/Mocap/Materials/M_Mocap_*.mat` (신규 8개) | 마네킹 색 |
| `Assets/Scenes/LV_DEV_FinalBossDanceMocap.unity` (신규) | 확인용 씬 |
| `Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller` | `FB_IntroGut` 클립 교체 |
| `Assets/Art/Animation/FinalBoss/Viewer/AC_FinalBossViewer_FB_IntroGut.overrideController` | 새 클립 |
| `Assets/Tests/EditMode/FinalBossIntroTests.cs:125` | 굿 클립 = 휴머노이드·루트 구움·등장→복귀 길이 이상 |

## 다시 만들기
```powershell
python -m venv .venv; .venv\Scripts\pip install mediapipe opencv-python-headless
.venv\Scripts\python Tools\Mocap\extract_pose.py <영상.mp4> pose_landmarker_heavy.task Assets\Art\Animation\FinalBoss\Mocap\gut_dance_pose.json --flip 0-1.65 --bridge 0.15 --overlay check.mp4
```
모델 파일 `pose_landmarker_heavy.task`는 MediaPipe 공식 배포(`storage.googleapis.com/mediapipe-models/pose_landmarker/...`)에서 받는다. Unity에서 메뉴 창을 열어 JSON·`SK_FinalBoss.fbx`·Standing Reference를 넣고 Bake.

## 검증 (2026-12-04)
| 항목 | 결과 |
|---|---|
| 컴파일·콘솔 Error | PASS 0건 |
| EditMode 전체 (2차) | 942/943 — `GutClip_IsBakedHumanoid_AndLastsFromRevealToReturn` PASS. FAIL 1개 `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`는 이번에 건드리지 않은 미니보스 1 가면 |
| 방향 (2차, RootQ 0.3초 간격) | PASS — 0~3.3초 몸 방향 151~180°(카메라 반대), 3.6초부터 돌아섬. 렌더에서도 0초 뒤통수·마네킹 눈띠 안 보임 |
| 원본 영상 vs Unity 렌더 12장 (2차) | 관찰 — 뒷모습 시작·2.1초 팔 펼침·4.2초 팔 듦·5.6초 정면·7.0초 회전 순서는 맞음. 0~1.4초 다리 벌림은 원본보다 크다(Kling 해석) |
| 굽기 정확도 (0초·6.3초 팔·몸통 방향, 데이터 vs 샘플링) | PASS — 방향 벡터 소수 둘째 자리까지 같음 (몸통은 0.06 이내) |
| 발 높이 (0~8초 0.5초 간격) | PASS — 낮은 쪽 발목 0.173m로 대기 동작과 같음 |
| 마네킹 영상 vs Unity 렌더 비교 12장 | 관찰 — 팔·다리 큰 방향은 맞음. 0초 몸통 25° 기울기는 마네킹 영상 자체의 런지 자세(2D 좌표도 -25.6°) |
| Play (컷씬 안 모습, 천 물리, 부채·방울 위치) | **NOT RUN** |

## 떨림 전·후 (2026-12-04, 최적화 보고 양식)
조건: 255프레임(30fps, 8.47초), 에디터, 몸 근육 55개, 지표 = 키 값 2차 차분 절댓값 평균(프레임당, 작을수록 매끄러움). 같은 측정 코드로 굽기 직후 잼.

| 단계 | σ1.5 | σ2.5 | 한 프레임 최대 튐 |
|---|---|---|---|
| 1차 (최소 회전, σ1.5) | 0.0393 | — | — |
| 굽힘 평면 | 0.0283 | 0.0208 | — |
| + 법선 보호·발 비틀림 0 | 0.0257 | 0.0186 | — |
| + 자르기·5프레임 중앙값 | 0.0150 | 0.0107 | 2.00 |
| + 한 바퀴 되돌림 (최종, σ2.5 채택) | 0.0098 | **0.0073** | 1.56 |

1차 대비 81% 줄었다. 남은 큰 튐: 오른팔 위아래 4.1~4.4초(팔을 머리 위로 드는 구간, 1.56), 오른 아래팔 비틀림 1.1초(1.00), 다리 비틀림 6.3초 회전 구간(0.9). 0.3 넘는 튐 58개.

## 남은 위험·임시
- **충실도**: Kling이 원본을 다시 해석한 영상이라 원본 춤과 다르다. 마네킹은 앞을 보고 시작해 0~1.65초를 뒤에서 본 것으로 뒤집었다(좌우·깊이 반전, 2D 실루엣은 같음). 0~0.7초는 마네킹이 거의 멈춰 있다.
- **팔 머리 위 (4.1~4.4초)**: 휴머노이드 근육 범위 끝이라 오른팔이 한두 프레임 튈 수 있다. 6.3·7.0초 근처는 마네킹이 화면 밖으로 잘리거나 다리 색이 흐려져 관절이 흔들릴 수 있다.
- **천**: 다리를 크게 벌리는 런지(0~1.4초)에서 치마 메시가 크게 늘어난다. 실제 프리팹의 천 물리(07)에서 어떻게 보이는지 Play 확인 필요.
- 손가락은 기본값이라 부채를 쥔 손 모양이 아닐 수 있다. 부채·방울은 손 소켓을 따라간다.
- 원본 영상의 권리를 확인하지 않았다 (다른 사람의 공연 녹화로 보임). `ref_right.mp4`는 체크인하지 않기를 권한다.
- 임시 아트(DEC-101): 클립 전체, 마네킹 머티리얼 8개.

## Play 체크리스트 (개발자)
1. `LV_DEV_FinalBossDanceMocap` Play: 왼쪽 국무와 오른쪽 색 마네킹이 같은 춤을 추는지, 마네킹 오른팔(빨강)이 국무 오른손(부채)과 같은 쪽인지.
2. 실제 컷씬(5~10.5초): 나비 등장과 함께 **뒷모습으로 바로** 나타나는지(돌아서는 섞임 없음), 얼굴 컷(8.5초, 클립 3.5초 = 돌아서는 중)에서 얼굴이 옆모습이라 어색하지 않은지, 10.5초에 대기로 0.5초 섞여 돌아가는지.
5. 4.1~4.4초(클립) 오른팔을 머리 위로 들 때 튀는지.
3. 치마·소매 천이 런지·회전에서 몸을 뚫거나 크게 튀지 않는지.
4. 발이 바닥에 붙어 있는지(뜨거나 묻히지 않는지).
