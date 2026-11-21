---
id: DESIGN-GAMEPLAY-ASSET-001
area: gameplay
type: asset-catalog
status: implemented (에셋 체크인 cs:14, AC_Player/AC_Enemy 연결 2026-11-03), Play NOT RUN
owner: unassigned
related_code:
  - Assets/Art/Animation/Hero/Clips/DualBlade/
  - Assets/Art/Animation/Hero/Clips/DualBlade/AV_DualBlade_Humanoid.asset
  - Assets/Art/Weapons/Sword/SM_Sword_DualBlade.fbx
  - Assets/Data/Combat/DA_AnimSet_DualBlade.asset
  - Assets/Prefabs/Weapons/PF_Weapon_DualBlade.prefab
related_decisions: [DEC-008, DEC-025, DEC-026, DEC-027]
last_verified: 2026-11-03
read_when:
  - "주인공·적 애니메이션 클립을 찾거나 AC_Player/AC_Enemy 상태에 클립을 연결할 때"
  - "쌍검 무기 메시·머티리얼을 찾을 때"
  - "새 무기 애니메이션 세트를 같은 구조로 추가할 때"
---

# 주인공 쌍검 애니메이션 세트 (Orientalism Dual Blade) — 에셋 카탈로그

출처: 노션 "Orientalism Dual Blade 애니메이션 리스트" (아트 담당 정리, 2026-11-03). 원본은 언리얼 `RPG_sword_ue8/Content/Orientalism_Dual_Blade_Anim_Set`.
임포트 절차·검증 기록은 [`Combat_Spike.md`](Combat_Spike.md) §4. 이 문서는 **클립을 찾아 고르는 용도**의 목록이다.

## 1. 찾는 법 (확인된 사실)
- UVCS `/main` **cs:14** (2026-11-03)에 체크인됨. 2026-11-03에 디스크 파일 128개와 아래 표 이름 128개가 1:1로 일치함을 확인했다.
- 경로: `Assets/Art/Animation/Hero/Clips/DualBlade/<분류>/<파일명>.fbx`, **ParryCounter만 `.anim`**.
- 분류 폴더: `Locomotion` `Attack` `Defence` `ParryCounter` `Dodge` `HitReact` `Down` `Death` `Equip` `Pose` (아래 각 절 제목 괄호).
- **클립 이름 = 파일 이름**. AnimatorController·`PlayerAnimatorDriver.ActionClips`의 ClipName에 그대로 쓴다.
- 검색: Unity MCP `manage_asset` search `t:AnimationClip A_Hero_DualBlade` 또는 파일 시스템 `Assets/Art/Animation/Hero/Clips/DualBlade/**/A_Hero_DualBlade_*`.
- FBX는 메시 없는 애니 전용(개당 약 0.6MB). 클립은 FBX 서브에셋이므로 경로로 참조할 때 `AssetDatabase.LoadAllAssetsAtPath(fbx)`에서 `AnimationClip`을 이름으로 고른다(`__preview__` 접두 클립 제외).
- 공용 아바타: `DualBlade/AV_DualBlade_Humanoid.asset` (UE4 마네킹 리그 기준, 메시 없음). 모든 FBX가 `avatarSetup=CopyFromOther`로 이것을 공유하고, Humanoid 리타겟으로 `SK_Hero`에서 재생된다.
- 쌍검 무기: `Assets/Art/Weapons/Sword/SM_Sword_DualBlade.fbx`, `Materials/M_Sword_DualBlade.mat`(URP Lit), `Textures/T_Sword_DualBlade_D.tga`. 프리팹 `Assets/Prefabs/Weapons/PF_Weapon_DualBlade.prefab`(오른손, 무기 정의) + `PF_Weapon_DualBlade_OffHand.prefab`(왼손), 수치 `DA_Weapon_DualBlade`, 애니메이션 세트 `DA_AnimSet_DualBlade` (DEC-026).
- 이름 규칙: `A_Hero_<무기>_<동작>_<세부>` (DEC-008, `NAMING_CONVENTION.md`). 다른 무기 세트는 `Assets/Art/Animation/Hero/Clips/<무기명>/`에 같은 분류 구조로 추가한다.
- 원본 이름은 대부분 `ANIM_<snake_case>` (예: `Combo_02_1` ← `ANIM_Combo_02_1`, `RunStrafe_Front` ← `ANIM_run_strafe_front`). 예외: `Run_Front` ← `ANIM_move_run_front`, `Step_Front/Back` ← `ANIM_move_step_*`, `Step_Front2/Back2` ← `ANIM_step_forward2/backward2`, `Equip_0N` ← `ANIM_equip_equip0N`, `Pose_Look*` ← `pose_Look*`.

