# VARCO Sound 효과음 프롬프트 목록

2026-11-20. 개발자가 VARCO Sound 웹에서 생성·선별하고, AI가 트림·이름 정리·데이터 연결을 한다 (DEC-079, `Feedback_Cues.md`).

## 받는 법
1. 항목마다 프롬프트를 넣고 테이크 3개 생성 → 들어 보고 괜찮은 것 2~3개 고르기 (뼈대 1 + 변형).
2. **WAV 원본**으로 받기 (다운로드 주소에 `?original=true`, 기본은 MP3 미리듣기).
3. 파일 이름 = `<이름>_<번호>.wav` (아래 표의 "파일 이름" 칸 + `_1`, `_2`, `_3`). 예: `GuardBlock_Heavy_2.wav`
4. 전부 `Assets/Audio/Raw/`에 넣고 알려 주기. 길이·여러 번 울림·음량은 AI가 첫 소리만 남기게 자르고 맞춘다.

공통 팁: 프롬프트 끝의 `single, short, no music, no voice`는 그대로 둔다. 너무 길거나 음악이 섞이면 VARCO의 음악 옵션을 끈다.

## 1순위 — 큐가 이미 있음 (받으면 바로 연결)

| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `GuardBlock_Light` | 약한 공격을 가드 | `A sword blocking a light quick strike, short crisp metal clink, close-up, single, short, no music, no voice` |
| `GuardBlock_Heavy` | 강한 공격을 가드 | `A heavy weapon slamming into a raised steel sword guard, deep metallic thud with a low impact rumble, single, short, no music, no voice` |
| `ParrySuccess_Light` | 약한 공격 패링 | `A quick sword parry, bright high-pitched steel ring, sharp clang, single, short, no music, no voice` |
| `ParrySuccess_Heavy` | 강한 공격 패링 | `A powerful sword parry deflecting a massive blow, loud resonant steel clang with sparks and a ringing tail, single, no music, no voice` |
| `Parry_Counter` (채택 방향) | 칼날 간파 반격 패링 | `A Japanese sword perfectly timed counter strike, a single crisp high-pitched blade ring with a quick airy slash and a subtle reverb tail, clean and punchy, single, short, no music, no voice` |
| `Footstep_Stone` | 마른 바닥 발소리 | `A single footstep on a stone palace courtyard, soft leather shoe, close-up, single, short, no music, no voice` |
| `FootstepWater` | 물에 잠긴 발소리 | `A single footstep in ankle-deep water, small wet splash, single, short, no music, no voice` |
| `WaterSplash` | 발이 수면을 뚫음 | `A foot plunging into a shallow pond, medium water splash, single, short, no music, no voice` |
| `BowDraw` | 활시위 당김 (변형 추가) | `A traditional Korean Joseon-era wooden longbow made of bamboo, wood and horn, drawn slowly by hand, soft organic wood creak and a natural silk bowstring stretching, warm and dry, no metal, no modern mechanical parts, about one second, no music, no voice` |

가드·패링 기준 피해값(가벼움/무거움 경계)은 클립을 넣을 때 적 공격 피해 범위를 보고 데이터에 정한다.

**진행 (2026-11-20):** AI가 VARCO MCP로 생성, 후보는 프로젝트 루트 `Audio_Candidates/`(체크인 안 함, fileId는 `fileIds.txt`). 1순위 연결 완료: Footstep_Stone(3번에서 걸음 4개), FootstepWater(3번의 두 번째 소리), GuardBlock(Heavy_1 첫 소리 하나 + 피치·필터 단계, DEC-080), ParrySuccess(`Parry_CounterB_3` 첫 소리 + 임팩트 강조, 1차 테이크 전부 탈락 후 칼날 간파 반격 느낌으로 재생성), BowDraw(`BowDraw_Joseon_1`, 현대 활 느낌이라 조선 나무활로 재생성). WaterSplash는 번잡해서 소리 없이 감. 가벼움/무거움은 소리를 따로 받지 않고 기준 소리 하나를 피치·필터로 바꾼다.

