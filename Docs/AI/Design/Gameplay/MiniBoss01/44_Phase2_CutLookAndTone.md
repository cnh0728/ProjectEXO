# 미니보스 1 §5.44 페이즈 전환 컷 — 얼굴 조명·구도·톤 (2026-12-06)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 관련: [41_Phase2_Collapse.md](41_Phase2_Collapse.md)(전환 10초 샷 표), [43_CharacterReadLights.md](43_CharacterReadLights.md)(캐릭터 조명)

개발자 요청 흐름: "페이즈 전환 컷씬 동안은 첫 번째 전투 시작 전 컷씬의 상태와 같으면 좋겠다(보스도 보이고 전장도 보이게)" → A안(캐릭터 조명 유지 + 진입 컷씬 얼굴 조명 추가) 승인 → "톤도 맞추고 싶다. 지금 페이즈 컷씬에서 얼굴이 아니라 애매하게 몸 쪽으로 너무 가까이 보인다" → 계획(샷 0·1·7 구도, 색보정만 맞춤) 승인.

### 1. 얼굴 조명 (A안)
| 항목 | 내용 | 위치 |
|---|---|---|
| 줄 | `PhaseChange` + `PF_FX_Temp_FaceKeyLight`, 머리 본, 오프셋 (0, 0.23, 1), bFollow·bScaleWithBody 켬 — 진입 컷씬(`Intro`) 줄과 같은 값 | `DA_EnemyFeedback_MiniBoss01` Sustains |
| 캐릭터 조명 | `Engaged` 줄이 전환 중에도 켜져 있으므로 그대로 유지 | §5.43 |

### 2. 구도 — 가슴 → 머리
원인: 보스 정면 샷이 가슴 본을 겨눠 3.6m 보스의 얼굴이 화면 맨 위(높이 79~84%)에 걸리고 화면이 몸통·소매로 찼다. 머리 본을 조금 아래(−0.15m)로 겨누고, 화각을 좁혀 상반신 구도로 바꿨다. 시간·순서·흔들림·다른 샷은 그대로다.

| 샷 | 이전 | 지금 |
|---|---|---|
| 0 분노 (0~1.2초) | 가슴, 오프셋 0, 5.5 → 4.5m, 화각 42 → 38 | 머리, 오프셋 (0, −0.15, 0), 3.8 → 3.2m, 화각 38 → 34 |
| 1 포효 (1.2~2.7초) | 머리, 각도 −12°, 3.5 → 3m | 머리, 각도 −6°, 4.5 → 4m (화각 그대로 40 → 34) |
| 7 착지 (8~9초) | 가슴, 오프셋 0, 6 → 5m, 화각 42 → 38 | 머리, 오프셋 (0, −0.15, 0), 4.6 → 3.8m, 화각 38 → 34 |

측정(편집 모드, 아트 씬, 실제 `PF_Enemy_MiniBoss01`을 정자 위 (−119.9, 1.94, 110)에 T포즈로 둠, 960 × 540, 후처리 켬). 얼굴 높이 = 머리 본 + 0.12m의 화면 세로 위치(0 아래 ~ 1 위):

| 샷 (끝 시점) | 이전 | 지금 |
|---|---|---|
| 0 | 0.84 | **0.64** (시작 0.60) |
| 1 | 0.56 (몸통이 화면 대부분) | **0.55** (시작 0.54, 엉덩이 −0.03 → 상반신) |
| 7 | 0.79 | **0.61** (시작 0.58) |

- 실제 애니메이션(분노·포효 자세, 착지 직후)에서는 머리 위치가 달라 구도가 조금 바뀐다. 샷 6(보스 뛰어들기 추적)과 플레이어·고정 카메라 샷(2~5)은 바꾸지 않았다.

### 3. 톤 — 색보정만 진입 컷씬과 같게 (§5로 대체됨)
> 2026-12-06 §5에서 이 무드는 `DA_StageMood_MiniBoss01_PhaseTwo`(전투 전 값 복사)로 바뀌었다. 아래 표는 당시 기록이다.

진입 컷씬 분위기(`PF_FX_Temp_StageMood`, `PreFight`)는 주변 조명 35%·앰비언트 ×0.6·안개·색보정 볼륨을 함께 바꾼다. 페이즈 2로 넘어갈 때는 이미 정자 조명 40개가 꺼지므로(§5.42) 조명까지 낮추면 "보스·전장이 보이게"와 반대가 된다. 그래서 **색보정 볼륨만** 같은 프로필로 건다.