## 2. 루트 모션 (DEC-025)
- 루프 이동(Idle·Strafe·Run_Front·LieDown_Idle·Stun·Pose) = **제자리**. 그 외 액션 = **XZ 루트 모션**(회전·높이는 포즈에 포함).
- [2026-11-03] **상태별로 골라 쓴다**: 동작마다 `DA_AnimSet_*`의 `bUseRootMotion`·`RootMotionScale`이 정하고, 소유자만 `AnimatorRootMotionRelay` → `PlayerMotor`로 옮긴다. 쌍검 기본값과 근거는 `Combat_Spike.md` §4 "애니메이션 클립 상태"·§5. 적은 루트 모션을 쓰지 않는다(제자리 재생).
- 아래 표의 "이동(m)"은 클립 전체 동안의 루트 수평 이동량이다.

## 3. 요약
| 분류 (폴더) | 개수 | 대표 클립 |
|---|---|---|
| Locomotion | 32 | Idle, Run_Front, RunStrafe·WalkStrafe 8방향 |
| Attack | 26 | Attack 3종, Combo_01~07 (+분할) |
| Defence | 4 | Defence_01~03, Counterattack |
| ParryCounter | 9 | 방어 3종 × 카운터 3종 (`.anim`, 합성) |
| Dodge | 8 | Roll 4방향, Avoid 4방향 |
| HitReact | 13 | Hit Body/Head/Heavy 각 4방향, Stun |
| Down | 18 | Down_*, Rise_* |
| Death | 5 | Dead_01~05 |
| Equip | 4 | Equip_01/02, Unequip_01/02 |
| Pose | 9 | Pose_Look* (1프레임) |
| **합계** | **128** | FBX 119 + `.anim` 9 (+ 아바타 1, 무기 3) |

표기: `A / _B / _C`는 마지막 세그먼트만 바꾼 형제 클립이다 (예: `RunStrafe_Front / _Back` = `A_Hero_DualBlade_RunStrafe_Front`, `A_Hero_DualBlade_RunStrafe_Back`). 아래 표에서는 접두 `A_Hero_DualBlade_`를 생략한다.

## 4. Locomotion
| 클립 (`A_Hero_DualBlade_` 생략) | 길이(s) | 루트 | 이동(m) | 비고 |
|---|---|---|---|---|
| Idle | 1.67 | 제자리·루프 | 0.00 | 쌍검 전투 대기 |
| Run_Front | 0.73 | 제자리·루프 | 3.34 | 전방 달리기 |
| RunStrafe_Front / _Back / _Left / _Right | 0.67 | 제자리·루프 | 2.66 | 달리기 4방향 |
| RunStrafe_FrontL45 / _FrontR45 / _BackL45 / _BackR45 | 0.67 | 제자리·루프 | 2.64~2.66 | 달리기 대각 |
| WalkStrafe_Front / _Back / _Left / _Right | 1.53 | 제자리·루프 | 1.20 | 걷기 4방향 |
| WalkStrafe_FrontL45 / _FrontR45 / _BackL45 / _BackR45 | 1.53 | 제자리·루프 | 1.20 | 걷기 대각 |
| RunStart_L / _R | 0.70 / 0.37 | 루트 모션 | 2.19 / 0.83 | 달리기 시작 |
| RunStop_L / _R | 1.20 | 루트 모션 | 0.56 / 0.53 | 달리기 정지 |
| WalkStart_L / _R | 1.17 / 1.97 | 루트 모션 | 0.98 / 1.62 | 걷기 시작 |
| WalkStop_L / _R | 1.07 / 1.50 | 루트 모션 | 0.23 / 0.14 | 걷기 정지 |
| Step_Front / _Back | 0.43 | 루트 모션 | 0.92 / 0.93 | 짧은 스텝 |
| Step_Front2 / _Back2 | 0.67 | 루트 모션 | 0.59 | 스텝 변형 |
| Jump | 1.07 | 루트 모션 | 0.07 | 제자리 점프 |
| Jump_Z1 | 1.07 | 루트 모션 | 0.07 | 점프 변형 (높이 포함 추정) |