2순위 (큐 추가 완료, DEC-081): 채택 SwordSwing(Light_2 첫 소리 하나로 보통/강), GuardBreak(1번 마지막), BowRelease(2번 첫), ArrowImpact_Wood(2번 첫), Land(3번 마지막), Revive(1번). Heavy 휘두르기 테이크 전부 탈락. HeavyHit·ArrowImpact_Body는 갑옷 소리라 탈락 → 살 박힘으로 재생성(`Hit_FleshStab_1~5`, `Hit_FleshSlash_1~5`, `ArrowImpact_Flesh_1~5`) 선별 대기. PlayerHurt는 Hit 소리로 대체. 살 타격음 채택: `Hit_FleshSlash_2`·`Hit_FleshStab_3` 첫 소리(일반·강 적중·피격 공용), `ArrowImpact_Flesh_5` 첫 소리(화살 살 박힘). Dodge 안 넣음(PerfectDodge만). PlayerDeath는 효과음 대신 BGM + "Die" 문구로 따로.

## 2순위 — 플레이어 전투 (큐 추가 코드 작업 필요)

| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `SwordSwing_Light` | 약공격 휘두르기 | `A fast single-handed sword swing whoosh, light and sharp, single, short, no music, no voice` |
| `SwordSwing_Heavy` | 강공격 휘두르기 | `A heavy two-handed sword swing, deep powerful whoosh, single, short, no music, no voice` |
| `HeavyHit` | 강화 공격·백어택 적중 | `A brutal heavy sword strike cutting into an armored body, deep impact with metal and flesh, single, short, no music, no voice` |
| `GuardBreak` | 가드가 깨짐 | `A sword guard being smashed apart, harsh metal crack and stagger impact, single, short, no music, no voice` |
| `BowRelease` | 화살 발사 | `A traditional Korean wooden longbow releasing an arrow, soft deep twang of a natural silk bowstring with a quick arrow whoosh, no metal, single, short, no music, no voice` |
| `ArrowImpact_Body` | 화살이 적에 박힘 | `An arrow hitting a body through cloth, dull thud, single, short, no music, no voice` |
| `ArrowImpact_Wood` | 화살이 나무·벽에 박힘 | `An arrow striking a wooden pillar, solid thunk with a short wooden vibration, single, short, no music, no voice` |
| `Dodge` | 구르기·회피 | `A quick evasive roll on stone ground, cloth rustle and a soft body thump, single, short, no music, no voice` |
| `PlayerHurt_Light` | 약하게 맞음 | `A light blade hit on cloth armor, quick slash impact, single, short, no music, no voice` |
| `PlayerHurt_Heavy` | 세게 맞음·넉백 | `A heavy blunt blow knocking a person back, deep body impact with cloth and armor rattle, single, short, no music, no voice` |
| `Land` | 착지 | `A person landing on stone ground after a jump, soft heavy thump, single, short, no music, no voice` |
| `PlayerDeath` | 플레이어 사망 | `A body collapsing onto stone ground with armor and cloth, heavy final thud, single, no music, no voice` |
| `Revive` | 동료 부활 | `A soft mystical revival chime with a warm rising shimmer, traditional Korean bell tone, about two seconds, no music, no voice` |

## 3순위 — 적 (금군·미니보스 1, `DA_EnemyFeedback_*`에 연결)

| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `Enemy_AttackWindup` | 공격 준비 예고 | `A short ominous metallic scrape as a warrior raises a weapon, tense warning cue, single, short, no music, no voice` |
| `Enemy_GrabWarning` | 가드 불가(잡기) 예고 | `A sharp eerie warning sting, distorted gong hit with a rising whisper-like tone, single, short, no music, no voice` |
| `Enemy_Swing` | 적 무기 휘두르기 | `A heavy spear or glaive swing, wide deep whoosh, single, short, no music, no voice` |
| `Enemy_Hit` | 적 피격 | `A sword slicing into an armored soldier, crisp metal and flesh impact, single, short, no music, no voice` |
| `Enemy_Death` | 적 사망 | `An armored soldier collapsing to the ground, weapon clattering on stone, single, no music, no voice` |
| `Enemy_GroggyEnter` | 그로기 진입 | `A heavy stagger impact with a dull ringing daze tone, enemy losing balance, single, short, no music, no voice` |
| `Enemy_GroggyExit` | 그로기 해제 | `A quick recovery sound, armor rattle as a warrior regains stance, single, short, no music, no voice` |
| `Boss_PhaseChange` | 보스 페이즈 전환 | `A dark supernatural surge, low rumbling boom with eerie ghostly wind and a distorted traditional Korean string pluck, about two seconds, no music, no voice` |
| `Boss_MaskFall` | 컷씬 가면 낙하 | `A painted wooden mask falling and clattering on a stone floor, single, short, no music, no voice` |
| `Boss_JointSnap` | 컷씬 관절 꺾임 | `A sickening bone crack and joint twist, crunchy and unnatural, single, short, no music, no voice` |
| `Boss_RedMoon` | 얼굴 공개·붉은 달빛 | `A horror reveal sting, sudden dissonant low drone with a sharp eerie metallic shriek, about two seconds, no music, no voice` |

## 4순위 — UI·시스템

| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `UI_Pickup` | 아이템 줍기 | `Picking up a small item, soft cloth and light wooden tap, single, short, no music, no voice` |
| `UI_Equip` | 장비 장착 | `Equipping a sword, short metal slide into a scabbard, single, short, no music, no voice` |
| `UI_InventoryOpen` | 인벤토리 열기 | `Unrolling an old paper scroll, soft quick paper rustle, single, short, no music, no voice` |
| `UI_InventoryClose` | 인벤토리 닫기 | `Rolling up an old paper scroll, soft quick paper rustle, single, short, no music, no voice` |
| `UI_Click` | 버튼 클릭 | `A soft wooden button tap, subtle and clean, single, very short, no music, no voice` |
| `Checkpoint` | 체크포인트 활성 | `A calm traditional Korean temple bell strike with a gentle warm resonance, single, no music, no voice` |

## 5순위 — 미니보스 1·2 전용 (2026-12-08 다시 정리)

**지금 연결된 소리 (2026-12-08 에셋 확인):** MB1 = `SFX_MB1_RevealScream`(`FightStart`), 정자 붕괴 5개(`DA_BossPhaseSetPiece_MB1`). MB2 = 없음. 두 보스 모두 배경음악 없음.
**연결 구분**
- ① 칸이 있음 — 받으면 클립만 넣는다. `DA_EnemyFeedback_*`의 `AttackCues[n]`(Windup·Active·Recovery)·`OneShots`, MB1 페이즈 2는 `DA_BossPhaseSetPiece_MB1`의 이벤트(프리팹 없이 소리만 가능).
- ①′ 줄 추가 — 코드는 그대로, 데이터에 줄만 더한다. MB2 `OneShots`는 지금 `PhaseChangeStart`·`PhaseChangeEnd` 두 줄뿐이라 나머지는 줄을 더해야 한다. MB1은 `Death` 줄이 없다.
- ② 큐·호출 지점 없음 — 계획·승인 뒤 코드 작업.
- ♪ 배경음악 — 최종보스에 쓴 `SustainedMusicPlaylist`(유지 연출 줄에 음악 프리팹)를 그대로 쓰면 코드 없이 붙는다. 반복 재생은 없다(목록이 끝나면 조용). 페이즈별 곡 전환은 아래 "배경음악" 참고.

파일은 `Assets/Audio/Enemy/`에 `SFX_MB1_*`·`SFX_MB2_*`·`SFX_Boss_*`, 음악은 `Assets/Audio/Music/MiniBoss01/`·`MiniBoss02/`에 둔다.

