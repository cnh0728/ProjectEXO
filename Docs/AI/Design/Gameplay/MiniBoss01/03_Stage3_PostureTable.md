# 미니보스 1 §5.2 3단계 — 태세 감소 표·단독 축적 끄기 (2026-11-16, DEC-067)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

기존 태세 규칙(`CoopMarkRules`)에 옵션 2개를 더했다. 둘 다 기본값이 기존 동작이라 훈련 보스·금군은 바뀌지 않는다.

| 옵션 (`FCoopRuleConfig`) | 기본 | 미니보스 1 | 동작 |
|---|---|---|---|
| `bSoloHitsBuildGroggy` | true | **false** | false면 `ApplyGroggyDamage`(DEC-051 단독 적중 축적)가 아무것도 하지 않는다 → 태세는 연계 완성으로만 감소, 한 명만 남으면 줄지 않음 (기획 3-3) |
| `bUsePostureTable` | false | **true** | true면 연계 완성 시 식 대신 `PostureDamageNoPrimary`·`OnePrimary`·`TwoPrimary`(10·20·50) 중 주스킬 인원에 맞는 값을 쓴다 |

- 식을 표로 바꾼 이유: 기획 수치 10·20·50은 배수가 1·2·5라 기존 식 `기본량 × (1 + 인당 보너스 × 인원)`으로 만들 수 없다.
- 변경 지점: `CoopMarkRules.ProcessHit`(표 선택), `CoopMarkRules.ApplyGroggyDamage`(옵션 검사), `PostureFormula.ComputePostureDamageFromTable`(신규).
- 그로기 4초·받는 피해 ×2는 기존 필드(`GroggyDuration`·`StateMultiplierGroggy`) 값만 넣으면 된다.
- **미니보스 1 데이터 에셋(`DA_Enemy_MiniBoss01`)은 아직 없다** — 위 값은 5단계에서 에셋에 넣는다. 지금은 테스트가 같은 설정으로 규칙만 확인한다.
