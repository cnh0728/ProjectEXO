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

## 프롬프트
- **P1 (오행 아이템 패):** 가이드 C1 공통 스타일(궁궐 단어 대신 "slightly weathered and worn") + "Shaman ritual charm plaque (pae) … approx. 0.12 x 0.02 x 0.18 meters, pale bleached unpainted wood, braided hemp cord loop and short hemp tassel, very light neutral off-white #E8E2D6 kept pale and evenly colored, vertical rounded-rectangle plaque with a small hole and cord loop on top, one simple shallow carved circular emblem with no letters" + C2 금지 + C3 구도.
- **P2 (HP/기력 아이템 주머니):** 같은 틀 + "Shaman medicine pouch (yak-jumeoni) … approx. 0.14 x 0.10 x 0.18 meters, undyed natural hemp cloth, twisted hemp drawstring tied in a simple knot, very light neutral off-white #E6E0D2, round bulging bag with a tightly cinched neck and a short frilled top opening, no embroidery" + C2 + C3.
- 두 모델 모두 색을 일부러 옅은 무채색으로 만들었다. 오행색·HP/기력 6색은 게임에서 `ItemData.TintColor`로 머티리얼에 곱한다 (모델 2개로 21종).
