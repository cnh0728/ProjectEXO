---
id: DESIGN-UI-003
area: ui
type: design-rationale
status: implemented
owner: unassigned
related_code:
  - ProjectSettings/EditorSettings.asset
  - Assets/Art/UI/Atlases/SA_UI_Inventory.spriteatlasv2
  - Assets/Scripts/Networking/Hud/CombatHud.cs
  - Assets/Tests/EditMode/UiBatchingBenchmarkTests.cs
related_decisions: [DEC-058, DEC-039, DEC-021, DEC-052]
last_verified: 2026-11-11 (컴파일·EditMode 299/299·편집 모드 렌더 전후 비교·Play 1인 호스트)
read_when:
  - "UI 스프라이트(T_UI_*, T_Icon_*)를 추가하거나 새 UI 화면에 스프라이트를 쓸 때 — 어느 아틀라스에 넣을지"
  - "인벤토리·HUD의 드로우콜·배칭을 다시 재거나, 프리팹 계층·Canvas 구성을 바꿀 때"
  - "HUD에 보스 바·스킬 아이콘·퀵슬롯 등 스프라이트 UI를 추가할 때"
---

# UI 배칭 (Sprite Atlas · Canvas 분리)

## 1. 목적
인벤토리 UI와 전투 HUD의 드로우콜(UI 배치)을 줄인다. 화면 레이아웃·비주얼과 기존 스프라이트 참조는 바꾸지 않는다 (개발자 요청, 2026-11-11).

## 2. 변경 전 상태 (2026-11-11 조사)
- **Sprite Packer 꺼짐**: `EditorSettings.m_SpritePackerMode: 0`(Disabled). 아틀라스가 하나도 없었다.
- **인벤토리**(`PF_InventoryCanvas` + 슬롯·물약 행·장비 카드 프리팹): 텍스처 21장(9-slice 12장 + 아이콘 9장)이 전부 따로였다. 무압축 RGBA32, Bilinear, 밉맵 없음, 플랫폼 개별 설정 없음. Mask·RectMask2D 없음, 이미지 머티리얼은 모두 기본값, TMP 폰트 2종(KR_Sans·KR_Serif).
- **전투 HUD**(`CombatHud`, 런타임 생성): 에셋 스프라이트가 없다. 게이지·적 HP 바·이름표 배경은 스프라이트 없는 `Image`(기본 흰 텍스처)라 이미 한 배치로 묶이고, 조준 링은 `Sprite.Create` 런타임 텍스처다. 적 HP 바·동료 이름표는 매 프레임 위치가 바뀌어 HUD Canvas 전체를 다시 배칭시켰다.
- 인벤토리는 이미 HUD와 다른 Canvas(sortingOrder 10)이고, 패널은 SetActive로 켜고 끈다.

## 3. 채택한 설계 (DEC-058, 개발자 승인)
| # | 결정 | 대안과 기각 이유 |
|---|---|---|
| ① Packer 모드 | **Sprite Atlas V2 - Enabled** (에디터·빌드) | "Enabled For Builds"는 에디터에서 효과를 측정·확인할 수 없다 |
| ② 아틀라스 | `Assets/Art/UI/Atlases/SA_UI_Inventory.spriteatlasv2` 1장. 패킹 대상 = `Art/UI/Sprites`의 11장(아래 제외 1장) + `Art/UI/Icons` **폴더** | 아이콘 별도 아틀라스(`SA_UI_ItemIcons`)는 아이콘 위에 테두리가 겹쳐 그려져 칸마다 깊이 층이 늘어 배치 +1~3. 아이콘이 적은 지금은 이득이 없다 |
| ③ 제외 | `T_UI_InkWash`(2048×1152 전체 화면 먹 배경) | 넣으면 아틀라스가 2048×2048(무압축 16MB)로 커지는데 줄어드는 배치는 최대 1 |
| ④ 아틀라스 설정 | 무압축(RGBA32)·Bilinear·sRGB·밉맵 없음(원본과 동일), Allow Rotation 끔, Tight Packing 끔(uGUI Image는 사각 메시), Padding 4(Bilinear 번짐 방지), 최대 2048, Include in Build | 압축을 켜면 메모리는 줄지만 비주얼이 바뀐다 → 이번 범위 밖(§8 제안) |
| ⑤ HUD | 아틀라스 대상 없음. 적 HP 바·동료 이름표를 하위 Canvas **`WorldMarkers`** 하나로 분리 | 분리하지 않으면 배치는 2로 최소지만 바가 움직이는 매 프레임 HUD 전체(424 정점)가 다시 배칭된다. 바·이름표를 각각 Canvas로 두면 Canvas가 2개 늘어 배치가 더 는다 |
| ⑥ 프리팹 계층 | 자식 순서 재배치(텍스트·이미지 교차 제거)는 **하지 않음** | 겹친 부분의 그리는 순서가 바뀌어 비주얼이 달라질 수 있다. 아틀라스만으로 교차에 의한 끊김(10회)이 2회로 줄었다(§6) |

