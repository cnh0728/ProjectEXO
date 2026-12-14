---
id: DESIGN-UI-TUTORIAL
area: ui
type: design-rationale
status: in-progress
related_code:
  - Assets/Scripts/Combat/Core/ETutorialCondition.cs
  - Assets/Scripts/Combat/Core/ETutorialArea.cs
  - Assets/Scripts/Combat/Core/TutorialQuestTracker.cs
  - Assets/Scripts/Combat/Data/TutorialQuestData.cs
  - Assets/Scripts/Networking/Hud/TutorialQuestHud.cs
  - Assets/Scripts/Networking/Hud/TutorialPanel.cs
  - Assets/Scripts/Networking/Hud/TutorialArea.cs
  - Assets/Scripts/Networking/Hud/TutorialQuestHud.Combat.cs
  - Assets/Scripts/Networking/Hud/TutorialMobDirector.cs
  - Assets/Scripts/Networking/NetworkEnemy.Tutorial.cs
  - Assets/Scripts/Networking/NetworkPlayer.Tutorial.cs
  - Assets/Scripts/Gameplay/Enemy/EnemyBrain.Scripted.cs
  - Assets/Scripts/Gameplay/Player/PlayerCombatController.Assist.cs
  - Assets/Scripts/Networking/Hud/TutorialQuestHud.Revive.cs
related_decisions: [DEC-143, DEC-145, DEC-172, DEC-177, DEC-197, DEC-214, DEC-222]
last_verified: 2026-12-04
read_when:
  - "튜토리얼 단계·문구·순서를 바꾸거나 새 조건을 추가할 때"
  - "튜토리얼 창 모양·완료 표시·소리를 바꿀 때"
  - "G01·G02 영역, 튜토리얼 엄폐물·금군 배치를 바꿀 때"
---

# 튜토리얼 (DEC-145, 기획: 튜토리얼 기획안 2026-12-04)

## 1. 목적
스폰 장소(Z01 시작 지점)에서 바로 시작해, 두 사람이 스폰 앞 엄폐물에서 각자(DEC-172, 2026-12-09. 그 전에는 G01을 지난 뒤 Z02 남쪽) 은신, 방울 유인, 전투 스킬과 특수 공격, 인벤토리를 한 번씩 해 본다. G02(유화문)를 처음 지날 때 보스 전 모달로 태세와 연계를 설명한다. 기획 원문은 Notion "튜토리얼 기획안"이다. 이 문서는 구현만 적는다.

## 2. 기존 동작 (DEC-143, 대체됨)
Z01(스폰 구역)에서 오른쪽 카드로 15단계를 진행했다. Z01에 연습 금군 6마리가 있었다. DEC-145로 카드, Z01 단계, 연습 금군을 모두 지웠다. 트래커(`TutorialQuestTracker`), 데이터 에셋(`DA_TutorialQuests`), 이벤트 구독 방식은 그대로 쓴다. 시작 지점(광화문 앞 (−1.25, 0.4, −42))과 Z01 물약 2개는 그대로 남아 있다.

## 3. 진행 단계 (구현 순서)
| 단계 | 내용 | 상태 |
|---|---|---|
| A | 뼈대(왼쪽 창, 그룹·점 진행도, 시작/취소/건너뛰기), TUT01 몸 숨기기, TUT02 방울 유인, Z01 금군 제거, 인벤토리 Tab | 구현 |
| TUT00 | 맨 앞 "상태 확인": 체력(주머니 끈, 시범) → 기력(노란 원, 회피해 보기) (DEC-202) | 구현, Play 1인 PASS (2026-12-12: 시작 즉시 표시, 끈 1.0→0.5→1.0, 체력 100 유지, 5.0초에 다음, 회피로 기력 완료, 몸 숨기기로 이어짐), 2인 NOT RUN |
| B | 튜토리얼 금군(고정 행동, 피해 0, HP 10% 하한, 담당자 반응), TUT03 다섯 요소, 판정 완화, 실패 5회, 활 자동 장착, 동료 대기, 확정 드롭 | 구현, 1인 Play 일부 PASS |
| C | TUT04 인벤토리(줍기, 열기, 장착, 무기 교체, 인벤토리 안 말풍선) | 구현, 1인 Play PASS (처치 단계부터) |
| TUT05 | ESC 메뉴·스테이터스 화면을 새로 만들고 TUT05 사주 확인 4요소 (2026-12-06 진행 결정: 동료 기력 숨김, 설정 비활성, 게임 종료 = 메인 메뉴로). 메뉴·스테이터스는 `Game_Menu.md` | 구현, 1인 Play PASS, 2인 NOT RUN |
| D | TUT06 보스 전 모달, 보스전 첫 연계 한 줄 안내 (2026-12-06 결정: 모달 문구 "체력 위에", 모달 중 Esc 무시, F1은 모달을 건너뛰지 않음) | 구현, 1인 Play PASS, 2인 NOT RUN |

