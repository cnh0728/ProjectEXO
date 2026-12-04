# 최종보스 8단계 — 등장 시네마틱 (문 닫힘 → 조명 전환 → 국무 등장)
상위 색인: [최종보스 — 국무](../Enemy_FinalBoss.md) · 결정: [DEC-116](../../../Decisions/EnemyFinalBoss/DEC-116.md)

상태: implemented (2026-12-01), 컴파일 Error 0, EditMode 801/803 PASS (FAIL 2개는 이전부터 알려진 것, 아래), **1인 Play PASS (2026-12-01)**, 2인 NOT RUN.

## 기획 (개발자 전달)
문이 닫히고 조명이 붉게 바뀐 뒤 어좌 앞에 굿을 하는 무당이 나타나고, 형제는 공식 굿을 열었던 그 국무임을 알게 된다. 외형 변형으로 드러내지 않는다. 대사는 없다(추후 추가 가능). 구도는 개발자가 보고 다듬는다.

추가 지시 (2026-12-01):
- 건너뛰기는 **접속한 플레이어 전원이 눌러야** 한다. 혼자 하는 디버그 플레이에서는 1명이 전원이다.
- 누가 누르면 **화면 오른쪽 아래에 체크 칸**으로 몇 명이 눌렀는지 보인다.
- 시네마틱은 **세션 중 첫 만남에만** 나온다. 한 번 보면 다시 나오지 않는다.

## 흐름 (임시 시간, `DA_BossIntro_FinalBoss`에서 고침)
| 단계 | 시각(초) | 카메라 (`DA_BossIntroCamera_FinalBoss`) | 일어나는 일 |
|---|---|---|---|
| 0 문 닫힘 | 0~2.5 | 근정전 안에서 입구 문을 정면으로, 8 → 6.5m로 다가감 (전환 0.6초) | 문 두 짝이 1.2초 동안 돌며 닫힘, 1.15초에 "쿵" |
| 1 조명 전환 | 2.5~5 | 입구 쪽 높은 곳(18°)에서 어좌를 넓게 | 어두운 무대가 풀리고(`EndOnCue`) 붉은 조명이 켜짐 |
| 2 국무 등장 | 5~8.5 | 어좌 앞 전신, 5 → 4m | 국무가 나타남 (나비 흩어짐 + 방울 길게), 굿 춤 |
| 3 정체 확인 | 8.5~10.5 | 얼굴 정면, 1.6 → 1.2m, 화각 35° | 0.3초 뒤 고개를 들어 카메라를 봄 (대사 없음) |
| 4 복귀 | 10.5~12 | 플레이어 시점으로 1.5초 | 춤 멈춤 → 12초에 전투 시작 |

- 0.5초 뒤부터 건너뛸 수 있다. 접속한 사람이 모두 누르면 바로 `Normal`이 되고, 문·붉은 조명·국무가 모두 전투 상태가 된다(상태만 따름).
- 재도전·두 번째 만남: `RetryStartStep` −1 → 컷씬 없이 5단계의 대체 연출(문·조명·등장이 같은 순간).
- 국무는 숨어 있는 동안 입구를 보고 있다(`BossTurnSeconds` 0).

