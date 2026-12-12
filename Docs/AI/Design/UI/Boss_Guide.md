---
id: DESIGN-UI-BOSS-GUIDE
area: ui
type: design-rationale
status: in-progress
related_code:
  - Assets/Scripts/Combat/Data/BossGuideData.cs
  - Assets/Scripts/Combat/Data/TutorialQuestData.cs
  - Assets/Scripts/Networking/Hud/BossGuideWindow.cs
  - Assets/Scripts/Networking/Hud/TutorialQuestHud.Modal.cs
related_decisions: [DEC-197, DEC-145]
last_verified: 2026-12-13
read_when:
  - "보스 안내 문구·그림·장 수를 바꾸거나 새 보스 안내를 추가할 때"
  - "보스 안내가 뜨는 자리나 넘기기 조작을 바꿀 때"
---

# 보스 안내 창 (DEC-197)

## 1. 목적
보스를 처음 만나기 전에 그 보스의 규칙과 대응법을 카테고리별로 한 장씩 보여 준다. 이전에는 미니보스 1 앞에서 다섯 줄을 한 화면에 번호로 나열했다(`Tutorial_Quest.md` TUT06).

## 2. 데이터
- 보스 하나 = `Assets/Data/UI/DA_BossGuide_<보스>.asset`: `Boss`(적 데이터 직접 참조), `Area`(뜨는 영역), `Title`, `Pages`(카테고리·그림·본문).
- `DA_TutorialQuests.BossGuides`에 등록한다. 창 모양·키·공통 문구는 같은 에셋의 `Modal*` 값이다.
- **새 보스 추가:** 안내 에셋을 만들고, `ETutorialArea`에 영역 값을 하나 더하고, 게임 씬 `TutorialAreas` 아래에 `TutorialArea`를 놓고, `BossGuides`에 넣는다.

| 보스 | 장 | 영역 (씬 오브젝트, 크기 m) |
|---|---|---|
| 꽃자리 여령 | 협동 연계 / 태세와 약점 / 꽃자리 / 공격 대응 | `Tutorial_G02` (−67, 2, 108), 3×6×10 |
| 상모 화랭이 | 상모 / 소고 / 거세지는 장단 | `Guide_MiniBoss02` (−88, 3, 239), 6×8×28 |
| 국무 | 부채와 방울 / 불꽃 나비 / 넋 소환 | `Guide_FinalBoss` (−20, 5.5, 241), 8×6×14 |

본문은 보스 데이터와 맞아야 한다(약점 주기 20초, 페이즈 전환 60%, 공격별 막기·튕기기 가능 여부). 보스 데이터를 바꾸면 문구도 확인한다. 2026-12-13 cs:160(체력·공격 간격·태세 배율 조정) 뒤에도 맞는 것을 확인했다.

## 3. 동작
- 내 플레이어가 영역에 들어왔고, 같은 데이터를 쓰는 적이 씬에 살아 있으면(`NetworkEnemy.Registry`) 띄운다.
- 인벤토리·메뉴·컷씬·쓰러짐이 끝날 때까지 기다린다. 열린 뒤 컷씬이나 쓰러짐이 오면 숨겼다가 보던 장으로 돌아온다.
- 열린 동안 `LocalUiFocus.bModalOpen`이 이동·전투·Tab·Esc를 막고 커서를 푼다. 게임은 멈추지 않는다.
- 버튼은 EventSystem 선택을 끈다. 클릭한 버튼이 선택된 채 Enter를 누르면 두 장이 한 번에 넘어가기 때문이다.
- 창 크기와 버튼 자리는 장이 바뀌어도 움직이지 않는다(본문 칸 높이 고정).
- 네트워크 메시지는 없다. 이미 동기화된 적 상태만 읽는다.

## 4. 변경 파일
코드는 위 `related_code`와 `ETutorialArea.cs`(값 5·6), `TutorialQuestHud.cs`(호출 이름 2곳). 데이터 `DA_BossGuide_*` 3개와 `DA_TutorialQuests`. 씬 `LV_Game_Gyeongbokgung`에 영역 2개 추가. 검사 `BossGuideTests`·`TutorialTextFitTests`(신규), `TutorialQuestTests`(옛 필드 검사 교체).

