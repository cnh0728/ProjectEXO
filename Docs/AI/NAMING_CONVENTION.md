# 네이밍 규칙

상태: `approved` (DEC-008, 2026-10-30)

Unreal 스타일을 Unity/C#에 응용한 규칙이며 개발자 승인(DEC-008)으로 확정되었다. Unity의 공식 필수 규칙은 아니므로 패키지·샘플 코드와 스타일이 다를 수 있다. 외부 코드(NGO·UGS 샘플 등)를 들여올 때는 이 규칙에 맞춘다.

## 네임스페이스·어셈블리
- 루트 네임스페이스: `ProjectEXO`. 하위는 폴더와 같다 (`ProjectEXO.Combat.Core`, `ProjectEXO.Gameplay`).
- asmdef 이름은 네임스페이스와 동일하게 짓는다 (`ProjectEXO.Combat.Core.asmdef`).
- 테스트 어셈블리는 `ProjectEXO.Tests.EditMode` / `ProjectEXO.Tests.PlayMode`.

## 코드 네이밍

| 대상 | 제안 | 예시 |
|---|---|---|
| 클래스 / 메서드 | PascalCase | `PlayerController`, `PerformAttack()` |
| 일반 변수 (필드·지역변수·매개변수) | PascalCase | `MoveSpeed` |
| bool 변수 | `b` + PascalCase | `bIsAttacking` |
| 상수 | PascalCase | `MaxHealth` |
| enum | `E` + PascalCase | `ECombatState` |
| struct | `F` + PascalCase | `FCombatStats` |
| interface | `I` + PascalCase | `IDamageable` |

## 에셋 접두사
- `SM_`: Static Mesh
- `SK_`: Skeletal Mesh
- `M_`: Material
- `T_`: Texture
- `A_`: Animation
- `PF_`: Prefab
- `AC_`: Animator Controller
- `LV_`: Scene
- `VFX_`: Visual Effects
- `SFX_`: Sound Effects
- `DA_`: Data Asset
- `SA_`: Sprite Atlas (`Assets/Art/UI/Atlases/`, [2026-11-11 추가] DEC-058)

## 직렬화 안전성
직렬화 필드 이름을 바꿀 때는 `FormerlySerializedAs` 등 데이터 보존 수단을 검토하고, 씬·프리팹 참조를 확인한다. 이 규칙은 DEC-008로 승인되었다. 변경이 필요하면 기존 기록을 지우지 말고 새 결정으로 대체한다.