## 구조
| 층 | 파일 | 내용 |
|---|---|---|
| Core | `Combat/Core/EEnemyCue.cs:22` | 큐 3개: `IntroDoorClose`(17)·`IntroLightShift`(18)·`IntroReveal`(19) |
| Core | `Combat/Core/BossIntroRules.cs:98` | `IsSkipAgreed(누른 수, 접속 수)` — 0명이면 false, 누른 수 ≥ 접속 수면 true |
| Core | `Combat/Core/BossIntroRules.cs:132` | `CountStartedSteps` — 경과 시간까지 시작한 단계 수 |
| Data | `Combat/Data/BossIntroData.cs:72` | `Presentation.RevealStep`·`RevealDelay` — 숨은 보스가 나타나는 시각. −1 = 처음부터 보임(미니보스 1 그대로). `GetRevealTime()` `:134` |
| Gameplay | `Gameplay/Enemy/BossIntroPlayer.cs:27` | `bHasRevealed`, `StartedStepCount`, `Revealed` 이벤트(`:109`) |
| Networking | `Networking/NetworkEnemy.Presentation.cs:36` | 숨김 = `PreFight`, 또는 `Intro`이면서 아직 등장 전. 등장 순간 `OnIntroRevealed`가 다시 맞춤 |
| Networking | `Networking/NetworkEnemy.BossFlow.cs:134` | 건너뛰기 투표: 보낸 사람 ID로 1표씩(중복 없음, 허용 시각 전 표는 버림). `:150` 틱마다 끊긴 사람 표를 빼고 접속 수와 비교, 바뀌면 `IntroSkipVotesRpc`(`:172`)로 (누른 수, 접속 수)를 모두에게 보냄 |
| Networking | `Networking/BossStageObjects.cs:20` | 소품마다 `IntroFightStep` — 컷씬 중 그 단계가 시작되면 '전투 중' 값을 씀. −1 = 컷씬 동안 '전투 전' 값 |
| Gameplay | `Gameplay/Camera/CinematicScreen.cs:20` | 건너뛰기 표 수(이 피어 화면용). 컷씬 화면이 시작·끝날 때 0으로 |
| Networking/Hud | `Networking/Hud/SkipVoteIndicator.cs` | 오른쪽 아래 "건너뛰기 ☐☐" — 칸 수 = 접속 수, 체크 = 누른 수. 아무도 안 눌렀거나 컷씬이 아니면 Canvas 끔. 체크·칸 그림은 코드로 그린 64px 텍스처(글꼴에 ✓가 없을 수 있어서) |
| Networking/Hud | `Networking/Hud/CombatHud.cs:92` | 표시 수치(정렬 101, 크기·여백·색·글자 "건너뛰기", 글꼴 = 표식 글꼴 `KR_Sans`) |
| Gameplay | `Gameplay/Environment/SwingCloseOnEnable.cs` | 켜질 때마다 열린 각도 → 닫힌 회전으로 가속하며 돎 (문짝 경첩) |

**새 동기화 변수 없음.** 늘어난 것은 RPC 1개(`IntroSkipVotesRpc`, 2바이트, 표가 바뀔 때만)와 기존 건너뛰기 RPC의 보낸 사람 ID뿐이다.

### 건너뛰기 규칙은 미니보스 1에도 적용된다
투표는 공용 `NetworkEnemy` 흐름이라 미니보스 1 컷씬도 이제 **둘 다 눌러야** 건너뛴다 (DEC-071의 "한 명이 누르면 둘 다"를 대체). 미니보스 1의 재도전 재생(`RetryStartStep` 1, DEC-075)은 그대로다.