| 항목 | 내용 | 위치 |
|---|---|---|
| 데이터 | 진입용 복제. 조명 배율 1, 앰비언트 배율 1·흰색, 안개 덮어쓰기 끔. 페이드 1.5초, 거리 감쇠 60/30m는 같음 | `Assets/Data/Feedback/DA_StageMood_MiniBoss01_PhaseCut.asset` (신규) |
| 프리팹 | `PF_FX_Temp_StageMood` 복제, 볼륨 프로필 `VP_FX_Temp_MiniBoss01Mood` 그대로, 데이터만 위 것 | `Assets/VFX/Enemy/PF_FX_Temp_StageMood_PhaseCut.prefab` (신규, 임시) |
| 줄 | `PhaseChange`, **bFollow 켬** — 연못으로 옮겨진 뒤에도 카메라 거리 감쇠(30m 밖에서 약해짐)에 걸리지 않게 보스를 따라간다 | `DA_EnemyFeedback_MiniBoss01` Sustains 끝 줄 |

- 코드 수정 없음(`StageMoodOverride`를 배율 1로 쓰면 볼륨만 바뀐다). 전환이 끝나면 1.5초에 걸쳐 풀린다.
- 볼륨의 노출 −0.15도 함께 걸린다(진입 컷씬과 같은 톤을 위해 그대로 둠).

### 4. Play 확인 후 수정 (2026-12-06, 개발자 "컷씬 쪽이 좀 별론데 너가 한번 봐봐" → 1~4번 승인)
개발자가 켜 둔 Play 세션에서 "이미 본 전환" 기록 두 개(`NetworkEnemy.ServerSeenPhaseMask`, `BossArenaRuinSwitch.bSeenRuin`)를 지워 첫 회 상태로 만들고, 전환 컷을 0.2~9.5초에 16장 찍었다. 그림은 세션 임시 폴더에 있어 남기지 않았다.

| # | 발견 | 원인 | 수정 |
|---|---|---|---|
| 1 | 캐릭터 조명이 Play에서 한 번도 켜지지 않음(콘솔 Error 1건) | 연출 재생기가 `Instantiate` 직후, 보스 아래에 붙이기 전에 `OnEnable`이 불려 보스를 못 찾고 스스로 꺼짐. 편집 모드 측정은 컴포넌트를 직접 불러 놓침 | `CharacterReadLights`: 보스 찾기를 첫 `LateUpdate`로 옮기고, 못 찾으면 Error 1회만 내고 꺼지지 않음 |
| 2 | 전장 이동(5.6초) 뒤 얼굴 조명이 꺼짐 | `BossArenaRuinSwitch`가 정자 범위 안 조명을 끌 때 보스 머리에 붙은 얼굴 조명까지 끔 | `IsBuildingLight`: 스위치와 같은 게임 씬의 조명·플레이어 아래 조명은 제외. 편집 모드 비교에서 끄는 건물 조명은 40 → 40 그대로 |
| 3 | 분노·착지 샷에서 얼굴이 화면 아래로(높이 0.69 → −0.05, −0.08), 포효 샷에서 위로(1.01) 나감 | 샷 시작 순간의 머리 위치를 고정 조준. 실제 동작은 숙일 때 머리가 1.3m 내려가고 펼 때 1m 올라감 | 샷 0·1·7 `bTrackFocus` 켬(매 프레임 머리를 따라감) |
| 4 | 붕괴 풀샷(4초)에서 색보정이 100% → 30% → 100% | 무드의 카메라 거리 감쇠(30~60m)에 풀샷 카메라(보스에서 약 50m)가 걸림 | `DA_StageMood_MiniBoss01_PhaseCut` 감쇠 150~200m |
| 5 (보류) | 붉은 입자(`PF_FX_Temp_PhaseChangeAura`)가 가까운 샷에서 렌즈를 덮음, 플레이어 머리 위 파란 팀 표시 공이 컷에 나옴, 도망 A 샷(2.9초)에서 보스 몸이 화면 왼쪽 1/3을 가림 | — | 이번 범위 밖 |

### 5. 페이즈 2 연못 분위기를 전투 전과 같게 (2026-12-06)
개발자: "전투 진입 전에 연못을 돌아다닐 때와 페이즈 2에 연못을 돌아다닐 때 분위기가 다르다" → 원인 조사 → "둘 다 진행"(분위기 복원 + 캐릭터 조명 낮춤) → Play 측정 → A안 "연못 안 최소 세기 고정" 승인.