## 5. 아트
| 에셋 | 상태 |
|---|---|
| `T_UI_GuideWindow`·`T_UI_GuideTag`·`T_UI_GuideFrame`·`T_UI_GuideArrow` | VARCO 생성 (`AI_Asset_Sources.md`) |
| 설명 그림 10장 `T_UI_GuideShot_<보스>_<번호>` | 개발자가 후보 45장에서 선택(여령 A·A·B·B, 화랭이 B·A·D, 국무 D·D·A). 12-13 1인 Play 화면을 16:9로 잘라 1024×576, 밉맵 없음, BC7. 화랭이(감마 1.35)·국무(1.3)는 원래 화면보다 밝게 보정. 여령 1의 동료 표식은 값을 넣어 띄운 장면 |
| 글꼴 (12-13, 개발자 B안 선택) | 제목·머리띠·버튼 = 덕온공주체(`KR_Deogon SDF`, 58·36·38), 설명 = 본명조 굵게(`KR_Serif SDF`, 24). 이전에는 전부 `KR_Sans SDF`였는데 가변 글꼴이 가장 가는 굵기(Thin)로 들어가 글자가 가늘었다. 덕온공주체는 작은 크기에서 "세"가 "게"처럼 보여 설명 글에는 쓰지 않는다. 글꼴은 씬 `TutorialQuestHud`의 `TitleFont`·`BodyFont`, 크기·굵기(`bBoldBody`)는 `DA_TutorialQuests`. 튜토리얼 왼쪽 창·말풍선도 같은 조합 |

텍스처는 안내 창이 열릴 때만 그리므로 공용 아틀라스에 넣지 않았다.

## 6. 검증 (2026-12-13)
| 항목 | 결과 | 근거 |
|---|---|---|
| 컴파일 | PASS | 콘솔 Error 0 |
| 새 검사 `BossGuideTests` | PASS | 3/3. 12-13 장마다 그림 연결·16:9 검사 추가 후 `TutorialQuestTests`와 함께 16/16 |
| EditMode 전체 | FAIL 4 / 1322 | 이번 변경과 무관: `CameraOcclusionFadeTests`·`MiniBoss02DataTests`·`MobRulesTests`(12-11부터), `BossRulesTests.MiniBoss01Data_MatchesDesignNumbers`(cs:160에서 체력 10000 → 7000) |
| 창 배치 | PASS (세 보스) | 12-13 1인 Play 1920×1080 화면에서 확인 |
| 1인 Play — 미니보스 1 | PASS | 구역 진입 시 표시, A·D·→·Space 넘김, 첫 장 A·마지막 장 D 멈춤, Esc로 안 닫힘, 마지막 장 "확인"으로 닫힘(버튼 이벤트 호출, 마우스 클릭 아님), 같은 Play에서 다시 지나도 안 뜸 |
| 1인 Play — 미니보스 2·최종보스 | PASS | 12-13 두 번째 Play: 구역 진입 시 표시, "다음"·"확인"으로 끝까지 넘기고 닫힘(버튼 이벤트 호출). 콘솔 Error 0 |
| 설명 그림 연결 | PASS | 10장 모두 연결. 그림이 들어간 창의 실제 화면은 개발자 Play 확인(2026-12-13, "다 확인했엉") |
| 글자 넘침 `TutorialTextFitTests` | PASS | 4/4. 왼쪽 창·말풍선 전 단계(주스킬 안내 포함), 안내 창 10장을 실제 코드로 만들어 글자 범위를 잼. 화면 확인은 Play NOT RUN |
| 문구와 실제 화면 | 고침 | 미니보스 1: 태세 게이지 "체력 위" → "체력 아래", 12-09에 끈 붉은 고리(`38_Telegraph_GroundRing.md` §3-8) 설명 → "몸을 낮추거나 뒤집으며 달려들면 돌진" |
| 2인 Play | NOT RUN | 아래 목록 |

**Play 체크리스트**
1. G02, G04 뒤, 근정전 문 앞에서 각각 그 보스의 안내가 한 번 뜬다. 다시 지나도, 전멸 뒤에도 뜨지 않는다.
2. A/D·방향키·화살표 클릭으로 앞뒤로 넘어가고, 첫 장의 왼쪽과 마지막 장의 오른쪽 화살표는 흐리고 눌리지 않는다.
3. 마지막 장에서만 "확인"이 보이고 닫힌다. 화살표를 클릭한 뒤 Enter를 눌러도 한 장만 넘어간다.
4. 열린 동안 이동·공격·Tab·Esc가 먹지 않고, 닫는 키로 회피·공격이 나가지 않는다.
5. 이어하기: 살아 있는 보스의 안내는 뜨고, 잡은 보스의 안내는 뜨지 않는다.
6. 2인: 각자 따로 뜨고 따로 닫는다.

## 7. 위험·한계
- 미니보스 1은 읽는 동안 동료가 먼저 전투를 시작할 수 있다(기존과 같음).
- 체크포인트 4는 `Guide_MiniBoss02` 안에 있어, 그곳에서 이어하면 시작하자마자 안내가 뜬다.
