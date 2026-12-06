# 최종보스 13단계 — 원거리 2(P06) 부채 3연타를 Blender 키 자세로

상위: [Enemy_FinalBoss.md](../Enemy_FinalBoss.md) · **2026-12-06 대체됨: P06은 `A_FinalBoss_Combo13`을 쓴다 ([15](15_Fix_Walk_Sleeve_RangedSwing.md), DEC-158). 이 클립·Blender 원본은 남아 있다.** · 상태: implemented (2026-12-04), 콘솔 Error 0, EditMode 971/972 (무관 1), **Play NOT RUN**. 결정: DEC-141(방식), DEC-144(타이밍·수평 이동).

## 목적
개발자가 준 참고 영상(무녀 둘의 부채 굿 4초)으로 P06 "원거리2 세 갈래" 동작을 다시 만든다. 이전 클립(11단계 "오른쪽→왼쪽 살랑 ×3", 2.1초)을 대체한다. 동세 추출 없이 AI가 프레임을 보고 키 자세를 잡았다 (DEC-141).

## 영상 → 클립 박자
| 영상 | 동작 | 클립 |
|---|---|---|
| 0~0.8초 | 부채를 머리 옆에 세워 듦 | 0.3 들기 → 0.6 더 젖힘 (예고) |
| 1.13초 | 몸을 돌리며 부채를 앞으로 뻗음 | **0.9 1타** (오른발 30cm 내딛기) |
| 1.3~1.9초 | 깊게 앉아 낮게 수평 쓸기 | 1.25 앉으며 오른쪽으로 → **1.5 2타** (엉덩이 42cm 내려감, 런지) → 1.7 왼쪽으로 쓸고 지나감 |
| 2.6~3.2초 | 일어나 몸을 돌려 크게 뻗기 | 1.88 2타의 왼쪽 쓸기를 이어 일어나며 부채를 몸 왼쪽으로 감음 → **2.1 3타** = 왼쪽→오른쪽 역방향 쓸기 |
| 3.4~4.0초 | 한 바퀴 돌기 | 3타 쓸기의 힘을 받아 **오른쪽(시계 방향)으로 360°**: 2.22 부채 팔이 앞장서며 −45° → 2.36·2.5·2.62 −135·−225·−315° (부채 팔 조금 앞, 반대 팔 조금 뒤) → 2.72 팔 내림 → 2.8 처음 자세 |

- 발사 = P06 판정 시작 = 0.9·1.5·2.1초. 세 타 모두 부채(오른손)가 몸 정면 앞에 있다 (Unity 확인: 손 높이 1.67 / 0.84 / 1.74m, 앞 0.97 / 0.83 / 0.89m).
- 데이터 (`DA_Enemy_FinalBoss` P06): `Windup` 0.5 → **0.9**, `HitInterval` 0.35 → **0.5**, `Active` 0.1·`Recovery` 0.6 그대로 → 전체 **2.8초**. `HitStartTimes`(타마다 시각)는 쓰지 않음 — 같은 간격이라 필요 없다.
- 소리: `SFX_FB_BellShort_x3.wav`는 `SFX_FB_BellShort`를 0.4초 간격으로 세 번 붙인 파일이었다 → 0.6초 간격으로 다시 붙임 (1.05 → 1.45초, GUID 같음). 판정 시작(0.9초)에 한 번 재생되므로 세 방울이 세 발사와 맞는다.

## 흐름 (굿 춤 3차와 같음)
| 단계 | 내용 |
|---|---|
| 1 | `Tools/Mocap/FanTriple/retime_ref.py`: 원본 영상의 세 뻗기가 0.9·1.5·2.1초에 오도록 시간을 다시 맞춘 `ref_retimed.mp4`(2.8초, 좌상단에 클립 시각 표시) |
| 2 | `Tools/Mocap/FanTriple/build_blend.py` → `FinalBoss_FanTriple.blend`: 국무 FBX + 키 자세(`KEYS` 표 15개) + 팔·다리 IK + 시간 맞춘 영상 판 + 정면 카메라 |
| 3 | Blender 텍스트 `Export_To_Unity.py` → `Assets/Art/Animation/FinalBoss/Mocap/fan_triple_edit.bonepose.json` (`rootXZInPose: true`) |
| 4 | Unity가 JSON을 가져오면 `BonePoseJsonToHumanoidClip`이 `A_FinalBoss_FanSweepTriple.anim`을 다시 굽는다 (GUID 유지 → 애니메이터·뷰어 씬 그대로) |

