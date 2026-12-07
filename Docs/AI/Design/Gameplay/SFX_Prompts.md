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

## 5순위 — 미니보스 1·2 전용 (2026-12-07 정리)

현재 연결: MB1은 `SFX_MB1_RevealScream`·정자 붕괴 5개(`DA_BossPhaseSetPiece_MB1`)뿐, MB2는 없음. 공용 소리(그로기·페이즈 전환·사망·가면 낙하·관절 꺾임)는 위 3순위 프롬프트를 쓴다.
구분: ① `DA_EnemyFeedback_*`에 칸이 있어 받으면 바로 연결(공격 칸 `AttackCues[n]`의 Windup·Active·Recovery, 원샷 큐) / ② 큐·호출 지점이 없어 계획·승인 후 연결 / ③ BGM — 미니보스 재생 방식 미정.
파일은 `Assets/Audio/Enemy/`에 `SFX_MB1_*`·`SFX_MB2_*`로 둔다.

### 공용 추가 (①)
| 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|
| `Boss_FinisherImpact` | 막타 강타 (`FinisherImpact`) | `A final devastating blade strike on a supernatural being, heavy deep impact with a sharp slice and a low boom tail, single, about one second, no music, no voice` |
| `Boss_PlayerHit` | 보스가 플레이어를 때림 (`PlayerHit`) | `A heavy supernatural blow striking a person, deep body impact with a cloth whip snap, single, short, no music, no voice` |
| `Boss_CoopHit` | 협동 공격 성공 (`CoopHit`) | `Two simultaneous sword strikes landing together on an enemy, layered sharp impacts with a bright resonant metallic ring, single, short, no music, no voice` |