### 아이템 아이콘 분리 기준 (②의 재검토 조건)
- 현재: 아이템 아이콘 4장(128px) + UI 아이콘 5장(64px). `Icons` 폴더 단위로 패킹하므로 새 아이콘은 **코드·아틀라스 수정 없이** 폴더에 넣기만 하면 포함된다 (DEC-027).
- 분리 검토 시점: 아이콘이 약 100장 이상이 되어 아틀라스가 2048×2048 한 장을 넘기 시작할 때, 또는 HUD 퀵슬롯·전리품 알림처럼 **인벤토리를 열지 않은 화면**에서 아이콘을 쓰게 될 때(그 화면이 인벤토리 아틀라스 전체를 메모리에 올리게 되므로). 그때는 `SA_UI_ItemIcons`로 나누고 아이콘 위 테두리 층 때문에 배치가 늘어나는 만큼을 측정해 비교한다.

## 4. 책임·데이터 흐름
- 스프라이트 참조(프리팹의 `m_Sprite`, `DA_Item_*.Icon`)는 **원본 텍스처의 Sprite GUID 그대로**다. Packer가 켜져 있으면 런타임에 같은 Sprite가 아틀라스 텍스처를 쓴다. 참조·`.meta`·GUID 변경 없음.
- 9-slice 테두리(`spriteBorder`)는 원본 Sprite 값이 그대로 쓰인다(패킹 후 `Sprite.border` 동일 확인).
- `CombatHud.Build`: 루트 Canvas `CombatHudCanvas` 아래 순서 = Nickname → HealthGauge → StaminaGauge → PartnerNickname → PartnerGauge → **WorldMarkers(하위 Canvas: EnemyBars, PartnerNameplate)** → AimReticle. 그리는 순서는 분리 전(EnemyBars → PartnerNameplate가 게이지와 조준선 사이)과 같다.
- `WorldMarkers`는 루트를 꽉 채우는 stretch Rect(피벗 중앙, 오프셋 0)라 `EnemyHealthBarLayer`·`WorldNameplate`가 `ScreenPointToLocalPointInRectangle`에 넘기는 기준 Rect를 이것으로 바꿔도 좌표가 같다.
- `CombatHud.SetOnline`이 루트와 하위 Canvas의 `enabled`를 함께 맞춘다. (편집 모드 확인: 루트만 꺼도 하위가 루트로 승격되지 않음 — `isRootCanvas=false` — 그래도 명시적으로 함께 끈다.)

