# 퀵슬롯 (회복약 1칸) — `PF_UI_QuickSlot`

> [2026-12-06, DEC-160] UI 명세서 2단계로 배치·게이지 규칙이 바뀌었다. 현재 사실은 `HUD_Spec.md`가 우선한다.

- 상태: implemented (2026-11-23, DEC-094). 컴파일 Error 0, EditMode 717/717 PASS, 개발자 직접 Play + AI 2인 Play(호스트 관찰) PASS, 참가자 화면 NOT RUN
- 관련: DEC-011(R = 사용), DEC-023(공유 인벤토리), DEC-058(UI 배칭), `Inventory_Shared.md`, `UI_Batching.md` §11

## 1. 목적
발표용 HUD에 회복약 퀵슬롯 1칸을 화면 우측 하단에 둔다. 남은 수량을 보여 주고, 키·클릭으로 사용한다.

## 2. 요청서와 다른 점 (개발자 승인, 2026-11-23)
| 요청 | 실제 | 이유 |
|---|---|---|
| 슬롯에 단축키 "1" 표시, 기존 키가 없으면 1 | **R** 표시·R 사용 | 회복약 단축키 R이 이미 있다(DEC-011). 1은 무기 슬롯 1 |
| 쿨타임 오버레이 하위 Canvas | 만들지 않음 | 기존 물약 사용에 쿨타임이 없다 |
| 터치 사용 | 클릭만 (uGUI Button이라 터치도 같은 경로) | 빌드 대상에 모바일 없음 |

## 3. 구조 (구현된 사실)
- 프리팹 `Assets/Prefabs/UI/PF_UI_QuickSlot.prefab`, `LV_Game_Gyeongbokgung` 루트에 `QuickSlot` 인스턴스 1개 (`CombatHud` 다음 형제).
- 루트: Overlay Canvas(sortingOrder 4 — HUD 0 위, 보스바 5·인벤토리 10 아래), CanvasScaler 1920×1080 match 0.5, GraphicRaycaster, `QuickSlotView`.
  - `Slot` (앵커·피벗 우측 하단, (−48, 48), 104×104): `T_UI_Slot` 9-slice + Button. **Raycast Target이 켜진 유일한 그래픽**
    - `Icon`: `DA_Item_Potion.Icon` (인벤토리와 같은 스프라이트 에셋)
    - `KeyBadge` + `KeyLabel`: 키 글자는 `InputActionReference`(Player/UseItem)의 `Keyboard&Mouse` 바인딩에서 읽는다 → 지금 "R"
    - `CountCanvas` (하위 Canvas) / `CountLabel`: 수량
  - `CheatIndicator` (하위 Canvas, 기본 꺼짐): `T_UI_BrushTag` + "협동공격 모드 ON" (`Design/Gameplay/CoopDemoMode_Cheat.md`)
- 이미지 스프라이트는 전부 `SA_UI_Inventory` 안에 있다 (새 아틀라스 없음). 글꼴 `KR_Sans SDF` 1종.

## 4. 데이터 흐름
- 읽기: `InventoryAccess`(인벤토리 UI와 같은 접근 계층) → `GetSlotInfo(Item)`의 `Count`·`bCanUse`(보유 && 사용 가능 && 살아 있음).
- 갱신 시점(이벤트): `PartyInventory.Changed`(수량, 두 플레이어 공유라 동료가 써도 갱신), `NetworkPlayer.LocalStateChanged`(스폰·사망). 값이 바뀐 요소만 다시 쓴다(수량 글자·색·interactable).
- 예외: 숨겨진 동안(로컬 플레이어·인벤토리가 아직 스폰 전)만 매 프레임 준비 여부를 확인한다 — `PartyInventory`에 스폰 이벤트가 없어서다. 보이는 동안 `Update`는 바로 끝난다.
- 사용: 키 R = 기존 `NetworkPlayer.Update` → `RequestUseItem` 경로 그대로(변경 없음). 클릭 = `InventoryAccess.RequestUse` → 같은 `UseItemRpc`(호스트가 수량 차감·회복 40). 수량 0이면 Button 비활성 + 아이콘 어둡게.

