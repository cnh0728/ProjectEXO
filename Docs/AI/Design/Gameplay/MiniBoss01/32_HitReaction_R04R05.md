# 미니보스 1 §5.32. 7단계 — 피격 들썩임 R04 · 강공격 경직 R05
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 결정: [DEC-112](../../../Decisions/EnemyMiniBoss01/DEC-112.md)

## 목적
기획 5-3(11/27판) R04·R05·N15를 넣는다.
- **R04 피격 들썩임:** 강공격이 아닌 공격(일반·회피·반격)에 맞으면 상체만 들썩인다. 하던 행동·판정·이동은 그대로.
- **R05 강공격 경직:** 강공격(충전 포함)에 맞고 경직 저항이 아니면 하던 행동을 끊고 0.6초 경직한다. 경직이 끝나면 5초 동안 경직 저항(그동안 강공격은 R04만).
- 원거리는 반응 없음. 그로기·페이즈 전환·전투 전에는 반응 없음. 같은 프레임 두 강공격은 R05 1회. 경직 중 태세 0이면 그로기 우선.

## 기존 동작
보스는 피격 반응이 없었다(패링 경직 `ParriedStaggerDuration` 0). 애니메이터 레이어 1개, `Hit` 상태는 영웅 쌍검 피격 클립으로 쓰이지 않았다.

## 클립 측정과 선택 (개발자 선택)
- `KillerDoll_StaggerBack01` 1.333초(기획 1.37초). 보스 크기(모델 배율 1.934 × humanScale 1.024)로 뒤로 2.4m 물러난다. 이동은 0~0.75초의 휘청이는 구간에 몰려 있고, 0.73초 이후는 회복 동작뿐이다.
- 제자리로 재생하면 발이 2m 넘게 미끄러진다. 편집 모드 미리보기로 세 안(회복 구간만 / 앞 0.3초 + 밀기 / 전체 + 2.4m 밀기)을 비교해 개발자가 **앞 0.3초 + 밀기**를 골랐다.
- 그래서 R05 = 앞 0.3초를 1배속 재생 → 0.3초 동안 원래 자세로 블렌드(합계 0.6초), 그 0.3초 동안 클립 루트 이동 곡선대로 보스를 뒤로 **0.90m** 옮긴다. 원래 발 위치와 같다(편집 모드 확인: 제자리 클립의 왼발 +0.68m − 밀기 0.90m = −0.22m, 원본 −0.22m).

