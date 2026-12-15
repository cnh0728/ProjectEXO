---
id: DESIGN-ART-004-ITEMICONS
area: art
type: source-record
status: active
related_decisions: [DEC-100, DEC-101]
read_when:
  - "아이템 아이콘(장신구 36·회복약·쌍검·활)을 교체하거나 다시 만들 때"
---

# 아이템 아이콘 AI 생성 출처 (2026-12-15)

파일 이름·`.meta`·데이터 참조는 그대로 두고 그림만 바꿨다 (128×128, `SA_UI_Inventory` 아틀라스).

| 파일 | 만든 방법 | license |
|---|---|---|
| `Assets/Art/UI/Icons/Items/ICO_{Qi,Judge,Posture}_{Wood,Fire,Earth,Metal,Water}.png` 15 | 하급 패 job `314ae3d3…`(앞 버전 `4c62aa35…` 수정) + 오행 문양 job `3178a8ec…`(앞 버전 `39cd5777…` 참조) | 미확인 |
| 같은 이름 `_Superior.png` 15 | 상급 패 job `3c0ff9c8…`(하급 패 수정) + 같은 문양 | 미확인 |
| `…/ICO_Vital_*.png` 6 | 주머니 job `a65a1802…`(앞 버전 `b7705070…` 수정) + 주머니 문양 job `810035c1…` | 미확인 |
| `Assets/Art/UI/Icons/T_Icon_Potion.png` | job `63d066a4…` (참조: VARCO 시안) | 미확인 |
| `Assets/Art/UI/Icons/T_Icon_Sword.png` | job `7e5e17c0…` (참조: 게임의 환도 모델) | 미확인 |
| `Assets/Art/UI/Icons/T_Icon_Bow.png` | job `f9ffc105…` | 미확인 |

- 모두 힉스필드 GPT Image 2.6 (high, 1K, 투명 배경).
- 조립: 무채색 패·주머니에 색을 곱하고(끈·쇠테·핏자국은 제외) 문양을 새겨 128로 축소. 저장소 밖 스크립트로 했다.
- 구분 규칙: 모양 = 종류(기운 좁은 패, 판정 둥근 패, 태세 아치 패), 색 + 문양 = 오행, 가시 쇠테 + 붉은 끈 = 상급.

## 프롬프트
- **I01 (하급 패):** "Edit the reference image into a frightening, cursed version for a Korean shaman-horror game. Keep the same three plates … old grave wood, deep dark vertical cracks … charred black burnt edges … long fingernail scratches … dark dried stains running down from the cord hole … matted black hair-like rope"
- **I02 (상급 패):** "… each plate is bound by a thick, uneven rim of blackened iron and old dark bronze … crooked hand-forged nails … small sharp thorn-like points … wet dark blood-red rope with a larger knot, and thin dark red runs"
- **I03 (주머니):** "… cloth cut from an old burial shroud, crudely patched and sewn with thick uneven black stitches … torn ragged mouth … dark dried stains … matted black hair-like rope"
- **I04 (오행 문양):** "Redraw the five symbols … menacing horror versions … THICK, SOLID, heavy silhouettes … dead tree … ghost flame … mountain of three sharp fang-like peaks … executioner's axe … two thick solid waves, each ending in a sharp hooked claw"
- **I05 (주머니 문양):** "Six separate symbols … marks violently slashed with a knife … anatomical human heart … wind strokes … cracked medicine bowl … rough spiral … torn crow feather … turtle shell … with deep cracks, like an old divination shell"

## 주의
- `ProjectEXO/Items/Build Accessory Items`와 `ProjectEXO/UI/Generate Inventory Art` 메뉴는 이 39개가 **이미 있으면 그대로 둔다** (2026-12-15, 개발자 승인). 파일이 없을 때만 옛 코드 생성 그림을 만든다. `AccessoryItemBuilder.BuildIcon`, `InventoryUiArtGenerator.SaveIfMissing`.
- `Generate Inventory Art`는 나머지 UI 그림(패널·칸·탭·엽전 등)을 지금도 덮어쓴다.

## 검증 (2026-12-15)
| 항목 | 결과 |
|---|---|
| 39개 128×128, `.meta` 변경 없음, 데이터 40개 아이콘 참조 Null 0 | PASS |
| `SA_UI_Inventory` 한 장(2048×1024 RGBA32)에 39개 모두 포함 | PASS |
| EditMode 전체 1,414 / 1,419 | FAIL 5 |
| 덮어쓰기 방지: 컴파일 (Unity 컴파일러로 프로젝트 밖에서) | PASS |
| 덮어쓰기 방지: 39개 생성 함수를 에디터에서 호출, 파일 변화 0 (메뉴 전체 실행은 아님) | PASS |
| 재컴파일 뒤 `QuickSlotTests`·`ItemCatalogTests`·`InventoryRulesTests` 70 / 70 | PASS |
| Play (인벤토리·퀵슬롯·획득 알림 화면) | NOT RUN |

- 실패 4개는 이전 기록에 있던 것: `BossRulesTests` 보스 체력, `CameraOcclusionFadeTests`, `MiniBoss02DataTests`, `MobRulesTests`.
- 새로 보인 1개: `QuickSlotTests.QuickSlotPrefab_References_UsePotionDataAndUseItemAction`. 프리팹과 `DA_Item_Potion`은 같은 스프라이트(guid·fileID·인스턴스 ID 동일, Unity `==` 참)인데 C# 객체 비교(`Is.SameAs`)만 다르다. 손대지 않은 엽전을 포함해 아이템 40개가 모두 같은 현상이다. 교체 전에 이 테스트를 돌리지 않아 언제부터인지는 모른다. 이후 재컴파일된 뒤에는 **PASS**로 돌아왔다. 원인은 확정하지 못했다.