## 5. 변경 파일
| 파일 | 내용 |
|---|---|
| `ProjectSettings/EditorSettings.asset` | `m_SpritePackerMode: 0 → 5` 한 줄만 변경 (UVCS 기준 cs:37과 비교) |
| `Assets/Art/UI/Atlases/` (+ `.meta`), `SA_UI_Inventory.spriteatlasv2` (+ `.meta`) | 새 폴더·아틀라스 |
| `Assets/Scripts/Networking/Hud/CombatHud.cs:78` | 하위 Canvas 필드 `WorldMarkerCanvas` |
| `Assets/Scripts/Networking/Hud/CombatHud.cs:117` | `EnsureBuilt` 재생성 조건에 하위 Canvas 포함 |
| `Assets/Scripts/Networking/Hud/CombatHud.cs:157` | `Build`: `WorldMarkers` 하위 Canvas 생성, 적 HP 바·이름표를 그 아래로 |
| `Assets/Scripts/Networking/Hud/CombatHud.cs:206` | `SetOnline`: 하위 Canvas도 함께 켜고 끔 |
| `Assets/Tests/EditMode/UiBatchingBenchmarkTests.cs` (+ `.meta`) | 측정 도구 (`[Category("Benchmark")]`, 2개 테스트) |
| `Docs/AI/Decisions/UI/DEC-058.md`, `Docs/AI/DECISIONS.md`, `Docs/AI/NAMING_CONVENTION.md`(`SA_` 접두사), `Docs/AI/INDEX.md`, `Docs/AI/Design/UI/Combat_HUD.md`, `Docs/AI/Design/Gameplay/Inventory_Shared.md` | 기록 |

프리팹·씬·스프라이트 임포트 설정은 바꾸지 않았다.

## 6. 측정 (DEC-039 전·후 비교)
**방법:** `UiBatchingBenchmarkTests`. 대상 Canvas를 Screen Space - Camera로 바꿔 1920×1080 RenderTexture에 렌더하고, 에디터 Profiler UI 모듈 데이터(`ProfilerProperty.GetUISystemProfilerInfo`)에서 그 Canvas(하위 포함)의 배치 수·끊긴 이유를 읽는다. 카메라 클리어·월드 렌더는 세지 않는다. Frame Debugger와 Game View 통계(`UnityStats`)는 편집 모드에서 이 Canvas만 따로 잡지 못해 쓰지 않았다.

**조건:** 에디터 6000.3.27f1, 편집 모드, `LV_DEV_Gyeongbokgung` 열린 상태.
- 인벤토리: 연 상태, 물약 1행(3/5), 장비 카드 2장(쌍검 장착·선택, 활 자물쇠), 획득 칸 10칸(앞 2칸 아이템), 아이템 정보 탭
- HUD: 적 HP 바 4개 + 동료 이름표가 60프레임 동안 매 프레임 이동

| 항목 | 단위 | 전 (Packer Disabled, 분리 없음) | 후 (V2 + SA_UI_Inventory + WorldMarkers) | 차이 |
|---|---|---|---|---|
| 인벤토리 UI 배치 | 배치/프레임 | **25** (텍스처 변경 14, 머티리얼 변경 10) | **4** (텍스처 변경 1 = 먹 배경, 머티리얼 변경 2 = TMP 폰트 2종) | **−21 (−84%)** |
| 인벤토리 정점 | 개 | 1224 | 1224 | 0 |
| HUD UI 배치 | 배치/프레임 | 2 (Canvas 1) | 4 (Canvas 2: 루트 2 + WorldMarkers 2) | +2 (예상대로) |
| 바·이름표가 움직일 때 다시 배칭되는 Canvas 정점 | 개 | 424 (HUD 전체) | 68 (WorldMarkers만) | −356 (uGUI는 바뀐 Canvas만 다시 배칭한다는 동작에 따른 추론, 직접 계측 아님) |
| 메인 스레드 `Canvas.BuildBatch` 평균 | ms/프레임 | 0.0632 | 0.0425, 0.0398 (2회) | 판단 불가 — 아틀라스만 적용하고 HUD 코드는 그대로였던 대조 측정이 0.0366으로, 노이즈가 차이보다 크다. 편집 모드 값이고 씬의 다른 Canvas도 포함된다 |
| `SA_UI_Inventory` 텍스처 | — | (원본 20장 개별, 합계 약 1.5MB 무압축) | 1024×512 RGBA32 1장 = 2MB | 아틀라스 빈 공간만큼 메모리 소폭 증가(추정) |

**비주얼:** 같은 조건의 렌더 PNG(`Temp/UiBatching/`, 버전 관리 밖)를 픽셀 비교했다.
- 인벤토리: 1920×1080 중 611픽셀이 **최대 2/255** 차이(차이 > 8인 픽셀 0). 아틀라스 UV 보간 반올림 수준으로 눈으로는 구별되지 않는다.
- HUD: 차이 0픽셀.

