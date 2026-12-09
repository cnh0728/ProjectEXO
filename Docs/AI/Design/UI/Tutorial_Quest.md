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
related_decisions: [DEC-143, DEC-145, DEC-172, DEC-177]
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
  - 모달: 내 플레이어가 `CancelArea`(G02)에 처음 들어가면 띄운다. TUT01~05를 끝냈든, F1로 건너뛰었든, 진행 중이든 상관없다(기획 9-6). 그때 인벤토리·메뉴가 열려 있거나 컷씬 잠금 중이면 닫힌 뒤에 띄운다. 화면 가운데 창(제목 / 설명 그림 / 본문 5줄 / 확인), 뒤는 반투명 검정. 게임은 멈추지 않는다.
  - 열린 동안 `LocalUiFocus.bModalOpen`이 켜져 인벤토리·메뉴와 같은 방식으로 이동·전투·줍기를 막고 커서를 푼다. Tab·Esc는 무시한다. 확인 버튼 클릭이나 `ModalConfirmBindings`(Enter·숫자패드 Enter·Space·패드 A)로만 닫는다. 닫는 프레임의 키·클릭은 전투 입력으로 넘기지 않는다(`bModalClosedThisFrame`).
  - 열린 채 컷씬 잠금이 걸리면 모달을 숨겼다가 끝나면 다시 보인다. 세션이 끝나거나 HUD가 꺼지면 열림 상태를 푼다.
  - 첫 연계 안내: 튜토리얼이 끝난 뒤, `NetworkEnemy.Registry`에서 `BossHealthBarSource`가 붙은 적에 연계 표시(`bHasMark`)가 처음 생기면 왼쪽 창에 "협동 연계" + 한 줄을 `CoopHintSeconds`(3초) 띄운다. `MarkOwner`가 내 클라이언트 ID면 "동료가 표시를 이어받을 차례입니다", 아니면 "동료가 만든 표시를 특수 공격으로 이어받으세요". 이미 동기화되는 표시 값만 읽어 새 네트워크 메시지는 없다.
  - 이어하기(시작 체크포인트 > `MaxStartCheckpointIndex`)면 튜토리얼처럼 둘 다 띄우지 않는다.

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
`Groups[]`(Id·Title·Steps[]), `Steps[]`(Keys[]·Description·PartialDescription·Condition·Target)에 더해 창 모양, 시간, 문구, 소리를 모두 여기에 둔다. 글꼴(`KR_Sans SDF`)과 AudioSource는 씬 컴포넌트가 가진다. 새 요소를 추가하려면 데이터에 항목만 넣으면 된다. 새 **종류**의 조건은 `ETutorialCondition` 값과 HUD 판정 한 곳이 필요하다.

| 그룹 | 요소 | 키 | 안내 | 조건 |
|---|---|---|---|---|
| TUT01 몸 숨기기 | 1 | X | 앉아서 몸을 낮추세요 | Crouch |
| | 2 | X | 앉은 채로 바닥에 표시된 곳까지 가세요 (서 있으면 "앉아서 몸을 낮추세요") | CoverReached |
| TUT02 방울 유인 | 1 | Q | 방울을 흔들어 금군을 부르세요 | BellRung |
| | 2 | — | 금군이 소리를 따라옵니다. 숨어서 기다리세요 | LureArrived |
| TUT03 전투 스킬과 특수 공격 (`bCombat`) | 1 | 좌클릭 | 세 번 이어서 베세요 → "연속 베기 성공" | LightComboHit · 금군 Face |
| | 2 | 좌클릭 길게 | 등 뒤로 돌아가 강공격하세요 → "백어택 성공" | BackAttackHit · TurnAway |
| | 3 | 우클릭 | 칼이 닿는 순간 막아 튕겨내세요 → "패링 성공" | Parry · Attack A01 3초 |
| | 4 | Shift | 돌진은 막을 수 없습니다. 닿는 순간 피하세요 → "정밀 회피 성공" | PerfectDodge · Attack A04 4초 |
| | 5 | 좌클릭 길게, 좌클릭 | 활을 들었습니다. 조준해서 빛나는 곳을 쏘세요 → "약점 적중" (활 자동 장착) | WeakPointHit · KeepDistance 8m |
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

