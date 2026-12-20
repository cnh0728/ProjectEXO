# ProjectEXO (화수목토)

한국풍 3인칭 2인 협동 PvE 소울라이크. 4명이 8주 동안 만든 Unity 프로젝트입니다.

두 플레이어가 서로의 공격 조건을 이어 맞춰 보스의 태세를 무너뜨리는 협동 전투가 중심이고, 생년월일로 계산한 사주 오행이 각자의 주특기를 정합니다.

## 기술 스택

| 항목 | 값 |
|---|---|
| 엔진 | Unity 6000.3.27f1 |
| 렌더 파이프라인 | URP 17.3.0 |
| 네트워크 | Netcode for GameObjects 2.13.3, Unity Multiplayer Services 2.4.1 (Relay, 호스트 중심) |
| 입력 | Input System 1.20.1 |
| 테스트 | Unity Test Framework 1.6.0 (EditMode) |

## 폴더

| 경로 | 내용 |
|---|---|
| `Assets/Scripts` | 게임 코드 (전투, 플레이어, 적, 네트워크, 세션, 저장) |
| `Assets/Data` | ScriptableObject 데이터 |
| `Assets/Tests` | EditMode 테스트 |
| `Assets/Art`, `Assets/Audio`, `Assets/VFX` | 팀이 만든 아트·사운드·이펙트 |
| `Docs/AI` | 설계 문서와 결정 기록 |

## 이 저장소에 없는 것

유료 에셋과 Unity Asset Store에서 받은 에셋·리소스는 라이선스상 재배포할 수 없어 올리지 않았습니다. 커밋 이력에서도 지웠습니다.

- Magica Cloth 2
- Killer Doll Animations
- CartoonVFX by Wallcoeur
- Ground Aura Free (Luminary Labs)
- Trails VFX - URP (Vefects)의 셰이더·텍스처

그래서 받은 그대로는 컴파일 오류와 빠진 참조가 생깁니다. 실행하려면 위 에셋을 각자 Asset Store에서 받아 원래 경로에 넣어야 합니다.

## 받는 방법

큰 바이너리는 Git LFS로 관리합니다.

```
git lfs install
git clone https://github.com/cnh0728/ProjectEXO.git
```

## 이력

원래 Unity Version Control(UVCS)로 관리하던 저장소를 Git으로 옮긴 사본입니다. 커밋 메시지의 `Changeset: N`이 UVCS 체인지셋 번호입니다. 작성자 이메일은 가렸습니다.