## 4. 구조
```
TutorialQuestHud (LV_Game 루트, AudioSource 동반)
 ├ TutorialQuestTracker (Core) — 단계 순서·완료 판정. 그룹은 데이터의 Groups를 평탄화해 TryLocate로 (그룹, 그룹 안 번호)를 구한다
 ├ TutorialPanel (코드 생성 uGUI) — 왼쪽 창: 단계 이름 / 진행도 점 / 키 상자 / 안내 문구 / 완료 체크
 ├ TutorialBubble (코드 생성 uGUI, 자체 캔버스 정렬 11) — 인벤토리·ESC 메뉴가 열린 동안의 말풍선 + 가리키는 칸 노란 테두리 (놓는 법: 아래/위, 오른쪽, 화면 아래 가운데)
 ├ TutorialArea (씬 오브젝트, 충돌체 없음) — G01·G02 통과 영역, 플레이어별 엄폐물 뒤 영역 + 바닥 표시 + 담당 튜토리얼 금군 참조
 └ 이벤트 (내 플레이어만): CrouchChanged, BellRung, AttackHit, IncomingAttackJudged, LocalItemPickedUp
```
- **시작:** 내 플레이어가 `StartArea`(GateG01 종류, 오브젝트 `Tutorial_G01`) 영역에 들어가면 첫 안내를 띄운다. DEC-172부터 이 영역이 시작 지점을 감싸므로 스폰하자마자 시작한다. 활성 체크포인트가 `MaxStartCheckpointIndex`(0)보다 크면 튜토리얼을 띄우지 않는다.
- **취소:** `CancelArea`(G02) 영역에 들어가면 남은 안내를 완료 처리하고 창을 닫는다(기획 3-3).
- **건너뛰기:** 안내가 떠 있을 때 `SkipBinding`(F1)을 `SkipHoldSeconds`(1초) 누르면 남은 안내를 모두 완료 처리한다.
- **완료:** 체크와 `CompleteText`, 완료음을 보여준 뒤 `CompleteHoldSeconds`(0.8초) 후 다음 안내로 넘어간다. 새 그룹이 시작될 때는 등장음을 낸다. 마지막 요소(TUT07 "앞에 보이는 문으로 가세요")를 마치면 `FinishText`("사냥을 시작하세요")를 `FinishSeconds`(3초) 보여주고 닫는다.
- **숨김:** `GameplayInputLock`(컷씬)이나 인벤토리·ESC 메뉴가 열려 있는 동안 창을 끈다(`LocalUiFocus.bAnyPanelOpen`). 진행은 유지된다.
- **각자 진행:** 판정은 모두 내 화면에서 한다. A단계에는 네트워크 메시지가 없다.
- **TUT00 (DEC-202, `TutorialQuestHud.Vitals.cs`):** ① 체력 — `HealthReadSeconds`(5초) 동안 안내를 보여 주고 넘어간다. `HealthDemoDelay`(1.5초) 뒤 주머니 끈을 `HealthDemoRatio`(0.5)까지 `HealthDemoSeconds`(1.5초) 줄였다 되돌린다(내 화면 표시만, 실제 체력·네트워크 값은 그대로). 컷씬·메뉴로 창이 가려진 시간은 세지 않는다. ② 기력 — 안내가 뜬 뒤 기력이 줄어드는 순간 완료(회피가 아닌 방법으로 써도 완료).
- **이미 채운 조건:** 앉아 있는 채로 TUT01-1이 시작되면 바로 완료한다(기획 3-6). 엄폐물 영역은 매 프레임 확인한다.
- **TUT01-2:** 엄폐물 뒤 영역에 서 있으면(앉지 않음) 안내를 `PartialDescription`("앉아서 몸을 낮추세요")으로 바꾼다(기획 4-6). 영역에 앉은 채 들어가면 완료한다. 동료의 엄폐물은 내 영역이 아니다.
- **TUT02-1:** 방울을 친 자리가 내 튜토리얼 금군에게서 `BellHearRange`(15m) 밖이면 완료하지 않는다(기획 5-6).
- **TUT02-2:** 내 튜토리얼 금군이 방울 자리에서 `LureArriveDistance`(2.5m, 수평) 안에 오면 완료한다.
- **TUT03 판정:** 모두 내 화면에서 한다. 콤보는 `bMarkCondition`(세 타 모두 같은 적), 백어택은 내 금군 기준 `BackAttackArcDegrees`(180°), 약점은 화살 적중점이 금군 가슴 뼈에서 `WeakPointHitRadius`(0.6m) 안이면 성공이다. 패링·정밀 회피는 기존 판정 결과를 쓴다. 규칙은 `TutorialQuestTracker.EvaluateHit/EvaluateIncoming`(Core, EditMode 테스트) 한 곳에 있다.
- **판정 완화 (`Assist`):** 전투 그룹 동안 `PlayerCombatController.SetJudgementAssist(내 금군, …)`를 건다. 패링 구간 ×2, 정밀 회피 구간 ×2는 **내 금군의 공격에만** 적용한다. 콤보 다음 입력 허용 +0.4초(0.4 → 0.8)는 대상 구분 없이 적용한다. 정밀 회피는 무적 구간 끝(0.35초)을 넘지 못한다. 그래서 0.25×2 = 0.5초여도 실제로는 무적 구간 안의 회피 전부가 정밀 회피가 된다.
- **실패:** 콤보는 마치지 못한 연타 뒤 다시 1타가 맞으면 실패 1회다. 백어택·약점은 내 금군에 맞았지만 조건이 안 맞으면 실패다. 패링은 내 금군 공격을 가드로 받으면(패링 시간을 놓침) 실패다. 회피는 회피 동작 중에 맞거나 정밀하지 않은 회피면 실패다. 가드·회피를 하지 않고 그냥 맞은 것은 실패로 세지 않는다(2026-12-06 수정, 금군이 스스로 휘둘러 저절로 넘어가던 문제). `MaxFailures`(5)가 쌓이면 공통 "완료" 문구만 보이고 다음 요소로 넘어간다.
- **성공 강조:** 요소별 `SuccessText`(예: "패링 성공")를 체크 줄에 보여 준다. `SuccessCue`(패링·정밀 회피)는 `SuccessReplayDelay`(0.5초) 뒤 한 번 더 재생한다. 슬로는 다시 넣지 않는다.
- **순서와 다른 성공:** 같은 그룹 뒤 요소의 성공 조건을 먼저 채우면 기억해 두었다가, 그 차례가 오면 바로 완료한다.
- **앞 단계를 건너뛰고 금군 공격:** TUT01·02 중에 내 튜토리얼 금군을 때리면 TUT03 첫 요소로 건너뛴다(그 타격은 세지 않음).
- **활 자동 장착:** `EquipItemId`(11 = 활)가 있는 요소는 활을 갖고 있으면 장착될 때까지 `TryEquipItem`을 다시 시도한다. 활이 없으면 그 요소를 이펙트 없이 넘긴다(시작 지급품이라 보통 생기지 않음).
- **주스킬:** 전투 그룹 이름 아래 "내 주스킬: X"(노란색)를 보여 준다. 요소의 `Skill`이 내 주스킬이면 안내 아래에 "[주스킬] 내 주스킬입니다…"를 덧붙인다.
- **동료 대기·처치:** 5번 요소 뒤 "동료를 기다리는 중"(`PartnerReady`)으로 바뀐다. 호스트가 모두 준비됐다고 알리면 "이제 금군을 쓰러뜨리세요"(`TutorialMobKilled`)로 넘어간다. 이 두 줄은 `bExtra`라 진행도 점으로 세지 않는다. 내 금군이 죽으면 TUT04로 넘어간다.
- **TUT04 (C단계):** 판정은 모두 내 화면의 인벤토리 상태로 한다(`TutorialQuestHud.Inventory.cs`).
  - 줍기(`ItemPickup`): `LocalItemPickedUp`. 동료가 먼저 주우면 다른 아이템을 주울 때 완료된다(기획 3-6). 동료에게 받는 기능은 아직 없다.
  - 열기(`InventoryOpened`): `LocalUiFocus.bInventoryOpen`.
  - 장착(`AccessoryEquipped`): 장신구가 하나라도 장착돼 있으면 완료. 장착 후 바로 해제해도 완료가 유지되고(기획 7-6), 이미 장착한 채 시작하면 바로 완료다(기획 3-6).
  - 무기 교체(`WeaponEquipped`): 장착 무기가 `EquipItemId`(10 = 쌍검)이면 완료. 이미 쌍검이면 바로 완료다. 전투 그룹이 아니므로 자동 장착하지 않는다.
