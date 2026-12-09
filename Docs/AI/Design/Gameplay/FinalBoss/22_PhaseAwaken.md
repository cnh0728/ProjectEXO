# 22 — 1 → 2페이즈 각성 연출

결정: [DEC-184](../../../Decisions/EnemyFinalBoss/DEC-184.md). 미니보스 2 페이즈 컷(DEC-148)과 같은 구조 — 상태 값(`EEnemyState.PhaseChange`)으로만 켜지고 네트워크 메시지 추가 없음.

## 흐름 (처음 전환, 5초)
| 시각(초) | 카메라 (`DA_BossPhaseCut_FinalBoss`) | 동작 (`A_FinalBoss_PhaseAwaken`) | 이펙트·소리 |
|---|---|---|---|
| 0 | 정면 아래에서 가슴을 올려다봄, 6 → 5m | 고개 숙이기 시작 | `SFX_FB_AwakenGather` (차오르는 웅웅거림) |
| 0.7 | | 숙여 팔 늘어뜨림 | 붉은 입자가 몸으로 빨려듦 (0.7~2.5초) |
| 1.2 | 얼굴 클로즈업, 숙이는 머리를 따라감 | 더 숙이며 손을 배 앞으로 모음 | 눈빛·발밑 불씨 켜짐 (2페이즈 외형) |
| 2.55 | 전신 올려다보며 5.5 → 8m 물러남, 흔들림 1.6 → 0.2 | 2.35 가장 웅크림 → 2.7 젖히며 팔 펼침 | 2.6 나비 폭발·붉은 섬광·바닥 불꽃 고리, `SFX_FB_AwakenBurst` (징·북) |
| 4.2 | 플레이어 시점 복귀 (0.8초) | 4.4 전투 자세 | |
| 5 | 전투 재개 (첫 공격 = 꽃비, 기존) | | |

모든 컷에서 플레이어를 숨긴다(`bHidePlayers`). 레터박스·조작 잠금은 미니보스 2 컷 설정 복사.

## 재도전 (같은 세션에서 다시 전환, 2초)
- `RetryTransitionDuration` 2 → 서버가 전환을 2초로 줄인다 (기존 `BossPhaseStageRules.LimitTransition`).
- `BossPhaseCutSustain.bFirstTimeOnly`: 컷 인스턴스는 적마다 한 번 만들어 재도전에도 남으므로, 두 번째부터는 카메라 컷 없이 `RetryGroup`만 켠다 — 0.5초에 폭발 이펙트 + `SFX_FB_AwakenBurstShort`.
- 동작 클립은 같은 상태라 처음 2초(숙이기)만 보이고 전투로 돌아간다.

## 데이터·에셋
| 종류 | 경로 |
|---|---|
| 페이즈 값 | `DA_Enemy_FinalBoss` Phases[0]: `TransitionDuration` 5, `RetryTransitionDuration` 2 (나머지 그대로) |
| 컷 | `Assets/Data/Combat/DA_BossPhaseCut_FinalBoss.asset` |
| 유지 연출 | `DA_EnemyFeedback_FinalBoss` Sustains: PhaseChange `PF_FX_FB_PhaseCut`, PhaseTwoLook `PF_FX_FB_PhaseLook`(발밑 불씨만, 몸 따라감 — 몸 주위 붉은 기운 입자 `Aura`는 2026-12-10 개발자 요청으로 뺌)·`PF_FX_FB_EyeGlow`(머리 뼈, 앞 0.22m) |
| 동작 | `Tools/Mocap/PhaseAwaken/build_blend.py` → `FinalBoss_PhaseAwaken.blend` → `phase_awaken_edit.bonepose.json` → Unity가 `A_FinalBoss_PhaseAwaken.anim`으로 굽기. 애니메이터 `bPhaseChange`(Bool) Any State → `FB_PhaseAwaken`(0.2초), false면 Locomotion(0.3초) |
| 소리 | `Assets/Audio/Enemy/FinalBoss/SFX_FB_AwakenGather·AwakenBurst·AwakenBurstShort.wav` (VARCO Sound, 잘라서 페이드) |
| 코드 | `BossPhaseCutSustain` 처음/재도전 묶음 3필드, 새 `DelayedAudioOnEnable` (켜진 뒤 n초에 `PlayDelayed`) |

## 각성 동작 다듬기 (Blender)
1. `Tools/Mocap/PhaseAwaken/FinalBoss_PhaseAwaken.blend`를 연다. 파란·빨간 `IK_Hand`·`IK_Foot` 조절점을 움직이고 키(I)를 넣는다.
2. Text Editor의 `Export_To_Unity.py`를 실행(Alt+P) → Unity로 돌아오면 클립이 다시 구워진다.
3. 처음부터 다시 만들려면 `build_blend.py`의 `KEYS` 표(시각·숙임·팔 방향·고개)를 고치고 아래 명령을 다시 돌린다.
   `blender -b --factory-startup -P Tools/Mocap/PhaseAwaken/build_blend.py -- <SK_FinalBoss.fbx> <out.blend>`

## 임시 아트
- 이펙트 3개: 기존 임시 이펙트(`FX_FB_ButterflyBurst`, `PF_FX_Temp_PhaseChangeBurst·Aura`, `PF_FX_Temp_EnragedGround`)를 복사해 키우고 지연을 건 것 + Unity 파티클로 만든 모임 입자·불꽃 고리·눈빛(파티클 조명 1개).
- 눈빛은 두 눈이 아니라 얼굴 앞 붉은 빛 하나.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| `FinalBossPhaseAwakenTests` 4개 + 관련 기존 테스트 | 보고 참고 |
| Play: 처음 전환 5초 컷·재도전 2초 폭발·2인 양쪽 화면·눈빛 위치 | NOT RUN |

## Play 체크리스트
1. 국무 체력 60% → 5초 컷: 올려다봄 → 얼굴(눈빛) → 2.6초 징과 함께 폭발, 화면 흔들림 → 플레이어 시점.
2. 컷 동안 플레이어가 화면에 안 보이고 조작이 막힘, 끝나면 바로 풀림.
3. 2페이즈 내내 발밑 불씨·눈빛이 따라다니고(몸 주위 붉은 입자 기운은 없음), 전멸 후 대기로 돌아가면 꺼짐.
4. 전멸 → 재도전 → 다시 60%: 카메라 컷 없이 2초, 0.5초에 폭발·징.
5. 2인: 손님 화면에서도 같은 컷·소리 (상태 값으로만 켜짐).
6. 눈빛이 얼굴 앞에 오는지 (어긋나면 `DA_EnemyFeedback_FinalBoss`의 EyeGlow Offset 조정).