**검증 상태**
| 항목 | 상태 |
|---|---|
| 컴파일 Error | PASS (0) |
| EditMode 전체 | PASS (299/299, 새 벤치마크 2개 포함) |
| 편집 모드 렌더 비주얼 비교 | PASS (위) |
| 씬 dirty·임시 오브젝트 잔여 | PASS (dirty 없음, 잔여 0, Profiler 설정 원복) |
| Play 1인 호스트: HUD 표시·적 HP 바 위치·온라인 전환, 인벤토리 열기·아틀라스 사용 | PASS (§6.1, 개발자 승인 "AI가 1인 실행", 1회 진입) |
| Play 2인: 동료 이름표가 `WorldMarkers` 아래에서 따라가는지 | NOT RUN |
| Play Mode Profiler로 `Canvas.BuildBatch` 실측 | NOT RUN |
| 빌드에서 아틀라스 포함 확인 | NOT RUN |

### 6.1 Play 1인 호스트 확인 (2026-11-11, 개발자 승인 "AI가 1인 실행", 1회 진입)
씬 `LV_DEV_Gyeongbokgung`(+ 아트 씬), `/combat-smoke`의 `00_host_start_solo` 절차로 Direct 호스트 시작(clients=1).
| 항목 | 근거 | 판정 |
|---|---|---|
| `WorldMarkers`가 루트 HUD 아래 하위 Canvas로 켜짐 | `root.enabled=True wm.enabled=True wm.isRootCanvas=False parent=CombatHudCanvas` | PASS |
| 적 HP 바 위치 = 루트 Canvas 기준 투영 위치 | 적 1, 활성 바 1, 기대 로컬 좌표 (0, 124.44)와 바 위치 거리 **0.00** | PASS |
| HUD 화면 | Game View 캡처: 좌상단 HP·기력, 적 머리 위 HP 바 정상 | PASS |
| HUD 배치 (Play Profiler UI) | `CombatHudCanvas` 2 + `WorldMarkers` 1 = **3** (1인이라 이름표 숨김 → 하위 Canvas는 이미지 1배치) | 기록 |
| 인벤토리 열기·아틀라스 사용 | 켜진 Image 34개 중 33개가 `sactx-0-1024x512-Uncompressed-SA_UI_Inventory` 텍스처, 1개는 `T_UI_InkWash`(제외 의도대로) | PASS |
| 인벤토리 화면 | 캡처: 9-slice 테두리·아이콘·탭·버튼 깨짐·번짐 없음 | PASS |
| 인벤토리 배치 (Play Profiler UI, 실제 데이터) | **6** (편집 모드 예시는 4). 상세 패널이 채워져(아이템 이름·종류 태그·설명·하트 줄) 글자 위 이미지 층이 2개 더 생긴다. 변경 전 Play 값은 재지 않았다 | 기록 |
| 세션 나가기 → HUD 꺼짐 | `listening=False root.enabled=False wm.enabled=False activeBars=0` | PASS |
| 콘솔 Error / 씬 dirty | 0 / 없음, Play 종료·Profiler 원복 | PASS |

관찰(기존 동작, 이번 변경과 무관): 인벤토리를 열어도 HUD(sortingOrder 0)가 아래에 비쳐 적 HP 바가 패널 위쪽에 희미하게 보이고, IMGUI 디버그 HUD(`CombatDebugHud`, 우상단)가 P2 칩을 가린다.

## 7. 개발자 테스트 체크리스트 (Play)
1. ~~1인 호스트 HUD·적 바·인벤토리~~ — §6.1에서 PASS. 남은 항목은 적에게 다가가고 멀어질 때 바가 따라가는 움직임을 눈으로 보는 것.
2. 2인(MPPM)으로 동료 머리 위 이름표가 보이고 따라가는가.
3. 세션을 나가면 HUD 전체(적 바·이름표 포함)가 사라지고, 다시 들어오면 나타나는가.
4. `I`로 인벤토리를 열어 슬롯·카드·탭·버튼·아이콘의 9-slice 테두리가 깨지거나 가장자리에 다른 스프라이트가 번져 보이지 않는가.
5. (선택) Window > Analysis > Profiler의 UI Details 모듈에서 인벤토리 Canvas 배치 수가 약 4인지.

