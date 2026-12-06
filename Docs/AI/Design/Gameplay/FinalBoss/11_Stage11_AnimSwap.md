# 최종보스 11단계 — 애니메이션 1차 교체·부채질 동작·소환 부채질 규칙

상위 색인: [최종보스 — 국무](../Enemy_FinalBoss.md)
상태: implemented (2026-12-02), 콘솔 Error 0, 깨진 참조 0, EditMode 914/914 PASS, **Play NOT RUN (외형·타이밍·천 물리는 개발자 화면 확인 필요)**. 결정: DEC-137.

## 목적
국무 동작이 주인공 쌍검 클립이라 플레이어처럼 보이던 것을, 프로젝트에 이미 있는 클립(유료 에셋 구매 없음) 중 어울리는 것으로 1차 교체한다. 원거리 1·2와 넋 소환에는 부채질 동작을 새로 만든다 (개발자 지시 2026-12-02).

## 클립 고른 기준
- 다른 캐릭터가 안 쓰는 클립 우선: 한손검(`Mob_01/Clips/Sword`, 참조 0 — 오른손 무기라 부채에 맞음), KillerDoll 중 미니보스 1이 안 쓰는 것.
- 판정 시각에 손이 가장 빨리 움직이도록: 원본 클립의 오른손 속도 최고점(휘두름) 시각을 재서, 행동의 판정 시작 시각에 오도록 시간을 다시 매핑한 **프로젝트 복제본**(`Assets/Art/Animation/FinalBoss/A_FinalBoss_*.anim`)을 만들었다. 원본 팩 클립은 고치지 않는다 (DEC-074). 복제본 길이 = 행동 전체 시간이라 `ActionSpeed` = 1.
- 복제본은 몸 수평 이동(`RootT.x/z`)을 0으로 눌렀다 (루트 모션을 쓰지 않으므로 보이는 몸이 앞으로 나가지 않게).

## 배정 결과
| 상태 | 클립 | 원본 / 시간 매핑 (행동 초 ← 원본 초) |
|---|---|---|
| Locomotion 대기/걷기/달리기 | 한손검 `Idle_Combat` / `Walk_Combat_Loop_F_0` / `Run_Combat_Loop_F_0` | 블렌드 임계값 0 / 0.44(2÷4.5 m/s) / 1. 걷기 재생 속도 ×1.31, 달리기 ×1.14 (발 미끄러짐 맞춤). **걷기는 새로 추가** |
| Hit | 한손검 `Hit_Combat_F` | 그대로 |
| Groggy | KillerDoll `StaggerStunnedLoop` (0.5초 반복) | 그대로 |
| Death | KillerDoll `Death02` | 그대로 |
| FB_Combo13 (P01a·P02a) | `A_FinalBoss_Combo13` | 한손검 `Wave_05_All`: 0.5←0.2, 1.2←0.83, 2.3←2.68 (3타 0.5·0.85·1.2초에 휘두름, 4번째 휘두름이 빈틈 구간에 남음) |
| FB_Spin45 | `A_FinalBoss_Spin45` | KillerDoll `PowerSpin` 1.08~2.63초 구간 |
| FB_Chase45 | `A_FinalBoss_Chase45` | 한손검 `Combo_Attack_02_02`: 0.3←0.27, 1.7←1.8, **몸 높이 변화 절반** (기존 테스트 FAIL 해결) |
| FB_Slam | `A_FinalBoss_Slam` | 한손검 `Combo_Attack_02_01`: 0.8←0.2 (휘두르기 전 동작을 늘려 예고로 씀) |
| FB_Sweep | `A_FinalBoss_Sweep` | 한손검 `Wave_05_01`: 0.8←0.2 |
| FB_DashSweep | `A_FinalBoss_DashSweep` | 한손검 `Wave_05_02`: 0.2←0.2 |
| FB_Dash | `A_FinalBoss_Dash` | 한손검 `Run_Attack_01`: 0.7←0.3 |
| FB_BellLong (P05) | `A_FinalBoss_FanSweepLong` **(새로 만듦, 2026-12-02 2차)** | 아래 "원거리 부채 휘두르기" |
| FB_BellTriple (P06) | `A_FinalBoss_FanSweepTriple` **(2026-12-04 13단계에서 영상 부채 3연타로 교체, 2.8초)** | [13단계](13_Stage13_RangedB_FanTriple.md) — 아래 "원거리 부채 휘두르기"의 P06 내용은 이전 판 |
| FB_FanSummon (넋 소환) | `A_FinalBoss_FanSummon` **(새로 만듦)** | 아래 |
| 그대로 둔 것 | FB_Burst `Wave_05_03`, FB_Retreat 쌍검 `Step_Back2`, FB_FlowerRain 미니보스 1 `IntroTwist`, FB_IntroGut 미니보스 1 춤 | 더 맞는 클립이 없음 |

