# 미니보스 2 §22. 배경음악·효과음

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md) · 프롬프트: [SFX_Prompts.md](../SFX_Prompts.md) "미니보스 2"

상태: **implemented (2026-12-13, 개발자 승인 "계획대로 진행").** 컴파일 Error 0, EditMode 소리 묶음 25/25 PASS. 상모 소리 3개는 같은 날 C안으로 교체(§3-1). **Play PASS** — 개발자 Play 확인(2026-12-13, "다 확인했엉"). 2인 NOT RUN.

## 1. 파일
- 배경음악 2곡: `Assets/Audio/Music/MiniBoss_02/`. 효과음 24개: `Assets/Audio/Enemy/SFX_MB2_*`(22), `SFX_Boss_Groggy*`(2, 미니보스 1과 같이 쓸 수 있으나 연결은 미니보스 2만).
- 원본 후보와 VARCO fileId: `Audio_Candidates/MB2/` (프로젝트 루트, 체크인 안 함). 효과음은 원본에서 잘라 모노 48kHz로 저장하고 종류별로 크기를 맞췄다.

## 2. 배경음악
| 곡 | 프리팹 (`Assets/VFX/Enemy/`) | 연결 (`DA_EnemyFeedback_MiniBoss02` Sustains) | 시작 | 끝 |
|---|---|---|---|---|
| `BGM_MB2_Battle_01` | `PF_FX_MB2_BattleMusic` | `Engaged`, `EndOnCue = PhaseChangeStart` | 등장 컷씬 뒤 전투 시작 | 페이즈 전환 시작·전멸 |
| `BGM_MB2_Phase2_01` | `PF_FX_MB2_Phase2Music` | `Enraged` | 페이즈 전환 끝 | 처치·전멸 |

- **반복:** `SustainedMusicPlaylist.bLoop`(새 필드, 기본 꺼짐). 마지막 곡이 끝나기 전 첫 곡으로 겹쳐 넘어간다. 최종보스는 꺼진 채라 그대로 반복하지 않는다(DEC-118).
- 곡이 하나면 같은 클립 두 개가 겹치므로 임포트를 Streaming이 아닌 **Compressed In Memory**(Vorbis 0.6)로 둔다.
- `PhaseTwoLook` 줄은 쓰지 않는다. 보스가 쓰러진 뒤에도 켜져 있어 음악이 계속 난다.
- `SustainedMusicPlaylist`는 `BgmDuck`을 읽지 않아 승리 배너 때 따로 작아지지 않는다(처치 때 4초 페이드 아웃은 된다).
- 프롬프트: A단조, 전투 100 BPM · 페이즈 2 130 BPM(장단 들썩임 §13과 맞춤). 실제 곡의 조성·BPM은 재지 않았다.

## 3. 효과음
| 공격 | Windup (공격 시작) | Active (판정 시작) |
|---|---|---|
| P01 | `Windup` | `SangmoWhirl_Short` (2.6초, 휙 3번) |
| P02 | `Windup` | `SangmoSweepLow` (1.7초, 휙 2번) |
| P03 | `Windup` | `SangmoWhirl_Long` (2.6초, 휙 5번) |
| P04 | `JumpSangmo` (예고 + 0.6초에 도약) | `LandCoins` (착지 + 엽전) |
| P05 | `Windup` | `SogoSlam` |
| P06 | `Windup` | `SogoDouble` (0초·0.6초 두 번) |
| P07 | `Windup` | `JumpSogo` (0.21초 뒤 강타 = 채가 바닥에 닿는 때) |
| M01 | — | `Retreat` |
| 추적 2종 | `ChaseStep` | — |

| OneShots 줄 | 파일 |
|---|---|
| `FightStart` · `Death` | `FightStart` · `Death` |
| `Hit` | `Hurt_1`·`Hurt_2` 중 무작위, 최소 간격 0.6초 |
| `GroggyEnter` · `GroggyExit` | `SFX_Boss_GroggyEnter` · `SFX_Boss_GroggyExit` |
| `PhaseChangeStart` · `PhaseChangeEnd` | `PhaseFaces`(3.3초) · `PhaseEnd` |
| `IntroBeat` · `IntroAccent` · `IntroReveal` | `SogoHit_1~3` 중 무작위 · `IntroMoan` · `IntroLand`(0.21초 뒤 착지) |

- 예고음은 공통 `AttackWindup` 줄이 아니라 공격 7종의 칸에만 넣었다. 공통 줄은 추적·물러나기에도 울린다.
- **공격 시간을 바꾸면 다시 맞출 파일:** P04 도약(0.6초), P06 두 번째 타(0.6초, 테스트가 막음), P07·`IntroReveal`(0.21초), P01~P03 회전(§3-1, 길이는 테스트가 막음).
- 동시 재생 수 `AudioVoices` 3 → 6.

### 3-1. 상모 소리 교체 (2026-12-13, 개발자 "듣기 거북한데 상모 소리가 맞는지 모르겠다" → "C로 교체")
- 이전 소리(`SangmoWhirl` 3번, `SangmoSweepLow` 2번 후보)는 5kHz 위 고음이 대부분이고, 원본이 작아 크게 키운 상태였다.
- 새 소리는 천이 공기를 가르는 "휙"(VARCO `SangmoSilk` 1·4번 후보) 조각을 이어 붙였다. "휙"의 가장 큰 지점을 끈이 정면(각도 0)을 지나는 때에 맞췄다.

