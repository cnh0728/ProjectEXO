# 15 — 걷기 몸 튐·소매 천 유연하게·원거리 1·2 휘두르기 클립 (2026-12-06)

상위: [Enemy_FinalBoss.md](../Enemy_FinalBoss.md) · 상태: **implemented**, 콘솔 Error 0, EditMode 1005/1005 PASS, 1인 Play 걷기·원거리 PASS · 소매 겉모습 BLOCKED, 2인 NOT RUN. 결정: DEC-158.

## 1. 걸어올 때 몸이 앞서갔다 되돌아감
**증상 (개발자):** "걸어올 때 이동이 너무 많이 되는데 서버랑 위치동기화하면 돌아가는 느낌".

**원인 (측정):** 걷기·달리기 클립(`Mob_01/Clips/Sword/Locomotion/A_Hero_Sword_Walk_Combat_Loop_F_0.fbx`, `..._Run_...`)이 가져오기 설정에서 수평 이동을 자세에 굽고(`Bake Into Pose` XZ, `loopBlendPositionXZ: 1`) 있었다. 국무는 루트 모션을 끄고 코드로 위치를 옮기므로, 몸이 클립 안에서 한 번 더 앞으로 나갔다가 반복마다 처음 자리로 튀었다. 동기화와 무관하게 호스트 화면에서도 생긴다.

| 측정 (Animator 재생, 루트 모션 끔, 엉덩이 앞뒤 위치) | 전 | 후 |
|---|---|---|
| 걷기 한 바퀴 (1.08초) | 0 → **2.26m** 앞으로 간 뒤 튐 | ±0.02m |
| 달리기 한 바퀴 (0.68초) | 0.10 → **3.84m** | ±0.05m |

**변경:**
- 두 FBX의 클립 가져오기 `lockRootPositionXZ`(= Bake Into Pose XZ) 끔 → 수평 이동이 루트 모션으로 빠지고 버려진다. 이 클립은 국무만 쓴다(`AC_Enemy_FinalBoss`, 뷰어 오버라이드 2개).
- 발 미끄러짐 맞춤 재생 속도 (`AC_Enemy_FinalBoss` Locomotion 블렌드 트리): 클립 자체 속도가 걷기 1.477·달리기 3.038m/s로 나와 걷기(2m/s) ×1.309 → **×1.354**, 달리기(`MoveSpeed` 4.5) ×1.138 → **×1.481**.

## 2. 소매 천 유연하게
**해석:** 개발자 "옷깃이 빳빳" → 국무 천은 소매·치마뿐이라 소매로 봤다.

`PF_Enemy_FinalBoss` `Cloth_Sleeve_L`·`_R` (프리팹 YAML 값만 바꿈 — MC2 초기화 캐시는 건드리지 않음, 씬 덮어쓰기 없음 확인):

| 값 | 전 | 후 |
|---|---|---|
| 감쇠 | 0.15 | 0.1 |
| 깊이 관성 | 0.7 | 0.5 |
| 각도 복원 강도 | 0.15 | 0.08 |
| 각도 제한 | 45° | 70° |
| 최대 거리 (애니메이션 자세에서) | 0.35m | 0.5m |

그래도 딱딱하면 다음 단계는 고정 띠(팔 뼈선에서 0.10m, [07](07_Stage7_Cloth.md)) 줄이기 — 마스크 재생성.

## 3. 원거리 1·2를 휘두르기 클립으로 (발사 = 휘두르는 순간)
오른손 속도 최고점을 Animator 재생으로 쟀다 (1/60초 간격):
- `A_FinalBoss_Sweep` (2.0초): **0.82초** 41~44m/s, 손이 몸 앞 0.68m.
- `A_FinalBoss_Combo13` (2.3초): **0.52 / 0.83 / 1.22초**, 그리고 빈틈 구간 1.43초에 4번째 휘두름(발사 없음).

| 행동 (`DA_Enemy_FinalBoss`) | 클립 | 예고 | 발사 | 전체 |
|---|---|---|---|---|
| P05 원거리1 관통 (`FB_BellLong`) | `FanSweepLong` → **`Sweep`** | 1.2 → **0.8** | 0.8초 | 2.4 → **2.0초** |
| P06 원거리2 세 갈래 (`FB_BellTriple`) | `FanSweepTriple` → **`Combo13`** | 0.9 → **0.5**, `HitInterval` 0.5 → **0.25**, 빈틈 0.6 → **1.0** | 0.5 / 0.85 / 1.2초 (같은 간격 0.35, 최고점과 2프레임 이내) | 2.8 → **2.3초** |

- `AC_Enemy_FinalBoss`의 `FB_BellLong`·`FB_BellTriple` 상태와 뷰어 오버라이드 2개도 같은 클립으로. 나비는 그대로 오른손에서 나간다.
- 소리: `SFX_FB_BellShort_x3.wav`를 0.35초 간격 세 방울(0.95초)로 다시 붙였다 (GUID 같음).
- 부채 클립 `A_FinalBoss_FanSweepLong`·`FanSweepTriple`과 Blender 원본(13단계)은 지우지 않고 남긴다 — 되돌릴 때 데이터·상태 참조만 바꾸면 된다.

