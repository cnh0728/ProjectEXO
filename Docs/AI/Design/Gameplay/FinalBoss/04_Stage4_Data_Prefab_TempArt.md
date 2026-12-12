# 최종보스 4단계 — 데이터·프리팹·임시 아트

상태: implemented (2026-11-28), 컴파일 Error 0, EditMode 740/740 PASS (신규 9), 깨진 참조 0, **1인 Play 2026-11-30 PASS (광역·꽃비 클립이 몸을 띄움 — 임시 클립 문제)**. 결정: DEC-107.

## 개발자 결정 (2026-11-28)
- 임시 모델: 마네킹(`PF_Enemy`) 키 2.1m + 프리미티브 고깔·부채·방울
- 임시 애니메이션: **최종보스 전용 AC**(`AC_Enemy_FinalBoss`) — 주인공 클립을 행동별로 연결해 자세로 구분 가능하게
- 사운드: VARCO Sound로 방울 길게 / 방울 짧게 / 광역 쇠붙이 3종
- 꽃비: 기획은 "패링 불가·가드 가능"이지만 DEC-060(패링 불가 = 가드 불가)과 충돌 → **패링·가드 둘 다 가능**으로 함 (개발자 선택)

## 만든 에셋
| 에셋 | 내용 |
|---|---|
| `Assets/Data/Combat/DA_Enemy_FinalBoss.asset` | 미니보스 1 데이터를 복사(태세 표·그로기 4초 ×2·약점 본 목록·가드 불가 예고 이미지 유지) 후 국무 값으로 바꿈. 행동 18개 (아래 표) |
| `Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller` | `AC_Enemy` 복사 + 트리거·상태 12개(`FB_*`), 속도 = `ActionSpeed` |
| `Assets/Prefabs/PF_Enemy_FinalBoss.prefab` | `PF_Enemy` 베리언트. 데이터·AC 교체, 몸 흰색·로고 홍색, 소품 `Prop_Gokkal`(머리)·`Prop_Fan`(오른손)·`Prop_Bell`(왼손), `EnemyFeedbackPlayer`·`BossHealthBarSource` 추가, `몸 크기 맞추기`로 2.1m. NGO 프리팹 목록 자동 등록 |
| `Assets/Prefabs/PF_FB_Spirit_Yeoryeong.prefab` | 미니보스 1 프리팹을 풀어 네트워크·두뇌·이동·Hurtbox·연출 컴포넌트를 빼고 `BossSpirit` 추가, 모든 렌더러 반투명 `M_FinalBoss_Spirit`, 그림자 끔. 크기는 미니보스 1 그대로(3.6m — 판정이 원래 행동과 같게) |
| `Assets/Prefabs/Weapons/PF_Projectile_FB_Earth.prefab` | 화살 프리팹 복사, 메시를 황토빛 발광 구(0.6m)로 |
| `Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset` | 행동별 예고·판정 이펙트·소리, 전투 중 나비, 사망 나비 흩어짐, 페이즈 전환 방울 |
| `Assets/Data/UI/DA_BossHealthBar_FinalBoss.asset` | 미니보스 1 체력바 복사, 이름 "국무" |
| `Assets/Art/Characters/FinalBoss/Materials/M_FinalBoss_*` | 임시 재질 (흰 #E9E4DE, 홍 #A8172B, 금 #C9A24A, 분홍, 부채, 넋 반투명, 투사체) |
| `Assets/Art/VFX/FinalBoss/FX_FB_*` | 임시 파티클 8종 + `M_FX_FinalBoss_Particle` |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_*.wav` | 방울 길게 2.6초, 방울 짧게 0.25초, 짧게 ×3(~~0.4초~~ → 0.6초 간격, 2026-12-04 [13단계](13_Stage13_RangedB_FanTriple.md) — 원거리 2 발사와 맞춤), 쇠붙이 1.05초 |

## 행동 표 (`DA_Enemy_FinalBoss.Attacks`)
피해 = 공격력 33 × 기획 배율 (페이즈 2 ×1.3은 호스트가 곱함). 가드 가능 근거리는 `StaminaDamage` 101 = 가드 즉시 풀림 (미니보스 1과 같은 방식, DEC-084).

| # | 행동 | 구간 가중치 | 트리거 → 클립 | 예고/판정/빈틈(초) | 판정 | 피해 | 패링/가드 | 비고 |
|---|---|---|---|---|---|---|---|---|
| 0 | P01a 연격1 1~3타 | 0~2.5: 17.5 | FB_Combo13 → DualBlade_Combo_01 | 0.5 / 0.2×3(간격 0.35) / 0.5 | 무기 | 23.1 | O/O | → 1 연결 |
| 1 | P01b 4·5타 회전 | – | FB_Spin45 → Combo_06_3 | 0.15 / 0.2×2 / 0.7 | 원 2.5m | 23.1 | O/O | |
| 2 | P02a 연격2 1~3타 | 0~2.5: 17.5 | FB_Combo13 | 0과 같음 | 무기 | 23.1 | O/O | → 3 연결 |
| 3 | P02b 4·5타 추격 | – | FB_Chase45 → Combo_07_2 | 0.3 / 0.2×2 / 0.7 | 무기, 전진 1.5m | 23.1 | O/O | |
| 4 | P03 내려찍기 | 0~2.5: 12.5, 2.5~4: 25 | FB_Slam → Attack_StingDown | 0.8 / 0.2 / 0.5 | 직사각형 4 × 1.2m | 49.5 | X/X | 넉백 1 |
| 5 | P04 휘두르기 | 0~2.5: 12.5, 2.5~4: 25 | FB_Sweep → Combo_04 | 0.8 / 0.25 / 0.95 | 부채꼴 3.5m 150° | 33 | O/O | 넉백 1 |
| 6 | P07 광역 | 0~2.5: 15, 2.5~4: 20 | FB_Burst → Sword_Combo_Attack_Wave_05_03 (2026-11-30, 전 Archer_Skill02) | 1.0 / 0.3 / 1.2 | 원 4m | 59.4 | X/X | 쿨타임 10초, 넉백 2 |
| 7 | M01 물러나기 | 0~2.5: 25 | FB_Retreat → Step_Back2 | 0.15 / 0.35 / 0.17 | 없음 | – | – | 3m |
| 8 | 다가가기 | 2.5~4: 30 | – | – | – | – | – | 2.5m까지 걷기 |
| 9 | P08a 돌진 | 4~10: 50 | FB_Dash → Attack_Sliding | 0.6 / 0.8 / 0.1 | 직사각형 1.5 × 1.4m, 돌진 8m | 33 | X/X | 첫 공격 제외, → 10 연결, 넉백 2 | **→ DEC-208로 교체, `24_FlashDash.md`**
| 10 | P08b 휘두르기 | – | FB_DashSweep → Combo_01_3 | 0.2 / 0.25 / 1.0 | 부채꼴 3m 150° | 33 | O/O | 넉백 1 |
| 11 | P05 원거리1 관통 | 4~10: 25, 10~: 30 | FB_BellLong → Archer_Skill01 | 1.2 / 0.1 / 1.1 | 투사체 반지름 0.6, 20m/s × 1초, 관통 | 42.9 | ~~X/X~~ O/O (DEC-132) | 예고 = 방울 길게 |
| 12 | P06 원거리2 세 갈래 | 4~10: 25, 10~: 30 | FB_BellTriple → Archer_Combo01_All | ~~0.5 / 0.1×3(간격 0.3) / 0.6~~ → 0.9 / 0.1×3(간격 0.5, 발사 0.9·1.5·2.1) / 0.6 ([13](13_Stage13_RangedB_FanTriple.md), DEC-144) | 투사체 반지름 0.4, 발마다 조준 | 23.1 | ~~X/X~~ O/O (DEC-132) | 판정 = 방울 짧게 ×3 |
| 13 | 추적 | 10~: 40 | – | – | – | – | – | 10m까지 추적 |
| 14 | P09 꽃비 | – (페이즈 2 고정 첫 공격) | FB_FlowerRain → MiniBoss01_IntroTwist (2026-11-30, 전 Archer_Skill03) | 0.3 / 0.2×3(간격 0.3) / 0.9 | 원 60m (경기장 전체) | 26.4 | **O/O** | 배율 ×1.3 제외 |
| 15~17 | S01 여령 넋 (MB1_P05·P06·P08 사본) | – | Attack0 (미니보스 1 AC) | 미니보스 1과 같음 | 무기 | 40.76 / 40.76 / 44.19 | O/O | 배율 제외, 넋 프리팹이 재생. 가드 = 뚫림 + 경직 0.8초·피해 0 (2026-11-30 DEC-110에 맞춤, `GuardBreakStun` 0.8·`StaminaDamage` 0) |

규칙 값: HP 14000, 태세 100, 추적 4.5 / 걷기 2 m/s (4m 안 걷기), 공격 사이 0.8~1.3초 → 페이즈 2 0.5~1.0초, 타겟 전환 2회, 등 뒤 타겟 변경 끔, 진입 돌진 끔, 전원 진입 시작, 구역 잠금, 처치 후 리스폰 없음, 넉백 면역, 패링 경직 0. 페이즈 2: HP 60%, 무적 2초, ×1.3, 첫 공격 14번(꽃비), 직후 넋 소환 고정, 이후 15초·40%.

## 임시값 (기획 [TBD] — 에셋 확정 후 데이터만 바꾼다)
1. 모든 예고·판정·빈틈 시간, 타 사이 간격 (위 표)
2. 판정 크기: 회전 원 2.5m, 내려찍기 4 × 1.2m, 휘두르기 3.5m 150°, 광역 4m, 돌진 1.5 × 1.4m · 이동 8m, 돌진 뒤 휘두르기 3m 150°, 꽃비 60m
3. 투사체 속도 20m/s, 수명 1초(=20m), 발사 위치 (0, 1.4, 0.6) → 2026-12-02 P05·P06은 오른손 뼈 위치 ([11](11_Stage11_AnimSwap.md))
4. 물러나기 시간(0.67초), 연격 2 전진 1.5m
5. 클립 선택 전부 (주인공 쌍검·활 클립 — 부채·방울 동작 아님)
6. `StopDistance` 1.5m

## 임시 아트 (DEC-101 — 정식본으로 바꿀 것)
| 항목 | 임시본 | 정식본 |
|---|---|---|
| 국무 모델 MDL_FB | ~~마네킹 + 흰/홍 재질 + 캡슐 고깔·평판 부채·구 방울~~ → 2026-11-30 6단계에서 교체 ([06](06_Stage6_FormalModel_Weapons.md)) | 정식 후보 적용됨. `몸 크기 맞추기`는 국무에 쓰지 않음 (06 "크기") |
| 애니메이션 ANI_FB_* | ~~주인공 쌍검·활 클립 12개~~ → 2026-12-02 한손검·KillerDoll 복제본 + AI 제작 부채질 3종 ([11](11_Stage11_AnimSwap.md)) | 구매/제작 클립을 `AC_Enemy_FinalBoss` 상태에 연결, 데이터 `Clip` 교체 |
| 넋 MDL_MB1_Spirit | 미니보스 1 모델 + 반투명 재질 | 같은 방식 유지 가능, 나타남·흩어짐 이펙트 추가 |
| FX_FB_Wood/Fire/Earth/Metal/Water | 단색 파티클 버스트 | 오행별 정식 이펙트 |
| FX_FB_FlowerRain | 붉은 파티클 300개 낙하 (20 × 20m, 높이 8m) | 꽃잎 메시·텍스처 |
| FX_FB_Butterfly / ButterflyBurst | ~~흰 점 파티클~~ → 2026-12-02 코드로 그린 나비 텍스처 + 가로 크기 날갯짓 ([10](10_Stage10_ButterflyProjectile.md)) | 나비 플립북 |
| 원거리 투사체 (P05·P06) | ~~황토 발광 구 `PF_Projectile_FB_Earth`~~ → 2026-12-02 불꽃 나비 `PF_Projectile_FB_Butterfly(Large)` ([10](10_Stage10_ButterflyProjectile.md)) | 나비 플립북·정식 텍스처 |
| FX_FB_Spirit (넋 나타남·흩어짐) | **없음** (반투명 재질만) | 추가 필요 |
| 방울·쇠붙이 소리 | VARCO 생성 3종 (후보는 `Audio_Candidates/FB_*`, fileId는 `fileIds.txt`) | 개발자 청취 후 교체 가능 |
| 넋 소환 방울 짧게 | **없음** (넋에 연출 플레이어 없음) | 넋 프리팹에 연출 추가 |
| 굿 장단 BGM·부채 바람·불꽃·물결 소리 | **없음** | 사운드 기획서 |

## 검증
| 항목 | 결과 |
|---|---|
| 컴파일 (Error 필터) | PASS |
| EditMode 전체 | PASS 740/740 |
| 신규 `FinalBossDataTests` 9개: 프리팹↔데이터, 행동별 클립·트리거가 각 애니메이터에 있음, 구간 가중치 합 = 기획 표(100) 4구간, 페이즈 2 첫 공격 = 꽃비·배율 제외·소환 고정, 연결 뒷부분 가중치 0, 연출 칸 수 = 행동 수 | PASS |
| 기존 데이터 검사(넋 설정·판정 모양 크기·가드 불가 예고 이미지·패링 불가는 가드 불가) | PASS |
| 깨진 참조 (`asset_refs`) | 0 |
| 외형·애니메이션·이펙트 위치·소리 | NOT RUN (Play 필요) |

## 남은 위험
- 소품 위치는 마네킹 뼈 축을 보지 않고 넣었다 → Play에서 고깔·부채·방울 위치가 어긋날 수 있다.
- 주인공 클립의 동작 길이와 판정 시간이 맞지 않을 수 있다 (`ActionSpeed`로 늘이고 줄임). 예고 자세 구분은 Play에서 확인.
- 꽃비를 패링하면 다음 공격 강화가 붙는다 (기획과 다름, 개발자 선택).

## 4단계 확인 (2026-11-30, 개발자 승인 1회 "AI가 실행")
편집 모드: 깨진 참조 0 (`PF_Enemy_FinalBoss`·`PF_FB_Spirit_Yeoryeong`·`DA_EnemyFeedback_FinalBoss`·`DA_Enemy_FinalBoss`, `asset_refs`). 프리팹을 열어 본 값 — 휴머노이드 마네킹, 머리까지 약 2.1m(고깔 끝 2.59m), 고깔은 `head` 자식으로 머리 위 0.39m, 부채는 `hand_r` 자식으로 손에서 0.14m, 방울은 `hand_l` 자식으로 0.11m. 넋은 NetworkObject·Hurtbox·충돌체 없음, 렌더러 3개 모두 `M_FinalBoss_Spirit`(알파 0.35)·그림자 끔.

1인 Play(`LV_DEV_Gyeongbokgung`, 1배속): 국무를 (-8, 246)에 묶고 행동 12개 + 넋 소환을 하나씩 실행하며 애니메이터 상태·클립 진행률·이펙트·소리·가드 불가 예고를 기록하고, 5장면을 일시정지해 옆에서 찍었다 (`Temp/FB4Shots/`, 에디터 Temp라 지워질 수 있음).

| 항목 | 결과 | 근거 |
|---|---|---|
| 행동 → 애니메이터 상태 | PASS 12/12 | FB_Combo13(P01a·P02a)·Spin45·Chase45·Slam·Sweep·Burst·Retreat·Dash·DashSweep·BellLong·BellTriple·FlowerRain |
| 클립 길이 = 행동 시간 | PASS | 끝날 때 진행률 0.96~1.00 (`ActionSpeed` 0.84~1.17) |
| 가드 불가 예고 | PASS | P03·P07·P08a·P05·P06에만 뜨고 판정 시작에 꺼짐. P01·P02·P04·P08b·P09에는 안 뜸 — 2026-12-02 DEC-132로 P05·P06은 패링·가드 가능이 되어 예고가 더 뜨지 않는다 (Play PASS, 2026-12-02) |
| 이펙트 | PASS | 나무(연격)·불(P03·P04)·쇠(P07 예고·판정)·물(P08a)·흙(P05·P06)·꽃비(P09 300개)·나비(전투 중) |
| 소리 | PASS | P05 예고에 방울 길게, P06 판정에 방울 짧게 ×3, P07 판정에 쇠붙이 |
| 체력바 이름 | PASS | "국무" |
| 넋 반투명 | PASS (화면) | 국무와 플레이어 사이에 반투명 여령 |
| 콘솔 Error / 종료 후 씬 | 0 / 변경 없음 | |

### 발견 (임시 아트, 코드 문제 아님)
- **광역 P07(`Archer_Skill02`)·꽃비 P09(`Archer_Skill03`) 클립이 몸을 공중으로 띄운다** — 예고 중 골반이 바닥 위 3.3m / 4.2m(캐릭터 위치는 바닥 그대로, 루트 모션 꺼짐). 판정은 캐릭터 위치 기준이라 피해는 맞지만, 보이는 몸과 맞는 몸(Hurtbox)이 어긋나 근접 공격이 허공에 맞는 것처럼 보인다. 정식 클립으로 바꿀 때 제자리 동작을 고르거나, 임시로 다른 제자리 클립으로 바꾼다.
  - [2026-11-30 변경, 개발자 "A안으로 진행"] 데이터 `Clip`과 `AC_Enemy_FinalBoss` 상태를 제자리 클립으로 바꿨다 — P07 `A_Hero_Sword_Combo_Attack_Wave_05_03`(높이 변화 0.30m), P09 `A_MiniBoss01_IntroTwist`(0.15m, 미니보스 1 컷씬 클립 참조만). 재발 방지 `FinalBossDataTests.ActionClips_StayNearGround`(몸통 높이 변화 ≤ 0.5m). 교체 뒤 Play 확인은 하지 않았다(개발자: 클립은 나중에 정식으로 바꿈).
  - **알려진 FAIL**: 같은 테스트가 P02b(`A_Hero_DualBlade_Combo_07_2`, 0.96m 도약)를 잡는다 — 개발자 결정 "클립 나중에 바꿀 거라 일단 놔둠". 정식 클립 교체 때 함께 해결. ([99](99_OpenIssues.md))
  - 확인 안 한 위험: 연격·휘두르기·돌진 클립은 몸이 앞으로 3~5m 나간다(`Combo_07_2` 5.1m, `Attack_Sliding` 4.1m). 루트 모션이 꺼져 있어 보이는 몸만 앞으로 나갈 수 있다 — Play 미측정.
- 전투 중 붉은 조명 때문에 흰·홍 재질 구분이 거의 안 되고, 고깔이 긴 머리처럼 보인다 — 개발자 화면 확인 필요.
- 소품(부채·방울)은 화면에서 작아 잘 안 보인다.