## 부채질 클립 (임시 아트, AI 제작)
- 바탕: KillerDoll `Idle03`(정면·차분한 서 있기)의 몸·다리·왼팔을 쓰고, 몸 회전의 좌우(yaw)는 0으로, 목·머리 끄덕임은 0으로(원본은 고개를 젖힘).
- 오른팔(어깨·팔·아래팔·손 근육 9개)과 허리·가슴 숙임을 키 포즈로 넣었다. 키 포즈는 목표(어깨 기준 손 위치 + 부채 위·앞 방향)를 정하고 근육 값을 자동 탐색해 찾았다.

| 키 포즈 | 손 위치(어깨 기준, m) | 부채 |
|---|---|---|
| 준비 | 가슴 앞 (0.13, −0.49, 0.46) | 세움 |
| 밀기 | 앞으로 편 팔 (0.08, −0.03, 0.62) | 세워서 앞을 봄 |
| 아래 | 허리 앞 (0.07, −0.62, 0.28) — 허리 0.4·가슴 0.3 숙임 | 눕혀 위를 봄 |
| 위 | 머리 위 (0.05, 0.54, 0.30) | 세움 |

| 클립 | 길이 | 흐름 |
|---|---|---|
| `FanSummon` (넋 0.8초에 나타남) | 2.0초 | 0.35 아래 → 0.75 위로 퍼올림 → 0.9~1.5 머리 위 살랑 ×4 → 2.0 복귀 |

- 살랑 = 손목 `Hand In-Out` ±0.3(머리 위).
- 1차의 원거리 "앞으로 밀기" 클립(`FanPushLong`·`FanPushTriple`)은 개발자 피드백으로 아래 휘두르기로 바꿨다 (같은 GUID로 이름만 `FanSweep*`로 옮기고 내용을 새로 씀).

## 원거리 부채 휘두르기 (2026-12-02 2차, 개발자 지시)
개발자: "휘두르기 애니메이션을 생각하고 말한 건데 그건 너무 팍 움직이고 좀 더 살랑거리면서", "원거리2는 오른쪽→왼쪽→오른쪽 이런 식으로 3번 살랑살랑살랑하면서 손 위치에서 나비 날라가기 시작".
- 한손검 휘두르기는 휘두름 한 번이 0.1~0.2초라 늘려도 칼 동작이 남는다 → 키 포즈로 새로 만들었다. 휘두름 한 번 0.2~0.25초 이상, 키 사이 ClampedAuto로 가감속.
- 키 포즈 (어깨 기준 손 위치, 척추·가슴 비틀기 ±0.15): 오른쪽 (0.50, −0.19, 0.30) / 가운데 = 오른어깨 앞 (0.08, −0.14, 0.60) / 왼쪽 = 몸 앞을 가로지름 (−0.40, −0.20, 0.39) / 끌어오기 (0.45, −0.05, −0.05). 가운데에서 부채 면이 왼쪽을 향해 오른쪽→왼쪽 휘두름을 이끈다.

| 클립 | 길이 | 흐름 (발사 = 가운데 통과) |
|---|---|---|
| `FanSweepLong` (P05, 발사 1.2초) | 2.4초 | 0.6 끌어오기 → 1.0 오른쪽 → **1.2 가운데** → 1.45 왼쪽 → 1.62 손목 끝 처리 → 2.4 복귀 |
| `FanSweepTriple` (P06, 발사 0.5·0.95·1.4초) | 2.1초 | 0.3 오른쪽 → **0.5 가운데** → 0.7 왼쪽 → **0.95 가운데** → 1.18 오른쪽 → **1.4 가운데** → 1.62 왼쪽 → 2.1 복귀 |