- **인벤토리 안 말풍선:** 인벤토리가 열려 있으면 왼쪽 창 대신 말풍선을 띄운다. 장착 요소는 방금 주운 장신구(없으면 장착 안 한 장신구) 칸을, 무기 교체 요소는 쌍검 카드를 가리키고 노란 테두리를 두른다. 그 아이템을 이미 골랐으면 상세 패널의 행동 버튼(장착)을 가리킨다. 실제 인벤토리는 칸을 누르면 고르고 행동 버튼으로 장착하기 때문이다. 전투 중(`InCombat`)이면 `InventoryCombatText`("싸우는 중에는 장착할 수 없습니다")만 보여 주고, 전투가 끝나면 원래 안내로 돌아간다(기획 7-6). 완료 체크 동안과 마무리 문구 동안은 오른쪽 아래에 그 문구를 띄운다. 인벤토리 코드는 읽기만 한다(`InventoryView.Tutorial.cs`).
- **TUT05 (사주 확인):** 판정은 내 화면의 메뉴 상태로 한다(`TutorialQuestHud.Menu.cs`). 메뉴 코드는 읽기만 한다(`GameMenuView.Current`).
  - 인벤토리 닫기(`InventoryClosed`): 인벤토리가 닫혀 있으면 완료. TUT04가 인벤토리를 연 채 끝나므로 보통 열린 상태에서 시작하고, 말풍선은 오른쪽 아래에 뜬다. 이미 닫혀 있으면 바로 완료다(기획 3-6). Esc로 닫아도 인벤토리만 닫히고 메뉴는 열리지 않는다(기획 8장 1번).
  - 메뉴 열기(`MenuOpened`): `LocalUiFocus.bMenuOpen`. 왼쪽 창으로 안내한다.
  - 스테이터스 열기(`StatusOpened`): 메뉴 안 스테이터스 버튼 오른쪽에 말풍선 + 버튼 노란 테두리(피그마 TUT05-3).
  - 스테이터스 닫기(`StatusClosed`): 스테이터스가 열려 있는 동안 화면 아래 가운데 말풍선(`BubbleBottomOffset` 72) + 상대 사주 칸 노란 테두리(피그마 TUT05-4). Esc나 "ESC 돌아가기"로 닫으면 완료. 앞 요소 완료 체크 중에 이미 닫았으면 이 요소는 시작하자마자 완료된다.
  - 메뉴가 열려 있고 메뉴 요소가 아니면(예: TUT03 중에 메뉴를 염) 말풍선을 띄우지 않는다. 완료 체크·마무리 문구는 인벤토리 때와 같이 오른쪽 아래 말풍선으로 보인다.
- **TUT06 (보스 전 모달, `TutorialQuestHud.Modal.cs`):** 트래커 단계가 아니라 따로 도는 두 안내다. 둘 다 내 화면에만, 세션당 한 번이다(HUD 인스턴스 필드, 전멸·부활해도 남는다).
  - 보스 전 모달은 DEC-197(2026-12-13)에서 보스 3종의 여러 장 안내 창으로 바뀌었다. 동작·문구·검증은 `Boss_Guide.md`에 있다. 아래 TUT06 모달 검증 기록과 체크리스트 1~5는 바뀌기 전 것이다.
  - 첫 연계 안내: 튜토리얼이 끝난 뒤, `NetworkEnemy.Registry`에서 `BossHealthBarSource`가 붙은 적에 연계 표시(`bHasMark`)가 처음 생기면 왼쪽 창에 "협동 연계" + 한 줄을 `CoopHintSeconds`(3초) 띄운다. `MarkOwner`가 내 클라이언트 ID면 "동료가 표시를 이어받을 차례입니다", 아니면 "동료가 만든 표시를 특수 공격으로 이어받으세요". 이미 동기화되는 표시 값만 읽어 새 네트워크 메시지는 없다.
  - 이어하기(시작 체크포인트 > `MaxStartCheckpointIndex`)면 첫 연계 안내를 띄우지 않는다.

### DEC-177 조정 (2026-12-10)
- **돌진 제자리 재시도:** `Attack` 행동에서 공격 동작이 재생되는 동안 제자리(`TutorialHoldPoint`)를 현재 위치로 계속 갱신한다(`NetworkEnemy.Tutorial.cs`). 돌진이 끝난 자리에 서서 다음 공격을 한다. TUT03-4 `Interval` 4 → 4.7초(A04 돌진 2.7초 + 쉬는 2초). 간격은 여전히 공격 시작부터 센다.
- **TUT07 출발:** 조건 `DoorOpened`(30). HUD가 `ETutorialArea.Door`(4) 영역을 찾아, 그 영역의 `Door`(`ProximityDoor`)가 열려 있으면 완료한다. 문 참조가 비면 영역 안에 들어갈 때, 영역이 없으면 바로 완료한다(막히지 않게). 문은 피어마다 동기화된 플레이어 위치로 여닫으므로 동료가 먼저 열어도 완료된다.
- **동료 깨우기 안내 (`TutorialQuestHud.Revive.cs`):** 튜토리얼이 끝난 뒤, 살아 있는 내 화면에서 동료가 처음 쓰러지면 `ReviveHintTitle`·`ReviveHintFormat`({0} = `DA_RespawnRules.ReviveRadius`, {1} = `ReviveSeconds`)을 `ReviveHintSeconds`(5초) 한 번 띄운다. 첫 연계 안내가 떠 있으면 기다리고, 이 안내가 떠 있는 동안에는 첫 연계 안내가 기다린다. 이어하기면 띄우지 않는다(`SkipBossGuides`). 부활 규칙·게이지 화면은 DEC-176(`Respawn_Checkpoint.md`·`Death_Wipe_Defeat.md`).

