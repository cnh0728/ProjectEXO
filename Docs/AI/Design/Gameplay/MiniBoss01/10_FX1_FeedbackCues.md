# 미니보스 1 §5.10 연출 1단계 — 적 연출 큐 구조·임시 연출 (2026-11-18, DEC-078)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

개발자 지시: "에셋 없어도 일단 임시 오브젝트로. 먼저 구조가 잡혀야 나중에 갈아끼우기 편하다" → 범위 승인 → "달빛 아래에서 춤추고 가면 쓰고 있다가 다가가면 전환" → "흑백 느낌인데 달빛 아래만 컬러" → "포함해서 시작".

### 목적·기존 동작
- 기존: 적 쪽에는 사운드·이펙트를 붙일 자리가 없었다. 연출 큐(`EFeedbackCue`·`PlayerFeedbackPlayer`)는 플레이어 전용이고, 보스는 규칙만 돌았다(전투 전에는 대기 클립으로 서 있음, 페이즈 전환은 2초 동안 서 있음).
- 목적: 연출 시점마다 "무엇을 낼지"를 데이터로 빼서, 정식 에셋이 오면 에셋의 참조만 바꾸게 한다. 새 보스·몹은 데이터 에셋 + 컴포넌트 추가로 붙는다 (DEC-027).

### 구조
```
Combat.Core                Combat.Data                         Gameplay (네트워크 모름)                         Networking
 EEnemyCue (한 번 터짐)      EnemyFeedbackData (SO)              EnemyFeedbackPlayer  재생(풀·오디오)·유지 오브젝트   NetworkEnemy  상태 값·HP 변화·리셋을 알림
 EEnemySustain (유지)         OneShots / Sustains / AttackCues   EnemyCueRules        상태 → 연출 시점 (순수 함수)     (재생기가 없으면 건너뜀)
                             ColorZoneData (SO)                  ISustainedCueVisual  스스로 꺼지는 유지 연출
                                                                 ScreenColorZone      흑백 화면 효과
```
- **연출 시점은 이미 모든 피어에 가는 신호만 쓴다 — 새 RPC·동기화 변수·상태 값 없음.**

  | 연출 시점 | 신호 |
  |---|---|
  | 공격 준비·판정·빈틈 (`AttackWindup`·`AttackActive`·`AttackRecovery`) | `EnemyAttackPlayback.PhaseChanged` — 각 피어가 공격 타임라인을 스스로 재생한다. 재생기가 직접 구독 |
  | 전투 시작·그로기 진입/해제·페이즈 전환 시작/끝·사망 | 상태 값 `StateValue`의 변화 → `NetworkEnemy.OnStateChanged` → `NotifyStateChanged` → `EnemyCueRules.GetTransitionCue` |
  | 피격 (`Hit`) | HP 값 `Health`가 줄어듦 → `NotifyHit`. 보스는 피격 동작 RPC가 없어서(경직 없음) HP 변화를 쓴다 |
  | 재도전 | 기존 `ResetVisualsRpc` → `NotifyReset` |
- **한 번 터지는 연출** (`FEnemyCueEntry`): 소리(여러 개면 무작위)·이펙트 프리팹·수명·붙일 위치. 같은 시점을 여러 줄 적으면 전부 재생.
- **유지되는 연출** (`FEnemySustainCue`): 조건이 맞는 동안 프리팹을 켜 둔다. 조건은 `EnemyCueRules.IsSustainActive` 한 곳 — `PreFight`(전투 전 대기), `Engaged`(전투 중), `Groggy`, `PhaseChange`, `Enraged`(전환을 마친 뒤의 전투 중).
  - 프리팹 루트에 `ISustainedCueVisual` 컴포넌트가 있으면 끌 때 바로 숨기지 않고 `EndSustain`만 부른다 → 서서히 꺼지는 연출이 가능하다 (`ScreenColorZone`).