- **P06 간격 변경 (개발자 선택 "0.45초로 늘리기")**: `HitInterval` 0.3 → 0.35. 실제 발사 간격은 `Active` 0.1 + `HitInterval`이라 0.4초 → **0.45초** (발사 0.5·0.9·1.3 → 0.5·0.95·1.4초), 전체 2.0 → 2.1초. 1차 문서의 "판정 0.5·0.8·1.1초"는 계산 실수였다.
- **나비가 손에서 나감**: `FEnemyAttackDefinition.ProjectileSpawnBone` (`Assets/Scripts/Combat/Data/FEnemyCombatConfig.cs:120`, 기본 `LastBone` = 기존 고정 위치) 추가. `EnemyAttackPlayback.GetProjectileOrigin` (`Assets/Scripts/Gameplay/Enemy/EnemyAttackPlayback.cs:183`)이 애니메이터의 그 뼈 위치를 쓴다. P05·P06만 `RightHand`. 방향·유도는 그대로(적 정면 + DEC-125 유도).
- 검사: `FinalBossDataTests.RangedFanAttacks_LaunchFromRightHand_ClipMatchesTimeline` (`Assets/Tests/EditMode/FinalBossDataTests.cs:231`) — 두 행동이 오른손 발사·클립 길이 = 행동 시간.
- 위험: ① 같은 날 다른 작업(DEC-133)으로 투사체는 호스트만 만들게 바뀌었고, 발사 위치도 호스트 애니메이션의 손 위치를 쓴다 (`EnemyAttackPlayback.RequestDueProjectiles`). 2인 화면은 NOT RUN. ② P06 판정 소리 "방울 짧게 ×3"은 0.4초 간격으로 만든 소리라 새 간격 0.45초와 끝으로 갈수록 0.1초 어긋난다 → 소리를 0.45초 간격으로 다시 만들거나 발사마다 한 번씩 내도록 바꿀지 결정 필요.

## 애니메이션 뷰어 씬 (2026-12-02, 개발자 지시)
- `Assets/Scenes/LV_DEV_FinalBossAnimViewer.unity`: 국무 20개가 5×4로 동작 하나씩 반복, 머리 위에 상태·클립·길이. 모델·부채·방울·천 물리만 남기고 네트워크·AI·판정 컴포넌트 제거 (프리팹 원본 변경 없음).
- 반복: `Assets/Art/Animation/FinalBoss/Viewer/AC_FinalBossViewer_Loop.controller`(상태 하나, 끝나면 0.25초 섞어 다시) + 동작마다 오버라이드 컨트롤러 20개. 클립은 `AC_Enemy_FinalBoss`에서 읽어 만들었다 → 클립을 같은 에셋에서 고치면 뷰어에 그대로 보인다. 상태에 새 클립 에셋을 연결했을 때는 오버라이드를 다시 만들어야 한다.
- Play 확인 (2026-12-02, 개발자 "AI가 Play" 승인 1회): 20개 모두 재생, 약 50fps, 콘솔 Error 0. 이름표 크기만 줄였다. 동작별 정지 사진은 Play가 도중에 꺼져 NOT RUN.
- 처음 만든 판은 몸 회전 쿼터니언 부호가 프레임마다 바뀌어 중간 시각에 몸이 뒤집혔다 → 부호를 이어지게 고침(편집 모드 렌더로 확인).