## 설계
| 위치 | 내용 |
|---|---|
| `Scripts/Combat/Core/BossHitReactionRules.cs` (새 파일) | `Resolve` → `None/Light/Heavy`, 경직 끝 = 지금 + 0.6, 저항 끝 = 경직 끝 + 5. `DelayNextAttack`: 경직 끝 + 공격 사이 간격(0.4~1초)보다 먼저 공격하지 않게 |
| `Scripts/Combat/Data/FBossHitReactionConfig.cs` (새 파일) | 사용 여부, 경직 스킬 `[HeavyAttack]`, 반응 없는 스킬 `[Ranged]`, 경직 0.6, 저항 5, 클립 2개 참조, 밀기 곡선·거리 |
| `Scripts/Combat/Data/FEnemyCombatConfig.cs:158` | `BossHitReaction` 필드 (기본 꺼짐) |
| `Scripts/Networking/NetworkEnemy.BossHitReaction.cs` (새 파일, partial) | 호스트 판정 → Heavy면 `Brain.BeginBossStagger` + `DelayNextAttack` + 기존 `StaggerRpc`(모든 쪽 `Playback.Cancel` + `Hit` 트리거), Light면 `BossHitLightRpc`(`HitLight` 트리거) |
| `Scripts/Networking/NetworkEnemy.PlayerHits.cs:173` | 적중 처리 끝(그로기 판정 뒤)에서 호출. 피해 타입은 원래 누른 공격(패링 강화 강공격 = 강공격) |
| `Scripts/Networking/NetworkEnemy.DeathReset.cs:195` | 체크포인트 리셋 때 저항 지움 |
| `Scripts/Gameplay/Enemy/EnemyBrain.BossStagger.cs` (새 파일, partial) | 경직 시작 때 방향(보스 뒤)·거리를 정하고 매 프레임 `곡선 진행도 차 × 거리`만큼 이동 |
| `Scripts/Gameplay/Enemy/EnemyBrain.cs:260`, `:397` | 보스 경로: 경직 중이면 `BossStaggerMotion`(기존 `Arena.ClampMotion` → `CharacterController.Move`를 지나 벽·구역 경계에서 멈춤). 리셋 때 밀기 중지 |
| `Scripts/Gameplay/Enemy/EnemyAnimatorDriver.cs:12`, `:137` | 트리거 `HitLight`, `PlayHitLight()` (`ActionSpeed`를 건드리지 않음) |
| `Animation/Enemy/AC_Enemy_MiniBoss01.controller` | 트리거 `HitLight`. 베이스 `Hit` 상태 클립 → `A_MiniBoss01_HitHeavy`, 나가는 전이 끝 시점 1.0·0.3초. 새 레이어 `UpperBodyHit`(가산, 가중치 1, 상체 마스크): `Empty` ← → `HitLight`(Any State, 0.05초 진입, 다시 맞으면 처음부터, 0.2초에 0.1초 블렌드로 나감) |
| `Art/Animation/MiniBoss_01/A_MiniBoss01_HitHeavy.anim` (새 파일) | StaggerBack01 0~0.3초, 반복 끔, 수평 이동 굽지 않음 |
| `Art/Animation/MiniBoss_01/A_MiniBoss01_HitLight.anim` (새 파일) | StaggerBack02 0~0.3초, 반복 끔, 수평 이동 굽지 않음 |
| `Art/Animation/MiniBoss_01/Masks/AM_MiniBoss01_UpperBody.mask` (새 파일) | Humanoid: Body·Head·팔·손가락·손 IK 켬, Root·다리·발 IK 끔 |
| `Data/Combat/DA_Enemy_MiniBoss01.asset` | `BossHitReaction` 켬, 위 값, 밀기 0.90m·곡선 10키 |

### 2인 동기화
- 판정·경직·저항·밀기는 호스트만 한다. 위치는 서버 권한 NetworkTransform이 보낸다.
- `Hit`·`HitLight` 트리거는 호스트의 `NetworkAnimator.SetTrigger`가 게스트에 보낸다(NGO 2.x `NetworkAnimator.SetTrigger`: 서버만 보내고, 비소유 클라이언트의 호출은 무시). 게스트도 RPC에서 같은 함수를 부르지만 아무 일도 하지 않는다 — 기존 공격 트리거와 같은 경로.
- 두 번째 레이어 상태 변화도 NetworkAnimator가 레이어별로 감시해 보낸다. 레이어 가중치는 1로 고정이라 가중치 동기화는 쓰지 않는다.
- 판정 창은 `StaggerRpc`가 모든 쪽에서 `Playback.Cancel()`로 닫는다.

## 검증
- 컴파일 Error 0. EditMode **730/730 PASS** (2026-11-30, 새 테스트 7개).
- 새 테스트 `Tests/EditMode/BossHitReactionTests.cs`: 경직 뒤 5초 저항·저항 중 강공격은 들썩임·저항이 늘지 않음, 같은 프레임 두 강공격은 1회, 원거리·반응 불가 상태는 없음·리셋, 공격 간격이 경직 끝에서 시작, 데이터 = 기획 값, 애니메이터 상태·레이어·마스크·트리거가 데이터 클립과 맞음·클립+블렌드 = 경직 시간, 밀기 곡선 = 클립 루트 이동·밀기 거리 = 클립 이동 × 모델 크기.
- **Play 2인 (2026-11-30, 개발자 지시 "AI가 2인으로")**: `LV_DEV_Gyeongbokgung`, MPPM Player 2(`AutoJoin`), 컷씬 건너뜀. 적중은 호스트 수신 경로 `ServerApplyMeleeHit`에 호스트·게스트 플레이어로 직접 넣었다(매 적중 전 태세 초기화, HP 유지).