## 8. 불변 조건·알려진 위험·제안
- **새 UI 스프라이트**: 인벤토리에서 쓰는 9-slice는 `Art/UI/Sprites`에 넣은 뒤 `SA_UI_Inventory`의 Objects for Packing에 **직접 추가**해야 한다(이 폴더는 InkWash 제외 때문에 파일 단위로 등록됨). `Art/UI/Icons`는 폴더 단위라 자동 포함.
- **다른 화면 전용 스프라이트**(메인 메뉴·로딩·HUD 아트)는 `SA_UI_Inventory`에 넣지 않는다. 화면별 아틀라스(`SA_UI_HUD`, `SA_UI_Menu` 등)를 따로 만든다 — 함께 그려지지 않는 것을 묶으면 쓰지 않는 텍스처까지 메모리에 올라간다.
- **HUD에 스프라이트를 추가할 때**: 스프라이트 없는 `Image`(흰 텍스처)와 아틀라스 스프라이트를 섞으면 텍스처가 달라 배치가 끊긴다. 그때 `SA_UI_HUD`에 흰색 4×4 스프라이트를 넣고 게이지 배경도 그것을 쓰게 하면 한 배치로 묶인다(제안, 미구현).
- **Packer 모드는 팀 전원에게 적용**된다. 아틀라스 패킹 때문에 첫 임포트·스프라이트 변경 후 에디터 재패킹 시간이 조금 늘 수 있다.
- **압축 제안(미구현)**: 아틀라스는 원본과 같은 무압축이다. Standalone에서 BC7 등으로 압축하면 2MB → 약 0.5MB가 되지만 비주얼이 미세하게 바뀌므로 아트 확인 후 결정한다.
- 콘솔 Warning "Ellipsis 문자 없음"(KR_Sans·KR_Serif)은 이 작업 이전부터 있던 것이다 (`Inventory_Shared.md` §21.4 관찰 3).
- `Temp/UiBatching/` 측정 이미지는 Temp라 버전 관리 대상이 아니다. 벤치마크를 다시 실행하면 덮어쓴다(`before/` 폴더만 이번 작업의 변경 전 사본).

## 9. 명식 입력·결과 창 (LV_MainMenu `SajuPanel`, 2026-11-11, DEC-059)
명식 창을 시안 톤으로 다시 만들면서 배칭을 정리했다 (개발자 지시 "스프라이트 아틀라스 등을 이용해서 최적화"). 새 아틀라스는 만들지 않았다 — 쓴 스프라이트가 전부 `SA_UI_Inventory`에 이미 들어 있다.

**적용한 것**
| # | 내용 | 이유 |
|---|---|---|
| ① | 이미지를 전부 `SA_UI_Inventory`의 스프라이트로 (`T_UI_PanelMain`·`T_UI_Slot`·`T_UI_BrushButton`·`T_UI_BrushTag`·`T_UI_Divider`) | 스프라이트 없는 `Image`(흰 텍스처)·uGUI 기본 스프라이트(버튼·드롭다운 배경·화살표)가 섞이면 텍스처가 달라 배치가 끊긴다 (§8) |
| ② | 드롭다운 화살표 이미지를 글자(▼)로 교체 | 화살표는 uGUI 내장 스프라이트라 아틀라스에 넣을 수 없다 |
| ③ | 글꼴을 `KR_Serif` 하나로 | 폰트가 두 종이면 머티리얼이 둘이라 배치가 하나 더 생긴다 |
| ④ | `Outline` 컴포넌트 제거 (테두리는 9-slice 스프라이트가 가진 것을 쓴다) | Outline은 그래픽의 정점을 5배로 만든다 |
| ⑤ | 화면 바탕도 아틀라스 스프라이트(`T_UI_PanelMain` 9-slice) | 전체 화면 `T_UI_InkWash`를 쓰면 아틀라스 밖 텍스처라 배치 +1 (§3 ③) |