## 데이터·에셋
| 에셋 | 내용 |
|---|---|
| `Assets/Data/Combat/DA_BossIntro_FinalBoss.asset` (신규) | 단계 5개, 박자 5개(문 소리 · 조명 전환 · 등장+굿 · 카메라 응시 · 춤 멈춤), 등장 = 2단계, 재도전 −1 |
| `Assets/Data/Combat/DA_BossIntroCamera_FinalBoss.asset` (신규) | 컷 5개(위 표). 문 컷은 국무 엉덩이 뼈 기준 (오른쪽 −2.02, 위 1.14, 앞 13.10)m — 국무 위치(−2.2, 3.56, 243.2)와 문 위치에 묶여 있다 |
| `Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset` | 한 번 연출 +2줄(`IntroDoorClose` = `SFX_FB_DoorClose`, `IntroReveal` = 나비 흩어짐 + `SFX_FB_BellLong`). 어두운 무대 줄 `EndOnCue` = `IntroLightShift`. **붉은 조명 줄 삭제** → 씬 오브젝트로 옮김(전에도 보스를 따라가지 않는 고정 위치였음) |
| `Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller` | `IntroPose`(Int) + 상태 `FB_IntroGut`(2026-12-04부터 `A_FinalBoss_IntroGut`, [12단계](12_Stage12_IntroGutMocap.md)). Any State → 굿 [IntroPose = 1] 0.3초, 굿 → Locomotion [≠ 1] 0.5초 |
| `Assets/Prefabs/PF_Enemy_FinalBoss.prefab` | `BossIntroPlayer`·`BossIntroBodyDirector`·`BossIntroCameraDirector` 추가 (공용 `PF_Enemy` 그대로) |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_DoorClose.wav` (신규) | VARCO Sound 생성 3개 중 1번 (3.2초). 나머지 후보 fileId: `46ed756e-0145-41ad-8da9-e6bf9f1fb137`, `5bd42380-2387-4542-8b2a-d112916734c4` |

## 씬 `LV_Game_Gyeongbokgung` (이 씬만 저장)
| 오브젝트 | 바뀐 것 |
|---|---|
| `FinalBoss_Door_Closed` | 크기 (0.4, 5, 6) → 1, 충돌체 크기를 (0.4, 5, 6)로 옮김(막는 범위 같음), 상자 렌더러 끔. 자식 `Door_Hinge_L`(z −3, 열림 −90°)·`Door_Hinge_R`(z +3, 열림 +90°) + 각 `Door_Leaf_*` 큐브(0.25 × 5 × 2.98, 충돌체 없음, 기존 `M_FinalBoss_Temp_Door`). 문짝은 바깥(−X)으로 열린 상태에서 닫힌다 |
| `FinalBoss_FightLight_Red` (신규, `PF_FX_FB_FightLight_Red` 인스턴스) | (−5.2, 9.56, 243.2) — 전에 연출 데이터가 만들던 자리와 같음. 평소 꺼짐 |
| `FinalBoss_StageObjects` | 문 `IntroFightStep` 0, 왕 머리 2개 −1, 붉은 조명 추가(전투 중 켬, `IntroFightStep` 1) |
| `FinalBoss_Z06` | 개발자의 저장 안 된 이동(x −4.19)을 개발자 선택으로 **되돌림** → 원래 (−2.2, 3.56, 243.2) |

저장 결과를 체크인 기준과 비교하면 위 항목 외에 TMP 글꼴 속성 몇 줄(`m_TextStyleHashCode`·`m_fontColor32`)이 프리팹 인스턴스 덮어쓰기로 추가돼 있다. Unity가 저장할 때 다시 직렬화하며 넣은 것으로 보이고, 이번 작업에서 바꾼 값은 아니다. `LV_DEV`는 임시 오브젝트를 만들 때 "변경됨" 표시가 붙었지만 내용은 바뀌지 않았고 저장하지 않았다.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS 0 |
| EditMode 전체 | 801/803 PASS. FAIL 2개는 이번 변경과 무관하고 이전부터 기록돼 있다: `FinalBossDataTests.ActionClips_StayNearGround`(P02b 클립, [99](99_OpenIssues.md)), `EnemyFeedbackTests.MiniBoss01Feedback_AttackCueCount_MatchesCombatData`(미니보스 1 데이터 11-30 변경) |
| 신규 `FinalBossIntroTests` 14개 | PASS — 건너뛰기 동의 5경우(0/1, 1/1, 1/2, 2/2, 0/0), 시작한 단계 수, 데이터 유효·등장이 컷씬 안, 첫 만남에만 재생, 문 → 조명 → 등장 순서와 등장 시각 일치, 미니보스 1은 처음부터 보임, 카메라 마지막 복귀, 프리팹 연결, 굿 상태, 연출 데이터 |
| 편집 모드 구도 캡처 (`Temp/FBIntroShots/`, 960 × 540, 레터박스 칠함) | 0.3초 문 정면 / 3.0초 높은 곳에서 어좌 / 5.3초 국무 전신 / 10.3초 얼굴. 편집 모드라 국무는 T자세이고 어두운 무대·문 움직임은 없다. 문 컷 이외의 카메라 → 바라보는 점 사이에 가리는 충돌체 없음 |
| 실제 재생·건너뛰기·체크 UI·재도전 생략 | 1인 Play PASS — 아래 표 |
| 2인 (두 명 모두 눌러야 건너뜀, 클라이언트 화면의 체크) | **NOT RUN** |

### 1인 Play (2026-12-01, 개발자 승인 1회 "AI가 1인 실행")
`LV_DEV_Gyeongbokgung` 실행. 에디터에 열려 있던 `LV_Game`·`LV_ART`는 실행 전에 닫았다가 끝난 뒤 다시 열었다(변경 없음). 플레이어는 순간이동으로 옮겼다(문 밖 (−19, 241.2) → 안 (−12.5, 241.2)). 상태는 0.25초마다 에디터 코드로 기록했고, 화면은 `Temp/FBIntroPlay/`에 캡처했다. 입력은 넣지 않았고, 건너뛰기는 `GameplayInputLock.RaiseSkipPressed`를 직접 불렀다.

| 항목 | 관찰 (컷씬 시작 기준 초) | 판정 |
|---|---|---|
| 진입 전 | `PreFight`, 국무 렌더러 0/11, 문 없음 | PASS |
| 진입 → 컷씬 | 진입 0.33초 뒤 `Intro`, 조작 잠금, 레터박스 | PASS |
| 문 | 0.26초에 켜짐, 경첩 273° → 1.26초 360°(닫힘). 화면: 1.0초 가운데 틈 → 1.6초 닫힌 문 | PASS |
| 조명 | 2.5초 붉은 조명 켜짐, 어두운 무대 4.0초에 꺼짐(1.5초 풀림) | PASS |
| 등장 | 5.0초에 렌더러 0 → 8/11(약점 빛남 등은 원래 꺼짐), 락온 가능. 5.5초 굿 상태 | PASS |
| 얼굴 | 8.5초 카메라 컷, 화면 9.6초 얼굴 정면(고개 들어 카메라를 봄) | PASS |
| 복귀·전투 | 10.5초 자세 0, 11초 굿 끝, 12.0초 `Normal`, 잠금 풀림, 카메라 플레이어 시점 | PASS |
| 재도전 (플레이어가 맞아 쓰러져 리스폰 → 다시 진입) | 0.33초 만에 `PreFight → Normal`, `Intro` 없음, 문·붉은 조명·국무 렌더러 바로 켜짐 | PASS |
| 이른 건너뛰기 (0.2초) | 무시됨, 표 0/1 | PASS |
| 체크 UI (2인 값을 흉내 내 1/2, 2/2를 직접 넣음) | 칸 2개·체크 1 → 체크 2, 화면 오른쪽 아래 "건너뛰기 ☑☐" (한글·체크 표시 정상) | PASS (흉내) |
| 혼자 건너뛰기 (2.5초) | 표 1/1 → 0.01초 안에 `Normal`, 국무 보임, 잠금 풀림, 체크 Canvas 꺼짐 | PASS |
| 콘솔 Error | 0 | PASS |

관찰:
- 문 컷은 어두운 무대 아래라 문짝이 어둡게 보인다. 플레이어(등)도 화면 아래 가운데에 들어온다. 구도를 다듬을 때 참고하면 된다.
- 혼자서는 누르자마자 넘어가서 체크 칸이 거의 보이지 않는다(1프레임 이내). 2인에서만 의미가 있다.
- 입력이 없어 전투 시작 7.4초 뒤 플레이어가 쓰러졌다. 이번 작업과 관계없다.

## Play 체크리스트
1. 근정전에 전원이 들어가면 레터박스가 생기고 카메라가 입구 문으로 간다. 문 두 짝이 바깥에서 돌며 닫히고 닫히는 순간 "쿵" 소리가 난다.
2. 2.5초: 높은 곳에서 어좌가 보이고 어두운 무대가 풀리며 붉은 조명이 켜진다. 국무는 아직 없다.
3. 5초: 어좌 앞에 나비가 흩어지며 방울 소리와 함께 국무가 나타나 굿 춤을 춘다.
4. 8.5초: 얼굴 클로즈업, 국무가 고개를 들어 카메라를 본다.
5. 10.5~12초: 플레이어 시점으로 돌아오고 춤이 멈춘 뒤 전투가 시작된다. 체력바 "국무".
6. 혼자(디버그): Esc를 한 번 누르면(0.5초 뒤) 오른쪽 아래에 "건너뛰기 ☑"이 잠깐 보이고 바로 전투로 넘어간다.
7. 2인: 한 명이 누르면 두 화면 모두 "건너뛰기 ☐☑", 아직 진행된다. 다른 한 명도 누르면 전투로 넘어간다.
8. 전멸 → 다시 들어가면 컷씬 없이 문·조명·국무가 한꺼번에 나온다(재도전 생략).
9. 미니보스 1 컷씬도 2인에서는 둘 다 눌러야 건너뛴다.

## 임시로 진행한 것 (정식본이 오면 교체)
| 항목 | 지금 | 바꾸는 곳 |
|---|---|---|
| 굿 춤 클립 | ~~미니보스 1 춤 참조~~ → 2026-12-04 참고 영상에서 딴 `A_FinalBoss_IntroGut` (8.47초, 쓸 구간 미정, [12단계](12_Stage12_IntroGutMocap.md)) | `AC_Enemy_FinalBoss` 상태 `FB_IntroGut`의 클립 |
| 문 | ~~큐브 두 짝 + 임시 문 머티리얼~~ → 9단계에서 VARCO 대문 모델로 교체(DEC-118), 1.2초 회전 | `FinalBoss_Door_Closed` 자식 |
| 문 닫힘 소리 | ~~VARCO 생성 1번~~ → 9단계에서 저음이 강한 새 후보로 교체(DEC-118), 같은 파일 `SFX_FB_DoorClose` | 연출 데이터 `IntroDoorClose` 줄 |
| 등장 연출 | 사망 때 쓰는 나비 흩어짐 + 방울 길게 재사용 | 연출 데이터 `IntroReveal` 줄 |
| 모든 시간·구도 | 위 표 값 (개발자가 다듬기로 함) | `DA_BossIntro_FinalBoss`·`DA_BossIntroCamera_FinalBoss` |
| 건너뛰기 체크 UI | 코드로 그린 흰 칸 + 초록 체크, "건너뛰기" 글자 | `CombatHud` 인스펙터 수치 / 정식 UI 리소스 |
| 굿 장단 BGM·장구 | 없음 | 사운드 기획 |

## 남은 위험
- 문 컷 구도는 국무·문 위치에 묶여 있다. 국무 위치를 옮기면(예: 개발자가 시도한 x −4.19) 카메라 문 컷 `LookOffset`의 앞 값도 같이 바꿔야 한다.
- 컷씬 카메라는 벽·기둥을 피하지 않는다. 편집 모드 확인에서는 가림이 없었지만 실제 자세(굿 춤)에서는 다를 수 있다.
- 문 소리는 보스 위치에서 난다(문에서 약 13m). 3D 소리라면 작게 들릴 수 있다 — Play에서 확인한다.
- 국무가 전투 중 몸에 두르는 나비(유지 연출 `Engaged`)는 전투 시작(12초) 때 켜진다. 등장 장면에서는 없다.
- 건너뛰기에 필요한 수는 "접속한 클라이언트 수"다. 2인 중 한 명이 컷씬 중 끊기면 남은 한 명만 눌러도 된다.

## 전투 시작 대기 (DEC-126, 2026-12-02)
개발자: "보스 시작하자마자 넋 날려서 반응이 힘들던데 시작하고 나서 유저가 상황 파악할 시간 주고 움직여".
- 기존: 연출이 끝나 `BossRules.Engage`가 불리는 순간 `NextAttackTime`이 0이라 같은 프레임에 공격을 골랐다. 1페이즈는 고정 첫 공격이 없고 플레이어가 멀어 나비(P05·P06)가 잘 뽑혔다.
- 변경: `FBossRuleConfig.EngageGraceSeconds`(`Assets/Scripts/Combat/Core/FBossRuleConfig.cs:38`, 기본 0 = 기존 동작). `Engage(S, Cfg, Now)`가 `EngageGraceUntil`과 첫 `NextAttackTime`을 `Now + 대기`로 둔다(`Assets/Scripts/Combat/Core/BossRules.cs:74`). 대기 중 두뇌는 공격·이동 없이 타겟 쪽으로 몸만 돌린다(`Assets/Scripts/Gameplay/Enemy/EnemyBrain.Boss.cs:46`). 호출 `NetworkEnemy.BossFlow.cs:38`(연출 끝·건너뛰기), `:99`(연출 없는 보스).
- 값: 국무 3초(임시, `DA_Enemy_FinalBoss`). 미니보스 1 등은 0.
- 대기 중에도 보스는 맞는다(무적은 전투 전 대기·페이즈 전환 때만). 페이즈 판정·넋 소환은 대기가 끝난 뒤 돈다.
- 검증: EditMode `BossRulesTests` 신규 3개(대기 끝까지 공격 시각 미룸, 대기 0이면 바로, Reset이 지움) + 기존 Engage 테스트 갱신 PASS. 전체 834 중 832 PASS / 2 FAIL(기존 2건). Play NOT RUN — 체크: 연출 끝 → 3초 동안 국무가 제자리에서 플레이어 쪽만 보고, 그 뒤 첫 행동.
- **Play 확인 (2026-12-02, 개발자 승인 1회 "AI가 실행"):** `LV_DEV_Gyeongbokgung` 1인 호스트, 입력 없음, 세션 시작 직후 플레이어를 (-8, 238)로 옮겨 등장 연출을 거쳤다. 전투 시작 t=19.25 → 대기 끝 22.25. 0.5초마다 기록: 0.5초 안에 플레이어 쪽으로 37.5° 돈 뒤 3초까지 회전·위치 변화 없음, HP 100 유지. **+3.01초 첫 행동 = P05 원거리1**(나비 발사 +4.22초), 첫 이동 +5.42초. PASS. 이후 입력 없는 플레이어가 맞아 HP 4.3이 됐지만 P05 명중 여부는 따로 구분하지 않았다. 콘솔 Error 0, 종료 후 세 씬 dirty 없음.