### 공용 — 두 보스가 같이 씀
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_Boss_GroggyEnter` | 그로기 진입 (`GroggyEnter`) | `A supernatural creature staggering and losing balance, heavy dull impact followed by a low ringing daze tone that wobbles down in pitch, single, about one second, no music, no voice` |
| ① | `SFX_Boss_GroggyExit` | 그로기 해제 (`GroggyExit`) | `A supernatural creature snapping back upright, quick cloth rustle with a short sharp inhale-like rising whoosh, single, short, no music, no voice` |
| ① | `SFX_Boss_FinisherImpact` | 막타 강타 (`FinisherImpact`) | `A final devastating blade strike on a supernatural being, heavy deep impact with a sharp slice and a low boom tail, single, about one second, no music, no voice` |
| ① | `SFX_Boss_PlayerHit` | 보스가 플레이어를 때림 (`PlayerHit`) | `A heavy supernatural blow striking a person, deep body impact with a cloth whip snap, single, short, no music, no voice` |
| ① | `SFX_Boss_CoopHit` | 협동 공격 성공 (`CoopHit`) | `Two simultaneous sword strikes landing together on an enemy, layered sharp impacts with a bright resonant metallic ring, single, short, no music, no voice` |

### 미니보스 1 — 꽃자리 여령 (궁중 무희, 한삼, 3.6m)
전투
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB1_HansamSwing` (변형 3) | P01·P02·P05·P06·P08 한삼 휘두름 (Active) | `A long silk sleeve of a Korean court dancer whipped through the air, fast airy fabric whoosh with a soft snap at the end, single, short, no music, no voice` |
| ① | `SFX_MB1_Kick` | P01 회전 발차기·P03 물구나무 발차기 (Active) | `A fast spinning kick through the air, sharp body whoosh with silk skirt flutter, single, short, no music, no voice` |
| ① | `SFX_MB1_LungeDash` | P03·P04·P07 돌진 (Active) | `A tall figure dashing forward across stone, quick slide of feet with heavy silk robes fluttering, single, short, no music, no voice` |
| ① | `SFX_MB1_GuardCrush` | P05·P06·P08 가드 뚫는 타격 (Active) | `A crushing blow breaking through a raised sword guard, harsh metal crack with a heavy cloth-wrapped impact, single, short, no music, no voice` |
| ① | `SFX_MB1_Windup` | 공격 예고 (Windup 공통, 돌진 붉은 고리와 함께) | `An eerie tense warning cue, a creaking joint and a quick rising breath-like silk rustle, unsettling, single, short, no music, no voice` |
| ① | `SFX_MB1_LeapUp` | M02 도약·M01 물러나기 뜀 (Active) | `A tall figure leaping high into the air, quick upward whoosh with long silk robes trailing and fluttering, single, short, no music, no voice` |
| ① | `SFX_MB1_LeapLand` | M02·M01 착지 (Recovery) | `A tall figure landing lightly but heavily on stone after a leap, soft thud with silk robes settling, single, short, no music, no voice` |
| ① | `SFX_MB1_Hurt` (변형 2) | 피격 (`Hit`) | `A ghostly woman's short pained gasp, breathy and hollow with a faint eerie echo, not a scream, single, very short, no music` |
| ①′ | `SFX_MB1_Death` | 사망 (`Death` 줄 추가) | `A ghostly woman's long fading wail dissolving into wind, sorrowful and hollow, with silk cloth collapsing softly onto stone at the end, about three seconds, no music` |

