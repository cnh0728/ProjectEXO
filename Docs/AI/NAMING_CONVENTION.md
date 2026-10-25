# 네이밍 규칙

상태: `proposed`

기존 프로젝트 스타일을 먼저 조사한다. 아래 규칙은 Unreal 스타일을 Unity/C#에 응용한 제안이며 Unity의 공식 필수 규칙이라고 주장하지 않는다. 팀 승인 전 대규모 이름 변경을 하지 않는다.

## 코드 네이밍 제안

| 대상 | 제안 | 예시 |
|---|---|---|
| 클래스 / 메서드 | PascalCase | `PlayerController`, `PerformAttack()` |
| 일반 변수 | PascalCase (팀 승인 필요) | `MoveSpeed` |
| bool 변수 | `b` + PascalCase (팀 승인 필요) | `bIsAttacking` |
| 상수 | PascalCase | `MaxHealth` |
| enum | `E` + PascalCase | `ECombatState` |
| struct | `F` + PascalCase | `FCombatStats` |
| interface | `I` + PascalCase | `IDamageable` |

## 에셋 접두사 제안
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

## 직렬화 안전성
직렬화 필드 이름을 바꿀 때는 `FormerlySerializedAs` 등 데이터 보존 수단을 검토하고, 씬·프리팹 참조를 확인한다. 최종 규칙은 개발자 승인 후 이 문서의 상태를 `approved`로 바꾸고 결정 로그에 기록한다.
