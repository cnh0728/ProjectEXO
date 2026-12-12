# 21 — 넋 미니보스 정식 모델·연희 넋, 3연격 중간 느린 구간 (+ 미니보스 수정 묶음)

결정: [DEC-182](../../../Decisions/EnemyBoss/DEC-182.md). 개발자 요청 (2026-12-10) 6건, 계획 "권장안대로 진행".

## 1. 미니보스 2 보상이 안 떨어짐
- 원인: `DA_ItemProgression` BR02의 `BossEnemy`가 비어 `PartyInventory.ServerGrantBossRewards`의 보스 비교가 늘 실패.
- 수정: BR02 → `DA_Enemy_MiniBoss02`. 등급 `Tier` 1(상급) 그대로. 검사: `AccessoryItemDataTests` (BR02 보스·상급).

## 2. 미니보스 2 상모 판정 — 변경 없음 (측정 근거)
`MiniBoss02HitMatchBenchmarkTests.HitMatch_CurrentPrefab_Reports` (60Hz, 플레이어 캡슐 0.4m·높이 0.4~1.4m, 보스 주변 격자 268칸):

| 공격 | 일치% | 닿아 보이는데 안 맞음(칸) | 맞는데 안 닿아 보임(칸) |
|---|---|---|---|
| P01 좌우 상모 | 94 | 0 | 15 |
| P02 앉아 상모 | 95 | 0 | 14 |
| P03 돌며 상모 | 97 | 0 | 9 |
| P04 점프 상모 | 93 | 2 | 18 |

- 판정은 이미 끈 본 9개(`Sangmo_00~08`)를 잇는 캡슐 = 선 판정이다.
- 판정 구간 동안 끈 뿌리 높이 3.3~3.8m(P01), 가장 낮은 점 0.3~0.7m — 플레이어 키(1.4m) 아래로 내려오는 건 끝쪽뿐이라 끝에 맞는 것처럼 보인다.
- 뿌리 쪽 쓸기(`SweepFromSegment` 4 → 0)·굵기(0.05 → 0.1)는 위 표상 놓치는 칸이 없어 바꾸지 않았다 (`MiniBoss02HitTraceTests`도 뿌리 쓸기 생략을 요구).

## 3. 미니보스 약점 전신 무작위
`DA_Enemy_MiniBoss01`·`02`의 `WeakPoint.Bones` = 최종보스와 같은 22개(Hips~RightHand, UpperChest). 모델에 없는 본은 `EnemyWeakPoint.Configure`가 건너뛴다.

## 4. 넋 소환 — 미니보스 정식 모델, 연희 추가
- 빌더: `Assets/Editor/FinalBossSpiritBuilder.cs` (메뉴 `ProjectEXO/Final Boss/Rebuild Spirits From MiniBoss Assets`). 미니보스 프리팹의 몸(`Yeoryeong_Body`·`SK_MB2_Yeonhui`)을 복사 → 천 시뮬레이션(MagicaCloth·콜라이더) 제거 → 원본 보스 루트를 가리키는 참조를 넋 루트의 같은 컴포넌트로 다시 연결 → 모든 메시 재질 `M_FinalBoss_Spirit`·그림자 끔 → `EnemyAnimatorDriver.TargetAnimator` 연결.
- 연희 넋: 미니보스 2의 `WeaponTrace`(채·소고 소켓)·`StrikeChains`(상모 끈·두 발)를 그대로 옮기고, 두뇌가 없으니 상모 끈 대기 자세는 `BoneChainMotion.StandaloneMotion` = 미니보스 2 `ChainMotionDefault`.
- `DA_Enemy_FinalBoss` 행동 19~21: `FB_S02 연희 넋 MB2_P01·P05·P06` (피해 19.8·49.5·26.4 = 원본 × 33/30, `bIgnoresPhasePower`, 가중치 0, `BlocksNext` 비움). `Spirit.Kinds`에 연희 추가. 연출 칸 3개 추가(비움 — 넋 공격은 넋 프리팹이 재생). **[2026-12-10 변경, DEC-187] P01 좌우 상모는 넋 소환 거리에서 닿지 않아 지웠다 — 행동 19·20 = P05·P06 (`23_SpiritFollow.md`).**
- `Boss.Summon.AloneRestSeconds` 2.6 → 4.7초 (나타남 0.8 + 연희 상모 3.8).
- shortcut: 넋 몸에 천 시뮬레이션이 없어 한삼·치마·상모 꼬리가 클립 자세로만 움직인다, 넋이 어색하다는 피드백이 오면 MagicaCloth를 남기고 소환 순간 비용을 잰다.