컷씬·페이즈
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB1_IntroStop` | 등장 컷씬 시작 — 춤이 멈춤 (`IntroStart`) | `A sudden eerie silence hit, a single low muffled drum thud with a cold reversed breath swelling in and cutting off, tense, single, about one second, no music, no voice` |
| ① | `SFX_MB1_JointSnap` (변형 3) | 컷씬 관절 꺾임 — 고개·팔꿈치·허리 (`IntroJointSnap`) | `A sickening bone crack and joint twist, crunchy and unnatural, dry and close-up, single, short, no music, no voice` |
| ① | `SFX_MB1_MaskFall` | 가면 낙하 (전투 전 가면 줄의 끝 연출) | `A painted wooden mask falling and clattering on a stone floor, two small bounces then still, single, short, no music, no voice` |
| ① | `SFX_MB1_PhaseSurge` | 페이즈 2 전환 시작 (`PhaseChangeStart`) | `A dark supernatural surge, low rumbling boom with eerie ghostly wind and a distorted traditional Korean string pluck, about two seconds, no music, no voice` |
| ① | `SFX_MB1_PhaseRoar` | 페이즈 2 컷 포효 (세트피스 1.2초) | `An enraged ghostly woman's inhuman shriek, layered with a deep monstrous growl underneath, long and furious with a harsh distorted edge, about two seconds, no music` |
| ① | `SFX_MB1_PondSplash` | 페이즈 2 컷 — 연못에 뛰어듦 (세트피스 6.5~8초) | `A heavy body plunging into a shallow pond from a leap, large water splash with falling droplets, single, about one second, no music, no voice` |
| ① | `SFX_MB1_PhaseEnd` | 페이즈 2 전환 끝 — 물에서 자세 잡음 (`PhaseChangeEnd`) | `Water dripping and sloshing as a tall figure rises in a shallow pond, wet silk dragging, ending with a short ominous low hum, about one second, no music, no voice` |

발소리·환경
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ② | `SFX_MB1_Footstep_Stone` (변형 3) | 보스 발소리 (돌) | `A single slow footstep of a tall figure in soft cloth shoes on stone, light dragging scrape, single, short, no music, no voice` |
| ② | `SFX_MB1_Footstep_Water` (변형 3) | 보스 발소리 (페이즈 2 연못) | `A single slow footstep in ankle-deep pond water, soft wet slosh with dragging silk, single, short, no music, no voice` |
| ①′ | `AMB_MB1_PondNight` | 전투 전 대기 환경음 (유지 연출 `PreFight` 줄에 반복 재생 프리팹) | `Quiet night ambience by a palace pond, gentle water lapping, soft wind through wooden eaves, distant crickets, calm and slightly eerie, seamless loop, ten seconds, no music, no voice` |

### 미니보스 2 — 상모 화랭이 (상모, 소고, 엽전)
**2026-12-13 생성·연결 완료 (Play NOT RUN).** 실제 파일 이름·연결은 아래 표가 아니라 [MiniBoss02/22_Sound.md](MiniBoss02/22_Sound.md)가 최신이다.