## 5. Attack (전부 루트 모션)
`Combo_0X` = 콤보 전체, `Combo_0X_N` = 같은 콤보의 타격 단위 분할(아트 담당 추정). 입력마다 다음 타로 넘기는 구조면 분할 클립, 연출용이면 전체 클립.

| 클립 | 길이(s) | 이동(m) | 비고 |
|---|---|---|---|
| Attack_01 | 1.67 | 1.79 | 단타 |
| Attack_Sliding | 1.73 | 3.49 | 점프 후 무릎 슬라이딩 베기 |
| Attack_StingDown | 1.50 | 0.41 | 내려찍기 (다운 적 공격용 추정) |
| Combo_01 | 2.67 | 0.73 | 전체 |
| Combo_01_1 / _2 / _3 | 1.33 / 1.13 / 1.70 | 0.79 / 0.23 / 0.41 | 분할 |
| Combo_02 | 3.40 | 0.84 | 전체 |
| Combo_02_1 / _2 / _3 / _4 | 1.37 / 1.50 / 1.50 / 1.73 | 0.55 / 0.72 / 0.35 / 0.52 | 분할 |
| Combo_03 | 3.00 | 0.79 | 전체 |
| Combo_03_1 / _2 / _3 | 0.83 / 1.30 / 1.50 | 0.24 / 0.81 / 0.99 | 분할 |
| Combo_04 | 2.00 | 2.19 | 단일 |
| Combo_05 | 2.80 | 0.64 | 전체 |
| Combo_05_1 | 1.50 | 0.75 | 분할 |
| Combo_06 | 2.53 | 0.98 | 전체 |
| Combo_06_1 / _2 / _3 | 1.17 / 1.27 / 1.57 | 0.79 / 1.10 / 1.36 | 분할 |
| Combo_07 | 2.47 | 1.79 | 전체 |
| Combo_07_1 / _2 | 1.00 / 1.87 | 0.80 / 1.80 | 분할 |

## 6. Defence (루트 모션)
원본에 "패링" 클립은 없다. 아트 담당 제안: Defence_01·02 = 패링, Defence_03 = 가드, Counterattack = 패링 성공 후 반격, Stun(HitReact) = 패링당한 쪽 경직.

| 클립 | 길이(s) | 이동(m) | 비고 |
|---|---|---|---|
| Defence_01 | 0.43 | 0.01 | 짧은 쳐내기 (패링 후보) |
| Defence_02 | 0.43 | 0.01 | 짧은 쳐내기 변형 (패링 후보) |
| Defence_03 | 0.80 | 0.09 | 긴 방어 |
| Counterattack | 1.53 | 1.00 | 반격 |

## 7. ParryCounter (`.anim`, 루트 모션)
원본에 없는 합성 클립. 방어 클립 끝 0.12초부터 카운터로 크로스페이드해 30fps로 구움(손발 IK 커브 포함, 원본 대비 골반 1~2mm·발 최대 3.5cm 오차).

| 클립 | 구성 | 길이(s) | 비고 |
|---|---|---|---|
| ParryCounter_01_Def01_Counterattack | Defence_01 → Counterattack | 1.85 | |
| ParryCounter_02_Def02_Counterattack | Defence_02 → Counterattack | 1.85 | |
| ParryCounter_03_Def03_Counterattack | Defence_03 → Counterattack | 2.21 | |
| ParryCounter_04_Def01_AttackSliding | Defence_01 → Attack_Sliding | 2.05 | 약 4m 돌진 |
| ParryCounter_05_Def02_AttackSliding | Defence_02 → Attack_Sliding | 2.05 | 약 4m 돌진 |
| ParryCounter_06_Def03_AttackSliding | Defence_03 → Attack_Sliding | 2.41 | 약 4m 돌진 |
| ParryCounter_07_Def01_Combo04 | Defence_01 → Combo_04 | 2.31 | |
| ParryCounter_08_Def02_Combo04 | Defence_02 → Combo_04 | 2.31 | |
| ParryCounter_09_Def03_Combo04 | Defence_03 → Combo_04 | 2.68 | |