### 미니보스 1 — 꽃자리 여령 (궁중 무희, 한삼, 3.6m)
| 우선 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB1_HansamSwing` (변형 2~3) | P01·P02·P05·P06·P08 한삼 휘두름 | `A long silk sleeve of a Korean court dancer whipped through the air, fast airy fabric whoosh with a soft snap at the end, single, short, no music, no voice` |
| ① | `SFX_MB1_Kick` | P01 회전 발차기·P03 물구나무 발차기 | `A fast spinning kick through the air, sharp body whoosh with silk skirt flutter, single, short, no music, no voice` |
| ① | `SFX_MB1_LungeDash` | P03·P04·P07 돌진 | `A tall figure dashing forward across stone, quick slide of feet with heavy silk robes fluttering, single, short, no music, no voice` |
| ① | `SFX_MB1_GuardCrush` | P05·P06·P08 가드 뚫림 | `A crushing blow breaking through a raised sword guard, harsh metal crack with a heavy cloth-wrapped impact, single, short, no music, no voice` |
| ① | `SFX_MB1_Windup` | 공격 예고 (돌진 붉은 고리와 함께) | `An eerie tense warning cue, a creaking joint and a quick rising breath-like silk rustle, unsettling, single, short, no music, no voice` |
| ② | `SFX_MB1_LeapLand` | M02 도약·M01 물러나기 착지 | `A tall figure landing lightly but heavily on stone after a leap, soft thud with silk robes settling, single, short, no music, no voice` |
| ② | `SFX_MB1_Footstep_Stone` | 보스 발소리 (돌) | `A single slow footstep of a tall figure in soft cloth shoes on stone, light dragging scrape, single, short, no music, no voice` |
| ② | `SFX_MB1_Footstep_Water` | 보스 발소리 (페이즈 2 연못) | `A single slow footstep in ankle-deep pond water, soft wet slosh with dragging silk, single, short, no music, no voice` |
| ② | `SFX_MB1_PondSplash` | 페이즈 2 연못 뛰어들기 | `A heavy body plunging into a shallow pond from a leap, large water splash with falling droplets, single, about one second, no music, no voice` |
| ③ | `BGM_MB1_PreFight` | 전투 전 달빛 춤 | `Slow haunting Korean court dance music, solo daegeum flute and soft haegeum, eerie and melancholic, moonlit night, loopable, no vocals` |
| ③ | `BGM_MB1_Battle_P1` / `_P2` | 보스전 페이즈 1·2 | `Dark Korean traditional boss battle music, janggu drums and haegeum with low strings, tense and driving, loopable, no vocals` (P2는 `faster and more frantic, add jing gong hits` 덧붙임) |

### 미니보스 2 — 상모 화랭이 (상모, 소고, 엽전)
| 우선 | 파일 이름 | 쓰임 | 프롬프트 |
|---|---|---|---|
| ① | `SFX_MB2_SangmoWhirl` (변형 2~3) | P01 좌우 상모·P03 돌며 상모 | `A long ribbon attached to a Korean farmer's dance hat spinning fast in circles, rhythmic whirring ribbon whoosh, about one second, no music, no voice` |
| ① | `SFX_MB2_SangmoSweepLow` | P02 앉아 상모 (바닥 쓸기) | `A long ribbon sweeping low across stone ground, whooshing swirl with a light scraping brush, single, short, no music, no voice` |
| ① | `SFX_MB2_JumpSangmo` | P04 점프 상모 | `A dancer leaping high while a long ribbon whirls overhead, rising whoosh with cloth flutter, single, short, no music, no voice` |
| ① | `SFX_MB2_Land` | P04·P07 착지 | `A heavy landing on stone after a high jump, deep thud with a small dust burst, single, short, no music, no voice` |
| ① | `SFX_MB2_SogoSlam` | P05 소고 내려치기 | `A small Korean hand drum sogo slammed down as a weapon, sharp hollow drum boom with a heavy impact, single, short, no music, no voice` |
| ① | `SFX_MB2_SogoHit` | P06 소고 2연타 (두 번 재생) | `A quick strike with a small Korean hand drum sogo, short punchy hollow drum hit, single, short, no music, no voice` |
| ① | `SFX_MB2_JumpSogo` | P07 점프 소고 | `A leaping overhead strike with a small hand drum, rising whoosh ending in a hollow drum boom, single, short, no music, no voice` |
| ① | `SFX_MB2_Retreat` | M01 물러나기 | `A quick backward hop on stone, light footsteps with cloth rustle and a faint jingle of coins, single, short, no music, no voice` |
| ① | `SFX_MB2_FightStart` | 전투 시작 | `A single loud Korean kkwaenggwari small gong strike with a ringing metallic tail, single, about one second, no music, no voice` |
| ② | `SFX_MB2_SangmoHit` | 상모 끈 적중 (채찍) | `A long cloth ribbon whipping into a body, sharp lash crack with a soft fabric slap, single, short, no music, no voice` |
| ② | `SFX_MB2_GuardStrip` | 가드 불가 첫 접촉으로 가드 풀림 | `A sword guard knocked aside by a whipping ribbon, quick metal ring with a fabric snap, no heavy impact, single, short, no music, no voice` |
| ② | `SFX_MB2_CoinRain` | 엽전 비 | `Many old brass coins falling and jingling onto stone, scattered metallic clinks, about two seconds, no music, no voice` |
| ② | `SFX_MB2_CoinBurst` | 엽전 터짐 | `A burst of brass coins exploding outward, sharp metallic jingle splash, single, short, no music, no voice` |
| ③ | `BGM_MB2_PreFight` | 전투 전 느린 상모 | `Slow eerie Korean pungmul folk music, distant kkwaenggwari and janggu, ghostly and sparse, loopable, no vocals` |
| ③ | `BGM_MB2_Battle_P1` / `_P2` | 보스전 페이즈 1·2 | `Fast intense Korean pungmul battle music, kkwaenggwari, janggu, buk and jing, frenzied shamanic rhythm, loopable, no vocals` (P2는 `even faster, more chaotic` 덧붙임) |

가벼움/무거움처럼 같은 계열은 기준 소리 하나 + 피치·필터 변형으로 줄일 수 있다 (DEC-080 방식).

## 큐가 아직 없는 것
2·4순위와 3순위 일부(`GrabWarning`·`Swing`)는 재생할 큐(`EFeedbackCue`·`EEnemyCue`)나 호출 지점이 없다. 소리를 받은 뒤 큐 추가 작업을 따로 계획·승인받아 연결한다. 발소리 나무 바닥(마루)은 표면 구분이 없어 지금은 `Footstep_Stone`만 쓴다.
