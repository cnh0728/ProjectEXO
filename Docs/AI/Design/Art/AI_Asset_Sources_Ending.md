---
id: DESIGN-ART-004-ENDING
area: art
type: source-record
status: active
related_decisions: [DEC-100, DEC-101, DEC-205]
read_when:
  - "엔딩 그림·소리를 교체하거나 다시 만들 때"
---

# 엔딩 AI 생성 에셋 출처 (2026-12-13)

| 파일 | 출처 |
|---|---|
| `Assets/Art/UI/Ending/T_UI_Ending_C06·C07·C09·C10·C11.png` | 기획자 제공 원본 그대로 (1376×768, 기획안 기준 2048×1152보다 작음) |
| `Assets/Art/UI/Ending/T_UI_Ending_C08.png` | 기획자 C08을 힉스필드 GPT Image 2.6으로 수정 (job `4a98edde…`, 2장 중 A, 2048×1152). E01 |
| `Assets/Audio/Music/Ending/BGM_Ending.mp3` | VARCO Music "Dawn after the long night_1" (177.6초, 2곡 중 1). E02 |
| `Assets/Audio/Environment/Ending/AMB_Ending_Dawn.wav` | VARCO Sound dawn_birds_2, 반복 이음·음량. E03 |
| `…/AMB_Ending_Hall.wav` | VARCO Sound wind_hall_1, 반복 이음·음량. E04 |
| `…/AMB_Ending_Courtyard.wav` | VARCO Sound breeze_courtyard_1, 반복 이음·음량(원본이 매우 작아 크게 올림). E05 |
| `…/AMB_Ending_Pungmul.wav` | VARCO Sound farm_festival_1, 반복 이음·음량. E06 |
| `…/AMB_Ending_Pass.wav` | VARCO Sound wind_bells_steps_1, 반복 이음·음량. E07 |
| `…/SFX_Ending_Return.wav` | VARCO Sound ethereal_whoosh_2. E08 |
| `…/SFX_Ending_GutStop.wav` | VARCO Sound ritual_perc_1의 1.5~3.25초. E09 |
| `…/SFX_Ending_GutMemory.wav` | VARCO Sound ritual_perc_3의 앞 3.5초, 페이드. E09 |
| `…/SFX_Ending_Reach.wav` | VARCO Sound robe_rustle_1의 앞 2.5초. E10 |
| `…/SFX_Ending_Footsteps.wav` | 기존 `SFX_Player_Footstep_1~4`를 걷기 주기(1.183초에 두 걸음)에 맞춰 두 사람분으로 배치. 2026-12-13부터 쓰지 않는다(발이 닿을 때 원본을 바로 재생) |
| `Assets/Art/UI/Ending/T_UI_Ending_TextShade.png` | AI 생성 아님. 계산으로 만든 8×463 그라데이션 |

## 프롬프트
- **E01:** "Edit the supplied Korean ink-wash (sumukhwa) painting. Change ONLY the two men kneeling in the centre of the courtyard: turn them around 180 degrees so they bow TOWARD the palace hall at the top of the picture, where the king sits. We now see them from BEHIND: rounded backs in plain pale grey robes, the backs of their heads with black topknot and black headband, foreheads lowered toward the stone stairs ahead of them… Keep everything else unchanged."
- **E02:** "Calm, deeply emotional Korean traditional ending theme. Solo daegeum bamboo flute opens alone, slow and breathy, then soft gayageum and low haegeum join, gently swelling to a warm hopeful peak in the middle, then fading back to the lone daegeum at the end. Very slow tempo, spacious, peaceful dawn after a long night, no drums, cinematic, 60 BPM"
- **E03:** "quiet early dawn ambience outside a wooden palace room, soft small birds chirping, one distant rooster crow, no voices"
- **E04:** "faint low wind drifting through a large empty wooden palace hall, very quiet, lonely stillness, no music"
- **E05:** "clear morning breeze in a wide stone courtyard with large cloth banners gently flapping, no birds, no voices"
- **E06:** "distant cheerful Korean farmers festival percussion, janggu drums and small brass gongs playing a lively folk rhythm far away across a field"
- **E07:** "gentle evening wind on a mountain pass with small brass bells jingling softly with slow footsteps, far away"
- **E08:** "ethereal reverse whoosh transition, returning from a dream to reality, airy shimmering rise that opens into calm silence, no impact"
- **E09:** "Korean shaman ritual percussion, janggu drum and small brass gong, one fast phrase ending on a single hard final hit that stops dead abruptly, then silence in a large wooden hall"
- **E10:** "soft silk and hemp robe cloth rustle, one slow arm reaching forward, close and quiet, no voice"