**측정 (DEC-039)** — 방법: `UiBatchingBenchmarkTests.SajuPanel_InputAndResultPages_ReportBatchCount` (§6과 같은 Profiler UI 방식). 조건: 에디터 6000.3.27f1, 편집 모드, 1920×1080, Packer `SpriteAtlasV2`, 결과 창 내용은 기획안 4-7 명식(본명 표시). 전 = cs:39에 체크인된 첫 구현(단색 판 + Outline + uGUI 기본 컨트롤 + KR_Sans), 후 = 재구성.

| 항목 | 단위 | 전 | 후 | 차이 |
|---|---|---|---|---|
| 입력 창 배치 | 배치/프레임 | **5** (텍스처 변경 1, 머티리얼 변경 3) | **2** (머티리얼 변경 1 = 이미지 → 글자) | −3 (−60%) |
| 입력 창 정점 | 개 | 1312 | 616 | −696 (−53%) |
| 결과 창 배치 | 배치/프레임 | **3** (텍스처 변경 1, 머티리얼 변경 1) | **2** | −1 (−33%) |
| 결과 창 정점 | 개 | 2012 | 1476 | −536 (−27%) |
| 텍스처 | — | 흰 텍스처 + uGUI 내장 스프라이트 + KR_Sans 아틀라스 | `SA_UI_Inventory` 1장 + KR_Serif 아틀라스 | 메인 화면에서 인벤토리 아틀라스(1024×512, 2MB)를 올리게 됨 (게임에 들어가면 어차피 쓰는 텍스처) |
| CPU 시간(`Canvas.BuildBatch` 등) | ms | NOT RUN | NOT RUN | 정적인 화면이라 재지 않았다 |

- **[같은 날 추가]** 결과 창에서 배율 목록을 뺀 뒤(`Game_Flow.md` §2.5): 결과 창 2 배치·**956** 정점, 입력 창 2 배치·616 정점. 화면 내용이 줄어든 것이라 최적화 효과로 세지 않는다.
- **[같은 날 추가] 오행 분포 레이더 차트를 넣은 뒤(`Game_Flow.md` §2.8):** 결과 창 **2 배치 유지**·1494 정점. 차트(`RadarChartGraphic`)는 메시 하나에 정점 색으로 그리고, 텍스처는 아틀라스 안의 불투명한 한 점(`T_UI_GaugeCell` 가운데)만 쓴다 — 기본 흰 텍스처를 썼다면 아틀라스 이미지와 텍스처가 달라 배치가 늘었을 것이다(그 조합은 재지 않음, §8의 규칙에 따른 추론).
- **해석:** 원래 화면도 배치가 3~5로 적어서 절대적인 이득은 작다. 의미는 "아트를 입혀도 배치가 늘지 않았다"는 것 — 같은 화면을 스프라이트 없는 판 위에 아틀라스 스프라이트를 섞어 만들었다면 배치가 오히려 늘었을 것이다(추론, 그 조합은 재지 않음).
- **측정 범위 밖:** 드롭다운을 펼친 상태(스크롤 마스크·uGUI 내장 스프라이트 때문에 배치가 늘어난다, 열려 있는 동안만), 페이드 중(CanvasGroup alpha는 배치 수에 영향 없음 — 추론), Play 모드 값.
- **§8 규칙과의 관계:** "다른 화면 전용 스프라이트는 `SA_UI_Inventory`에 넣지 않는다"는 그대로다 — 이번에는 새 스프라이트를 넣지 않고 **이미 있는 것을 다시 썼다.** 메인 메뉴 전용 아트(한지 배경·낙관 등)가 생기면 그때 `SA_UI_Menu`를 따로 만들고, 그 화면이 쓰는 공용 스프라이트를 어느 쪽에 둘지 다시 정한다.

## 10. 보스 체력바 (`PF_UI_BossHealthBar`, 2026-11-22, DEC-091)
- 전용 Overlay Canvas + 전용 아틀라스 `SA_UI_BossBar`(2048×256). 측정 테스트 `BossHealthBar_VisibleAfterHit_ReportsBatchCountAndIdleState`로 **배치 2(이미지 1 + 이름 TMP 1), 정점 40**. 전·후 표와 판단 근거는 `Design/UI/Boss_HealthBar.md` §8.
- `SA_UI_Inventory`와 합치지 않는다 — Canvas가 달라 배치가 줄지 않고 메모리만 함께 올라간다.