**구현된 것**
| 항목 | 내용 | 위치 |
|---|---|---|
| 대기 자리 앵커 | `FEnemyCueAnchor.bAtHome`(신규 데이터 값): 켜면 적이 씬에 처음 놓인 자리·방향 기준으로 놓는다(뼈·따라가기 무시). `EnemyFeedbackPlayer`가 `Awake`에서 자리를 기억 | `EnemyFeedbackData.cs`, `EnemyFeedbackPlayer.cs`, `EnemyCueAnchorMath.ResolveAtHome` |
| 페이즈 2 무드 | `_PhaseCut` → `DA_StageMood_MiniBoss01_PhaseTwo` / `PF_FX_Temp_StageMood_PhaseTwo`로 이름 변경(GUID 유지). 값은 전투 전 무드 복사, 다른 점은 조명 배율 1(정자 조명은 이미 꺼짐)·풀림 0초 | `Assets/Data/Feedback/`, `Assets/VFX/Enemy/` |
| 페이즈 2 분위기 줄 | `PhaseTwoLook`(전환 중 + 분노 이후) + `bAtHome`: 무드, 달빛, 달 분위기광, 무대 안개, 달 물안개, 연못 물안개 — 전투 전 줄과 같은 자리·오프셋 | `DA_EnemyFeedback_MiniBoss01` |
| 즉시 되돌림 | `StageMoodOverride.EndSustain`: 풀림 0초면 같은 프레임에 비활성화 → 재도전 때 전투 전 무드가 덮어쓴 값을 원래 값으로 기억하지 않음 | `StageMoodOverride.cs` |
| **연못 안 최소 세기** | `StageMoodData`에 `bUseHoldArea`·`HoldAreaOffset`·`HoldAreaSize`·`HoldAreaStrength`·`HoldAreaEdge`(신규). 카메라가 영역(x·z) 안이면 세기 = max(거리 감쇠, 최소 세기 × 경계 완화). 두 무드 모두 영역 = 연못 바닥(대기 자리 기준 (0.3, −3, −31.8), 97.8 × 108.2m), 최소 0.55, 경계 4m | `StageMoodData.cs`, `StageMoodOverride.ComputeHoldAreaStrength` |
| 캐릭터 조명 | 보스 4 → 1.5, 플레이어 0.8 → 0.5 (Play에서 하얗게 뜸) | `DA_CharacterReadLight_MiniBoss01` |

**왜 최소 세기인가 (Play 측정, 1인 호스트, 플레이어 (−120, 66), 고정 카메라 F1·F2)**
| 항목 | 전투 전 | 페이즈 2 (최소 세기 전) |
|---|---|---|
| 무드 세기 | 0.55 (메인 카메라 ↔ 대기 자리 43m) | 0.23 (53m) |
| 안개 시작 / 색 | 3.6m / (0.26, 0.34, 0.37) | 6.1m / (0.25, 0.37, 0.41) |
| 앰비언트 | 0.231 | 0.283 |
| 화면 밝기 F1 / F2 | 0.212 / 0.169 | 0.267 / 0.268 |
| 페이즈 2에 세기 0.55를 강제 | — | F1 0.235 / F2 0.211 |

- 무드 세기는 메인 카메라와 대기 자리의 거리로 정해져, 같은 자리에서도 바라보는 방향에 따라 카메라가 10m 움직이면 0.55 ↔ 0.23으로 출렁였다. F2 밝기 차이(0.099)의 약 60%(0.057)가 이 몫이다.
- 나머지는 정자 붕괴로 연못 오른쪽의 큰 그림자가 없어진 것, 물 위 흰 빛 덩어리(−112, 77 부근, 달빛 스포트를 꺼도 남음 — 출처 미확인), 보스·식별광·붉은 바닥 이펙트.
- 최소 세기는 max이므로 정자 앞(전투 전 보스 앞)은 지금처럼 100%다. 전투 전 연못에서도 55%보다 옅던 곳(연못 남쪽 등)은 조금 진해진다.
- 원점 `PF_FX_MB1_PhaseCollapse_Fx`는 `BossPhaseSetPieceSustain`이 재사용하려고 보스 밖에 둔 빈 묶음(자식 전부 꺼짐)이라 화면 영향이 없다.

