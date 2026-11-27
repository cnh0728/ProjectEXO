# 경로별 규칙

구조 승인(DEC-008, 2026-10-30) 후 실제 경로에 맞춰 설정했다. 경로 조건이 없는 전역 규칙은 두지 않는다.

| 파일 | paths | 내용 |
|---|---|---|
| `unity-csharp.md` | `Assets/Scripts/**` | 네이밍, 어셈블리 의존 방향, 구현 원칙 |
| `tests.md` | `Assets/Tests/**` | EditMode 테스트 위치·실행 수단·기록 |
| `networking.md` | `Assets/Scripts/Networking/**`, `Assets/Scripts/Session/**` | NGO 타입 격리, 소유자 권한, 호스트 소유 상태 |
| `art-assets.md` | `Assets/Art/**` | 3D 에셋 제작 가이드 먼저 읽기, 라이선스·텍스처·콜라이더·이름 필수 규칙 (DEC-100) |

새 폴더가 승인되면 해당 규칙의 `paths`를 갱신한다.
