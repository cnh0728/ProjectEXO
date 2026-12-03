---
id: DESIGN-ART-004
area: art
type: source-record
status: active
related_decisions: [DEC-100, DEC-101]
read_when:
  - "AI(VARCO 등)로 생성한 에셋을 추가·교체할 때 (3D_Asset_Guide §6 B14)"
---

# AI 생성 에셋 출처 기록

에셋 하나당 한 줄. 프롬프트 전문은 아래 "프롬프트" 절에 둔다.

| 에셋 | 도구 | 날짜 | 원본 이미지 | 생성 옵션 | license | 프롬프트 |
|---|---|---|---|---|---|---|
| `Assets/Art/Items/Charm/SM_Item_Charm` | VARCO 3D (GenerateImage → Generate3D), 플로우 `130b5457…` 노드 `893d6b6d…` | 2026-11-27 | VARCO `/api/objects/bc28ae09988d43e217df63197a17d9ef.png` | tri 2000, 텍스처 1024(임포트 512), PBR | PRIVATE | P1 |
| `Assets/Art/Items/Pouch/SM_Item_Pouch` | VARCO 3D, 같은 플로우 노드 `f7037881…` | 2026-11-27 | VARCO `/api/objects/5492af3dab5ea60e0ca0d0e8d33db70a.png` | tri 2000, 텍스처 1024(임포트 512), PBR | PRIVATE | P2 |
| `Assets/Art/Characters/FinalBoss/Models/SK_FinalBoss` | 힉스필드 Seedream 5.5(3면도, job `99e374f8…`) → Tripo H3.1 멀티뷰(job `7bc0a1cc…`) → Meshy 리깅(job `797a3c64…`) → Blender 스크립트(부위 분리·최소 절단·텍스처 변환) | 2026-11-30 | 개발자 원화 `Korean_Shaman_Costume-output-2.png`(힉스필드 media `a5353ebf…`) | face_limit 65000, PBR, detailed, 리깅 높이 2.5m | **미확인** (힉스필드 PRIVATE 옵션 없음) | P3 |
| `Assets/Art/Weapons/Fan/Models/SM_Fan_FinalBoss` | VARCO 3D, 플로우 `09c5103c…` 노드 GenerateImage `3edbe372…` → Generate3D `448677e7…` | 2026-11-30 | VARCO `/api/objects/3a2685502d825936d3aed44e5ed76e34.png` | tri 6000, 텍스처 1024, PBR | PRIVATE | P4 |
| `Assets/Art/Environment/Gyeongbokgung/Models/Props/Z06/SM_FB_DoorLeaf` | VARCO 3D, 플로우 `09c5103c…` 노드 GenerateImage `a0b39a00…` → Generate3D `713f86fa…` (task `d32da755…`) | 2026-12-01 | VARCO `/api/objects/ec8b8c1538f4dfc7e331b6dd6a3dc702.png` | tri 6000, 텍스처 1024, PBR | PRIVATE | P6 |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_DoorClose.wav` (교체) | VARCO Sound text_to_sound 5개 중 1번 (fileId `21e12f69-f948-449d-ab7f-7a9c772901bd`) | 2026-12-01 | — | 4.62초, 48kHz 모노 | VARCO 계정 결과물 | P7 |
| `Assets/Audio/Music/FinalBoss/BGM_FB_Battle_01·02·03.mp3` | VARCO Sound 음악 생성 3회 **3차**(무당 진혼곡·장례 행진·웅장 고조), 1곡 A·2곡 A·3곡 B (fileId `4e6c2f5c…`, `31eb8bea…`, `c0bec661…`). 게임에는 01만 연결(2026-12-02). 2차(`16e05980…`, `3f243cc1…`, `3f6f0aa1…`)·1차(`0fa231bd…`, `133a0edc…`, `a1769c59…`)는 교체됨 | 2026-12-02 | — | 보컬 없음, 211.2 / 219.1 / 223.0초 | VARCO 계정 결과물 | P8 |
| `Assets/Art/Weapons/Bell/Models/SM_Bell_FinalBoss` | VARCO 3D, 같은 플로우 GenerateImage `4e55489c…` → Generate3D `c1831eac…` | 2026-11-30 | VARCO `/api/objects/8bcc415d65d40a21695ba0e0622c0297.png` | tri 2000(결과 2270), 텍스처 1024(임포트 512), PBR | PRIVATE | P5 |
| `Assets/Art/Characters/MiniBoss_01/Models/SK_MiniBoss01_Yeoryeong` (+ `Textures/T_MiniBoss01_Yeoryeong_BC·N·MASK`) | 힉스필드 Seedream 5.5 3면도 6장(v1 `ce621e26…` → v6 `20077b83…`, v6 사용) → Tripo H3.1 멀티뷰(job `ca155e68…`) → Blender 리깅(Killer Doll UE 뼈 이름 23개)·ORM→MASK. v3 3D(`1ea2b0a1…`)는 비교용, 안 씀 | 2026-12-03 | 개발자 원화 앞·뒤 2장 | face_limit 65000, PBR, detailed | **미확인** (힉스필드 PRIVATE 옵션 없음) | P9 |

## 프롬프트
- **P1 (오행 아이템 패):** 가이드 C1 공통 스타일(궁궐 단어 대신 "slightly weathered and worn") + "Shaman ritual charm plaque (pae) … approx. 0.12 x 0.02 x 0.18 meters, pale bleached unpainted wood, braided hemp cord loop and short hemp tassel, very light neutral off-white #E8E2D6 kept pale and evenly colored, vertical rounded-rectangle plaque with a small hole and cord loop on top, one simple shallow carved circular emblem with no letters" + C2 금지 + C3 구도.
- **P2 (HP/기력 아이템 주머니):** 같은 틀 + "Shaman medicine pouch (yak-jumeoni) … approx. 0.14 x 0.10 x 0.18 meters, undyed natural hemp cloth, twisted hemp drawstring tied in a simple knot, very light neutral off-white #E6E0D2, round bulging bag with a tightly cinched neck and a short frilled top opening, no embroidery" + C2 + C3.
- **P3 (국무 본체 3면도):** "Character turnaround sheet of ONE character for 3D modeling: three full-body views … front, left side profile, back … strict T-pose, hands open and EMPTY … young Korean female shaman (mudang) ghost … pale skin, eyes closed … tall white pointed peaked hood hat (goggal) with two thin red stripes and red ties … white overcoat (jangsam) with extremely long wide sleeves … navy front apron #1F2357, blue collar #2E4A9A, red chest sash #A8172B with peony and cloud embroidery, two long embroidered sash panels, pink skirt #D07A8C, brown wooden prayer beads #6B4128, five-color norigae … Remove all props: no fan, no bells, no butterflies, no fire" + C1 + C2/C3(회색 배경, 평면 조명). 21:9 4K, 2장 중 B 사용.
- **P4 (부채):** C1 + "Shaman ritual folding fan (mubuchae) … fully opened into a half-circle, approx. 0.55 x 0.03 x 0.35 meters, painted mulberry paper leaf and lacquered red wooden ribs #A8172B, yellow-green paper leaf painted with a row of traditional Korean folk shaman deity figures, gold rivet" + C2 + C3. 2장 중 1번 사용.
- **P5 (방울):** C1 + "Shaman ritual bell bundle (mugu bangul) … approx. 0.10 x 0.10 x 0.26 meters, polished gold-colored brass #C9A24A, short handle topped by a tight cluster of about seven small round brass bells" + C2 + C3. 2장 중 1번 사용.
- 국무 처리 스크립트(Blender, 저장소 밖): `split_v3.py`(부위 분리·최소 절단·구멍 메우기·소매 웨이트), `export_assets.py`(ORM→MASK·2K·FBX). 2026-11-30 저장소 밖 `C:\Users\User\Downloads\workspace\unity\ArtSource\FinalBoss\`(`blend\`·`scripts\`)로 복사함 (UVCS 대상 아님).
- P1·P2 두 모델은 색을 일부러 옅은 무채색으로 만들었다. 오행색·HP/기력 6색은 게임에서 `ItemData.TintColor`로 머티리얼에 곱한다 (모델 2개로 21종).
- **P6 (최종보스 입구 문짝):** C1 + "Throne hall entrance door leaf: one single leaf of a massive double entrance gate of a Joseon royal throne hall … approx. 3 x 0.25 x 5 meters, thick heavy vertical wooden planks, rows of round black iron studs, horizontal iron straps, iron corner brackets, one round iron ring handle … faded dull vermilion paint mostly peeled off revealing dark wood, #4A3626 / #7A3A2A / #2B2B2B" + C2(+ no door frame, no wall) + C3. 3:4 2장 중 2번(실제 비율에 더 가까움).
- **P7 (문 닫힘 소리):** "enormous ancient wooden palace gate slamming shut, two massive heavy wooden door leaves with iron studs closing together, deep booming low thud, heavy wood and iron impact, long reverberant echo tail inside a vast wooden throne hall, cinematic, grand and ominous". 후보 전체는 `Audio_Candidates/`.
- **P8 (전투 음악 3곡, 3차):** 공통 = "Part N of 3 of one continuous epic cinematic requiem for a Korean shaman (mudang) who was cruelly and wrongfully killed: dark, grieving, ominous and majestic, never playful, never bouncy, no swing. Korean traditional instruments fused with a large dark orchestra. D minor, slow 66 BPM, heavy 4/4 funeral-march pulse, long sustained legato notes. Instruments: deep buk war drums on slow heavy downbeats, huge jing gong swells, low strings (cellos and double basses), low brass (horns, trombones, tuba), dark wordless choir, weeping sliding haegeum, piri playing a slow descending lament theme. No kkwaenggwari, no janggu rolls, no bells, no rattles, no staccato, no pizzicato, no 12/8 or shuffle rhythm." + 곡별 "This part: …"(1·2곡은 "No intro, no fade in, no fade out, no final cadence", 3곡은 절정 뒤 징 한 번). (2차는 씻김굿 88 BPM 굿거리 12/8 — "통통 튐"으로 교체, 1차는 96 BPM 영웅적 고조) 곡별 지시 요약은 `Design/Gameplay/FinalBoss/09_Stage9_Door_Sound_BGM.md` §1 "3차".
- **P9 (미니보스 1 여령 3면도):** 원화 2장을 참조로 "Character turnaround sheet of the SAME single character shown in the reference images … front, left side, back, T-pose, no weapons, no props, no jewelry" + C1~C3. v2~v6은 앞 결과를 참조로 한삼만 고침: 전통 한삼 추가 → 폭 1.5~2배·비단·좌우 대칭 → 손을 알파 없이 불투명 소매·한삼 안에 완전히 숨김(개발자 지시). 3D는 v6 정면·왼쪽·뒷면을 정사각형으로 잘라 넣음.
