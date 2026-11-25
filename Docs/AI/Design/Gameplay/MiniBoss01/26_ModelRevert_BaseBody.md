# 미니보스 1 §5.26 모델 되돌림 — KillerDollUnity_BaseBody, 키 3.6m 유지 (2026-11-24, DEC-097)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

- 목적: 정식 모델 `SK_MiniBoss01`과 흔들림·천 구현을 걷어 내고, 새 모델·MagicaCloth2를 붙이기 전까지 기본 휴머노이드로 둔다.
- 프리팹 `PF_Enemy_MiniBoss01`: `SK_MiniBoss01` 인스턴스(LODGroup·SpringChain×4·HansamClothProxy 포함) 삭제. `KillerDoll_BaseBody_Old` → `KillerDoll_BaseBody`로 켬, 위치 0·회전 0·균등 배율 **1.9337**(1.862m → 3.6m), 머리·발 뼈 배율 오버라이드 되돌림, `Hansam_Temp_L/R` 삭제. Body·Head·Eyes 렌더러 레이어 1 → 129(얼굴 조명 레이어 포함, 이전 몸 메시와 같음), 렌더러 화면 범위는 `SkinnedBoundsTool`로 다시 맞춤.
- 다시 연결한 참조 7곳: `NetworkAnimator.m_Animator`, `EnemyAnimatorDriver.TargetAnimator`, `EnemyWeakPoint.BodyAnimator`·`GlowTargets`(Body·Head 2개), `BossIntroCameraDirector.BodyAnimator`, `BossIntroBodyDirector.BodyAnimator`, `BossTwitch.BodyAnimator`. 연출·약점·피니셔·경련 데이터는 `HumanBodyBones`로 뼈를 찾아 그대로 동작한다.
- 판정 위치 재점검 (대기 자세 = `A_Hero_DualBlade_Idle` 0초, 키 3.6m 기준, 단위 m):

  | 항목 | 이전 `SK_MiniBoss01` | 지금 BaseBody | 판정 값 |
  |---|---|---|---|
  | 머리 꼭대기 | 3.22 | 3.18 | 피격 캡슐 높이 3.6 — 머리까지 덮음 |
  | 골반 | 1.81 | 1.67 | `AttackOrigin` 1.1 (플레이어 키 기준 고정, 변경 없음) |
  | 가슴 / 윗가슴 | 2.13 / 2.33 | 1.96 / 2.13 | 락온 2.4 (목 아래 높이, 약 0.2 위로 감) |
  | 머리 뼈 | 2.90 | 2.83 | 경고 3.9 (머리 위) |
  | 몸 정점 수평 거리 중앙값 / 90% | 0.35 / 0.90 | 0.47 / 1.10 | 피격 캡슐 반지름 0.75 |

  몸 비율은 거의 같고, BaseBody가 조금 더 굵다(90% 정점이 캡슐 밖 0.35m). 판정 값은 바꾸지 않았다.
- [같은 날, 개발자 "네, 고쳐 주세요"] 이동 블렌드 트리 재생 속도를 새 모델 발 속도에 맞춤: 걷기 `KillerDoll_WalkForward03` **1.55 → 1.67배**(발 1.85 → 2.00 m/s, `WalkSpeed` 2.0), 추적 `KillerDoll_RunForward03` **0.56 → 0.60배**(발 4.17 → 4.47 m/s, `MoveSpeed` 4.5). `AC_Enemy_MiniBoss01`에서 이 두 값만 바꿨다. EditMode 662/662 PASS.
- [같은 날, DEC-098] 전투 중 경련 `BossTwitch` 제거: 코드 3개·데이터·테스트 8개 삭제, 프리팹 컴포넌트·컨트롤러 태그 `NoTwitch` 4개 제거, F3 치트의 경련 끄기 줄 제거. 걷기·추적 클립과 머리 떨림 8° 검사는 유지. EditMode 654/654 PASS.
- 남은 점: 씬 `LV_Game_Gyeongbokgung`에 없어진 렌더러 2개를 가리키는 쓰이지 않는 오버라이드(AABB)가 남아 있다(동작 영향 없음).