| 공격 | 판정 시작부터 "휙" 시각(초) | 한 바퀴 |
|---|---|---|
| P01 | 0.6 · 1.4 · 2.2 | 0.8초 |
| P02 | 0.4 · 1.2 | 0.8초 |
| P03 | 0.25 · 0.75 · 1.25 · 1.75 · 2.25 | 0.5초 |

- 판정음은 타격마다가 아니라 공격마다 한 번 난다(`EnemyAttackPlayback.SetPhase`가 같은 단계를 무시). 이전 P01 소리는 1.0초라 세 바퀴 중 첫 바퀴에만 났다.
- 박자가 어긋나지 않게 세 칸의 피치는 1로 고정했다. `DA_ChainMotion_MB2_P01~P03`의 회전 속도를 바꾸면 소리도 다시 만든다.

## 4. 임시값 (기획에 없음 — Play 뒤 조정)
| 항목 | 값 |
|---|---|
| 음악 볼륨 | 0.5 (최종보스와 같음) |
| 전투곡 페이드 인 / 아웃, 페이즈 2 곡 | 1.5 / 2.5초, 0.3 / 4초 |
| 반복 겹침 | 4초 |
| 효과음 볼륨 | 예고·추적 0.7, P04 도약·공격 0.9, 피격 0.6, 컷씬 0.8, 착지·사망 1.0 |

## 5. 개발자 선별 (2026-12-13)
| 파일 | 고른 후보 | | 파일 | 고른 후보 |
|---|---|---|---|---|
| `BGM_MB2_Battle_01` | 1 | | `SFX_MB2_Retreat` | 1 |
| `BGM_MB2_Phase2_01` | 2 | | `SFX_MB2_ChaseStep` | 3 |
| `SFX_MB2_Windup` | 1 | | `SFX_MB2_FightStart` | 3 |
| `SFX_MB2_SangmoWhirl` | 3 | | `SFX_MB2_SangmoHit` | 1 |
| `SFX_MB2_SangmoSweepLow` | 2 | | `SFX_MB2_Hurt` | 2·3 (번갈아) |
| `SFX_MB2_JumpSangmo` | 2 | | `SFX_MB2_Death` | 3 |
| `SFX_MB2_Land` | 3 | | `SFX_MB2_PhaseFaces` | 3 |
| `SFX_MB2_CoinBurst` | 1 | | `SFX_MB2_PhaseEnd` | 1 |
| `SFX_MB2_SogoSlam` | 1 | | `SFX_MB2_IntroMoan` | 3 |
| `SFX_MB2_SogoHit` | 3 | | `SFX_Boss_GroggyEnter` | 1 |
| `SFX_MB2_JumpSogo` | 3 | | `SFX_Boss_GroggyExit` | 3 |

## 6. 변경 파일
- 코드: `Assets/Scripts/Gameplay/Feedback/SustainedMusicPlaylist.cs` (`bLoop`, `GetNextTrack`)
- 데이터: `Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset`
- 프리팹 2개, 소리 26개(위 §1), 테스트 `Assets/Tests/EditMode/MiniBoss02SoundTests.cs`

## 7. 검증 (2026-12-13)
- 컴파일 Error 0 PASS. `MiniBoss02SoundTests`·`BattleMusicTests` 22/22 PASS, 상모 소리 교체 뒤 25/25 PASS.
- EditMode 전체(교체 전) 1335/1339. 실패 4건은 이번에 건드리지 않은 곳이다: 미니보스 1 체력(10000 기대, 7000), 카메라 구멍 셰이더 변형, 체크포인트 이름, NavMesh 데이터.
- Play PASS — 개발자 Play 확인(2026-12-13, "다 확인했엉"). 항목별 결과는 따로 받지 않았고 2인은 NOT RUN. 체크리스트:
  1. 등장 컷씬: 소고 장단, 얼굴 신음, 착지음이 화면과 맞는지
  2. 전투 시작 때 꽹과리와 전투곡이 나오는지, 2분 49초 뒤 자연스럽게 반복되는지
  3. 공격 7종의 예고음·타격음 시점, 특히 P04 도약·P06 두 번째 타·P07 강타
  4. 체력 60%: 전투곡이 줄고, 전환 뒤(건너뛰기 포함) 페이즈 2 곡이 시작되는지
  5. 처치하면 음악이 멈추는지, 전멸 뒤 재도전하면 전투곡부터 다시 나오는지
  6. 효과음이 음악에 묻히거나 너무 크지 않은지, 2인에서 양쪽 모두 들리는지

## 8. 남은 일
- `SFX_MB2_SangmoHit`(플레이어가 끈에 맞는 소리): `PlayerHit` 큐는 플레이어가 보스를 때렸을 때 나므로 쓸 수 없다. 플레이어 피격음(`EFeedbackCue.PlayerHurt`)을 공격한 적마다 다르게 내는 코드가 필요하다 — 별도 계획.
- 줄 삐걱임(컷씬 큐 칸 없음), 엽전 비 소리.
