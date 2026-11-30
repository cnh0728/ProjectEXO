# 최종보스 3단계 — 넋 소환 (FB_S01, 여령)

상태: implemented (2026-11-27), 컴파일 Error 0, EditMode 731/731 PASS (신규 7), Play·2인 NOT RUN. 결정: DEC-107.

## 목적
페이즈 2에서 국무의 타겟이 아닌 플레이어 앞에 여령의 넋을 띄워 미니보스 1 행동 1회(MB1_P05·P06·P08 중 무작위)를 쓰게 한다. 언제 소환할지(페이즈 2·쿨타임 15초·40%·꽃비 직후 고정·혼자면 국무 공격 쉼)는 1단계 `BossRules`가 정하고, 이 단계는 **누구에게·무엇을·어떻게 띄우는지**를 맡는다.

## 구조 (선택과 근거)
- **넋은 네트워크 오브젝트가 아니다.** 호스트가 `SummonSpiritRpc`로 (종류·공격 번호·인스턴스 번호·위치·방향)을 보내고, 각 피어가 프리팹을 로컬로 띄운다. NetworkManager 프리팹 목록을 건드리지 않고, 수명 2~3초짜리 오브젝트의 스폰·디스폰 비용을 피한다.
- **넋 공격은 보스 `Attacks` 배열 안의 항목**(Weight 0)이다. 그래서 호스트의 기존 경로(인스턴스 번호 → 공격 데이터 → 피해·가드 계산)를 그대로 쓴다. 피해 값은 데이터에 최종값(기획: 여령 40.76 / 44.19)을 넣고 `bIgnoresPhasePower`를 켠다 (4단계 데이터).
- **판정**: 넋 프리팹의 `EnemyAttackPlayback`·`WeaponTrace`(또는 2단계 판정 모양)가 `FTraceHit.AttackerRoot = 넋`으로 친다 → 패링 각도·넉백 방향은 넋 기준. 맞은 플레이어의 보고만 `BossSpirit.ReportOwner`(소환한 보스)로 보낸다 (`NetworkPlayer.CombatRelay.cs:39`).
- **연계 표식 없음**: 넋에는 `Hurtbox`가 없어 맞지 않으므로 표식이 생기지 않는다. 넋 공격을 패링해도 보스 경직을 주지 않는다 (`NetworkEnemy.cs:354`).

## 흐름
1. `EnemyBrain.BossSummonRequested` → 호스트 `NetworkEnemy.Summon.cs:38`
   - 대상: 보스 타겟이 아닌 첫 생존 플레이어, 혼자면 그 사람 (`BossSummonRules.PickVictimIndex`)
   - 종류 균등 → 그 종류의 공격 균등 (`BossSummonRules.PickUniform`)
   - 위치: 대상 정면(수평) `SpawnDistance`(2m), 대상을 바라봄
   - 타 수만큼 인스턴스 번호 예약 (`:157`, 보스 공격과 같은 함수)
2. 각 피어 `SummonSpiritRpc` (`:120`) → `BossSpirit.Begin` (`Gameplay/Enemy/BossSpirit.cs:19`): `AppearSeconds`(0.8초) 뒤 공격 1회 → 끝나면 사라짐 (`:39`)
3. 예외
   - 나타나는 중 대상이 쓰러짐·끊김 → `DismissSpiritRpc` (판정 없음) (`:88`)
   - 국무 사망 → 즉시 소멸 (`NetworkEnemy.DeathReset.cs:90`)
   - 전멸 재도전 → 삭제 (`NetworkEnemy.DeathReset.cs:196`)
   - 국무 그로기 → 넋은 끝까지 (아무것도 하지 않음)
   - 보스 디스폰 → 로컬 넋 삭제

## 데이터 (`FEnemyCombatConfig.Spirit`, `FEnemyCombatConfig.cs:102`)
| 필드 | 뜻 | 최종보스 값(4단계) |
|---|---|---|
| `AppearSeconds` | 나타나는 시간 | 0.8 |
| `SpawnDistance` | 대상 정면 거리 | 2 |
| `Kinds[]` | 넋 종류(프리팹 + 공격 번호들) | 여령 1종: MB1_P05·P06·P08 사본. 재인은 미니보스 2 이후 항목 추가 |

넋 프리팹 조건(테스트가 검사): `BossSpirit` + `EnemyAttackPlayback`, `NetworkObject`·`Hurtbox` 없음. 공격 항목은 Weight 0·구간 가중치 없음·`Kind = Attack`.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| EditMode 전체 | PASS 731/731 |
| 신규 `BossSummonTests` 7개 (대상 선택 4·균등 선택·넋 공격 판별·전 적 데이터 넋 설정 검사) | PASS |
| 실제 소환·넋 공격 적중·패링(피해만 무효)·가드 풀림·대상 쓰러짐 시 흩어짐·사망 시 소멸·2인 | NOT RUN (넋 프리팹·최종보스 데이터는 4단계) |

## 남은 위험
- 소환체는 한 번에 하나만 추적한다 (`shortcut:` 주석, `NetworkEnemy.Summon.cs:34`). 쿨타임(15초)이 수명보다 길어 문제없지만, 쿨타임을 줄이면 목록으로 바꾼다.
- 피어마다 RPC 받는 시각만큼 넋 시작이 어긋난다. 판정은 맞는 플레이어 자기 화면 기준이라 공정성 문제는 없다.
- 넋 공격의 돌진 이동(`LungeDistance`)은 넋이 두뇌 없이 제자리라 적용되지 않는다. MB1_P05·P06·P08을 2m 앞에서 쓰므로 사거리 안이다 — Play에서 확인.
- 흩어짐 연출(나비)·반투명 머티리얼은 4단계 임시 아트.