방어 3종의 끝 자세와 공격 11종의 시작 자세가 같아, 같은 방식으로 최대 33조합(좌우 반전 66)까지 추가 제작 가능(아트 담당 설명).

## 8. Dodge (루트 모션)
| 클립 | 길이(s) | 이동(m) | 비고 |
|---|---|---|---|
| Roll_Front / _Back / _Left / _Right | 0.80 | 4.07 / 2.85 / 2.99 / 4.20 | 구르기 4방향 |
| Avoid_Up / _Down / _Left / _Right | 0.60 | 0.10 / 0.61 / 0.09 / 0.26 | 짧은 몸 빼기 4방향 |

## 9. HitReact
| 클립 | 길이(s) | 루트 | 이동(m) | 비고 |
|---|---|---|---|---|
| Hit_Body_Front / _Back / _Left / _Right | 0.40 | 루트 모션 | 0.01~0.34 | 몸통 약피격 |
| Hit_Head_Front / _Back / _Left / _Right | 0.40 | 루트 모션 | 0.01~0.06 | 머리 약피격 |
| Hit_Heavy_Front / _Back / _Left / _Right | 0.80~0.90 | 루트 모션 | 1.33~1.82 | 강피격(밀려남) |
| Stun | 2.47 | 제자리·루프 | 0.06 | 스턴·경직 |

## 10. Down
| 클립 | 길이(s) | 루트 | 이동(m) | 비고 |
|---|---|---|---|---|
| Down_Knockdown_Down | 1.13 | 루트 모션 | 0.79 | 엎어짐 |
| Down_Knockdown_Up01 / _Up02 / _Up03 | 1.50 / 1.20 / 1.17 | 루트 모션 | 1.32 / 1.79 / 0.82 | 뒤로 넘어짐 3종 |
| Down_Bound_Down / Down_Bound_Up | 1.00 / 0.97 | 루트 모션 | 0.76 / 0.72 | 바닥 튕김 |
| Down_Bound_Down_High / Down_Bound_Up_High | 1.17 | 루트 모션 | 0.77 / 0.70 | 높이서 떨어져 튕김 |
| Down_LieDown_Idle_Down / _Up | 1.33 | 제자리·루프 | 0.00 | 누운 대기 |
| Down_LieDown_Hit | 0.93 | 루트 모션 | 0.67 | 누운 상태 피격 |
| Down_Wall_LieDown_Down / _Up | 1.20 / 1.50 | 루트 모션 | 0.80 | 벽에 부딪혀 쓰러짐 |
| Rise_01 / _02 / _03 / _04 | 0.93 / 0.83 / 0.93 / 0.73 | 루트 모션 | 0.30~0.75 | 기상 4종 |
| Rise_Down | 0.83 | 루트 모션 | 0.71 | 엎드린 상태 기상 (추정) |

## 11. Death (루트 모션)
| 클립 | 길이(s) | 이동(m) | 비고 |
|---|---|---|---|
| Dead_01 | 1.33 | 3.52 | 크게 날아감 |
| Dead_02 | 1.00 | 1.60 | |
| Dead_03 | 1.00 | 1.09 | |
| Dead_04 | 1.43 | 4.35 | 크게 날아감 |
| Dead_05 | 1.23 | 2.05 | |

## 12. Equip
| 클립 | 길이(s) | 비고 |
|---|---|---|
| Equip_01 / _02 | 0.60 / 0.80 | 칼 뽑기 |
| Unequip_01 / _02 | 0.60 / 0.80 | 칼 넣기 |