모달·첫 연계(TUT06): 제목 `ModalTitle`, 그림 `ModalImage`(비우면 그림 칸 없이 그린다, 640 × 360), 본문 `ModalBody`(한 문자열, 줄바꿈으로 5줄), 버튼 `ModalConfirmLabel`·278 × 62, 너비 1200(높이는 내용에 맞춤), 정렬 `ModalSortingOrder` 12(말풍선 11 위), 배경 #3A3A3A, 뒤 가림 검정 50%. 첫 연계 문구 `CoopHintTitle`·`CoopHintMakerText`·`CoopHintPartnerText`, 시간 `CoopHintSeconds` 3. 본문 1번은 기획의 "체력 아래에"를 실제 화면에 맞춰 "체력 **위에**"로 바꿨다(태세 게이지는 HP 위, `Boss_HealthBar.md` §10, 2026-12-06 결정).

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
| TUT06 모달 틀·확인 버튼 | 코드 생성 uGUI. 2026-12-09: 창은 ESC 메뉴 색(#0E0D0C), 확인 버튼은 ESC 메뉴와 같은 Button01 (`UiWidgets.CreateButton01`) | 버튼 정식(공용 부품), 창 **임시** |
| TUT06 설명 그림 `Assets/Art/UI/Sprites/T_UI_TutorialCoopGuide.png` (640 × 360, Sprite, 밉맵 없음) | 1인 Play 게임 화면 캡처(2026-12-06): 미니보스 1 전투, 디버그로 넣은 내 연계 표시 + 태세 65% + HP. 개발용 IMGUI 창은 끄고 찍었다. 원본 게임 창이 작아(1187 × 514, ×2 확대 캡처) 해상도가 낮다 | **임시** (1080p에서 다시 찍기) |
| `SFX_UI_TutorialAppear`·`SFX_UI_TutorialComplete` | DEC-143에서 만든 것을 재사용 | **임시 — 청취 확인 필요** |
- **2026-12-09 ESC 메뉴 톤 맞춤 (개발자 지시 "튜토리얼 UI 너무 날것"):** 왼쪽 창·말풍선 바탕을 회색에서 ESC 메뉴 검갈색 `#0E0D0C`(알파 F0)으로, 제목 `#D8D0C0`·본문 `#E8DFCC` 크림색으로 바꿨다. 모달은 창 `#0E0D0C`·덮개 `DA_UiCommon.PopupDimColor`. `DA_TutorialQuests.UiCommon`(= `DA_UiCommon`)을 새로 두고 키 상자와 확인 버튼을 공용 부품으로 그린다. 지운 필드: `KeyBackColor`·`KeyTextColor`·`ModalButtonColor`·`ModalButtonHoverColor`·`ModalButtonFontSize`·`ModalButtonTextColor`. `UiCommon`이 비면 튜토리얼 HUD가 Error를 내고 꺼진다(`TutorialQuestTests.Data_GroupsAreComplete`가 검사). 강조 노랑·완료 초록·진행도 점은 그대로. 컴파일 Error 0, EditMode 1181/1184(실패 3개 무관). Play 확인 NOT RUN.
- **2026-12-09 창 바탕 스프라이트 (개발자 지시):** 왼쪽 창·인벤토리 말풍선 바탕을 단색 사각형에서 `T_UI_Button01`(ESC 메뉴 버튼과 같은 흰 붓 획, 좌우 72px만 9-slice)에 `PanelColor`를 곱해 그린다. 데이터 `DA_TutorialQuests.PanelSprite`, 코드 `TutorialPanel.AddBackground`(말풍선도 같이 씀). 말풍선 꼬리와 보스 전 모달 창은 단색 그대로. 위아래 테두리가 없어 창이 높아지면 끝부분이 세로로 늘어난다. Play 확인 NOT RUN.
- DEC-143의 카드 배경, 붓 획, 낙관(`T_UI_SealComplete.png`)은 더 이상 쓰지 않는다. 파일은 지우지 않았다.

## 9. 검증
| 항목 | 결과 (2026-12-04, A단계) |
|---|---|
| 컴파일 | PASS (에러 없음) |
| 씬 직렬화 참조 (`TutorialArea` 4개: 종류·번호·크기·금군·Marker) | PASS (`find_component`) |
| EditMode 전체 | 972/973 PASS. 실패 1건 `EnemyCueAnchorTests.MiniBoss01Mask_SizeAndPlace_FitFace`는 튜토리얼과 무관하며 이전부터 실패 |
| Play 1인·2인 | NOT RUN |

| B단계 EditMode (TutorialQuestTests·WeaponStrategyTests·MobRulesTests 62개) | PASS. 전체 975/976 (위 가면 테스트 1건만 실패) |
| B단계 Play | 1인 일부 PASS (아래) |

### 1인 Play 결과 (2026-12-06, AI 실행, LV_DEV_Gyeongbokgung 호스트 단독)
입력은 Input System에 키보드·마우스 이벤트를 넣는 방식(실제 키 경로)으로 넣었다. 활 조준과 적 공격 적중만 스모크 방식(`Combat.Tick` 조준점, `RememberAttack`+`NotifyStruck`)으로 넣었다.

| 항목 | 상태 | 근거 |
|---|---|---|
| Z01·흥례문 전에는 창 없음 | PASS | 시작 지점에서 `HudCanvas.enabled=false`, `bStarted=false` |
| G01 통과 → "몸 숨기기" 창 | PASS | 점 2개, X 키, "앉아서 몸을 낮추세요" (스크린샷) |
| TUT01-1 X 앉기 | PASS | 실제 X 키 → 단계 0→1 |
| TUT01-2 서서 표시 안 → 부분 문구, 앉으면 완료 | PASS | 노란 바닥 표시 보임, 문구 "앉아서 몸을 낮추세요"로 바뀜 → X → 완료 |
| B-1 금군 대기 위치 | PASS | M2가 엄폐물에서 약 10m, 엄폐물에 등을 돌림 |
| TUT02 방울(Q) → 금군 유인 → 도착 완료 | PASS | 실제 Q 키, M2 Investigate로 걸어와 완료 |
| TUT03 창 이름·"내 주스킬: 원거리 공격"(노란색)·점 5개 | PASS | 스크린샷 |
| TUT03-1 세 번 베기 | PASS | 실제 좌클릭 3번, 3타에 표식 조건 → 완료 |
| TUT03-2 등 뒤 강공격 | PASS | 금군이 등을 돌림(180°), 충전 100% 강공격 적중 → 완료. 첫 시도는 거리 2.4m라 빗나감 |
| TUT03-3 패링 | 판정 PASS / 진행 주의 | 우클릭 가드 직후 A01 적중 → `Parried`. 다만 그 전에 금군의 실제 A01이 3초마다 맞아 **실패 5회로 먼저 넘어갔다** (아래 위험) |
| TUT03-4 정밀 회피 | PASS | 실제 LShift 회피 0.1초 뒤 A04 → `Dodged precise=True` → 완료 |
| TUT03-5 활 자동 장착·약점 | PASS | 활(Ranged) 자동 장착, 주황 구가 가슴 위치, 금군 8m 유지, 충전 화살 적중 → 완료 |
| 동료 대기(1인) | PASS | 혼자라 0.85초 만에 "이제 금군을 쓰러뜨리세요"로 넘어감 |
| 금군 피해 0 | PASS | 수십 번 맞았지만 HP 100/100 |
| 금군 HP 10% 하한 | PASS | 처치 단계 전까지 HP 10에서 멈춤 |
| 처치 → 드롭 1개 → 끝 | PASS | 충전 화살로 처치, `PF_Item_Judge_Wood` 1개, 트래커 `bFinished` |
| 마무리 문구 "사냥을 시작하세요" | NOT RUN | 3초 안에 캡처하지 못함 |
| 처치 뒤 튜토리얼 해제·재생성 | PASS | `bTutorialActive=False`, `bTutorialSpent=True`. 처치 약 41초 뒤(시체 30초 + 재생성 10초) HP 100, `Patrol` 일반 금군으로 재생성. 체크리스트의 "30초"는 실제 약 40초 |
| F1 건너뛰기, G02 취소, Tab 인벤토리 중 숨김 | NOT RUN | |
| 2인(각자 진행, 동료 대기) | NOT RUN | |
| 완료음·등장음 | NOT RUN | AI가 들을 수 없음 |
| Error 콘솔 | PASS | 0건 |

### C단계 1인 Play 결과 (2026-12-06, AI 실행, LV_DEV_Gyeongbokgung 호스트 단독)
G01로 옮겨 튜토리얼을 시작한 뒤 트래커를 처치 요소(10)로 옮기고 금군을 `ServerDebugDamage`로 처치했다. E·Tab은 Input System 키 이벤트로 넣고, 인벤토리 칸 선택·장착 버튼은 `OnSlotClicked`·버튼 `onClick`으로 눌렀다(마우스 좌표 클릭은 쓰지 않음). 스크린샷은 `Temp/AiShots/`(체크인 대상 아님).

| 항목 | 상태 | 근거 |
|---|---|---|
| 처치 → "인벤토리" 창(점 4개, E 떨어진 물건을 주우세요) | PASS | 처치 직후 단계 11, 스크린샷 |
| 확정 드롭 1개 | PASS | `PF_Item_Judge_Water` 1개, 금군에서 1.5m |
| E 줍기 → 다음 요소 | PASS | 실제 E 키, `LastPickedItemId`=115, 단계 12 |
| Tab 열기 → 완료 | PASS | 실제 Tab 키, 인벤토리 열림과 함께 완료 |
| 장착 말풍선이 주운 장신구 칸을 가리킴 + 노란 테두리 | PASS | 스크린샷 (획득 아이템 칸 ×1) |
| 칸을 고르면 말풍선이 "장착하기" 버튼으로 이동 | PASS | 스크린샷 |
| 전투 중 문구 | PASS | 일반 금군 M3 앞으로 옮겨 실제 전투(`InCombat`) → "싸우는 중에는 장착할 수 없습니다", 버튼 "전투 중". 전투가 끝나자 원래 안내로 돌아옴 |
| 장착 → 완료 | PASS | 장신구 1/1 |
| 쌍검을 이미 든 채 무기 교체 요소 시작 → 바로 완료 | PASS | 앞 단계를 건너뛰어 쌍검이었음 → 즉시 끝 |
| 활을 든 채 무기 교체 요소 → 쌍검 카드에 말풍선·테두리, 장착하면 완료 | PASS | 요소 14로 되돌려 확인, 스크린샷 |
| 마무리 "사냥을 시작하세요" 말풍선 (오른쪽 아래) | PASS | 스크린샷 |
| 인벤토리를 닫으면 말풍선 꺼짐 | PASS | 말풍선 캔버스 비활성 |
| 처치 전 TUT01~03 실제 진행, 2인 | NOT RUN | 이번에는 요소를 건너뛰어 확인 |
| Error 콘솔, 씬 더티 | PASS | 0건, 세 씬 모두 더티 없음 |

C단계 Play에서 본 문제:
- **(수정함, 2026-12-06) 인벤토리 아래 안내가 "[ I ] 열기 / 닫기"로 남아 있었다.** `PF_InventoryCanvas`의 직렬화 값과 `InventoryUiStrings` 기본값을 "[ Tab ]"으로 바꿨다. 씬에는 이 값의 오버라이드가 없다.
- 전투 테스트 중 일반 금군에게 맞아 플레이어가 죽었다(시험 절차 문제). 죽어 있는 동안 버튼은 "전투 중"인데 말풍선은 원래 안내였다. 죽은 채 인벤토리를 여는 경우만 해당한다.
- 개발 씬의 개발 부트스트랩 창(왼쪽 아래)이 쌍검 카드 말풍선 일부를 가린다. 실제 게임 흐름에는 없다.

발견한 문제 (Play 1인, 2026-12-06):
- **(수정함, 2026-12-06) 패링 요소가 저절로 넘어간다.** 패링 요소 동안 금군이 A01을 3초마다 실제로 휘두르고, 맞을 때마다 실패 1회가 되어 가만히 있어도 약 15초면 넘어갔다. 정밀 회피 요소(A04 4초)도 같은 구조였다. 이제 패링은 `Guarded`만, 회피는 정밀하지 않은 `Dodged`와 회피 동작 중 `Hit`만 실패로 센다(`TutorialQuestTracker.EvaluateIncoming`의 `bDodging`). 튜토리얼 금군에게는 정밀 회피 시간이 ×2(0.5초)로 무적 끝(0.35초)보다 길어, 실제 회피 실패는 대부분 "회피 중 맞음"이다. 수정 뒤 Play는 NOT RUN.
- 처치 단계에서 활이 남는 것은 인벤토리에서 무기를 바꿀 수 있어 그대로 둔다(개발자 판단, 2026-12-06).
- **처치 단계에서 활로는 싸우기 어렵다.** 약점 요소에서 자동 장착된 활이 그대로 남는다. 금군이 3초마다 때려(피해 0) 경직이 생기면 활 충전이 끊겨, 충전 화살 3번 중 1번만 나갔다. 1·2 숫자키 무기 교체는 입력(`Previous` 등)이 코드에 연결돼 있지 않아 키로 검으로 돌아갈 수 없다(인벤토리에서만 바꿀 수 있음, TUT04는 C단계 대기).
- 개발 씬에서는 개발 부트스트랩 창(왼쪽 아래 IMGUI)이 튜토리얼 창 아래쪽과 조금 겹친다. 실제 게임 흐름에는 없다.

### TUT05 검증 (2026-12-06)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | Error 0건 |
| EditMode 전체 | PASS | 1004/1004 (새 `GameMenuTests` 4개, `TutorialQuestTests.Data_GroupsAreComplete`에 스테이터스 순서 검사 추가) |
| 씬 직렬화 참조 (`GameMenu`: Data·SajuUi·Font) | PASS | 저장 뒤 다시 읽어 셋 다 있음. 다른 씬 더티 없음 |
| Play 1인 | PASS | 아래 "TUT05 1인 Play 결과" |
| Play 2인 | NOT RUN | 상대 사주에 동료 값이 채워지는지는 2인에서만 확인된다 |

### TUT05 1인 Play 결과 (2026-12-06, AI 실행, LV_DEV_Gyeongbokgung 호스트 단독)
인벤토리를 연 뒤 트래커를 TUT05 첫 요소(15)로 옮겨 시작했다. Esc·Tab·W는 Input System 키 이벤트로 넣고, 메뉴 버튼은 `onClick`으로 눌렀다. 스크린샷은 `Temp/AiShots/tut05_*.png`(체크인 대상 아님).

| 항목 | 상태 | 근거 |
|---|---|---|
| 인벤토리가 열린 채 시작 → 오른쪽 아래 "Tab 인벤토리를 닫으세요" 말풍선, 아래 안내 "[ Tab ] 열기 / 닫기" | PASS | 스크린샷 |
| Esc → 인벤토리만 닫힘, 메뉴 안 열림, 완료 | PASS | 단계 15→16, `bMenuOpen` false |
| 왼쪽 창 "사주 확인"(점 4개) "ESC 메뉴를 여세요" | PASS | 스크린샷 |
| Esc → 메뉴 열림, 완료, 튜토리얼 창 숨김, 커서 풀림 | PASS | 단계 17, `HudCanvas` 꺼짐 |
| 스테이터스 버튼 노란 테두리 + 오른쪽 말풍선 "좌클릭 스테이터스를 누르세요" | PASS | 스크린샷 |
| 왼쪽 그라데이션 | PASS | 같은 자리 픽셀이 42→22, 54→41로 어두워짐 (장면이 어두워 눈에 덜 띔) |
| 스테이터스 누름 → 완료, 아래 가운데 말풍선 + 상대 칸 노란 테두리, "동료 없음" | PASS | 스크린샷 |
| 내 사주: 속성 土·주스킬 원거리 공격(土 줄 노란 테두리), 8글자 오행 색, 쌍검, 빈 장신구 5칸, 체력·기력 | PASS | 스크린샷. 배율 값이 개발 HUD와 같음(火 1.14 水 0.88 木 0.80 土 1.87 金 0.94), 장신구 없음 → 진한 막대만 |
| Esc → 스테이터스 닫힘(메뉴로 돌아감), TUT05 완료 | PASS | 트래커 끝 |
| 마무리 "사냥을 시작하세요" 말풍선(메뉴가 열려 있어 오른쪽 아래) | PASS | 표시 시간 3초가 MCP 호출 간격보다 짧아 `FinishUntil`만 30초로 늘려 스크린샷 |
| 설정·게임 종료 비활성(개발 씬, 흐름 관리자 없음) | PASS | `interactable` false |
| Esc로 메뉴 닫기 → 커서 잠김 | PASS | `Locked`, 안 보임 |
| 메뉴가 열린 동안 W 이동 막힘 | PASS | 같은 방법으로 메뉴 닫힘 1.43m 이동 / 메뉴 열림 0m |
| 메뉴가 열린 동안 Tab 무시 | PASS | 인벤토리 안 열림 |
| 메뉴 "인벤토리" → 메뉴 닫히고 인벤토리 열림 → Esc로 인벤토리만 닫힘, 커서 잠김 | PASS | |
| 스테이터스 "ESC 돌아가기" → 메뉴, 메뉴 "ESC 돌아가기" → 닫힘 | PASS | |
| Error 콘솔, 씬·데이터 더티, 폰트 에셋 변경 | PASS | 0건, 없음, 없음 |

TUT05 Play에서 본 것:
- Game 창 비율이 1187 × 514로 아주 넓어 캔버스 높이가 948이 되자 스테이터스 아래 가운데 말풍선이 내 칸의 土·金 줄 위에 겹쳤다. 16:9(높이 1080)에서는 칸 끝(940)과 말풍선 윗변(약 928, 가로로 떨어짐)이 겹치지 않는다. 16:9 화면 확인은 NOT RUN.
- 개발 씬의 개발 부트스트랩 창(왼쪽 아래 반투명 IMGUI)이 메뉴 버튼(설정·게임 종료)과 스테이터스 막대 앞부분을 덮는다. 실제 게임 흐름에는 없다.
- 개발 HUD(오른쪽 위 임시 HUD)에 아직 "[I] 인벤토리"라고 적혀 있다. 개발용 화면이라 고치지 않았다.

Play 체크리스트 (A단계):
1. 시작 후 Z01, 흥례문까지는 창이 뜨지 않는다.
2. G01을 지나면 왼쪽에 "몸 숨기기" 창(점 2개, X 키)이 뜨고 등장음이 난다.
3. X로 앉으면 완료 체크가 보이고, 0.8초 뒤 2번 요소로 넘어간다. 그때 바닥 표시가 보인다(호스트는 CV_Z02_03, 참가자는 CV_Z02_05).
4. 서서 표시 안에 들어가면 문구가 "앉아서 몸을 낮추세요"로 바뀐다. 앉으면 완료된다.
5. "방울 유인" 창(Q)이 뜬다. 금군 B_M2(참가자는 C_M3)에게서 15m 밖에서 Q를 누르면 완료되지 않고, 안에서 누르면 완료된다.
6. 금군이 방울 자리 2.5m 안에 오면 완료되고, "사냥을 시작하세요"가 3초 뜬다.
7. 진행 중 F1을 1초 누르면 바로 닫힌다. G02(유화문 서쪽)를 지나도 닫힌다.
8. 진행 중 Tab으로 인벤토리를 열면 창이 숨고, 닫으면 다시 보인다.

### TUT06 검증 (2026-12-06)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | Error 0건 |
| EditMode 전체 | PASS | 1005/1005. 새 `TutorialQuestTests.Data_BossModalAndCoopHintAreFilled`: 모달 문구·확인 키(Esc 없음)·정렬(말풍선 위)·첫 연계 문구 두 개가 다름 |
| Play 1인 (모달, 만든 사람 문구) | PASS | 아래 "TUT06 1인 Play 결과" |
| Play 2인 (동료 문구) | NOT RUN | |

### TUT06 1인 Play 결과 (2026-12-06, AI 실행, LV_DEV_Gyeongbokgung 호스트 단독)
플레이어를 순간이동으로 G02·미니보스 1 앞에 옮겼다. 키는 Input System 키 이벤트로 넣었다(Game 창에 포커스가 없으면 키 이벤트가 버려져 먼저 포커스를 줬다). 연계 표시는 호스트에서 `MarkOwner`를 내 ID로 직접 넣었다(실제 특수 공격 성공 경로는 아님). 스크린샷은 `Temp/AiShots/tut06_*.png`(체크인 대상 아님).

| 확인 | 결과 | 근거 |
|---|---|---|
| 인벤토리를 연 채 G02 진입 → 모달 대기 | PASS | `bModalPending` 참, 모달 닫힘 |
| Tab으로 인벤토리 닫기 → 모달 열림, 왼쪽 창 숨김, 커서 풀림 | PASS | 모달 캔버스 켜짐 |
| 모달 화면 (제목, 본문 5줄 "체력 위에", 확인 버튼) | PASS | 그림 넣기 전 캡처 `tut06_modal.png` |
| 모달 중 W 약 190프레임 → 위치 그대로, Esc → 메뉴 안 열림, Tab → 인벤토리 안 열림 | PASS | |
| Space로 닫힘, 같은 누름으로 점프 안 함 | PASS | 높이 0.080 그대로 |
| 나갔다 다시 G02 진입 → 다시 안 뜸 | PASS | |
| 보스전 중 전멸해 시작 지점 부활 → 모달 안 뜸 | PASS | 우연히 전멸함(보스 공격) |
| 미니보스 1에 내 연계 표시 → 왼쪽 창 "협동 연계 / 동료가 표시를 이어받을 차례입니다" | PASS | `tut06_coop_hint.png` |
| 3초 뒤 닫힘, 표시를 다시 넣어도 다시 안 뜸 | PASS | |
| Console Error | PASS | 0건 |
| 씬 dirty·글꼴 에셋 변경 | 없음 | |

확인하지 않은 것: Enter·마우스 클릭으로 닫기(Space와 같은 처리 경로), 그림을 넣은 뒤의 모달 화면(그림은 Play 뒤에 넣었다 — 창 높이 약 796으로 피그마와 같아야 함), 실제 특수 공격으로 생긴 표시, 동료 문구(2인).
Play에서 본 것: 게임 창이 작으면(높이 514) 확인 버튼의 검은 글자가 작게 줄어 회색처럼 보인다. 개발용 IMGUI 창(부트스트랩·임시 HUD)은 uGUI 위에 그려져 모달 위에 겹친다(개발 씬 전용).

### DEC-172 스폰 장소 시작 검증 (2026-12-09)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 | PASS | Error 0건 |
| 씬 참조 (`TutorialArea` 4개: 새 금군·Marker·WeakPoint, 시작 영역 크기) | PASS | `find_component` |
| 새 NetworkObject 해시 중복 | PASS | 씬 안 중복 없음. MagicaCloth 초기 데이터가 새 위치로 다시 기록됨 |
| 배치 (바닥·NavMesh·막힘, 시작 지점이 시작 영역 안, 영역-수레 거리 1.25m) | PASS | 레이캐스트·`NavMesh.SamplePosition`·`OverlapBox` |
| `MobRulesTests` 금군 수 (19, Z01 `Tut_` 2, `bTutorialOnly` 2) | PASS | 수 검사는 통과. 같은 테스트 끝의 NavMesh 검사는 실패(아래) |
| EditMode 전체 | 1183/1188 | 실패 5건은 이번 변경과 무관: NavMesh 데이터 이름 바뀜(`MobRulesTests`가 옛 `NavMesh-LV_Game_Gyeongbokgung.asset`를 찾음, 2026-12-09 00:51 다시 구운 `NavMesh-NavMeshSurface.asset`가 체크인 대기), `DA_TutorialQuests.PanelSprite` 비어 있음(`TutorialQuestTests.Data_GroupsAreComplete`), LV_NetSpike 두 건, 카메라 가림 셰이더 변형 한 건 |
| Play 1인·2인 | NOT RUN | |

Play 체크리스트 (DEC-172):
1. 게임에 들어가 스폰하자마자 "몸 숨기기" 창이 뜬다(컷씬 잠금이 있으면 끝난 뒤).
2. 스폰 앞 왼쪽(호스트)·오른쪽(참가자) 약 18m에 수레가 있고, X로 앉은 뒤 수레 남쪽 노란 바닥 표시까지 앉아서 가면 완료된다.
3. 각자의 금군이 수레 북쪽 약 10m에서 등을 돌리고 서 있다. 방울(Q)을 치면 내 금군만 수레를 돌아 와서 완료된다.
4. TUT03 처치 → 드롭 → 금군 시체가 사라진 뒤 다시 나오지 않는다. 전멸해 시작 지점에서 부활해도 나오지 않는다.
5. F1 건너뛰기나 G02 통과 때 살아 있던 전용 금군은 바로 사라진다.
6. 1인 개발 씬: 참가자 금군(오른쪽)은 보이지 않는다. Z02 M2·M3는 처음부터 일반 금군으로 정찰한다.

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
