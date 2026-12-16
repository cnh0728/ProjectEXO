---
id: ART-AI-ASSET-SOURCES-BOSSBAR
area: art
type: reference
status: active
related_decisions: [DEC-224]
last_verified: 2026-12-15
read_when:
  - "보스 체력바 프레임·방울 그림을 바꾸거나 다시 만들 때"
---

# 보스 체력바 그림 출처 (2026-12-15)

| 에셋 | 도구 | 날짜 | 원본 이미지 | 생성 옵션 | license | 프롬프트 |
|---|---|---|---|---|---|---|
| `Assets/Art/UI/BossHealthBar/T_UI_BossBar_Frame.png` (보스 바 프레임, 같은 이름으로 교체, 1904×199, 표시 1360×142) | 힉스필드 GPT Image 2.6 (2k, 21:9, 투명, 2장 중 1장) → 막대 칸 1200×24·1200×14에 맞춰 조립(테두리 줄 늘리기, 천 줄이기, 채도 낮춤) | 2026-12-15 | 힉스필드 같은 작업 2장: `ac6c1562…`·`98071611…`. 참고 그림은 VARCO 시안 A안 | 2688×1152 → 1904×199 | 미확인 | P52 |
| `Assets/Art/UI/BossHealthBar/T_UI_BossBar_Bell.png` (보스 바 방울, 114×192, 표시 높이 90) | 힉스필드 GPT Image 2.6 (1k, 1:1, 투명, 2장 중 1장) → 여백 자르고 줄임 | 2026-12-15 | 힉스필드 같은 작업 2장: `932ca9b1…`·`d1940718…`. 참고 그림은 VARCO 방울 시안 2번 | 1024×1024 → 114×192 | 미확인 | P53 |

## 프롬프트
- **P52 (보스 바 프레임, 2026-12-15):** "Game UI asset on a fully transparent background: an empty boss health bar frame for a dark Korean shamanic horror action game. Use the reference image for the design language and layout only, and make it cleaner, thinner and darker. Flat straight-on front view, no perspective. LAYOUT: one very long thin horizontal frame spanning about 94 percent of the image width, centered. Three thin parallel, perfectly straight horizontal rails joined at both ends: a top rail, a thinner middle divider rail, a bottom rail. Exactly two long empty slots between them, fully transparent: upper slot taller, lower slot about half that height. Nothing crosses or hangs into the slots. The total height from top rail to bottom rail is only about 7 percent of the frame width. STYLE: rails of charred, cracked black wood with a thin edge of corroded dark bronze. Mostly black and dark brown. Only three or four small scorched remnants of faded Korean five-color paint (dull blue, dull brick red, dirty ochre, grey-white) per rail, very desaturated. A little dried black-red blood in the cracks near the two ends, no long drips. LEFT END: a compact tight knot of blood-stiffened dark rope, about 1.6 times the frame height, with a few black hairs, and SHORT shredded five-color ritual cloth strips hanging from it, hanging below the bottom rail by no more than one frame height. The cloth is old, dirty and dark, muted colors, frayed ends soaked dark. No hook. RIGHT END: a short splintered black wooden end cap with one rusted nail, same height as the frame, simple silhouette. MOOD: menacing, cursed, restrained and clean, realistic painterly detail, low saturation, clear silhouette. Do not draw any bell. No gauge fill, no text, no letters, no glow, no drop shadow, no background, no extra objects."
- **P53 (보스 바 방울, 2026-12-15):** "Game UI sprite on a fully transparent background: one single old Korean shaman jingle bell, based on the reference image. Flat straight-on front view, hanging perfectly straight down at rest, centered, filling about 85 percent of the image height. Keep the design: round closed bronze crotal bell with a raised band around the middle, a narrow dark slit at the bottom ending in two round holes, one deep crack running up from the slit, dried dark blood in the crack and along the band, a small bronze loop on top. The twisted blood-darkened cord above the loop is SHORT, about one fifth of the bell's height, ending in a small ring at the very top center. It will be shown very small (about 60 pixels wide), so use a clear silhouette and slightly stronger light-dark contrast: blackened bronze with worn dull-gold highlights on the upper left, darker lower right, thin dark outline. Very little green verdigris. Blood dark and dry, not bright. No loose hairs. Mood: cursed, menacing, realistic painterly detail, low saturation. No other objects, no ribbon, no text, no glow, no drop shadow, no background."