다시 만들기 (프로젝트 루트에서):
```
python Tools/Mocap/FanTriple/retime_ref.py <원본.mp4> Tools/Mocap/FanTriple/ref_retimed.mp4
blender -b --factory-startup -P Tools/Mocap/FanTriple/build_blend.py -- <프로젝트>/Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss.fbx <프로젝트>/Tools/Mocap/FanTriple/FinalBoss_FanTriple.blend <프로젝트>/Tools/Mocap/FanTriple/ref_retimed.mp4
blender -b Tools/Mocap/FanTriple/FinalBoss_FanTriple.blend --python-text Export_To_Unity.py
```
**주의:** `build_blend.py`를 다시 돌리면 Blender에서 손으로 다듬은 키가 덮어써진다. 다듬은 뒤에는 `.blend`가 원본이다.

## 설계 근거
- **몸 전체를 키 자세로.** 굿 춤은 몸통을 2차 모캡에서 가져왔지만 DEC-141로 동세 추출을 안 하므로, 엉덩이(높이·앞뒤·회전·숙임), 척추 3개(숙임·비틀기 균등 분배), 목·머리, 팔·다리 IK를 모두 `KEYS` 표 한 줄에 둔다. 몸 회전은 "쉬는 자세 기준 변화량"으로 계산해 뼈 축(roll)과 무관하게 같은 의미다: 자식 변화량 = 부모 변화량 × 자기 변화량, 뼈 키 = 쉬는 자세⁻¹ × 변화량 × 쉬는 자세.
- **팔**: 굿 춤과 같이 손 방향(바깥·위·앞, 가슴 기준)·뻗은 정도·팔꿈치 방향. 팔꿈치는 Unity `Forearm Stretch` 축으로만 굽는다 (소매 비틀림 일치, 같은 `ELBOW_HINGE` 값).
- **다리**: `IK_Foot.L/R`(부모 없음, 월드 축 → 위치 키가 곧 월드 이동이라 키 사이에서도 발 높이 0) + `IK_Knee.L/R`. 발 방향은 `IK_Foot`을 돌리면 자식 `IK_FootRot`(숨김, 발 쉬는 자세 축)이 따라 돌고 발이 Copy Rotation으로 받는다. 무릎은 쉬는 자세의 무릎 굽힘 축으로만 굽는다. 회전(스핀) 중에는 발 위치가 엉덩이 회전을 따라 돈다.
- **수평 이동을 자세에 남김 (DEC-144).** 처음 구운 판은 Blender와 Unity가 평균 10cm, 최대 24cm 어긋났다. Unity가 몸 중심의 수평 이동을 루트 모션으로 떼어 내는데 국무는 루트 모션을 끄고 있어(`PF_Enemy_FinalBoss` `m_ApplyRootMotion: 0`), 내딛기·런지가 지워지고 고정된 발이 미끄러졌다. JSON 선택 항목 `rootXZInPose`(`Assets/Editor/BonePoseJsonToHumanoidClip.cs:25`, `:108`)가 켜진 클립만 `loopBlendPositionXZ`를 켠다. 기본은 꺼짐이라 굿 춤은 그대로.
- 대안으로 키에서 엉덩이 앞뒤 이동을 빼는 방법도 있었지만, 팔을 뻗을 때 무게중심이 움직여 발이 여전히 조금 미끄러지고 런지가 약해진다.

