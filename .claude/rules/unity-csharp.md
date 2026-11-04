---
paths:
  - "Assets/Scripts/**"
---

# Unity C# 규칙 (Assets/Scripts)

## 네이밍 (승인됨, DEC-008 · `Docs/AI/NAMING_CONVENTION.md`)
- 클래스·메서드·프로퍼티·변수·상수: PascalCase (지역변수·매개변수도 PascalCase)
- bool: `b` + PascalCase (`bIsAttacking`)
- enum: `E` + PascalCase (`ECombatState`), struct: `F` + PascalCase (`FCombatStats`), interface: `I` + PascalCase
- 루트 네임스페이스: `ProjectEXO`. asmdef 이름은 네임스페이스와 같다 (`ProjectEXO.Combat.Core`)
- 에셋 접두사: `PF_` 프리팹, `M_` 머티리얼, `T_` 텍스처, `A_` 애니메이션, `AC_` 애니메이터 컨트롤러, `LV_` 씬, `DA_` ScriptableObject

## 어셈블리 의존 방향 (승인됨, `Docs/AI/Design/Architecture/InitialSetup_Handoff.md` §5)
- `Combat/Core`는 아무것도 참조하지 않는다. `UnityEngine`·NGO·UGS 사용 금지 (`noEngineReferences=true`). 순수 C#만.
- `Combat/Data` → Core. `Gameplay` → Core, Data, InputSystem. `Save` → Core. `Session` → NGO·UGS만(프로젝트 asmdef 참조 없음). `Networking` → Core, Data, Gameplay, Session, Save, NGO.
- Gameplay 컴포넌트(PlayerMotor 등)는 네트워크를 모른다. 소유자 판정·동기화는 `Networking`의 NetworkBehaviour가 맡고 Gameplay를 Tick한다.
- 역방향 참조 금지. Core가 MonoBehaviour나 네트워크 타입을 알게 하지 않는다.
- 새 폴더·asmdef 추가는 개발자 승인 후.

## 구현 원칙
- 입력은 `UnityEngine.InputSystem`만 쓴다. `UnityEngine.Input` 호출은 런타임 예외 (`activeInputHandler=1`).
- 시간은 `Time.time` 대신 매개변수로 받은 시각(초)으로 계산한다. 코루틴·개별 타이머 대신 타임스탬프 비교.
- 이벤트·네트워크 메시지는 `struct`로 정의해 GC를 피한다. 핫패스에서 문자열·배열·LINQ 할당 금지.
- 전투 수치를 코드 상수로 넣지 않는다. 수치 클래스(`F*Config`)와 ScriptableObject 래퍼(`*Data`)는 `Combat/Data`(`ProjectEXO.Combat.Data`)에 두고, 에셋은 `Assets/Data/Combat/DA_*.asset`으로 만들어 프리팹이 참조한다 (Phase C, DEC-017). 컴포넌트에 인라인 설정 필드를 새로 두지 않는다.
- 아이템 정의는 프리팹 인라인 필드가 아니라 `ItemData`(`Assets/Data/Items/DA_Item_*.asset`, `DA_ItemCatalog`에 등록, Id 유일)로 만든다. 보유 수량은 공유 `PartyInventory`만 가진다 (DEC-023). 인벤토리 UI는 `InventoryAccess`를 통해서만 데이터를 읽고 NetworkList를 직접 만지지 않는다.
- 직렬화 필드 이름 변경 시 `FormerlySerializedAs`를 검토하고 씬·프리팹 참조를 확인한다.
- `Assets/_Test/`의 스크립트·에셋을 참조하지 않는다 (폐기 예정). 캐릭터 아트는 `Assets/Art/Characters/Hero/`(DEC-009).
- 무기별 공격 입력(탭/홀드·충전·발사)은 `PlayerCombatController`에서 무기 종류로 분기하지 않고 `IWeaponStrategy` 구현에 둔다. 새 무기 = `WeaponDefinition` 파생 + 전략 클래스 + 무기 프리팹에 부착 (DEC-014). 무기 수치는 그 정의의 `[임시]` 설정 클래스에.
- 애니메이션 트리거는 `IAnimatorTriggerSink`를 통해 보낸다 (Networking이 NetworkAnimator 구현을 끼움). 동작 클립 길이는 `ActionSpeed` 파라미터로 전투 타이밍(초)에 맞춘다.
- 플레이어 사운드·이펙트는 코드에서 AudioSource/Instantiate를 직접 부르지 않고 `EFeedbackCue` + `PlayerFeedbackPlayer.Play/PlayDelayed`(또는 클립의 애니메이션 이벤트 `PlayCue`)로 낸다. 클립·프리팹은 `Assets/Data/Feedback/DA_PlayerFeedbackCues.asset`에 (DEC-020, `Design/Gameplay/Feedback_Cues.md`).
- 스크립트 추가·변경 후 Unity 콘솔을 `Error`만 필터링해 확인한다.
- 추가·변경한 코드에는 `// [YYYY-MM-DD 추가|변경] 이유` 주석을 남기고, 보고에서는 `파일 경로:줄 번호`로 지점을 가리킨다 (CLAUDE.md §6).