## 11. 퀵슬롯 (`PF_UI_QuickSlot`, 2026-11-23, DEC-094)
전용 Overlay Canvas, 스프라이트는 전부 `SA_UI_Inventory` 재사용(새 아틀라스 없음), 수량 글자·협동공격 표시는 하위 Canvas. 측정 `QuickSlot_CountShownWithAndWithoutCheatIndicator_ReportsBatchCount` (§6과 같은 Profiler UI 방식, 에디터 6000.3.27f1, 편집 모드, 1920×1080, 수량 3). Frame Debugger는 편집 모드에서 Canvas 하나만 잡지 못해 쓰지 않았다(§6).

| 항목 | 단위 | 전 (퀵슬롯 없음) | 후 | 차이 |
|---|---|---|---|---|
| 게임 화면 UI 배치 (전투 HUD + 보스 체력바 + 퀵슬롯) | 배치/프레임 | 6 (HUD 4 + 보스바 2) | 9 (+ 퀵슬롯 3) | +3 |
| 같은 조건, 협동공격 표시 ON | 배치/프레임 | — | 11 (+ 퀵슬롯 5) | +5 (발표 치트 켰을 때만) |
| 퀵슬롯 정점 | 개 | — | 72 (표시 ON 144) | — |
| 수량이 바뀔 때 다시 배칭되는 정점 | 개 | — | 8 (`CountCanvas`만) | 하위 Canvas가 없었다면 72 (uGUI 동작에 따른 추론, 직접 계측 아님) |

- 퀵슬롯 3 배치 = 루트(이미지 3장 1 + 키 글자 1) + `CountCanvas` 글자 1. 이미지 3장은 같은 아틀라스라 1 배치로 묶였다(끊긴 이유에 텍스처 변경 없음).
- 이것은 최소화한 추가이지 최적화(감소)가 아니다. 더 줄이려면 하위 Canvas를 없애야 하는데(−1), 그러면 수량이 바뀔 때마다 루트 Canvas 전체가 다시 배칭된다 — 수량은 드물게 바뀌므로 어느 쪽이든 체감 차이는 작다.
- Play Frame Debugger 실측: NOT RUN.

## 변경 이력
- 2026-12-09: 적 HP 바가 막대마다 World Space Canvas로 바뀌어 `WorldMarkers` 아래 `EnemyBars`가 없어졌다(`Combat_HUD.md`). 적 바는 적 수만큼 Canvas·배치가 생긴다(측정 NOT RUN). HUD 측정 테스트는 `CombatHud_WithMovingNameplate_ReportsBatchCountAndBuildTime`(이름표만 이동)으로 바꿨다. 아래 §의 적 바 수치는 변경 전 기록이다.
- 2026-11-23 (DEC-094): §11 퀵슬롯 측정 추가. 게임 화면 UI 6 → 9 배치(협동 표시 ON 11). EditMode 716/716 PASS.
- 2026-11-22 (DEC-091): §10 보스 체력바 측정 추가, 측정 파일의 주석 제거(DEC-077). EditMode 681/681 PASS.
- 2026-11-11 (DEC-059): §9 명식 창 배칭. 입력 5→2 배치·1312→616 정점, 결과 3→2 배치·2012→1476 정점. 새 아틀라스 없음(`SA_UI_Inventory` 재사용). EditMode 311/311 PASS, Play NOT RUN.
- 2026-11-11 (DEC-058): 최초 작성. Sprite Packer V2 켜기, `SA_UI_Inventory`, HUD `WorldMarkers` 하위 Canvas, 측정 도구. 인벤토리 25→4 배치, HUD 2→4 배치, 비주얼 동일. 컴파일 Error 0, EditMode 299/299 PASS. 같은 날 Play 1인 호스트 PASS(§6.1, 실제 데이터 인벤토리 6 배치·HUD 3 배치), 2인 NOT RUN.