전투
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB2_SangmoWhirl` (변형 3) | P01 좌우 상모·P03 돌며 상모 (Active) | `A long ribbon attached to a Korean farmer's dance hat spinning fast in circles, rhythmic whirring ribbon whoosh, about one second, no music, no voice` |
| ① | `SFX_MB2_SangmoSweepLow` | P02 앉아 상모 — 바닥 쓸기 (Active) | `A long ribbon sweeping low across stone ground, whooshing swirl with a light scraping brush, single, short, no music, no voice` |
| ① | `SFX_MB2_JumpSangmo` | P04 점프 상모 (Active) | `A dancer leaping high while a long ribbon whirls overhead, rising whoosh with cloth flutter, single, short, no music, no voice` |
| ① | `SFX_MB2_Land` | P04·P07 착지 (Recovery) | `A heavy landing on stone after a high jump, deep thud with a small dust burst, single, short, no music, no voice` |
| ① | `SFX_MB2_SogoSlam` | P05 소고 내려치기 (Active) | `A small Korean hand drum sogo slammed down as a weapon, sharp hollow drum boom with a heavy impact, single, short, no music, no voice` |
| ① | `SFX_MB2_SogoHit` (변형 2) | P06 소고 2연타 (Active, 두 번 재생) | `A quick strike with a small Korean hand drum sogo, short punchy hollow drum hit, single, short, no music, no voice` |
| ① | `SFX_MB2_JumpSogo` | P07 점프 후 소고 휘두르기 (Active) | `A leaping overhead strike with a small hand drum, rising whoosh ending in a hollow drum boom, single, short, no music, no voice` |
| ① | `SFX_MB2_Retreat` | M01 물러나기 (Active) | `A quick backward hop on stone, light footsteps with cloth rustle and a faint jingle of coins, single, short, no music, no voice` |
| ① | `SFX_MB2_ChaseStep` | 추적 중거리·원거리 (Active) | `Fast running footsteps closing in on stone, three quick steps with cloth rustle and faint jingling coins, short, no music, no voice` |
| ① | `SFX_MB2_Windup` | 공격 예고 (Windup 공통) | `A short tense warning cue, a dry rattle of a small drum and a tightening cloth creak, unsettling, single, short, no music, no voice` |
| ①′ | `SFX_MB2_FightStart` | 전투 시작 (`FightStart`) | `A single loud Korean kkwaenggwari small gong strike with a ringing metallic tail, single, about one second, no music, no voice` |
| ② | `SFX_MB2_SangmoHit` | 상모 끈이 플레이어를 때림 (`PlayerHit`는 플레이어가 보스를 때린 큐라 쓸 수 없음 — 큐 추가 필요) | `A long cloth ribbon whipping into a body, sharp lash crack with a soft fabric slap, single, short, no music, no voice` |
| ①′ | `SFX_MB2_Hurt` (변형 2) | 피격 (`Hit`) | `A ghostly man's short muffled grunt of pain, hollow and choked with a faint eerie echo, single, very short, no music` |
| ①′ | `SFX_MB2_Death` | 사망 (`Death`) | `A ghostly man's long exhausted dying groan fading out, a small hand drum dropping and rolling on stone, a few coins scattering, about three seconds, no music` |

