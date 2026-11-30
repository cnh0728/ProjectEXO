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

## 데이터 주도·확장성 (DEC-027, 2026-11-03 개발자 지시)
- **하드코딩 금지 대상**: 전투·이동 수치, 에셋 경로, 클립 이름, 애니메이션 클립↔동작 매핑, 무기별 분기, 캐릭터·리그별 본 이름. 코드에는 "어떻게"만 두고 "무엇을·얼마나"는 데이터에 둔다.
- **데이터 위치**: 수치·매핑은 `Combat/Data`의 `F*Config`/`*Data`(ScriptableObject) → `Assets/Data/**/DA_*.asset`. 무기 하나 = 무기 프리팹(`PF_Weapon_*`, `WeaponDefinition` 파생) + 수치(`DA_Weapon_*`) + 애니메이션 세트(`DA_AnimSet_*`, DEC-026). 새 무기는 이 세 가지를 추가하는 것으로 끝나야 하며, `PlayerCombatController`·`PlayerAnimatorDriver`에 무기 이름이나 종류 분기를 넣지 않는다.
- **참조 방식**: 문자열 이름 매칭(`clip.name == "A_..."`)보다 에셋 직접 참조(`AnimationClip`, `GameObject`, `RuntimeAnimatorController` 필드)를 쓴다. 본은 이름 대신 `Animator.GetBoneTransform(HumanBodyBones.*)`로 찾는다. 이름 규칙이 꼭 필요하면(예: AC 트리거 = `EPlayerAnimAction` 이름) 규칙을 한 곳에 정의하고 EditMode 테스트로 검증한다.
- **기본값**: 코드 안의 기본값은 "데이터가 비었을 때 동작은 하되 Error 로그를 낸다"는 대비용일 뿐이다. 실제 값의 출처는 에셋 하나로 유지한다.
- **확장 지점 우선**: 지금 하나뿐이어도 늘어날 것이 분명한 것(무기, 적 종류, 애니메이션 세트, 캐릭터 모델)은 배열·참조·인터페이스로 받아 둔다. 단, 쓰이지 않는 추상화 층을 미리 쌓지 않는다 — "데이터 추가로 확장 가능"까지가 기준이다.
- **검증**: 데이터와 에셋이 서로를 가리키는 곳(애니메이션 세트 ↔ Animator Controller 상태, 프리팹 참조)은 EditMode 테스트로 어긋남을 잡는다.

## 파일 크기·기능 분리 (2026-11-25, 개발자 지시, DEC-099)
- C# 파일이 **600줄을 넘거나** 서로 다른 기능이 2개 이상 섞여 있으면, 그 파일을 고치는 작업의 계획에 기능별 분리안을 넣고 승인받은 뒤 나눈다 (DEC-070 — 승인 없이 리팩터링하지 않는다).
- 새 기능은 큰 파일에 덧붙이지 않고 처음부터 별도 파일로 만든다.
- 나누는 방법(위에서부터 우선): ① 순수 규칙·계산은 `Combat/Core`의 별도 static 클래스 ② 같은 컴포넌트의 기능 묶음은 `partial class` 파일 `<클래스>.<기능>.cs` — 클래스 이름·스크립트 GUID·직렬화 필드가 그대로라 프리팹·씬 참조가 깨지지 않는다 ③ 독립 동작이면 별도 컴포넌트 — 프리팹 변경이 생기므로 위험으로 보고한다.
- 분리만 하는 변경에는 동작 변경을 섞지 않는다. 분리 뒤 컴파일 + EditMode 전체를 돌린다.