## 넋 소환 부채질 규칙 (DEC-137)
- `FBossSummonConfig.GestureIndex` (`Assets/Scripts/Combat/Core/FBossRuleConfig.cs:93`), `EBossActionKind.Gesture` (`:104`, 피해 판정 없이 재생만 — `bDealsDamage` false라 가드 불가 예고도 안 뜸).
- `FinalBossAttackRules.SkipsThisRound`가 소환을 시작하면 부채질을 예약하고(`FinalBossAttackRules.cs:51`), `TrySelect`가 그 행동을 고른다(`:67`). 혼자면 `OnActionEnded`가 `AloneRestSeconds`까지 다음 공격을 미룬다(`:86`).
- 데이터: `DA_Enemy_FinalBoss` 18번 `FB_S00 넋 소환 부채질` (예고 0.7 / 0.3 / 빈틈 1.0 = 2.0초, 가중치 0, 트리거 `FB_FanSummon`), `Summon.GestureIndex = 18`. 연출 칸 18번은 비어 있음.
- 애니메이터: 트리거 `FB_FanSummon` + 상태 `FB_FanSummon`(속도 = `ActionSpeed`), Any State → 상태 전환은 `FB_BellLong`과 같은 값, 0.95에서 Locomotion으로.
- 소환 이벤트는 부채질 시작과 같은 틱에 나가고 넋은 0.8초 뒤 나타난다 → 퍼올림이 끝나는 0.75초와 맞음.

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Art/Animation/FinalBoss/A_FinalBoss_*.anim` (10개, 새 폴더) | 복제본 7 + 부채질 3 |
| `Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller` | 상태 12개 클립 교체, Locomotion 3점(걷기 추가), 트리거·상태 `FB_FanSummon` 추가 |
| `Assets/Data/Combat/DA_Enemy_FinalBoss.asset` | 행동 10개 `Clip` 교체, 18번 추가, `Summon.GestureIndex` |
| `Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset` | 18번 빈 칸 추가 (칸 수 = 행동 수 검사) |
| `Assets/Scripts/Combat/Core/FBossRuleConfig.cs`, `FinalBossAttackRules.cs` | 위 규칙 |
| `Assets/Tests/EditMode/BossActionRulesTests.cs:348`, `:370` | 2인 소환 = 부채질 후 일반 공격 복귀 / 혼자 = 넋 끝까지 쉼 |
| `Assets/Tests/EditMode/FinalBossDataTests.cs:217` | 부채질 행동: Gesture·피해 없음·가중치 0·클립 있음·넋 나타남보다 김 |

클립은 저장소 밖 일회성 에디터 코드(MCP)로 만들었다. 시간 매핑 값은 위 표가 전부라 같은 값으로 다시 만들 수 있다. 세부 조정은 Animation 창에서 `.anim`을 직접 고치면 된다.

## 검증 (2026-12-02)
| 항목 | 결과 |
|---|---|
| 컴파일·콘솔 Error | PASS 0건 |
| EditMode 전체 | PASS 914/914 (이전 FAIL `ActionClips_StayNearGround` P02b 해결, 신규 3개 포함). 2차(원거리 휘두르기·손 발사) 뒤 PASS 918/918 |
| 원거리 휘두르기 2종 편집 모드 렌더 (7장씩) | PASS — 오른쪽→가운데→왼쪽, P06은 세 번 왕복. 가운데 통과 시 손 높이 약 1.6m |
| 깨진 참조 (`AC_Enemy_FinalBoss`·`DA_Enemy_FinalBoss`) | PASS 0 |
| 부채질 3종 편집 모드 렌더 (자세 6장씩) | PASS — 준비·밀기·퍼올림·머리 위 살랑이 보임, 부채가 손을 따라감 |
| 공격 복제본 판정 시각 렌더 (7종 × 2장) | 관찰 — 한손검 원본이 판정 순간 몸을 40~50° 숙이며 휘두르는 동작이라 자세가 과감하다(복제 오차 아님, 원본과 대조 확인) |
| Play (외형·타이밍·천 물리·2인 동기화) | **NOT RUN** |

## 남은 위험·임시
- 연격(Combo13)·휘두르기·돌진 후 휘두르기·광역이 모두 같은 한손검 `Wave_05` 묶음이라 동작이 비슷해 보일 수 있다.
- 한손검 공격은 깊게 숙이거나 몸을 크게 돌린다 → 소매 천이 몸을 덮는 기존 문제가 커질 수 있다 (07, 99).
- 4·5타 회전(PowerSpin 구간)은 회전 중간에서 시작·끝나 전환 0.05~0.1초 동안 튈 수 있다.
- 그로기 0.5초 반복 비틀거림이 4초 동안 단조로울 수 있다.
- 물러나기·광역·꽃비·굿 춤은 여전히 주인공·미니보스 1 클립이다.
- 부채질 클립은 키 포즈 보간이라 동작이 기계적일 수 있다 — 임시 아트(DEC-101).
- 넋 소환 부채질 연출 칸(소리·이펙트)은 비어 있다 (기존 "넋 소환 방울 소리 없음"과 같은 항목).

## Play 체크리스트 (개발자)
1. 대기·걷기·달리기: 다가올 때 걷기, 추적할 때 달리기로 바뀌고 발이 크게 미끄러지지 않는지.
2. 연격 1~3타·4·5타 회전·추격: 휘두르는 순간과 맞는 순간이 같은지, 몸이 바닥에서 뜨지 않는지.
3. 내려찍기·휘두르기: 예고(느린 준비 동작)가 읽히는지.
4. 원거리 1: 방울 소리 동안 부채를 오른쪽으로 끌어와 → 오른쪽→왼쪽 한 번 살랑 휘두르며 가운데에서 나비가 **손에서** 나감. 원거리 2: 오른쪽→왼쪽→오른쪽→왼쪽 세 번 살랑, 가운데를 지날 때마다 손에서 나비 하나 (0.45초 간격), 방울 소리와 어긋나는지.
5. 페이즈 2 소환: 국무가 공격 대신 아래에서 위로 퍼올리는 부채질 → 넋이 다른 플레이어 앞에 나타남. 2인일 때 그 사이 국무 공격 없음.
6. 피격·그로기·사망 동작.
7. 소매·치마 천이 새 동작에서 덮이거나 뚫리지 않는지.