컷씬·페이즈
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB2_PhaseFaces` | 페이즈 2 컷 — 가슴의 붙은 얼굴들이 들썩임, 피눈물 (`PhaseChangeStart`, 컷 3.3초) | `Many muffled ghostly voices moaning and whispering together from inside a body, wet fleshy squirming, rising in intensity and ending with a sharp eerie metallic sting, about three seconds, no music` |
| ① | `SFX_MB2_PhaseEnd` | 페이즈 2 전환 끝 (`PhaseChangeEnd`) | `A sudden violent burst of spinning ribbon and a hard kkwaenggwari gong crash, aggressive and sharp, single, about one second, no music, no voice` |

보류 (연출이 아직 연결 안 됨)
| 구분 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ② | `SFX_MB2_GuardStrip` | 가드 불가 첫 접촉으로 가드 풀림 | `A sword guard knocked aside by a whipping ribbon, quick metal ring with a fabric snap, no heavy impact, single, short, no music, no voice` |
| ② | `SFX_MB2_CoinRain` | 엽전 비 (이펙트 미연결) | `Many old brass coins falling and jingling onto stone, scattered metallic clinks, about two seconds, no music, no voice` |
| ② | `SFX_MB2_CoinBurst` | 엽전 터짐 (이펙트 미연결) | `A burst of brass coins exploding outward, sharp metallic jingle splash, single, short, no music, no voice` |
| — | 등장 컷씬 소리 | 컷씬이 계획 단계라 장면이 정해진 뒤 정한다 | — |

### 배경음악 (♪)
재생 방식(제안, 미승인): 최종보스와 같이 유지 연출 줄에 `SustainedMusicPlaylist` 프리팹을 건다. 전투 전 곡 = `PreFight` 줄, 페이즈 1 곡 = `Engaged` 줄 + `EndOnCue = PhaseChangeStart`, 페이즈 2 곡 = `PhaseTwoLook` 줄. 코드 변경 없이 되는지는 연결 계획 때 `PhaseTwoLook`이 켜지는 시점과 재도전 때 동작을 확인한다(지금은 추정). 반복 재생이 없으므로 곡은 3분 이상으로 받는다. 한 보스의 세 곡은 조성·템포를 고정해 이어 들리게 한다(최종보스 9단계 방식).

| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `BGM_MB1_PreFight` | MB1 전투 전 달빛 춤 | `Slow haunting Korean court dance music in E minor, 60 BPM, solo daegeum bamboo flute melody over a soft weeping haegeum and sparse gayageum plucks, very quiet low string drone, moonlit palace pond at night, lonely, elegant and uneasy, no percussion, no vocals, no intro fade, instrumental` |
| `BGM_MB1_Battle_P1` | MB1 페이즈 1 | `Dark Korean traditional boss battle music in E minor, 120 BPM, flowing 6/8 court dance rhythm turned menacing, aggressive haegeum lead melody, daegeum counter lines, fast gayageum ostinato, driving janggu and deep buk drums, low cello and double bass, occasional large jing gong hits, graceful but deadly, tense and relentless, starts immediately at medium intensity with no intro, no ending cadence, never playful, never cheerful, no vocals, instrumental` |
| `BGM_MB1_Battle_P2` | MB1 페이즈 2 (무너진 정자·연못) | `Dark Korean traditional boss battle music in E minor, 120 BPM, 6/8, same theme as a court dance turned into rage, screaming haegeum lead, shrill daegeum, frantic gayageum ostinato, pounding buk and janggu, heavy low strings and dark brass swells, wordless dark choir, repeated jing gong crashes, desperate, furious and tragic, starts immediately at high intensity with no intro, builds to a climax and ends on a single gong hit, never playful, no vocals, instrumental` |
| `BGM_MB2_PreFight` | MB2 전투 전 느린 상모 | `Slow eerie Korean pungmul folk music in G minor, 70 BPM, distant lone kkwaenggwari taps and a slow janggu pulse echoing in an empty palace courtyard, low drone, a faint mournful taepyeongso phrase far away, ghostly, sparse and hollow, no vocals, no intro fade, instrumental` |
| `BGM_MB2_Battle_P1` | MB2 페이즈 1 | `Fast intense Korean pungmul battle music in G minor, 140 BPM, driving hwimori rhythm, harsh kkwaenggwari, pounding janggu and buk, heavy jing gong on downbeats, wailing taepyeongso lead melody, low distorted string drone and dark brass stabs underneath, frenzied shamanic and threatening, a festival turned into a nightmare, starts immediately at medium-high intensity with no intro, no ending cadence, never cheerful, never festive, not bouncy, no vocals, instrumental` |
| `BGM_MB2_Battle_P2` | MB2 페이즈 2 (붙은 얼굴·피눈물) | `Chaotic Korean pungmul battle music in G minor, 150 BPM, relentless hwimori rhythm, clashing kkwaenggwari and jing, thunderous buk, screaming taepyeongso, moaning wordless dark choir like many trapped souls, heavy low strings and brass, horrifying, tragic and unhinged, starts immediately at high intensity with no intro, builds to a violent climax and ends on a single gong crash, never cheerful, never festive, no vocals, instrumental` |

위험: 풍물 편성은 밝고 통통 튀게 나오기 쉽다(최종보스 2차 때 같은 이유로 다시 만듦). MB2 곡이 발랄하게 나오면 `kkwaenggwari`를 빼고 `buk`·`jing`·`taepyeongso` 위주로 다시 받는다.

가벼움/무거움처럼 같은 계열은 기준 소리 하나 + 피치·필터 변형으로 줄일 수 있다 (DEC-080 방식).

## 큐가 아직 없는 것
2·4순위와 3순위 일부(`GrabWarning`·`Swing`)는 재생할 큐(`EFeedbackCue`·`EEnemyCue`)나 호출 지점이 없다. 소리를 받은 뒤 큐 추가 작업을 따로 계획·승인받아 연결한다. 발소리 나무 바닥(마루)은 표면 구분이 없어 지금은 `Footstep_Stone`만 쓴다.
