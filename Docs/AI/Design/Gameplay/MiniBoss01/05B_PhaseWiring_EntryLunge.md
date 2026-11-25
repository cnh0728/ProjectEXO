# 미니보스 1 §5.5 5-B단계 — 페이즈 연결·진입 돌진 (2026-11-16)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md)

### 페이즈 전환 연결
- `EEnemyState.PhaseChange = 8` 추가 (개발자 승인, 기존 0~7 유지). 표시·동기화용.
- `NetworkEnemy`가 매 틱 `Brain.BossHealthRatio`(HP ÷ 최대 HP)를 넣고, `EnemyBrain.TickBoss`가 `BossRules.TickPhase`를 부른다. 시작·종료는 `BossPhaseChanged` 이벤트 → `NetworkEnemy.OnBossPhaseChanged`가 `StateValue`를 `PhaseChange` ↔ `Normal`로 바꾼다.
- **무적**: 전환 연출 중(`BossRuleState.bPhaseTransitioning`)에는 `ServerApplyMeleeHit`이 적중을 통째로 무시하고(피해·넉백·표식·태세 없음, 기존 연계 표시는 유지), `ServerApplyHpDamage`가 지속 피해(불씨 틱)도 막는다 → 연출 중 HP 0이 될 수 없다.
- **공격력 배율**: 호스트가 플레이어 피해를 낼 때(`ServerResolveIncomingAttack`) `BossRules.GetAttackPowerMultiplier`를 곱한다. 미니보스 1 페이즈 2 = ×1.3 (P07 51 → 66.3).
- **전환 후 첫 공격(N07) 거리 맞추기**: 고정 공격의 사거리보다 가까우면 타겟을 본 채 걷기 속도로 뒤로 물러나고, 멀면 일반 접근. 전환 연출 중에는 제자리.
- **대기 제한(기획에 없는 안전장치)**: `FBossPhaseConfig.FirstAttackMaxWait` 3초. 연출이 끝난 뒤 이 시간 안에 사거리를 못 맞추면 고정을 풀고 평소대로 고른다 — 플레이어가 계속 붙어 있거나 보스가 벽에 막히면 공격을 영영 안 하게 되는 것을 막는다. 0 이하면 제한 없음.

### 진입 돌진 (N12)
`BossRules.TickEntryLunge` — 다가가던 중 타겟이 `EntryLungeRange`(5m) 안으로 들어온 틱에 `EntryLungeChance`(0.7) 확률로, 공격 사이 간격이 남아 있어도 그 거리에서 쓸 수 있는 공격(돌진 구간)을 바로 쓴다. 전투 첫 공격 전·공격 재생 중·전환 연출 중·전환 후 첫 공격 대기 중에는 적용하지 않는다. 들어온 순간 한 번만 판정한다.

### 알려진 단순화
- **가드 시 기력 소모는 배율 전 피해 기준**: 페이즈 2에서 연격을 가드하면 호스트의 HP 계산은 ×1.3 피해를 쓰지만, 소유자 클라이언트가 깎는 기력은 배율 전 값이다. 맞추려면 공격 재생 RPC에 배율을 실어야 하는데 메시지 형식 변경이라 승인 사항 — 제안으로 남긴다.
- **전환 연출 동작·이펙트 없음**: 상태 값만 바뀌고 2초 동안 제자리에 서 있는다 (`ANI_MB1_PhaseChange`·`FX_MB1_Phase2` 에셋 없음).
- 뒤로 물러날 때 걷기 애니메이션이 앞으로 걷는 동작으로 나온다 (임시 모델).
- 타겟이 바뀌어 거리가 갑자기 5m 안이 되는 경우도 "진입"으로 본다.