## 5. 변경 파일
- `Assets/Scripts/Networking/Hud/QuickSlotView.cs` (새 파일)
- `Assets/Prefabs/UI/PF_UI_QuickSlot.prefab` (새 파일)
- `Assets/Scenes/LV_Game_Gyeongbokgung.unity` (인스턴스 1개 추가)
- `Assets/Tests/EditMode/QuickSlotTests.cs` (새 파일, 7개), `UiBatchingBenchmarkTests.cs` (측정 1개 추가)

## 6. 검증
| 항목 | 상태 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | PASS (716/716) |
| 아이콘 = DA_Item_Potion 아이콘·입력 액션·필수 참조 | PASS (`QuickSlotTests`) |
| Raycast Target = 슬롯 프레임만 | PASS |
| 수량 글자 = 하위 Canvas, 협동 표시 = 하위 Canvas·기본 꺼짐 | PASS |
| 스프라이트 전부 `SA_UI_Inventory`에 포함 (`SpriteAtlas.CanBindTo`) | PASS |
| 수량 0 → 어둡게·버튼 비활성, 3 → 복귀 | PASS |
| 편집 모드 렌더 (우측 하단·R·수량) | PASS (`Temp/UiBatching/QuickSlot*.png`) |
| Play: R 경로·클릭 사용 시 수량 감소가 슬롯·공유 인벤토리에 같게 반영 | PASS (§6.1, 호스트) |
| Play 2인: 참가자가 쓴 물약이 호스트 슬롯 수량에 반영 | PASS (§6.1) |
| Play 2인: 참가자 화면의 슬롯 표시 | NOT RUN (클론 에디터가 MCP에 연결되지 않음, 클론 로그 예외 없음) |
| 해상도 변경 시 우측 하단 고정 | NOT RUN (앵커 설정만 확인) |

### 6.1 2인 Play 확인 (2026-11-23, MPPM 2인, 개발자 "직접테스트했는데 혹시모르니까 ai가 멀티로 실행해주요" — AI 실행 1회)
`LV_DEV` 실행, Player 2를 껐다 켜서 최신 코드로 자동 참가(clients=2, 세션 시작). 참가자 사용은 호스트 수신 경로(`UseItemRpc`)를 직접 호출해 넣었다 — 참가자 입력은 원격 조종 불가.
| 항목 | 관찰 (호스트) | 판정 |
|---|---|---|
| 시작 시 물약 0개 | 슬롯 0, 사용 불가 | PASS |
| 호스트에서 4개 추가 | 같은 프레임에 슬롯 4·사용 가능 (이벤트 갱신) | PASS |
| 호스트 사용 (R 키와 같은 `RequestUseItem`) | 공유 4 → 3, 슬롯 3, HP 40 → 80 | PASS |
| 참가자 사용 (호스트 수신 경로) | 공유 3 → 2, 호스트 슬롯 2, 참가자 HP 40 → 80 | PASS |
| 슬롯 클릭 (`OnSlotClicked`) | 공유 2 → 1, 슬롯 1, HP 80 → 100(최대) | PASS |
| 0개 | 슬롯 0, 버튼 비활성, 아이콘 (0.35, 0.35, 0.35, 0.85), 사용 요청 거부 | PASS |
| 콘솔 Error (호스트) / 클론 로그 예외 | 0 / 없음 | PASS |

## 7. Play 체크리스트
1. 게임 시작 → 우측 하단에 물약 칸, 왼쪽 위 "R", 오른쪽 아래 수량(시작 5).
2. R → HP 회복·수량 −1. `I`로 인벤토리를 열어 같은 수량인지.
3. 인벤토리를 연 상태(커서 풀림)에서 슬롯 클릭 → 사용.
4. 0개 → 아이콘 어둡게, R·클릭 모두 반응 없음.
5. 2인: P2가 R → P1 슬롯 수량도 줄어든다.
6. Game View 해상도를 바꿔도 우측 하단에 붙어 있다.

## 8. 위험·참고
- 게임 중에는 커서가 잠겨 있어 클릭 사용은 커서가 풀렸을 때(인벤토리 열림·Esc)만 된다.
- 클릭 경로는 인벤토리 버튼과 같아 "공격 중 사용 금지"(`Combat.bCanSwapWeapon`)를 거치지 않는다. R 키는 거친다 (기존 동작).
- 인벤토리를 열면 인벤토리 Canvas(10)가 위에 그려지지만 슬롯은 숨기지 않는다.
- `LV_NetSpike`에는 배치하지 않았다.

## 변경 이력
- 2026-11-23 (DEC-094): 최초 구현.