## 13. Pose (1프레임, 제자리)
`Pose_LookC / _LookU / _LookD / _LookL / _LookR / _LookLU / _LookLD / _LookRU / _LookRD` — 고개·상체 에임오프셋용 9방향 (언리얼 AimOffset `lookaround` 원본).

## 14. 게임 연결 상태 (2026-11-03, DEC-026)
`AC_Player`·`AC_Enemy`가 이 세트를 쓴다. 바꾸려면 컨트롤러 상태 Motion과 `Assets/Data/Combat/DA_AnimSet_DualBlade.asset`의 같은 동작 항목을 **함께** 바꾼다 (`AnimationSetDataTests`가 어긋남을 잡는다). 코드는 고치지 않는다(DEC-027).

| 상태/트리거 | 연결된 클립 | 아직 안 쓴 후보 |
|---|---|---|
| Locomotion (블렌드 트리) | Idle → Run_Front | (락온 시) RunStrafe/WalkStrafe 8방향 — 2D 블렌드 트리·방향 파라미터 필요 |
| Airborne | Jump | Jump_Z1 |
| Attack1/2/3 | Combo_01_1 / _2 / _3 | 다른 Combo_0X_N 분할 |
| Heavy | Combo_04_Release (Combo_04 10~59프레임 복제, [2026-11-21]. [2026-11-22] 원본 44~60프레임의 모든 커브(130개)를 44프레임 자세로 고정 — 원본 끝의 되돌림 걸음(뒷발 +1.65m, 몸 +0.81m)을 없앤다. 그 걸음이 끝 속도를 남겨 Locomotion 전환 중 Run 블렌드 루트 모션으로 앞으로 걸어가던 문제. AC_Player Heavy→Locomotion 전환 0.1→0.2초) | Attack_Sliding |
| (상체 Charge) | Combo_04_Windup (Combo_04 0~9프레임 복제, 강공격 충전 자세, [2026-11-21]) | |
| Dodge | Roll_Front (회피 방향으로 몸을 돌린 뒤 재생) | Roll_* 방향별, Avoid_* |
| Parry | Defence_01 | Defence_02, 성공 후속 ParryCounter_0N (반격 전용 트리거 필요) |
| Hit | Hit_Body_Front | Hit_Head_*, 강타 Hit_Heavy_* |
| Death | Dead_02 | Dead_01·03~05 |
| 적 Attack0 / Attack1 | Combo_01_1 / Combo_04 | |
| 적 Hit / Death / Groggy | Hit_Body_Front / Dead_02 / Stun | |

**다른 무기 세트(양손검 등)를 붙일 때:** 무기 폴더 `Assets/Art/Animation/Hero/Clips/<무기명>/`에 같은 분류 구조로 클립을 넣고, AC_Player 기반 `AnimatorOverrideController` + `DA_AnimSet_<무기명>` + `DA_Weapon_<무기명>` + `PF_Weapon_<무기명>`를 만든다 (`Combat_Spike.md` §5).

## 15. 옮기지 못한 원본 에셋 (미해결)
- 블렌드스페이스 `BlendSpace`, 에임오프셋 `lookaround` → Unity Blend Tree로 재구성 필요.
- 애니메이션 블루프린트 → Animator Controller로 재구성 필요.
- 파티클 `P_Hit`·`P_Sparks`·`P_Trail` (Cascade) → Unity VFX로 새로 제작 필요.
- 칼 궤적 소켓 위치(Trail_Start/End)는 아트 담당이 기록해 둠(프로젝트 내 위치 미확인).
- 원본 `sample_anim` 4개(칼 본 포함 별도 스켈레톤 Generic)와 UE4 마네킹 메시는 제외됨.
- 애니메이션 세트 **라이선스 확인 보류 중** (아트 담당 메모).

## 변경 이력
- 2026-11-03 (2차): AC_Player/AC_Enemy·`DA_AnimSet_DualBlade` 연결 반영(§14), 루트 모션 결정 반영(§2, DEC-025·026).
- 2026-11-03: 초기 작성. 노션 목록을 클립 탐색용 카탈로그로 정리, 디스크 128/128 일치·UVCS cs:14 확인.