## 변경 파일
| 파일 | 내용 |
|---|---|
| `Assets/Art/Animation/Mob_01/Clips/Sword/Locomotion/A_Hero_Sword_Walk_Combat_Loop_F_0.fbx.meta`, `..._Run_...fbx.meta` | Bake Into Pose XZ 끔 |
| `Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller` | 걷기·달리기 재생 속도, `FB_BellLong`·`FB_BellTriple` 클립 |
| `Assets/Prefabs/PF_Enemy_FinalBoss.prefab` | 소매 천 값 5개 × 2 |
| `Assets/Data/Combat/DA_Enemy_FinalBoss.asset` | P05·P06 클립·타이밍 |
| `Assets/Art/Animation/FinalBoss/Viewer/AC_FinalBossViewer_FB_BellLong/BellTriple.overrideController` | 클립 |
| `Assets/Audio/Enemy/FinalBoss/SFX_FB_BellShort_x3.wav` | 0.35초 간격 |

## 검증
| 항목 | 결과 |
|---|---|
| 걷기·달리기 몸 앞뒤 이동 (위 표) | PASS |
| 휘두름 시각 vs 발사 시각 | PASS (차이 0.02초 이하) |
| 컴파일·콘솔 Error | PASS 0건 |
| EditMode 전체 | PASS 1005/1005 (`RangedFanAttacks_LaunchFromRightHand_ClipMatchesTimeline` 포함) |
| 1인 Play (아래) | 걷기 PASS · 원거리 PASS · 소매 겉모습 BLOCKED |
| 2인 Play | NOT RUN |

### 1인 Play (2026-12-06, 개발자 승인 1회 "AI가 1인 Play 실행")
`LV_DEV_Gyeongbokgung` 1인 호스트, 입력 없음, 플레이어 HP는 매 프레임 100으로 채움. `LV_Game`·`LV_ART`는 실행 전에 닫았다가 끝난 뒤 다시 열었다(세 씬 모두 dirty 없음).

| 항목 | 결과 | 근거 |
|---|---|---|
| 걷기·달리기 몸 튐 | **PASS** | 실제 전투 60초 중 걷기·달리기(Speed > 0.3, 전환 제외) 390프레임에서 엉덩이 앞뒤 위치가 보스 기준 −0.01~0.12m (전에는 한 바퀴에 2.26m까지 나갔다 튐). Speed 최대 1.0(달리기)까지 나옴 |
| 원거리 2 자연 발생 | PASS | 10.2m에서 보스가 스스로 `FB_BellTriple`을 썼고 2.3초 뒤 Locomotion으로 |
| P05 발사 시각 | **PASS** | 발사 0.81초, 오른손 휘두름 최고점 0.85초, 나비가 손 옆(0.03~0.11m)에서 나옴 |
| P06 발사 시각 | **PASS** | 발사 0.51 / 0.85 / 1.20초, 휘두름 최고점 0.54 / 0.83 / 1.23초. 1.44초 4번째 휘두름엔 발사 없음(설계대로) |
| 소매 천 빌드·값 | PASS | `Cloth_Sleeve_L/R` 빌드 `Success`, 실행 중 각도 제한 70·최대 거리 0.5 |
| 소매 겉모습 (유연함·몸 관통) | **BLOCKED** | 임시 카메라 3번 중 1번째는 계단 난간에 가려 판단 불가, 2·3번째는 계단·기둥 안에 들어가 보스가 안 보임. 같은 문제 2회라 중단(CLAUDE.md §5) → 개발자 화면 확인 필요 |
| 콘솔 Error | 0 | |

- 관찰: P06 2발째(0.85초)는 손이 몸 옆·약간 뒤(앞 −0.03m)에 있을 때 나간다. 나비는 유도로 타겟을 향하므로 판정에는 문제없지만, 보기에 옆으로 튀어나가는 듯할 수 있다.

## Play 체크리스트 (개발자)
1. 국무가 걸어오고 뛰어올 때 몸이 앞서갔다 튀지 않는지, 발이 미끄러지지 않는지 (호스트·손님 둘 다).
2. 소매가 덜 빳빳한지, 회전 큰 동작(Spin45·Combo13)에서 소매가 몸을 뚫거나 덮지 않는지.
3. 10m 넘게 떨어져 P05: 휘두르는 순간 나비 1마리. P06: 세 번 휘두를 때마다 나비, 방울 세 번이 맞는지. 4번째 빈 휘두름이 어색하지 않은지.

## 남은 위험
- P06 발사 간격 0.6 → 0.35초로 좁아져 피하기 어려워졌다. P05·P06 모두 짧아졌다 — 난이도 확인 필요.
- 칼 휘두르기 동작이라 12-02 "살랑거리게" 요청과 반대 방향의 느낌이다 (개발자 지시로 교체).
- Combo13의 4번째 휘두름(1.43초)에는 발사가 없다.
- 소매 값을 풀어 7단계의 "회전 큰 동작에서 소매가 몸 앞을 덮음"이 심해질 수 있다.
- 걷기·달리기 재생 속도가 빨라졌다 (특히 달리기 ×1.48). 다리 움직임이 바빠 보이면 블렌드 트리 `m_TimeScale`만 낮춘다 (그만큼 발이 미끄러짐).