### DEC-177 1인 Play (2026-12-10, 개발자 승인 1회 "AI가 1인 확인", LV_DEV_Gyeongbokgung 호스트 단독)
튜토리얼 단계는 트래커 `StepIndex`를 직접 옮겨 건너뛰었다. 금군 위치·문 상태·창 글자는 매 프레임 기록기로 쟀다.
| 항목 | 결과 | 근거 |
|---|---|---|
| 시작 물약 | PASS | 스폰 직후(0.02초) 내 슬롯 물약 5 |
| TUT03-4 돌진 뒤 제자리 | PASS | 1차 돌진 9.6초 (−3.7, −36.0) 시작 → 12.3초 (−1.4, −41.5)에서 끝. 그 자리에 그대로 서 있고 되돌아가지 않음 |
| 돌진 끝 → 다음 돌진 2초 | PASS | 2차 돌진 14.3초 시작(끝난 뒤 2.0초), 같은 자리에서 |
| TUT07 창 | PASS | "출발 / 앞에 보이는 문으로 가세요" |
| 흥례문 열림 → 완료 → 마무리 | PASS | 흥례문 남쪽 4m로 옮기자 0.33초에 문 열림, 0.36초 "완료", 1.17초 "사냥을 시작하세요" + 트래커 끝 |
| 동료 깨우기 안내 | NOT RUN | 동료가 필요하다(2인) |
| 콘솔 Error / 씬 dirty | 0 / 없음 | 종료 뒤 |
| EditMode 전체 (2026-12-10) | 1265/1271 PASS | 새 `Data_ReviveHintAndDoorStep_AreFilled` 포함 튜토리얼 테스트 PASS. 실패 6건은 이번 변경과 무관: `Data_GroupsAreComplete`(체크인된 원본부터 `PanelSprite` 비어 있음 → 같은 날 `T_UI_Button01` 연결, `TutorialQuestTests` 13/13 PASS), `MobRulesTests` NavMesh 에셋 이름(테스트는 `NavMesh-LV_Game_Gyeongbokgung.asset`, 실제는 `NavMesh-NavMeshSurface.asset`), `MiniBoss02DataTests` 체크포인트 이름(다른 작업이 `Checkpoint_*_Z0N`으로 바꿈), `LV_NetSpike` 2건, 카메라 구멍 셰이더 변형 1건 |
- 시험용 순간이동을 y 0.4로 해서 흥례문 문턱 바닥(y ≈ 1.2) 안에 들어가 플레이어가 떨어졌다. 시험 방법 문제이고, 문 판정은 그 전에 끝났다.

### DEC-214 조정 (2026-12-13)
- **빗나간 회피:** `TickSwing`이 내 금군의 공격 단계(`NetworkEnemy.AttackPhase`)를 매 프레임 본다. 준비·타격 중에 굴렀고 판정 없이 회수로 넘어가면 `TutorialQuestTracker.EvaluateMissedSwing`이 실패로 센다. 공격이 중간에 끊기면 세지 않는다.
- **실패 안내:** 실패한 요소에 `PartialDescription`이 있으면 안내 글을 그것으로 바꾼다.
- **락온·점프:** 조건 `LockOn`(33)은 락온 대상이 있으면, `Jumped`(34)는 `PlayerMotor.Jumped` 때 완료된다. 금군이 없으면 락온은 바로 넘어간다.
- **F1 안내:** `SkipHintText`. 건너뛸 수 있는 안내에만 보인다(협동 연계·동료 깨우기·마무리 글에는 없음).

### DEC-222 조정 (2026-12-14)
- **막힘 원인 수정:** 공격 요소의 금군은 밀려난 자리에서 그대로 플레이어를 본다(원래 자리로 걸어가지 않음). 스크립트로 움직이는 동안 가드와 끝난 경직은 `MobRules.SettleScripted`가 푼다.
- **방울:** TUT02-1은 방울을 친 뒤 금군 상태가 `Investigate`로 바뀌어야(호스트 값) 완료된다. TUT02-2에서 다시 치면 목표 자리가 바뀐다. 경직 중이거나 앞 요소 완료 표시 중에 친 방울은 호스트가 기억했다가(`NetworkEnemy.TutorialBell.cs`, `BellEarlySeconds` 3초) 반응한다. 담당 플레이어의 방울만 듣는다.
- **동료 대기:** 대기 요소 이후로 간 동료도 준비된 것으로 본다.
- **재배치 (`NetworkEnemy.TutorialRescue.cs`, 호스트):** `MobStuckSeconds`(8초) 동안 공격을 시작하지 못하면 플레이어 앞 `Distance` 자리로 옮긴다. 앞이 막혔으면 45도씩 돌며 내비메시 위의 트인 쪽을 찾는다. 콘솔에 거리·높이 차·각도·상태를 남긴다.
- **자동 통과 (`TutorialQuestHud.Timeout.cs`):** `bAutoPass` 요소는 창이 보인 시간이 `StepTimeoutSeconds`(60초)를 넘으면 이펙트 없이 완료된다.
- **검증:** `TutorialQuestTests`·`MobRulesTests` 새 검사 PASS, 2인 Play NOT RUN.

### 튜토리얼 금군 (호스트, B단계)
- **진행 보고:** 각 플레이어는 현재 단계 번호를 `NetworkPlayer.ReportTutorialStepRpc(byte)`(소유자 → 호스트)로 보낸다. 바뀔 때만 보내고, 끝나거나 건너뛰면 255를 보낸다.
- **조율:** `TutorialMobDirector.ServerTick`(호스트, HUD Update)이 엄폐물 영역마다 담당 플레이어의 단계를 보고 그 단계의 `FTutorialMobCue`를 금군에 건다(`NetworkEnemy.ServerSetTutorial`).
  - 담당 플레이어가 없으면 그동안 일반 금군으로 둔다. 단, 튜토리얼 전용 금군(`NetworkEnemy.bTutorialOnly`, DEC-172)은 그동안 숨는다. 숨은 상태는 시체 숨김과 같은 상태라 맞기·락온·AI가 꺼진다. 담당 플레이어가 생기면 정찰 시작점에서 다시 나온다(`ServerResetState`).
  - 255를 받으면 영구히 일반 금군으로 돌린다(`ServerReleaseTutorial(true)`). 전용 금군은 대신 영구히 숨는다. 처치된 전용 금군은 시체가 사라진 뒤 재생성하지 않고, 전멸 체크포인트 리셋에도 살아나지 않는다(`bTutorialGone`).