- **공격별 연출** (`AttackCues`): 전투 데이터의 공격 순서와 1:1. 칸에 내용이 있으면 공통 연출 대신 그것을 쓰고, 비어 있으면 공통 연출. 공격 정의(`FEnemyAttackDefinition`, 금군 공용)는 건드리지 않았다 — 개수는 테스트로 맞춘다.
- **붙일 위치** (`FEnemyCueAnchor`): 루트 또는 Humanoid 뼈(`HumanBodyBones`). 오프셋·방향은 항상 **적 루트 기준**이다 (뼈마다 축이 달라 뼈 기준 오프셋은 모델을 바꾸면 틀어진다).
- `Enraged`: 페이즈 번호는 클라이언트에 동기화되지 않아 각 피어가 상태 흐름(전환 종료를 봤는가)으로 판단한다. 전환이 끝난 뒤 접속한 피어는 이 표시가 빠진다 — 2명이 모여야 시작하는 지금 구조에서는 해당 경우가 없다.

### 공용 파일 변경 (금군·훈련 보스와 공용)
- `NetworkEnemy.cs`: 스폰 때 같은 오브젝트에서 재생기를 찾고(직렬화 필드 아님 — `PF_Enemy` 프리팹을 건드리지 않기 위함), 상태 변화·HP 감소·리셋 때 알린다. 재생기가 없으면 전부 건너뛴다. 전투 전 대기 동작 파라미터도 실제 상태 값이 바뀔 때 맞춘다(`ApplyStatePresentation`) — `ResetVisualsRpc`의 고정 `Normal`에 묶지 않는다(6-B의 벽 잠금과 같은 이유).
- `EnemyAnimatorDriver.cs`: `SetPreFight(bool)` — 컨트롤러에 Bool `bPreFight`가 있을 때만 값을 넣는다. `AC_Enemy`(금군·훈련 보스)에는 없어서 건너뛴다.
- `PF_Enemy`·`PF_Enemy_Mob01`·`AC_Enemy`·금군 데이터는 바꾸지 않았다 (테스트 `ExistingEnemyPrefabs_HaveNoFeedbackPlayer`·`SharedEnemyController_HasNoPreFightParameter`).

- [2026-11-19 추가] `NetworkPlayer.cs`(플레이어 공용): 첫 스폰 때 개발용 시작 지점이 있으면 그 방향(Y)으로 돌린다. 개발 씬 부트스트랩이 지점을 넣을 때만 동작하고 정식 흐름·리스폰은 그대로다 (`Checkpoint.TryGetDebugStartYaw`).

#### [2026-11-19 추가] 금군 담당 팀원 고지 — `NetworkEnemy.cs` 변경 전체 (cs:55·56·58)
금군과 같이 쓰는 `Assets/Scripts/Networking/NetworkEnemy.cs`를 미니보스 1 연출 때문에 세 번 고쳤다. **금군 동작은 바뀌지 않는다** — 추가 코드는 전부 보스 프리팹에만 있는 컴포넌트(`EnemyFeedbackPlayer`·`BossIntroPlayer`)가 있을 때만 돌고, `PF_Enemy_Mob01`·`PF_Enemy`·`AC_Enemy`에는 없어서 건너뛴다.
1. **적 연출 재생기 (cs:55, DEC-078):** 스폰 때 같은 오브젝트에서 `EnemyFeedbackPlayer`를 찾아 상태 변화·HP 감소·리셋 때 알린다. 새 RPC·동기화 변수 없음(기존 상태 값·HP만 사용).
2. **보스 진입 컷씬 (cs:56, DEC-071):** `BossIntroPlayer`가 있는 적만 첫 진입 때 `Intro` 상태(컷씬)를 거쳐 전투에 들어간다. 없는 적은 기존처럼 바로 전투. 건너뛰기 RPC `RequestSkipIntroRpc` 1개 추가(컷씬 있는 보스만 사용).
3. **전투 시작 조건 (cs:56, DEC-072):** 데이터 `FBossRuleConfig.EngageRadius > 0`이면 수평 거리로 시작, 기본값 0이면 기존처럼 전투 구역 진입.
4. **컷씬 시작 때 보스 돌기 (cs:58, DEC-074·075):** 컷씬 첫 `BossTurnSeconds`(0.6초) 동안 발동시킨 플레이어 쪽으로 돈다(`ServerTickIntroTurn`, 회전은 NetworkTransform이 동기화). 컷씬 진행 중일 때만 실행. 재도전은 데이터의 재시작 단계부터.
- 팀원 부탁: `NetworkEnemy.cs` 작업 중이면 체크인 전에 Update로 cs:58 이후 버전을 먼저 받는다. 금군 테스트 중 상태 전환·리셋·전투 시작 거리가 예전과 다르면 알려 준다.
- 바꾼 곳은 모두 `// [2026-11-18 추가|변경]` 주석이 있어 파일 안에서 `2026-11-18`로 찾을 수 있다.
- 고지가 늦었다: cs:55~58 체크인 때 이 절을 같이 올렸어야 했다(개발자 지적, 2026-11-19).