### 변경 파일
- `Assets/Data/Combat/DA_BossPhaseCut_MB1.asset` — 샷 0·1·7 수치
- `Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset` — `PhaseChange` 줄 2개(얼굴 조명, 색보정)
- `Assets/Data/Feedback/DA_StageMood_MiniBoss01_PhaseCut.asset`(+ .meta), `Assets/VFX/Enemy/PF_FX_Temp_StageMood_PhaseCut.prefab`(+ .meta) — 신규
- `Assets/Tests/EditMode/CharacterReadLightTests.cs` — `MiniBoss01Feedback_PhaseCut_UsesIntroFaceKeyLight`, `MiniBoss01Feedback_PhaseCut_UsesIntroColorGradingOnly` 추가
- §4: `Assets/Scripts/Gameplay/Feedback/CharacterReadLights.cs`(보스 찾기 시점), `Assets/Scripts/Gameplay/Enemy/BossArenaRuinSwitch.cs`(`IsBuildingLight`), `Assets/Tests/EditMode/MiniBoss01PavilionRuinTests.cs`(`IsBuildingLight_KeepsGameplayAndPlayerLights`), `CharacterReadLightTests`(`MiniBoss01PhaseCut_BossFaceShots_TrackHeadThroughCrouchAndRise`)
- `Assets/Tests/EditMode/EnemyFeedbackTests.cs` — `MiniBoss01Feedback_HasStageMood_...`가 진입 무드 줄만 보도록 `PhaseChange`·`PhaseTwoLook` 줄 제외(검사 내용은 그대로), 연못 물안개 테스트가 `PhaseTwoLook` 줄도 허용
- §5: `Combat/Data/EnemyFeedbackData.cs`(`bAtHome`), `Combat/Data/StageMoodData.cs`(영역 최소 세기), `Gameplay/Feedback/EnemyCueAnchorMath.cs`·`EnemyFeedbackPlayer.cs`·`StageMoodOverride.cs`, `DA_StageMood_MiniBoss01`(영역 추가)·`_PhaseTwo`(이름 변경), `DA_CharacterReadLight_MiniBoss01`, 테스트 `StageMoodHoldAreaTests.cs`(신규)·`CharacterReadLightTests`(페이즈 2 무드·연못 분위기·`ResolveAtHome`)

### 검증
| 항목 | 결과 |
|---|---|
| 컴파일 | 콘솔 Error 0 |
| EditMode 전체 | PASS 1025/1025 → §4 수정 뒤 PASS 1027/1027 (새 2: 샷 0·1·7 머리 추적, `IsBuildingLight` 제외 규칙. 톤 테스트에 감쇠 거리 검사 추가) |
| 구도 캡처 | 위 표 (편집 모드 T포즈) — 실제 동작과 달라 §4-3 문제를 놓쳤다 |
| Play — §4 수정 전 첫 회 전환 컷 | 개발자가 켜 둔 세션에서 AI가 확인 → §4 발견 |
| Play — §4 수정 뒤 재확인 | **NOT RUN** |
| EditMode 전체 — §5 | PASS 1033/1033 |
| Play — §5 전 측정(전투 전 vs 페이즈 2 연못) | 위 §5 표 |
| Play — §5 최소 세기 적용 뒤 (AI, 개발자가 켜 둔 1인 세션) | 연못 (−120, 66), 메인 카메라가 대기 자리에서 53m여도 무드 0.55 유지. 안개 시작 3.6m·색 (0.26, 0.34, 0.37)·앰비언트 0.232 — 전투 전과 같음. 화면 밝기 F1 0.213 → 0.233, F2 0.172 → 0.205. 안개 입자 수 전투 전 = 페이즈 2 (연못 물안개 약 20, 무대 안개 21, 달 물안개 18). 안개를 끈 화면과의 차이(안개 기여) F2 0.016 → 0.008 — 정자 그림자가 없어져 뒤 배경(물)이 밝아 안개 대비가 낮다. 물 위 흰 빛 = 방향광 `Z01_Moon`의 물 반사(끄면 그 영역 밝기 0.583 → 0.054), 전투 전에는 정자 그림자 안 — 그대로 둔다(2026-12-06 개발자 결정: 무너진 정자에 원래 정자 그림자가 남으면 더 어색하다. 숨긴 정자를 그림자만 그리게 하는 안을 넣었다가 되돌림) |
| 2인 | **NOT RUN** |

### 위험
- 색보정 무드가 켜질 때 앰비언트 값을 기억했다가 끝날 때 되돌린다(배율 1이라 바꾸지는 않음). 전환 중에 다른 기능이 앰비언트를 바꾸면 그 값이 되돌려진다 — 지금 그런 기능은 확인되지 않았다.
- 진입 무드와 같은 우선순위(50)의 전역 볼륨이다. 두 줄이 동시에 켜지는 경우는 없다(전투 전 ↔ 전환 중).

### Play 체크리스트
1. 전환 0초 분노·1.2초 포효·8초 착지 샷에서 얼굴이 화면 위쪽 1/3 근처, 몸통이 화면을 덮지 않는다.
2. 컷 동안 얼굴에 진입 컷씬 같은 키 조명이 있고, 캐릭터 조명도 유지된다.
3. 컷이 시작되면 1.5초에 걸쳐 진입 컷씬과 같은 색감이 되고, 전장 조명·안개는 바뀌지 않는다.
4. 연못으로 옮겨진 뒤에도 색감이 유지되고, 전투 재개 뒤 1.5초에 걸쳐 원래 색으로 돌아온다.
5. 전멸 → 재도전에서 페이즈 2 진입 시 같은 동작.