- **동료 대기 해제:** 접속한 모든 플레이어가 `bCoopDone` 요소에 있거나 튜토리얼을 마쳤고, 그중 대기 중인 사람이 있으면 대기 중인 사람에게만 `TutorialPartnerReadyRpc`(호스트 → 소유자)를 한 번 보낸다. 동료가 나가거나 건너뛰어도 남은 사람은 바로 풀린다(기획 3-6).
- **금군 행동 (`ETutorialMobAction`):**
  - `Hold`: 엄폐물 영역에서 정찰 A 쪽으로 `MobStartDistance`(10m) 떨어진 자리에 서서 엄폐물에 등을 돌린다. 방울을 무시한다.
  - `Lure`: Hold처럼 서 있다가, 방울을 들으면 기존 조사 행동(돌아봄 → 걸어옴 → 둘러봄)을 그대로 쓰고 도착한 자리에 멈춘다.
  - `Face`: 제자리에서 플레이어를 본다.
  - `TurnAway`: 제자리에서 플레이어에게 등을 보인다.
  - `Attack`: 플레이어를 보고 `Interval`마다 `AttackIndex` 공격을 한다(A01 3초, A04 4초). `Distance`보다 멀면 다가간다.
  - `KeepDistance`: 플레이어에게서 `Distance`(8m) 떨어진 자리를 잡는다. 2m 넘게 어긋날 때만 다시 자리를 잡는다.
- **규칙:**
  - 감지·전투 이탈·절(Bowing)·가드는 쓰지 않는다(`EnemyBrain.Scripted`로 이동만 대신함).
  - 플레이어에게 주는 피해는 `MobDamageScale`(0)배이다.
  - `bKillable` 전까지 HP가 `MobHealthFloor`(10%) 아래로 내려가지 않는다(백어택 ×10, 불씨 포함).
  - 처치되면 아이템 `MobDropCount`(1)개가 반드시 떨어진다. 종류는 무작위이고, 존 처치 수(보장 드롭 횟수)에 포함한다. 그 뒤 기존 재생성 규칙대로 일반 금군으로 돌아온다.
- **약점 표시:** 엄폐물 영역의 `WeakPointMarker`(임시 주황 구)를 5번 요소 동안 내 화면에서만 내 금군 가슴 뼈 위치에 띄운다. 보스 약점 셰이더는 몹 프리팹 변경이 필요해 쓰지 않았다.

## 5. 데이터 `Assets/Data/UI/DA_TutorialQuests.asset`
`Groups[]`(Id·Title·Steps[]), `Steps[]`(Keys[]·Description·PartialDescription·Condition·Target)에 더해 창 모양, 시간, 문구, 소리를 모두 여기에 둔다. 글꼴(제목 `TitleFont` = `KR_Deogon SDF`, 본문 `BodyFont` = `KR_Serif SDF` 굵게, DEC-197 8항)과 AudioSource는 씬 컴포넌트가 가진다. 새 요소를 추가하려면 데이터에 항목만 넣으면 된다. 새 **종류**의 조건은 `ETutorialCondition` 값과 HUD 판정 한 곳이 필요하다.

| 그룹 | 요소 | 키 | 안내 | 조건 |
|---|---|---|---|---|
| TUT00 상태 확인 | 1 | — | 곁에 뜬 주머니의 끈이 체력입니다 | HealthShown |
| | 2 | Shift | 몸을 피해 보세요. 노란 원이 기력입니다 | StaminaSpent |
| | 3 | Space | 뛰어오르세요. 걸어서 못 오르는 턱은 뛰어서 오릅니다 | Jumped |
| TUT01 몸 숨기기 | 1 | X | 앉아서 몸을 낮추세요 | Crouch |
| | 2 | X | 앉은 채로 바닥에 표시된 곳까지 가세요 (서 있으면 "앉아서 몸을 낮추세요") | CoverReached |
| TUT02 방울 유인 | 1 | Q | 방울을 흔들어 금군을 부르세요 | BellRung |
| | 2 | — | 금군이 소리를 따라옵니다. 숨어서 기다리세요 | LureArrived |
| TUT03 전투 스킬과 특수 공격 (`bCombat`) | 1 | T | 금군을 바라보고 누르세요. 몸이 늘 금군을 향해 막기 쉬워집니다 | LockOn · Face, `EquipItemId` 10 |
| | 2 | 좌클릭 | 세 번 이어서 베세요 → "연속 베기 성공" | LightComboHit · 금군 Face |
| | 3 | 좌클릭 길게 | 등 뒤로 돌아가 강공격하세요 → "백어택 성공" | BackAttackHit · TurnAway |
| | 4 | 우클릭 | 칼이 닿는 순간 막아 튕겨내세요 → "패링 성공" | Parry · Attack A01 3초 |
| | 5 | Shift | 돌진은 가드로 버틸 수 없습니다. 닿는 순간 피하세요 → "정밀 회피 성공" (실패하면 "너무 일찍 피했습니다…") | PerfectDodge · Attack A04 4.7초 |
| | 6 | 좌클릭 길게, 좌클릭 | 활을 들었습니다. 조준해서 빛나는 곳을 쏘세요 → "약점 적중" (활 자동 장착) | WeakPointHit · KeepDistance 8m |
| | (점 없음) | — | 동료를 기다리는 중 | PartnerReady · Face, `bCoopDone` |
| | (점 없음) | — | 이제 금군을 쓰러뜨리세요 | TutorialMobKilled · Attack A01, `bKillable` |
| TUT04 인벤토리 | 1 | E | 떨어진 물건을 주우세요 | ItemPickup |
| | 2 | Tab | 인벤토리를 여세요 | InventoryOpened |
| | 3 | 좌클릭 | 눌러서 장착하세요. 오행 배율이 바뀝니다 (말풍선) | AccessoryEquipped |
| | 4 | 좌클릭 | 쌍검을 눌러 무기를 바꾸세요. 싸우는 중에는 바꿀 수 없습니다 (말풍선) | WeaponEquipped · `EquipItemId` 10 |
| TUT05 사주 확인 | 1 | Tab | 인벤토리를 닫으세요 (인벤토리가 열려 있으면 말풍선) | InventoryClosed |
| | 2 | ESC | 메뉴를 여세요 | MenuOpened |
| | 3 | 좌클릭 | 스테이터스를 누르세요 (메뉴 안 말풍선) | StatusOpened |
| | 4 | — | 오른쪽 상대 사주에서 동료가 잘하는 스킬을 확인하세요 (스테이터스 안 말풍선) | StatusClosed |
| TUT07 출발 (DEC-177) | 1 | — | 앞에 보이는 문으로 가세요 | DoorOpened (`Tutorial_Door`의 문 `Gate_G01`이 열리면) |