## 구현 원칙
- 입력은 `UnityEngine.InputSystem`만 쓴다. `UnityEngine.Input` 호출은 런타임 예외 (`activeInputHandler=1`).
- 시간은 `Time.time` 대신 매개변수로 받은 시각(초)으로 계산한다. 코루틴·개별 타이머 대신 타임스탬프 비교.
- 이벤트·네트워크 메시지는 `struct`로 정의해 GC를 피한다. 핫패스에서 문자열·배열·LINQ 할당 금지.
- 전투 수치를 코드 상수로 넣지 않는다. 수치 클래스(`F*Config`)와 ScriptableObject 래퍼(`*Data`)는 `Combat/Data`(`ProjectEXO.Combat.Data`)에 두고, 에셋은 `Assets/Data/Combat/DA_*.asset`으로 만들어 프리팹이 참조한다 (Phase C, DEC-017). 컴포넌트에 인라인 설정 필드를 새로 두지 않는다.
- 아이템 정의는 프리팹 인라인 필드가 아니라 `ItemData`(`Assets/Data/Items/DA_Item_*.asset`, `DA_ItemCatalog`에 등록, Id 유일)로 만든다. 보유 수량은 `PartyInventory.Entries`만 가지며 항목마다 소유자 슬롯(`OwnerSlot`)이 붙은 개인 소유다 (DEC-102). 장신구 수치는 `ItemStatRules`로 시트를 만들어 `PlayerCombatController.ApplyItemStats`·`NetworkEnemy`의 착용자 보정으로만 반영하고, 공용 `DA_*` 에셋 값을 바꾸지 않는다 (DEC-103). 인벤토리 UI는 `InventoryAccess`를 통해서만 데이터를 읽고 NetworkList를 직접 만지지 않는다.
- 직렬화 필드 이름 변경 시 `FormerlySerializedAs`를 검토하고 씬·프리팹 참조를 확인한다.
- `Assets/_Test/`의 스크립트·에셋을 참조하지 않는다 (폐기 예정). 캐릭터 아트는 `Assets/Art/Characters/Hero/`(DEC-009).
- 무기별 공격 입력(탭/홀드·충전·발사)은 `PlayerCombatController`에서 무기 종류로 분기하지 않고 `IWeaponStrategy` 구현에 둔다. 새 무기 종류 = `WeaponDefinition` 파생 + 전략 클래스 (DEC-014). 같은 종류의 새 무기(쌍검·양손검 등)는 코드 없이 프리팹 + `DA_Weapon_*` + `DA_AnimSet_*`로 만든다 (DEC-026·027).
- 애니메이션 트리거는 `IAnimatorTriggerSink`를 통해 보낸다 (Networking이 NetworkAnimator 구현을 끼움). 동작 클립 길이는 `ActionSpeed` 파라미터로 전투 타이밍(초)에 맞추고, 길이·루트 모션 설정은 장착 무기의 `PlayerAnimationSetData`(`DA_AnimSet_*`)에서 읽는다. AC_Player 트리거·상태 이름 = `EPlayerAnimAction` 이름. 무기별 애니메이션은 AC_Player 기반 AnimatorOverrideController로만 바꾼다 (NetworkAnimator 파라미터 동일, DEC-026).
- 루트 모션은 동작별 데이터로 켜고, 소유자만 `AnimatorRootMotionRelay` → `PlayerMotor`로 옮긴다. Animator가 transform을 직접 옮기게 두지 않는다 (DEC-025).
- 플레이어 사운드·이펙트는 코드에서 AudioSource/Instantiate를 직접 부르지 않고 `EFeedbackCue` + `PlayerFeedbackPlayer.Play/PlayDelayed`(또는 클립의 애니메이션 이벤트 `PlayCue`)로 낸다. 클립·프리팹은 `Assets/Data/Feedback/DA_PlayerFeedbackCues.asset`에 (DEC-020, `Design/Gameplay/Feedback_Cues.md`).
- [2026-11-18, DEC-078] 적(보스·몹) 사운드·이펙트·유지 연출(가면·조명·상태 표시)도 코드에서 직접 만들지 않고 `EEnemyCue`/`EEnemySustain` + 적별 `Assets/Data/Feedback/DA_EnemyFeedback_*.asset` + 프리팹의 `EnemyFeedbackPlayer`로 낸다. 연출 시점은 가능하면 이미 동기화되는 신호(공격 타임라인·상태 값·HP)를 쓴다. 호스트 판정 결과와 하나씩 대응해야 하는 연출만 호스트가 확정 메시지를 보낸다(타격 지점 피 `NetworkEnemy.HitPointRpc`, DEC-093). 연출 프리팹에는 충돌체를 두지 않는다 (`EnemyFeedbackTests`가 검사, `Design/Gameplay/MiniBoss01/10_FX1_FeedbackCues.md`).
- [2026-11-18, DEC-071] 컷씬 등으로 플레이어 조작을 막을 때는 `GameplayInputLock.Acquire/Release`를 쓴다(잠근 쪽이 반드시 푼다). 입력 맵을 끄거나 컴포넌트를 끄지 않는다. 보스 컷씬의 순서·시간은 `DA_BossIntro_*`에 두고, 카메라·동작·UI는 `BossIntroPlayer`의 `Started`·`StepStarted`·`Finished` 이벤트에 붙인다 (`Design/Gameplay/MiniBoss01/13_Intro1_CutsceneSkeleton.md`).
- [2026-11-18, DEC-072] 아트 씬(`LV_ART_*`)의 조명·앰비언트·후처리를 연출 때문에 바꿔야 하면 씬 파일을 고치지 않고 `StageMoodOverride` + `DA_StageMood_*`로 실행 중에만 덮어쓰고 꺼질 때 되돌린다. 보스 전투 시작 조건은 `FBossRuleConfig.EngageRadius`(0 = 전투 구역 진입)로 정한다 (`Design/Gameplay/MiniBoss01/14_IntroBundle1_Engage_Lighting.md`).
- [2026-11-18, DEC-074] 보스 컷씬의 단계 안 세부 시점(가면 벗기·관절 꺾임·뼈 소리·조명 키·깜빡임)은 클립 애니메이션 이벤트가 아니라 `BossIntroData.Beats`(단계 번호 + 지연)에 둔다. 유지 연출을 조건이 남아 있는 중에 특정 순간 끄려면 `FEnemySustainCue.EndOnCue`·`EndEntry`를 쓴다(전투 전 대기로 돌아가면 다시 켜짐). 외부 팩 클립은 수정하지 않고 프로젝트 클립(`Assets/Art/Animation/**`)으로 복제해 쓴다 (`Design/Gameplay/MiniBoss01/17_IntroBundle3_Mask_Twist.md`).
- [2026-11-04, DEC-039] 성능을 이유로 바꾸는 코드(물리 쿼리 → 목록 순회, 캐싱, 자료구조 교체, 할당 제거)는 바꾸기 **전** 수치를 먼저 재고 같은 방법으로 **후** 수치를 재서 비교 표로 보고한다. 측정 코드는 `Assets/Tests/EditMode/`의 벤치마크 테스트(`*BenchmarkTests`, `[Category("Benchmark")]`)로 남겨 다음에 같은 조건으로 다시 잴 수 있게 한다.
- 스크립트 추가·변경 후 Unity 콘솔을 `Error`만 필터링해 확인한다.
- 주석은 코드로 알 수 없는 이유(why)만 한 줄로 단다. 이력·설명·`///` 주석은 쓰지 않는다. 일부러 단순하게 만든 곳은 `// shortcut: <한계>, <언제 고칠지>`. 건드리는 파일의 이력·설명·`///` 주석은 지우고 이유·`shortcut:` 주석은 남긴다(`[Tooltip]`·`[Header]` 유지). 변경 지점은 보고에서 `파일 경로:줄 번호`로 알린다 (DEC-106, CLAUDE.md §6).
