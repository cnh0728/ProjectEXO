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

## 큐가 아직 없는 것
2·4순위와 3순위 일부(`GrabWarning`·`Swing`)는 재생할 큐(`EFeedbackCue`·`EEnemyCue`)나 호출 지점이 없다. 소리를 받은 뒤 큐 추가 작업을 따로 계획·승인받아 연결한다. 발소리 나무 바닥(마루)은 표면 구분이 없어 지금은 `Footstep_Stone`만 쓴다.