말풍선: 너비 `BubbleWidth`(400), 칸과 거리 `BubbleGap`(14), 화면 아래 가운데에 놓을 때 아래 여백 `BubbleBottomOffset`(72), 테두리 `HighlightColor`(#F2C94C)·`HighlightThickness`(4), 가리킬 칸이 없으면 오른쪽 아래에서 `BubbleFallbackOffset`(40, 120). 아래 공간이 모자라면 칸 위에 띄운다.

첫 연계(TUT06): 문구 `CoopHintTitle`·`CoopHintMakerText`·`CoopHintPartnerText`, 시간 `CoopHintSeconds` 3. 보스 안내 창의 `Modal*` 값은 `Boss_Guide.md`.

창: X 35, 세로 가운데, 너비 420, 여백 24·20, 배경 #505050, 단계 이름 18, 안내 22(흰색), 키 상자 높이 48(흰 바탕·검은 굵은 글자), 점 13px. 키가 하나면 키 상자 오른쪽에 안내 문구를 놓고, 둘 이상이면 키 줄 아래에 안내 문구를 놓는다.

## 6. 레벨 배치 (`LV_Game_Gyeongbokgung`, 루트 `TutorialAreas`)
| 오브젝트 | 종류 | 플레이어 | 위치 / 크기 | 비고 |
|---|---|---|---|---|
| Tutorial_G01 (시작) | GateG01 | 누구나 | (−1.25, 2, −41) / 24 × 6 × 16 | 시작 지점 `Checkpoint_0_Start` (−1.25, 0.4, −42)를 감싼다. 스폰하자마자 시작 (DEC-172). 그 전에는 (0, 2, 66.5) 흥례문 북쪽 띠 |
| Tutorial_G02 | GateG02 | 누구나 | (−67, 2, 108) / 3 × 6 × 10 | 유화문 문틀(x −63.8) 서쪽 Z03 쪽 |
| Tutorial_Cover_Host | Cover | 1 (호스트) | (−16, 1, −31), Y 180 / 3 × 3 × 1.5 | 엄폐물 `CV_Z01_TutHost`(수레, (−16, 0, −28.55), Y 180)의 남쪽(스폰 쪽) 면에서 1.25m. 금군 `Mob01_Z01_Tut_Host`, 바닥 표시 Marker, 약점 표시 WeakPoint |
| Tutorial_Cover_Guest | Cover | 2 (참가자) | (14, 1, −31), Y 180 / 3 × 3 × 1.5 | 엄폐물 `CV_Z01_TutGuest`((14, 0, −28.55), Y 180) 남쪽 면에서 1.25m. 금군 `Mob01_Z01_Tut_Guest` |
| Tutorial_Door (DEC-177) | Door | 누구나 | (0.62, 2, 52.74) / 16 × 6 × 8 (흥례문 `Gate_G01` (0.62, 0, 56.74) 남쪽 4m) | `Door` = `Gates_Proximity/Gate_G01`. 문 참조가 있으면 영역 크기는 쓰지 않는다 |

| 튜토리얼 금군 (DEC-172) | 정찰 시작 / B | 비고 |
|---|---|---|
| `Mob01_Z01_Tut_Host` | (−16, 0.05, −17) / (−10, 0.05, −13) | `bTutorialOnly`. Hold 자리는 엄폐물 영역에서 북쪽 10m (−16, −21)라 수레가 플레이어와 금군 사이에 있다 |
| `Mob01_Z01_Tut_Guest` | (14, 0.05, −17) / (8, 0.05, −13) | `bTutorialOnly` |
- 스폰에서 각 엄폐물 영역까지 약 18.5m, 두 엄폐물은 30m 떨어져 있다. 각 금군의 Hold 자리에서 상대 플레이어 엄폐물 영역까지는 31.6m라 상대의 방울(`BellHearRange` 15m)을 듣지 않는다.
- 수레 프리팹의 `NavMeshObstacle`(carve)이 실행 중에 NavMesh 구멍을 내므로 NavMesh는 다시 굽지 않았다. 유인된 금군은 수레를 돌아 온다.
- Z02 엄폐물(CV_Z02_*)과 금군 M2·M3는 이제 일반 배치다.
- 영역은 충돌체를 쓰지 않는다. 트리거 상자가 금군 시야선(`SightBlockerMask` = 전체)을 막지 않게 하려고 위치를 직접 계산한다.
- Z01 연습 금군 `Mob01_Z01_A_M1`~`C_M6`는 지웠다. 금군은 Z02 7 + Z04 10 + Z01 튜토리얼 전용 2 = 19마리다(`MobRulesTests`, DEC-172).

## 7. 입력
인벤토리 열기는 `<Keyboard>/i` → `<Keyboard>/tab`으로 바꿨다(`InputSystem_Actions.inputactions`, 래퍼 코드 생성 없음). 다른 키와 겹치지 않는다. 닫기는 Esc 그대로다. 인벤토리 아래쪽 안내 문구도 "[ Tab ] 열기 / 닫기"로 고쳤다(2026-12-06, `PF_InventoryCanvas`·`InventoryUiStrings`). ESC 메뉴 입력은 `Game_Menu.md` §3. TUT06 모달의 확인 키는 `DA_TutorialQuests.ModalConfirmBindings`(Esc는 넣지 않음, EditMode 테스트가 검사).

## 8. 아트·소리
| 항목 | 출처 | 상태 |
|---|---|---|
| 진행도 점 `T_UI_TutorialDot_Filled`·`_Empty` (64²) | 스크립트로 생성 | **임시** |
| 완료 체크 `T_UI_TutorialCheck` (64²) | 스크립트로 생성 | **임시** |
| 엄폐물 바닥 표시 `T_FX_TutorialCoverMarker` (512×256, 노란 타원 + 점선 테두리), `M_FX_TutorialCoverMarker` (URP Unlit 투명), Quad | 스크립트로 생성 | **임시** |
| 약점 표시 `M_FX_TutorialWeakPoint` (URP Unlit 투명 주황) + 지름 0.35m 구 | 스크립트로 생성. 보스 약점 이펙트 재사용은 몹 프리팹 변경이 필요해 보류 | **임시** |
| 성공 강조 | 기존 `ParrySuccess`·`PerfectDodge` 큐 재생. 콤보·백어택·약점은 기존 성공 이펙트가 없어 문구만 | 기존 재사용 |
| 주스킬 노란색 `PrimaryColor` #F2C94C | 사주 화면은 색 강조가 없어(Game_Flow) 기획 문구대로 노란색을 정함 | 정식 후보 |
| 키 상자 | 2026-12-09: ESC 메뉴 키 표시와 같은 `DA_UiCommon` 키 스프라이트·색 (`UiWidgets.AddKeyFace`) | 정식 (공용 부품) |
| 인벤토리·메뉴 안 말풍선·칸 강조 테두리 | 코드 생성 uGUI(창과 같은 배경색, 45° 돌린 사각형 꼬리, 노란 테두리 4줄) | **임시** |
| ESC 메뉴·스테이터스 화면 | 코드 생성 uGUI (`Game_Menu.md` §6) | **임시** |
| TUT06 보스 안내 창·설명 그림 | `Boss_Guide.md` §5 | — |
| `SFX_UI_TutorialAppear`·`SFX_UI_TutorialComplete` | DEC-143에서 만든 것을 재사용 | **임시 — 청취 확인 필요** |
- **2026-12-09 ESC 메뉴 톤 맞춤 (개발자 지시 "튜토리얼 UI 너무 날것"):** 왼쪽 창·말풍선 바탕을 회색에서 ESC 메뉴 검갈색 `#0E0D0C`(알파 F0)으로, 제목 `#D8D0C0`·본문 `#E8DFCC` 크림색으로 바꿨다. 모달은 창 `#0E0D0C`·덮개 `DA_UiCommon.PopupDimColor`. `DA_TutorialQuests.UiCommon`(= `DA_UiCommon`)을 새로 두고 키 상자와 확인 버튼을 공용 부품으로 그린다. 지운 필드: `KeyBackColor`·`KeyTextColor`·`ModalButtonColor`·`ModalButtonHoverColor`·`ModalButtonFontSize`·`ModalButtonTextColor`. `UiCommon`이 비면 튜토리얼 HUD가 Error를 내고 꺼진다(`TutorialQuestTests.Data_GroupsAreComplete`가 검사). 강조 노랑·완료 초록·진행도 점은 그대로. 컴파일 Error 0, EditMode 1181/1184(실패 3개 무관). Play 확인 NOT RUN.
- **2026-12-09 창 바탕 스프라이트 (개발자 지시):** 왼쪽 창·인벤토리 말풍선 바탕을 단색 사각형에서 `T_UI_Button01`(ESC 메뉴 버튼과 같은 흰 붓 획, 좌우 72px만 9-slice)에 `PanelColor`를 곱해 그린다. 데이터 `DA_TutorialQuests.PanelSprite`, 코드 `TutorialPanel.AddBackground`(말풍선도 같이 씀). 말풍선 꼬리와 보스 전 모달 창은 단색 그대로. 위아래 테두리가 없어 창이 높아지면 끝부분이 세로로 늘어난다. Play 확인 NOT RUN.
- DEC-143의 카드 배경, 붓 획, 낙관(`T_UI_SealComplete.png`)은 더 이상 쓰지 않는다. 파일은 지우지 않았다.

## 9. 검증
→ [Tutorial_Quest_Verification.md](Tutorial_Quest_Verification.md)

## 10. 미해결·위험
- **DEC-172 한계:** 전용 금군을 숨길 때 렌더러를 RPC로 끈다. 그래서 숨긴 뒤에 접속한 클라이언트에게는 보인다(맞기·AI는 꺼진 시체 상태). 정식 흐름은 2인이 모여야 시작하므로 지금은 생기지 않는다(`NetworkEnemy.Tutorial.cs`의 `shortcut:`). 숨김·재등장은 NetworkBehaviour라 EditMode로 검사하지 못하고 Play 체크리스트로 남긴다.
- **TUT06 Play 체크리스트 (1~6 1인 PASS 2026-12-06 — 3번은 Space만, 6번은 디버그 표시로; 7 2인 NOT RUN):**
  1. G02(유화문 서쪽)를 처음 지나면 화면 가운데에 "함께 무너뜨리기" 모달이 뜨고 왼쪽 튜토리얼 창은 닫힌다. 커서가 풀린다.
  2. 모달이 열린 동안 WASD·공격·회피·Tab·Esc가 먹지 않는다. 동료와 적은 계속 움직인다.
  3. 확인 클릭, Enter, Space 중 하나로 닫히고 커서가 다시 잠긴다. 닫은 그 키로 회피·공격이 나가지 않는다.
  4. G02를 다시 지나도, 전멸 뒤 다시 지나도 모달이 다시 뜨지 않는다. F1로 TUT01~05를 건너뛰고 G02를 지나도 모달은 뜬다.
  5. 인벤토리를 연 채 G02를 지나면 인벤토리를 닫은 뒤에 모달이 뜬다.
  6. 미니보스 1에서 내가 특수 공격으로 연계 표시를 처음 만들면 왼쪽 창에 "협동 연계 / 동료가 표시를 이어받을 차례입니다"가 3초 뜬다. 이후 표시가 다시 생겨도 뜨지 않는다.
  7. 2인: 동료 화면에는 같은 순간 "동료가 만든 표시를 특수 공격으로 이어받으세요"가 뜬다.
- **TUT06 한계:** 모달을 읽는 동안 동료가 먼저 보스전을 시작할 수 있다(기획대로 막지 않음). 첫 연계 안내는 보스 체력바가 있는 적만 본다(미니보스 1·2, 최종보스 중 처음 표시가 생기는 쪽). 미니보스 1에서 연계가 한 번도 안 나오면 미니보스 2에서 뜬다. 설명 그림은 작은 게임 창에서 찍은 임시본이다.
- **B단계 Play 체크리스트:**
  1. 게임에 들어가면 M2(호스트)·M3(참가자)가 엄폐물에서 10m 떨어진 자리에서 엄폐물에 등을 돌리고 선다. 이 동안 감지하지 않는다.
  2. TUT02에서 엄폐물 근처에서 방울을 치면 내 금군만 걸어온다.
  3. TUT03 창 이름 아래에 "내 주스킬: X"가 보이고, 내 주스킬 요소에 노란 [주스킬] 줄이 붙는다.
  4. 3타 콤보 → 등 뒤 강공격 → A01 패링(3초 간격) → A04 정밀 회피(4초 간격) → 활 자동 장착 후 가슴 주황 구 맞히기 순서로 진행된다. 각 요소에서 일부러 5번 실패하면 넘어간다(패링은 늦은 가드, 회피는 늦거나 이른 회피). 가만히 맞기만 하면 넘어가지 않는다.
  5. 금군에게 맞아도 HP가 줄지 않는다. 금군 HP는 10%에서 더 줄지 않는다.
  6. 먼저 끝낸 사람에게 "동료를 기다리는 중"이 보이고, 동료가 끝나면 둘 다 "이제 금군을 쓰러뜨리세요"로 넘어간다.
  7. 금군을 처치하면 아이템이 1개 떨어지고 "사냥을 시작하세요"가 뜬다. 금군은 30초 뒤 일반 금군으로 재생성된다.
  8. F1 건너뛰기나 G02 통과 시 금군이 바로 일반 금군으로 돌아가 정찰한다.
- **C단계 Play 체크리스트:**
  1. 금군을 처치하면 "인벤토리" 창(점 4개)에 "E 떨어진 물건을 주우세요"가 뜨고, 떨어진 장신구를 E로 주우면 완료된다.
  2. "Tab 인벤토리를 여세요" → Tab으로 열면 완료, 오른쪽 아래에 "완료" 말풍선이 잠깐 뜬다.
  3. 주운 장신구 칸에 노란 테두리와 "좌클릭 눌러서 장착하세요…" 말풍선이 뜬다. 칸을 누르면 말풍선이 장착 버튼으로 옮겨 가고, 장착하면 완료된다.
  4. 쌍검 카드에 말풍선이 뜬다. 쌍검을 골라 장착하면 완료되고 "사냥을 시작하세요"가 말풍선으로 3초 뜬다.
  5. 전투 중에 인벤토리를 열면 말풍선이 "싸우는 중에는 장착할 수 없습니다"로 바뀌고, 전투가 끝나면 돌아온다.
  6. 처치 단계에서 이미 쌍검으로 바꿨으면 4번은 바로 완료된다.
- **TUT05 Play 체크리스트 (1~5 1인 PASS 2026-12-06, 6 2인 NOT RUN):**
  1. TUT04를 마쳐 인벤토리가 열린 채이면 오른쪽 아래 말풍선 "Tab 인벤토리를 닫으세요". Tab이나 Esc로 닫으면 완료되고, Esc로 닫아도 메뉴는 열리지 않는다.
  2. 왼쪽 창 "ESC 메뉴를 여세요" → Esc로 메뉴가 열리면 완료. 메뉴가 열린 동안 왼쪽 튜토리얼 창은 숨는다.
  3. 메뉴 안 스테이터스 버튼에 노란 테두리, 오른쪽에 "좌클릭 스테이터스를 누르세요" 말풍선. 누르면 완료.
  4. 스테이터스에 내 사주(왼쪽)·상대 사주(오른쪽, 노란 테두리), 아래 가운데 말풍선. Esc나 오른쪽 아래 "ESC 돌아가기"로 닫으면 완료되고 메뉴로 돌아간다. 다시 Esc면 메뉴가 닫히고 커서가 잠긴다.
  5. 마무리 "사냥을 시작하세요"가 3초 뜬다(메뉴가 열려 있으면 오른쪽 아래 말풍선).
  6. 2인: 상대 사주 칸에 동료의 8글자·무기·장신구·HP가 보이고 기력 막대는 없다. 혼자면 "동료 없음".
- **2026-12-07 인벤토리 교체 (DEC-167):** 인벤토리가 UI 명세서 10장 화면으로 바뀌어 장착 버튼·선택이 없어졌다. 말풍선은 항상 보관함 칸(장착 안 된 사본 우선)이나 무기 칸을 가리키고, 칸을 좌클릭하면 바로 장착된다(`InventoryView.Tutorial.cs`, `Inventory_Status.md` §5). 문구 "좌클릭 눌러서 장착하세요"는 그대로 맞다. 1인 Play 재확인 NOT RUN.
- **C단계 한계:** 인벤토리 칸 위치는 `InventoryView`의 칸 풀에서 아이템 ID로 찾는다. 인벤토리 프리팹 구조가 바뀌면(칸 풀 이름·행동 버튼) `InventoryView.Tutorial.cs`도 같이 봐야 한다. TUT04 마지막 요소는 인벤토리가 열린 채 끝나므로 마무리 문구는 말풍선으로 보인다. TUT05의 "인벤토리를 닫으세요"로 이어진다.
- **조율·판정 위치:** 동료가 내 금군을 때려도 피해만 들어간다(금군은 담당자만 본다). 피격 경직은 평소처럼 나온다.
- **연결 끊김:** 담당 플레이어가 나가면 그 금군은 일반 금군으로 돌아간다(기획 3-6, 개발 재량). 다시 들어오면 튜토리얼을 처음부터 진행하고 금군도 다시 튜토리얼 금군이 된다. 이미 처치됐거나 끝낸 금군은 돌아오지 않는다.
- **판정 위치:** 백어택·약점 성공 판정은 소유자 화면에서 한다. 호스트의 실제 피해(백어택 ×10, 약점 배율)는 기존 규칙 그대로다. 그래서 완화된 180° 안의 측면 타격은 튜토리얼상 성공이지만 ×10 피해는 들어가지 않는다.
- **스킬 이름 중복:** `SkillNames`는 `InventoryUiStrings.SkillNames`와 같은 내용을 데이터에 한 번 더 둔다.
- `NetworkEnemy.CoopCompleted`, `NetworkPlayer.LocalItemUsed`(DEC-143에서 튜토리얼용으로 추가)는 지금 쓰는 곳이 없다. D·C단계에서 다시 쓸지 보고 정한다.
- 플레이어 번호는 낮은 번호부터 채운다. 호스트가 먼저 들어오므로 1이다. 참가자가 나갔다 다시 들어오면 2를 다시 받는다.
