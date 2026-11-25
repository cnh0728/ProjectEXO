# 미니보스 1 §5.18 임시 모델 교체 — UE4 마네킹 → Killer Doll 몸체 (2026-11-18)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

개발자 지적: 캡처 속 보스 가슴에 "언리얼 로고 아니냐" → "언리얼 마네킹 말고 유니티 휴머노이드를 써야 맞는 거 아냐?" → 선택지(Killer Doll 몸체 / Starter Assets 설치 / 그대로) 보고 → "Killer Doll 몸체로". **미니보스 1만** 바꿨다 — 플레이어·금군·`PF_Enemy`는 여전히 UE4 마네킹(DEC-028, 라이선스 R-001)이고 바꾸려면 따로 결정이 필요하다.

| 항목 | 이전 (UE4 마네킹 × 1.2571) | 지금 (`KillerDollUnity_BaseBody` × 1.2352) |
|---|---|---|
| 모델 | `Assets/Art/Characters/Mannequin/Models/SK_Mannequin.fbx` (언리얼 로고) | `Assets/KillerDollAnimations/Art/Models/KillerDollUnity_BaseBody.fbx` — 이미 구입한 Killer Doll 팩의 유니티용 몸체(몸·머리·눈 메시 3개, 머티리얼은 FBX에 들어 있음). 보스가 쓰는 걷기·돌진·뒤틀림 클립이 이 몸체용이다. 뼈 이름은 마네킹과 같은 UE 방식 |
| 키 | 2.3m | 2.3m (원래 1.862m) — 대기 자세(`A_Hero_DualBlade_Idle`)에서 2.03m |
| 머리 뼈 높이 / 골반 | 2.081 / 1.15m | 2.009 / 1.219m |
| 걷기 재생 배수 (§6.9 9-1) | 2.42배 | **2.57배** (발 속도 테스트로 다시 계산) |
| 한삼 (§6.9 10-2) | 손목에서 1.78m | 손목에서 1.828m (팔 0.693 → 0.672m), 지름 0.16m. 방향은 새 손 뼈 기준 아래팔 → 손 방향으로 다시 맞춤 |
| 가면 위치 (§6.9 23번) | 머리 뼈 앞 0.137·위 0.07m | 앞 0.139·위 0.08m |
| 공격 판정 기준 (§6.9 1번) | 골반 뼈 | 골반 뼈(새 몸체) — 길이 2.2m 그대로. 골반이 0.07m 높아졌다 |

- 프리팹 `PF_Enemy_MiniBoss01`(여전히 `PF_Enemy` 베리언트): 물려받은 `SK_Mannequin`을 이 프리팹에서만 지우고 `KillerDoll_BaseBody`(모델 프리팹 인스턴스)를 넣었다. Animator(컨트롤러·루트 모션 끔·`AlwaysAnimate` 그대로)·`FootWaterEmitter`를 새 모델에 두고, 참조 5개(`NetworkAnimator.m_Animator`, `EnemyAnimatorDriver.TargetAnimator`, `WeaponTrace.BladeBase`, `BossIntroCameraDirector`·`BossIntroBodyDirector`의 `BodyAnimator`)와 한삼 2개를 옮겼다. `PF_Enemy`·금군·공용 마네킹 머티리얼은 그대로다.
- 바꾸지 않은 것: 충돌 캡슐·피격 영역(§6.9 10-1), 카메라 컷 구도 값, 꺾임 각도(§6.9 46번 — 같은 UE 뼈 구조라 그대로 씀).
- 검증: 콘솔 Error 0, EditMode 553/553 PASS(교체 직후 걷기 발 속도 테스트 1건 FAIL → 배수 2.57로 고친 뒤 PASS). 편집 모드 캡처(임시 오브젝트, 씬 더티 없음): 머티리얼 정상(흰 도자기 인형 톤), 가면이 얼굴 위쪽을 덮고 턱이 보임, 손 포즈·뒤틀림 끝 자세가 그대로 나옴. 편집 모드에서는 한삼 천 시뮬레이션이 돌지 않아 팔 방향 막대로 보이고, 캡처의 가면은 머리 기울기를 따르지 않는다(게임에서는 머리 뼈를 따라감).
- §5.17의 묶음 3 캡처 설명은 마네킹으로 찍은 것이다 — 이 절의 캡처가 Killer Doll 몸체 기준이다.
- **Play NOT RUN**: 걷기 미끄러짐, 한삼이 늘어진 모습, 돌진 판정 적중(골반 높이 변화), 가면이 얼굴에 맞는지, 2인.