## 5. 공격 중간 느린 구간 (3연격)
- `FEnemyAttackDefinition.SlowClipStart`·`SlowClipSeconds`·`SlowSpeed` (기본 0 = 없음 → 다른 적 동작 그대로).
- 속도 계산 `AttackClipSpeedRules` (Core): 보통 배속 = (클립 − 준비 − 느린 구간 클립) ÷ (전체 − 준비 시간 − 느린 구간 시간). 구간: 준비 → 보통 → 느린 → 보통.
- `EnemyAnimatorDriver.PlayAttack`이 구간 시각을 한 번 계산해 두고, `EnemyAttackPlayback.Tick` → `TickAttackSpeed(경과)`가 구간이 바뀔 때만 `ActionSpeed`를 쓴다 (기존 `PlayAttackAfterLead` 대체, 준비동작만 쓰는 공격의 배속은 같음).
- 국무 FB_P01a·P02a (클립 2.3초): 준비 0.333→1.5초, 보통 1.0배, 클립 1.2~1.4초(2타 → 3타)를 0.5배 = 0.4초. 타 시점 1.6667 / 2.3667 / **2.7667**. 전체 3.4667 → 3.6667초.
- 위험: 2타 판정 창(0.2초)은 느린 구간 앞 절반만 덮는다 — 2타 휘두름 뒷부분은 판정 없이 보인다. Play에서 어색하면 2타 이후 `Active`를 따로 늘리는 항목이 필요하다.

## 6. 미니보스 1 재도전 컷씬
`DA_BossIntro_MiniBoss01.RetryStartStep` 1 → −1 (DEC-116과 같은 규칙). `BossIntroBeatTests`가 −1을 확인.

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| 관련 EditMode (보상·약점·속도 규칙·최종보스 데이터·넋 프리팹·컷씬) | PASS (아래 보고 참고) |
| EditMode 전체 | 1264개 중 무관 실패 6 (씬·셰이더 변형·튜토리얼 스프라이트 — 다른 진행 중 작업) |
| Play: 넋 2종 소환·연희 상모 판정·3연격 느린 구간·재도전 컷씬 생략 | NOT RUN |
| Play 1인 호스트: 미니보스 2 보상 드랍 (2026-12-12, 개발자 요청 "확인부탁해", AI 실행 1회) | PASS — 아래 |

### 미니보스 2 보상 Play 확인 (2026-12-12)
방법: `LV_DEV_Gyeongbokgung` Play → 1인 호스트(일간 토) → 실행 중에만 `PF_Enemy_MiniBoss02`를 플레이어 앞 8m에 생성·Spawn(씬 저장 안 함) → 컷씬(Intro, 이 동안 피해 무시) 끝난 뒤 `ServerDebugDamage(0.3)` 4회로 처치(실제 HP 피해 → `ServerDie` 경로).

| 항목 | 결과 |
|---|---|
| EditMode `AccessoryItemDataTests`·`BossRewardRulesTests` | PASS 13/13 |
| 처치 → BR02 지급 기록 | PASS — `HasGrantedBossReward("BR02")` true, BR01 false |
| 드랍 | PASS — `PF_Item_Qi_Fire_Superior` 1개(1인), 보스에서 1.4m, 네트워크 스폰됨. 색은 일간(토)이 아닌 무작위 |
| 재지급 차단 | PASS — 같은 처치를 한 번 더 처리해도 상급 드랍 1개 그대로 |
| 콘솔 Error | 5건, 모두 시험 방식 때문(전투 구역·컷 씬 기준점 없이 생성). 게임 코드 오류 없음. 종료 뒤 씬 더티 없음 |

NOT RUN: 2인일 때 2개가 서로 다른 색으로 떨어지는지(EditMode `RandomDistinct_TwoRewardsHaveDifferentElements`로만 확인), 정식 씬 `LV_Game_Gyeongbokgung`의 실제 전투 구역에서 처치.

## Play 체크리스트
1. 국무 페이즈 2 → 넋 여러 번 소환: 여령·연희 모두 정식 모델이 반투명으로 보이고, 연희 상모가 돌며 맞는지.
2. 국무 3연격: 2타 뒤 0.4초 동안 느려졌다가 3타. 2타 휘두름과 판정이 어긋나 보이지 않는지.
3. 미니보스 2 처치 → 상급 장신구 플레이어 수만큼 드랍.
4. 미니보스 1·2 전멸 후 재도전 → 컷씬 없이 바로 전투.
5. 활로 미니보스 약점 → 매번 다른 부위로 바뀜.