| 항목 | 관찰 (호스트) | 판정 |
|---|---|---|
| R04 공격 중 일반공격 | P01 재생 중 → `Light`, P01 계속 재생, 상체 레이어 `Empty→HitLight`, 0.3초 뒤 `HitLight→Empty` | PASS |
| R05 공격 중 강공격(충전 0) | P02 재생 중 → `Heavy`, 재생 끊김, 베이스 `Hit` | PASS |
| R05 밀기 | +0.11초 0.38m → +0.22초 0.66m → +0.31초 0.90m, 이후 멈춤, 방향 = 보스 뒤(내적 1.00) | PASS |
| R05 경직 시간 | 경직 끝 +0.60초, `Hit→Locomotion` 블렌드 +0.4~0.6초 | PASS |
| 저항 | 1차 경직 60.70초 → 저항 끝 66.30(= +5.6). 62.71초 충전 강공격 → `Light`(상체 들썩임) | PASS |
| 게스트 강공격 | 저항 끝 뒤 게스트 강공격 → `Heavy`, 밀기 0.90m·경직 0.60초 동일 | PASS |
| 같은 프레임 두 강공격 | 호스트 `Heavy` → 게스트 `Light`, 저항 1회(77.93) | PASS |
| 원거리 / 회피공격 | 원거리 `None`, 회피공격 `Light` | PASS |
| 도약 중 강공격 | M02 재생 중 맞음 → 끊김·경직 (도약 이동도 멈춤) | 참고 |
| 경직 뒤 다음 공격 (두 플레이어 구역 안, 3회) | 경직 끝 +0.62초 P05, +0.77초 P03 (간격 0.4~1초 안). 1회는 +0.03초 P04 — 밀려서 대상과 4m가 된 뒤 다시 들어오며 **4m 진입 돌진**(기획 N12: 공격 사이 간격이 남아 있어도 적용) | PASS (진입 돌진은 기존 규칙) |
| 콘솔 / 씬 | 호스트 Error 0, 종료 후 씬 3개 더티 없음, 컨트롤러 더티 없음, Player 2 비활성화 | PASS |
| 게스트 화면 | 게스트 에디터가 MCP에 연결되지 않아 직접 기록하지 못함 | NOT RUN |

- 첫 실행에서 경직 뒤 3초 동안 공격이 없었던 것은 대상이 구역 밖의 게스트(15.9m)로 바뀌어(타겟 3회 전환) 쫓기만 했기 때문이다. 경직과 무관(두 플레이어를 구역 안에 둔 두 번째 실행에서 확인).
- **게스트 화면 체크리스트 (개발자 확인 필요):** Player 2 창에서 ① 일반공격에 맞을 때 공격 동작은 이어지고 상체만 들썩이는지 ② 강공격에 맞으면 동작이 끊기고 뒤로 휘청이며 호스트와 같은 위치(약 0.9m 뒤)로 밀리는지, 발이 미끄러지거나 순간이동하지 않는지 ③ 경직 0.6초 뒤 자연스럽게 서기 자세로 돌아오는지 ④ 5초 안에 다시 강공격하면 들썩임만 나오는지.

## 위험·남은 것
- 기획은 "StaggerBack01 1.37초를 2.3배로 0.6초"지만 앞 0.3초 + 0.9m 밀기로 바꿨다(개발자 선택). 기획자 확인 필요.
- 강공격에 보스가 0.9m 밀린다. 근접 거리 1.5m 경계에서 다음 공격 종류가 바뀔 수 있다.
- 프리팹 `PF_Enemy_MiniBoss01`의 NetworkAnimator 전이 목록(에디터가 OnValidate로 만드는 직렬화 목록)은 다시 저장하지 않았다. 에디터 Play는 로드 때 다시 만들어 영향이 없지만, 빌드 전에 프리팹을 한 번 열어 저장하면 새 레이어가 목록에 들어간다(기존 Attack8·9 추가 때와 같음).
- 임시 아트: 클립 2개는 KillerDoll 팩 동작. 정식 Humanoid 모델이 오면 마스크는 그대로 쓰고 클립·밀기 곡선·거리를 다시 만든다(`MiniBoss01HeavyStagger_PushFollowsClipRootTravel`이 어긋남을 잡는다).
- 편집 모드 미리보기 렌더에서 머리 메시가 몸과 떨어져 보였다(미리보기 렌더 문제로 판단, 게임 화면 확인 필요).
- 임시값: §6.9 표 74·75번([93_TempValues_Finisher_Blood.md](93_TempValues_Finisher_Blood.md)).