### 전투 전 대기 동작 (춤)
- `AC_Enemy_MiniBoss01`에 Bool `bPreFight`, 상태 `PreFight`(클립 `KillerDoll_AttackInPlacePowerSpin`, 4.83초, 반복), Any State → `PreFight`(조건 `bPreFight`, 자기 전이 끔, 0.2초), `PreFight` → `Locomotion`(조건 `bPreFight` 꺼짐, 0.2초).
- 클립은 AI가 임시로 골랐다 — 팩에 이름이 춤인 클립이 없고 모습은 AI가 볼 수 없다. 다른 후보: `IdleCurtsy`. 바꿀 때는 컨트롤러의 `PreFight` 상태 클립만 바꾼다(반복 재생 설정 필요 — 테스트가 검사).
- **[2026-11-23 변경] 춤 클립 교체 — `KillerDoll_AttackInPlacePowerSpin` 0.35배 → `A_MiniBoss01_Dance` 1.0배** (개발자 지시 "PreFight에 연결" → 계획 승인 "1.0배로 진행").
  - 클립: `Assets/Art/Animation/MiniBoss_01/Clips/A_MiniBoss01_Dance.fbx`. 30초·30fps·Humanoid·Loop Time, 첫·끝 프레임 같은 자세. 개발자가 준 궁중정재 기본 영상(2:47부터 30초, 왼쪽 무용수)의 주요 자세를 보고 Blender에서 `SK_MiniBoss01` 뼈대에 만든 제자리 춤이다(모션캡처 아님). 손 모으고 디딤 5.5초 → 양팔 펴기·한쪽으로 틀며 굴신하고 한 팔 머리 위로 감기를 좌우 6회 → 팔 내려 모으기.
  - 임포트: 아바타는 이 FBX에서 새로 만든다(`SK_MiniBoss01` 아바타 복사는 포즈가 깨짐). FBX 0프레임은 T포즈(아바타 기준), 클립 구간은 1~901프레임 — 0프레임을 클립에 넣거나 T포즈 프레임 없이 내보내면 발이 약 10cm 어긋난다. 한삼·치마·댕기 뼈 커브는 없다(스프링이 움직임).
  - 바꾼 곳: `AC_Enemy_MiniBoss01` 상태 `PreFight`의 클립·속도 두 값. 전이·태그 `NoTwitch`·Foot IK 꺼짐·파라미터, 코드·프리팹·데이터·테스트는 그대로.
  - 검증: Unity에서 클립을 `SK_MiniBoss01`에 샘플링한 머리·손·발·골반 위치가 Blender와 2mm 이내(6개 시점) PASS, EditMode 702/702 PASS, 콘솔 Error 0 PASS. Play(한삼·치마 스프링 모습, 컷씬 진입 전이 0.2초) NOT RUN.
  - **[2026-11-23 변경] 재생 속도 1.0 → 1.3배** (개발자가 보고 "한 1.3배속해도되겠는데요"). 한 바퀴 30초 → 약 23.1초. 바꾼 곳은 `PreFight` 상태 속도 한 값. EditMode 702/702 PASS, Play NOT RUN.
  - Blender 원본·생성 스크립트는 워크스페이스 밖 `C:\Users\namyo\wkspaces\ProjectEXO_BlenderWork\MiniBoss01_Dance\`에 있다.

### 흑백 화면 효과 (`ScreenColorZone`)
- "화면은 흑백, 보스가 선 자리의 세로 기둥 안만 컬러". 전체 화면 패스가 픽셀의 깊이로 월드 위치를 구해, 중심과의 **수평 거리**가 반지름보다 멀수록 흑백으로 섞는다 (`SH_FX_ScreenColorZone.shader`).
- `Assets/Settings/PC_Renderer.asset`에 Full Screen Pass Renderer Feature `ColorZone` 추가(개발자 승인): 머티리얼 `M_FX_ScreenColorZone`, 깊이 요구, **평소 꺼짐**. `ScreenColorZone`이 세기가 0보다 클 때만 켜고, 꺼질 때·비활성화될 때 다시 끈다 → 평소에는 패스가 돌지 않는다.
- **후처리 뒤(After Rendering Post Processing)에 적용한다.** 처음에는 후처리 앞에 두었으나 아트 씬의 색 보정이 흑백 위에 다시 입혀져 청록 단색이 됐다 (편집 모드 렌더로 비교 — 앞: 먼 곳 채도 0.61 / 뒤: 0.00, 중심 0.45). 보고 때 "아트 무드가 위에 얹힌다"고 한 것과 달라진 점이다: 지금은 아트 후처리가 먼저 적용되고 그 결과를 흑백으로 만든다.
- 세기 = 켜짐 정도(서서히) × 카메라 거리 계수 × 데이터의 흑백 세기 (`ScreenColorZone.ComputeStrength`). 카메라가 중심에서 `FadeStartDistance`보다 멀면 0이라 레벨 전체가 흑백이 되지 않는다.
- 전투 시작(유지 조건이 꺼짐) → 중심을 마지막 위치에 두고 `FadeOutSeconds` 동안 풀린 뒤 스스로 비활성화. 각 피어가 자기 카메라로 계산하고 동기화하지 않는다. 전역 셰이더 값 한 벌이라 한 번에 하나만 켜는 것이 전제다.
- 한계: 반투명(파티클·물·한삼 천)은 깊이를 쓰지 않아 뒤에 있는 불투명 물체 기준으로 색이 정해진다. 기둥은 세로로 끝이 없어 중심 바로 위의 천장·연등도 컬러로 남는다.

### 에셋
| 에셋 | 내용 |
|---|---|
| `Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset` | 미니보스 1 연출 데이터 (시점 10줄 — 내용이 있는 것은 4줄, 유지 6줄, 공격별 8칸 전부 비움) |
| `Assets/Data/Feedback/DA_ColorZone_MiniBoss01.asset` | 흑백 효과 수치 |
| `Assets/VFX/Enemy/PF_FX_Temp_*.prefab` 8개, `M_FX_Temp_Mask.mat` | 임시 연출 (아래 표) |
| `Assets/VFX/Screen/M_FX_ScreenColorZone.mat`, `Assets/Art/Shaders/FX/SH_FX_ScreenColorZone.shader` | 흑백 화면 효과 |
| `PF_Enemy_MiniBoss01.prefab` | `EnemyFeedbackPlayer` 추가 (데이터 연결) |

| 시점 | 임시 연출 | 위치 |
|---|---|---|
| 전투 전 대기 (유지) | `PF_FX_Temp_Mask` 흰 원반 — [2026-11-18 변경] 눈·연지가 있는 가면 모양 (§5.12) | 머리 뼈, 앞 0.137m·위 0.07m ([2026-11-18 변경] 얼굴에 맞춤, 이전 앞 0.19m·위 0.09m) |
| 전투 전 대기 (유지) | [2026-11-18 추가] `PF_FX_Temp_LotusPetals` 떨어지는 꽃잎 (§5.12) | 켜지는 순간의 보스 위치 위 3.6m에 고정 |
| 전투 시작 | [2026-11-18 추가] `PF_FX_Temp_LotusBurst` 꽃잎 터짐, `PF_FX_Temp_MaskDrop` 가면이 벗겨져 떨어짐 (§5.12) — [2026-11-18 변경] 가면은 컷씬 3.0초에 벗겨진다. 떨어지는 가면은 가면 유지 줄의 `EndEntry`로 옮겼고, 벗기 전에 전투가 시작될 때만 이 시점에 떨어진다 (§5.17) | 루트 위 1.2m / 머리 뼈 앞 0.137m·위 0.07m |
| 전투 전 대기 (유지) | `PF_FX_Temp_Moonlight` 푸른 스포트라이트 + 흑백 화면 효과 | 켜지는 순간의 보스 위치에 고정 (조명은 위 4.5m) |
| 전투 시작 | 기존 `PF_FX_PerfectDodge` 확산 링 | 루트 위 1.2m |
| 전투 중 (유지) | `PF_FX_Temp_FightLight` 붉은 점 조명 | 전투가 시작된 자리 위 3m에 고정 — [2026-11-18 변경] 보스를 따라가지 않는다 (개발자 지적) |
| 공격 판정 시작 | 기존 `PF_FX_JumpDust` | 발밑 |
| 그로기 (유지) | `PF_FX_Temp_GroggyStars` 노란 구슬 | 루트 위 2.65m, 보스를 따라감 — [2026-11-18 변경] 머리 뼈 기준이었으나 머리와 함께 돌아서 바꿈 |
| 페이즈 전환 중 (유지, 2초) | `PF_FX_Temp_PhaseChangeAura` 붉은 입자가 몸으로 모임 | 루트 위 1.2m — **2026-12-11 개발자 지시로 끔**(`DA_EnemyFeedback_MiniBoss01` `bMuted`, 참조는 남김) |
| 페이즈 전환 끝 | `PF_FX_Temp_PhaseChangeBurst` (`PF_FX_PerfectDodge`를 붉게·2배로 한 사본) | 루트 위 1.2m — **2026-12-11 개발자 지시로 끔**(`bMuted`, 참조는 남김) |
| 페이즈 2 (유지) | `PF_FX_Temp_EnragedGround` 발밑 붉은 입자 | 발밑 |
| 사망 | `PF_FX_Temp_Death` 흩어지는 입자 | 루트 위 1.2m |
| 공격 준비·빈틈, 피격, 그로기 진입·해제, 전환 시작 | 비어 있음 (자리만) | — |
| 사운드 전부 | 비어 있음 | — |

재도전으로 보스가 대기 상태에 돌아가면 가면·달빛·춤·흑백도 다시 켜진다 (기획이 "한 번 벗으면 끝"이면 연출 3단계에서 맞춘다).

[2026-11-18 추가] **머리 위 체력 바는 전투 전 대기 중에 숨긴다** (개발자 지시 — 멀리서 춤추는 보스 위에 체력 바가 떠 있었다). 가면이 벗겨지는 전투 시작 순간부터 보인다. 변경은 HUD 쪽 `EnemyHealthBarLayer` 표시 조건 한 줄(`Design/UI/Combat_HUD.md` 변경 이력). 컴파일 Error 0·EditMode 500/500 PASS, Play는 개발자가 직접 확인.

[2026-11-30 변경] **머리 위 체력 바를 아예 그리지 않는다** (개발자 지시 — 화면 아래 보스 체력바와 겹침). `BossHealthBarSource`가 있는 적은 `EnemyHealthBarLayer`가 제외한다(`Design/UI/Combat_HUD.md` 변경 이력). 위 대기 중 숨김 규칙은 일반 적에게만 의미가 남는다.

### 정식 에셋으로 바꾸는 법
- 소리·이펙트·조명·가면: `DA_EnemyFeedback_MiniBoss01`의 해당 줄에서 클립·프리팹 참조만 바꾼다. 정식 모델에 가면이 달려 오면 가면 줄을 지운다.
- 공격마다 다른 소리·이펙트: `AttackCues`의 그 공격 칸(준비·판정·빈틈)에 넣는다.
- 춤: `AC_Enemy_MiniBoss01`의 `PreFight` 상태 클립.
- 새 보스·몹: `DA_EnemyFeedback_*` 새로 만들고 프리팹에 `EnemyFeedbackPlayer` 추가. 코드 변경 없음.

### 이 단계에 넣지 않은 것
구역 벽·꽃자리 표시(연출 2), 반전 시퀀스·페이즈 전환 동작·카메라·입력 잠금(연출 3 — 새 상태 값 필요), 보스 게이지 UI(7), 근접·대기·그로기·사망 클립 교체, 금군 연출, 사운드.

### 검증 (2026-11-18)
| 항목 | 결과 |
|---|---|
| 컴파일 | 콘솔 Error 0 |
| EditMode 전체 | PASS 498/498 (기존 485 + 신규 13, `EnemyFeedbackTests`) |
| 흑백 화면 효과 — 편집 모드 렌더 (임시 카메라, 보스 14m 앞·6m 위, 960 × 540, 세기 1·반지름 4m·경계 2m) | PASS — 보스 주변 꽃자리만 색이 남고 바깥은 채도 0.00(중심 60px 안 0.45). 셰이더 컴파일 메시지 없음. 렌더 뒤 패스 꺼짐·씬 3개 더티 없음 확인 |
| Play 1인 (아래) | PASS 9항목, 개발자 지적 1건 수정, AI 발견 2건 수정 |
| 흑백 패스의 프레임 비용 | 에디터 직접 렌더 기준 평균 +0.17ms (4.40 → 4.58ms, 회차별 +0.01~+0.50) — 아래. 빌드 측정은 NOT RUN |
| 2인 (클라이언트 화면에서 같은 연출이 나오는지) | **NOT RUN** |

### Play 1인 확인 (2026-11-18, 1인 호스트, 개발자 승인 1회 "AI가 1인 실행")
`LV_DEV` 실행(호스트 자동 시작). 재생기의 유지 연출 목록·풀·애니메이터 상태·전역 셰이더 값을 에디터 코드로 읽어 확인했다. 플레이어는 위치를 옮기고 HP를 100으로 되돌렸고, 페이즈는 보스 HP를 5900으로, 그로기는 규칙 코어의 그로기 진입을 직접 불러, 처치는 HP 1에서 피해 10을 넣어 유도했다. 콘솔 Error 0, 종료 후 씬 3개 더티 없음, 흑백 패스 꺼짐.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 전투 전 대기 | 상태 `PreFight`, 애니메이터 상태 `PreFight`·클립 `KillerDoll_AttackInPlacePowerSpin` 비중 1.00, 가면(머리 뼈 자식, 머리 앞 0.19m·위 0.10m)·달빛 켜짐. 나머지 유지 연출 꺼짐 | PASS |
| 화면 모습 (캡처 2장: 보스 14m 앞, 보스 3.6m 앞) | 화면은 흑백, 보스와 꽃자리 주변만 컬러, 꽃자리에 푸른 조명 원. 얼굴 앞에 흰 가면이 보인다. 춤은 한 발을 들고 도는 동작 | PASS (정지 화면 기준) |
| 거리에 따른 흑백 세기 | 카메라 168.9m: 패스 꺼짐·세기 0 / 40.2m: 패스 켜짐·세기 0.661(계산값 0.661) / 25m 안: 1.00 | PASS |
| 전투 시작 (플레이어를 구역 안 8m에 놓음) | 상태 `Normal`, 가면·달빛 꺼짐, 붉은 조명 켜짐, 춤 상태에서 빠져나옴, 흑백 패스 꺼짐·세기 0. 풀에 `PF_FX_PerfectDodge`(전투 시작)·`PF_FX_JumpDust`(공격 판정) 사용 흔적 | PASS |
| 페이즈 전환 (HP 5900) | 전환 중 기운 생성 → 꺼짐, 끝에 `PF_FX_Temp_PhaseChangeBurst` 사용, 이후 발밑 붉은 입자 켜짐(입자 30개) | PASS (전환 2초 구간은 직접 보지 못하고 전·후 상태로 확인) |
| 그로기 | 그로기 표시 생성 → 4초 뒤 상태 `Normal`로 돌아오며 꺼짐. 페이즈 2 입자는 유지 | PASS |
| 재도전 (플레이어 쓰러짐 → 전멸 재시작) | 보스 `PreFight` 복귀, 가면·달빛 다시 켜짐, 붉은 조명·페이즈 2 입자 꺼짐 | PASS |
| 처치 | 상태 `Dead`, 유지 연출 전부 꺼짐, `PF_FX_Temp_Death` 재생 | PASS |
| 콘솔 | Error 0 | PASS |

- **[2026-11-18 변경] 개발자 지적 "컬러로 전환된 이후에도 미니보스 1이 조명 달고 따라오는 건 오류" → 달빛·전투 중 붉은 조명을 따라가지 않게 바꿨다** (`DA_EnemyFeedback_MiniBoss01`의 두 줄 `bFollow` 끔). 둘 다 켜지는 순간의 보스 위치(= 꽃자리)에 고정된다. AI가 붉은 조명을 "보스를 따라감"으로 넣었던 것이다. 발밑 붉은 입자·그로기 표시·페이즈 전환 기운은 보스에 붙는 표시라 그대로 따라간다. 수정 뒤 Play는 NOT RUN.
- **AI 발견 ①: 스폰 직후 호스트에서 한 프레임 동안 붉은 조명이 켜졌다 꺼졌다.** 연출 상태 맞춤을 호스트가 초기 상태(`PreFight`)를 쓰기 전에 불렀기 때문 → `NetworkEnemy.OnNetworkSpawn`에서 초기 상태를 쓴 뒤로 옮겼다. 수정 뒤 Play는 NOT RUN.
- **AI 발견 ②: 그로기 표시를 머리 뼈에 붙였더니 머리가 숙여질 때 함께 돌아 머리 옆으로 내려왔다**(종료 시점에 머리 위 -0.03m) → 루트 기준 높이 2.65m로 바꿨다(데이터만). 수정 뒤 Play는 NOT RUN.
- **프레임 비용 측정 실패**: 패스를 켜고 끄며 구간 평균 프레임 시간을 쟀으나 6.36ms(켬) → 6.43ms(끔) → 8.58ms(켬) → 17.85ms(끔)로 켜짐·꺼짐과 무관하게 계속 느려졌다. 에디터 창이 포커스를 잃어 프레임이 제한된 상태였다(`isApplicationActive` = false). 이 값으로는 비용을 말할 수 없다. 조건: 에디터 Play, 1920 × 1080, VSync 끔, 구간 13~18초. 다시 재려면 에디터에 포커스를 둔 채 같은 방법으로 재거나 빌드에서 잰다.
- **수정 3건 재확인 Play (2026-11-18 두 번째, 1인 호스트, 개발자 승인 1회 "AI가 1인 실행")**: 콘솔 Error 0, 종료 후 씬 더티 없음·패스 꺼짐.

  | 항목 | 관찰 | 판정 |
  |---|---|---|
  | 스폰 직후 | 붉은 조명·그로기·페이즈 연출 오브젝트가 만들어지지 않음(전부 없음), 가면·달빛만 켜짐 | PASS |
  | 전환 뒤 조명 고정 | 보스가 꽃자리에서 10.9m 떨어진 (z 125.11)까지 쫓아간 시점에 붉은 조명은 꽃자리 위 (z 114.20, 높이 4.94)에 그대로, 달빛도 꽃자리(꺼진 상태). 보스 자식에 조명 없음 | PASS |
  | 그로기 표시 위치 | 보스 루트 기준 (0, 2.65, 0) — 머리(2.17m) 위 0.48m, 루트의 자식 | PASS (위치만 — 켜진 순간은 전멸 재시작이 먼저 와서 보지 못함. 켜짐·꺼짐은 첫 Play에서 확인) |

- **흑백 패스 프레임 비용 (같은 Play, 측정 방법 변경)**: 에디터가 다시 포커스를 잃어 프레임 평균 방식 대신, 임시 카메라를 플레이어 카메라와 같은 자리에 두고 한 번의 호출 안에서 60회씩 직접 렌더해 걸린 시간을 쟀다(구간 끝에 1픽셀을 읽어 GPU 작업이 끝나기를 기다림). 조건: 에디터 Play, 1920 × 1080 HDR, 후처리 켬, 보스 약 20m 앞, 세기 1, RTX 4070 Laptop, 켬·끔을 번갈아 4회씩.

  | | 끔 (ms/렌더) | 켬 (ms/렌더) | 차이 |
  |---|---|---|---|
  | 1회 | 4.404 | 4.906 | +0.502 |
  | 2회 | 4.321 | 4.464 | +0.143 |
  | 3회 | 4.411 | 4.449 | +0.038 |
  | 4회 | 4.473 | 4.480 | +0.007 |
  | 평균 | 4.402 | 4.575 | **+0.172 (약 3.9%)** |

  회차마다 차이가 0.01~0.50ms로 흔들린다(1회가 가장 큼 — 첫 구간의 준비 비용이 섞였을 수 있다). 에디터에서 카메라를 직접 렌더한 값이라 빌드의 실제 프레임 비용과 같지 않다. 꺼져 있을 때는 패스가 돌지 않는다(`isActive` = false 확인).
- 관찰: 개발 씬의 플레이어 스폰 지점에 훈련 보스가 1.3m 거리에 있어, 입력 없이 두면 플레이어가 쓰러져 전멸 재시작이 반복된다(이번 변경과 무관). 확인 중 재도전이 여러 번 일어났다.
- NOT RUN: 움직이는 모습(춤이 자연스러운지, 흑백이 풀리는 1초), 플레이어 카메라 시점, 2인, 사운드(비어 있음), 빌드에서의 프레임 비용.

### Play 체크리스트 (연출 1)
1. 레벨 시작: 보스가 꽃자리에서 춤을 추고, 얼굴 앞에 흰 가면, 위에서 푸른 조명이 내려온다.
2. 멀리(60m 밖)서는 화면이 평소 색이고, 다가갈수록 흑백이 짙어져 30m 안에서는 보스 주변(반지름 4m)만 색이 보인다.
3. 전투 구역에 들어서는 순간: 가면·달빛이 꺼지고 흑백이 약 1초에 걸쳐 풀리며, 확산 링이 한 번 터지고 붉은 조명이 켜진다. 보스가 춤을 멈추고 싸운다.
4. 공격 판정이 시작될 때마다 발밑에 먼지가 인다 (연격은 첫 타에 한 번).
5. 그로기: 머리 위에 노란 구슬이 돌고, 풀리면 사라진다.
6. HP 60%: 2초 동안 붉은 입자가 몸으로 모이고, 끝나면 붉은 링이 터지며 발밑 붉은 입자가 계속 난다.
7. 처치: 흩어지는 입자, 붉은 조명·발밑 입자가 꺼진다.
8. 전멸 후 재도전: 보스가 꽃자리로 돌아가 다시 춤·가면·달빛·흑백. 발밑 붉은 입자는 꺼져 있다.
9. 가면이 얼굴 앞에 제대로 붙어 있는지, 춤 동작이 어색하지 않은지 (AI가 판단할 수 없는 항목).
10. (2인) 클라이언트 화면에서도 1~8이 같게 보인다. 흑백 세기는 각자 카메라 거리로 달라도 된다.
11. 금군·훈련 보스의 동작이 이전과 같다 (연출 없음).

### 임시로 끈 연출 (2026-12-09, 개발자 "돌진할 때 먼지·빨간 알갱이 임시로 삭제" → "둘 다 끄기")
- **지금 꺼져 있는 것** (`DA_EnemyFeedback_MiniBoss01`, 연결·값은 그대로):
  - 공격 판정 순간 발밑 먼지 — One Shots 1번(`AttackActive`, `PF_FX_JumpDust`) `Entry.bMuted`. 돌진뿐 아니라 모든 공격에서 꺼진다.
  - 페이즈 2 발밑 붉은 입자 — Sustains 5번(`Enraged`, `PF_FX_Temp_EnragedGround`) `bMuted`.
  - 그로기 중 머리 위 노란 점 — Sustains 3번(`Groggy`, `PF_FX_Temp_GroggyStars`) `bMuted` (같은 날 추가 지시 "그로기 별도 꺼주세요").
  - 발밑 예고 고리 5칸 — [38_Telegraph_GroundRing.md](38_Telegraph_GroundRing.md) §3-8.
- 방법: `FEnemyCueEntry.bMuted`(§5.38 3-8)에 더해 유지 연출 `FEnemySustainCue.bMuted` 추가(기본 꺼짐). `EnemyFeedbackPlayer.ApplySustains`가 켜진 줄을 켜지 않는다.
- **되살리기:** 위 칸의 `bMuted` 체크 해제.
- 검증: 컴파일·콘솔 Error 0, 연출 관련 EditMode 테스트 PASS(개수는 보고 참조). Play NOT RUN.