## 변경 이력
- 2026-12-04 2차 (개발자 "마지막에 턴 도는거 반대로 … 휘두르는 방향으로 힘 받아서 자연스럽게"): 3타를 오른쪽→정면에서 **왼쪽→오른쪽 역방향 쓸기**로, 회전을 왼쪽에서 **오른쪽(시계 방향)**으로 바꿨다. 2타(오른쪽→왼쪽)가 1.88에서 몸 왼쪽 감기로 이어지고, 3타 쓸기 방향 = 회전 방향이라 부채 손이 왼쪽 → 정면 → 오른쪽 → 뒤 → 정면으로 끊기지 않고 약 490° 돈다 (Unity 0.07초 간격 측정, 역방향 없음). 발사 시각·길이는 그대로.
- 같은 때 발 IK 조절점을 월드 축으로 바꿨다: 1차 판은 조절점 축이 기울어 키 사이 보간에서 높이가 섞여 회전 중 발이 ±4cm 오르내렸다 → 전 구간 오른발 0.1605m·왼발 0.1821m 고정.
- 2차 검증: Blender↔Unity 평균 0.005cm·최대 0.012cm, 콘솔 Error 0, 클립 2.80초 유지. **EditMode 2차 NOT RUN** — Unity 테스트 실행기가 다른 실행으로 사용 중(busy)이었다. 1차 결과는 아래 표.

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Tools/Mocap/FanTriple/build_blend.py` (신규) | Blender 파일 생성: 키 자세 표 `KEYS`, 팔·다리 IK, 극 각도 자동 맞춤, 내보내기 스크립트 |
| `Tools/Mocap/FanTriple/retime_ref.py` (신규) | 참고 영상 시간 맞추기 (`TIME_MAP`) |
| `Tools/Mocap/FanTriple/FinalBoss_FanTriple.blend` (신규) | **원거리 2 클립 원본** |
| `Tools/Mocap/FanTriple/ref_retimed.mp4` (신규) | 시간 맞춘 참고 영상 (Blender 판) |
| `Assets/Art/Animation/FinalBoss/Mocap/fan_triple_edit.bonepose.json` (신규) | Blender 내보내기 결과 (85프레임 × 뼈 24) |
| `Assets/Art/Animation/FinalBoss/A_FinalBoss_FanSweepTriple.anim` | 2.1 → 2.8초, 새 동작 (GUID 같음, 수평 이동 자세에 굽기) |
| `Assets/Data/Combat/DA_Enemy_FinalBoss.asset` | P06 `Windup` 0.9, `HitInterval` 0.5 |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_BellShort_x3.wav` | 0.6초 간격 세 방울 (1.45초) |
| `Assets/Editor/BonePoseJsonToHumanoidClip.cs` | JSON 선택 항목 `rootXZInPose` |
| `Assets/Tests/EditMode/BonePoseJsonTests.cs` | `RootXZInPoseJson_ClipKeepsHorizontalMoveInPose` 추가 |

## 검증 (2026-12-04)
| 항목 | 결과 |
|---|---|
| Blender IK 손·발 = 목표 (키 15곳) | PASS — 최대 0.01cm |
| Blender 자세 vs Unity 클립 (29프레임 × 손·발·머리·엉덩이 6곳) | 처음 FAIL (평균 10cm, 최대 24cm, 수평 이동 빠짐) → `rootXZInPose` 뒤 **PASS 평균 0.005cm, 최대 0.014cm** |
| 발 바닥 높이 (85프레임 전부) | 1차 회전 중 ±4cm → 2차 **PASS 오른발 0.1605·왼발 0.1821m 고정** |
| Unity 렌더 (프리팹, 메시 굽기, 정면·옆 9시각) | 관찰 — 0.3 부채 머리 옆, 0.9·2.1 앞으로 뻗음, 1.25~1.7 깊은 런지·낮은 쓸기, 2.4 뒤돈 회전. 천 물리(소매·치마)는 편집 모드라 돌지 않음 |
| 부채 방향 (Unity, 3타) | 관찰 — 부채 끝이 정면을 향하고 면은 옆을 봄(쓸기 방향). 2타는 앞·아래 |
| 컴파일·콘솔 Error | PASS 0건 |
| EditMode 전체 | 971/972 (FAIL `MiniBoss01Mask_SizeAndPlace_FitFace` — 무관, 이전부터). 신규 테스트 PASS, `RangedFanAttacks_LaunchFromRightHand_ClipMatchesTimeline`·`ActionClips_StayNearGround` PASS |
| Play (1인·2인) | **NOT RUN** |

## Play 체크리스트 (개발자)
1. 국무와 10m 넘게 떨어져 P06이 나오게 한다 (또는 뷰어 씬 `LV_DEV_FinalBossAnimViewer`에서 `FB_BellTriple` 확인).
2. 0.9·1.5·2.1초에 나비가 **부채 쪽 손에서** 나가는지, 방울 세 번이 발사와 맞는지.
3. 런지·회전 때 치마·소매 천 물리가 몸을 뚫거나 튀지 않는지.
4. 회전 끝(2.8초) 뒤 다음 행동으로 넘어갈 때 몸 방향이 튀지 않는지.
5. 2인: 손님 화면에서도 나비가 손 위치에서 나가는지 (발사 위치는 호스트 애니메이션 기준, DEC-133).

## 남은 위험·임시
- 키 자세는 영상을 눈으로 보고 잡은 대략값이다. 손목은 기본 각도라 부채 면 각도는 다듬을 대상.
- 회전 중 발은 엉덩이를 따라 미끄러지듯 돈다 (치마에 가려지는 것을 가정).
- 천 물리(07단계)가 2.8초 안의 런지·시계 방향 360° 회전을 어떻게 따라가는지 미확인.
- P06이 0.7초 길어지고 발사 간격이 넓어져 피하기 쉬워졌다 — 난이도 확인 필요.
- 임시 아트(DEC-101): 클립 전체.
