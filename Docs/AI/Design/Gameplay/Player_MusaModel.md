# 플레이어 모델 SK_Hero_Musa·오행 옷 색 (2026-12-09)

상태: **implemented**, 콘솔 Error 0, 대상 EditMode PASS, Play·2인 NOT RUN. 결정: DEC-173.

## 1. 목적
- 임시 마네킹(`SK_Mannequin`)을 체크인된 무사 모델 `SK_Hero_Musa`로 바꾼다.
- 머리 위 호스트/접속자 구(`TeamMarker`)를 없애고, 옷 색을 사주 오행으로 물들여 두 플레이어를 구분한다(같은 색이어도 됨).

## 2. 모델 교체
- `SK_Hero_Musa.fbx.meta`: Generic → **Humanoid**, 아바타 `SK_Hero_MusaAvatar`(본 52개 매핑). 기존 휴머노이드 클립·`AC_Player`를 그대로 쓴다.
- 인트로 씬 `LV_ART_Gangnyeongjeon`의 `PC_Hyeong`·`PC_Au`는 아바타 없는 Animator + Generic 클립(본 경로 재생)이라 영향 없음(씬 파일 차이 0).
- `PF_Player` 자식: `SK_Hero_Musa`(스케일 1, Animator `AC_Player`·루트 모션·Musa 아바타, `FeedbackAnimEventReceiver`·`AnimatorRootMotionRelay`·`FootWaterEmitter`) · `Hurtbox`. `TeamMarker` 삭제.
- 다시 연결한 참조(끊긴 참조 0): `NetworkAnimator.m_Animator`, `PlayerAnimatorDriver.TargetAnimator`·`RootMotionRelay`, `WeaponTrace.BladeBase`·`BladeDirectionReference`, `PlayerEquipment.HandSocket`·`ForeArmReference`·`OffHandSocket`·`OffHandForeArmReference`.
- 재질: 몸 `M_Hero_Musa_Body`, 옷·고름 `M_Hero_Musa_Clothes_Tint`, 허리끈 `M_Hero_Musa_Sash`, 방울 `M_Hero_Musa_Bell`·`M_Hero_Musa_BellHanger`.

### 무기 쥐는 값 (`PlayerEquipment.Slots`)
손가락 본으로 손 좌표계를 만든다: 축 = 새끼손가락 첫마디 → 검지 첫마디, 비틀림 = 무기 +X, 위치 = 손목 → 손가락 첫마디 중점의 75%. 이 방법으로 옛 마네킹 값을 그대로 재현함을 확인한 뒤 무사 본에 적용했다.

| 슬롯·손 | 축 | 각도(Euler) | 위치 |
|---|---|---|---|
| 0 쌍검 오른손 | (-0.026, 0.552, 0.833) | (0, 88.5, 0) | (0.058, 0.040, 0.001) |
| 0 쌍검 왼손 | (0.026, 0.553, 0.833) | (0, 91.5, 0) | (0.058, 0.040, -0.001) |
| 1 활 오른손 | (-0.235, 0.713, -0.661) | (0, 167.11, 0) | (0.061, -0.107, -0.005) |
| 1 활 왼손 | 슬롯 0 왼손과 같음 | | |

활 오른손은 따로 맞춘 원래 값(축 (0.867, 0.261, -0.424), 184.84°)을 손가락 좌표계로 옮겨 변환했다(잔차 0°).

## 3. 오행 옷 색
### 데이터 흐름
`NetworkPlayer` 스폰·사주 차트 변경 → `ApplyElementTint()` → 차트만으로 오행 수치(`TryGetSkillMultipliersWith(default, …)`, 장신구 기운 제외 — 모든 피어가 같은 색) → `DA_ElementTint.Resolve` → `MaterialPropertyBlock._TintColor` → 옷·고름 렌더러.

### 섞는 규칙 (`ElementTintRules.ComputeWeights`, 순수 C#)
- 최고값 오행(허용 오차 0.0001, 동점이면 모두) 비중 1.
- 나머지: `SecondaryStrength × ((값 - 최저) / (최고 - 최저))^SecondaryExponent` (기본 0.35, 1.5).
- 합이 1이 되게 나눈다. 다섯 값이 모두 같으면 0.2씩.
- `ElementTintData.Resolve`는 **sRGB**에서 섞는다. 선형에서 섞으면 금(흰색)이 조금만 섞여도 수(검정)가 회색이 된다.

### 색 (`DA_ElementTint`, 옷 색 변형 텍스처의 옷 영역 평균색)
| 목 | 화 | 토 | 금 | 수 |
|---|---|---|---|---|
| (103, 122, 123) | (163, 96, 96) | (134, 117, 57) | (196, 193, 184) | (46, 50, 60) |

### 셰이더·마스크
- `T_Hero_Musa_Clothes_TintMask.png`(1024², sRGB 끔): 파랑 기본 텍스처와 색 변형 9장의 최대 차이로 만든 겉옷 색 영역 마스크(`clip((diff-8)/16)`). 이 마스크 + 아래 식으로 변형 텍스처를 평균 오차 약 6/255로 재현한다.
- `SH_CH_LitTintMask`("ProjectEXO/Character/Lit Tint Mask", `SH_CH_LitPhaseBlend`와 같은 방식의 URP Lit 복사본): 마스크 영역의 알베도를 `휘도 / _TintRefLuma × _TintColor`로 바꾼다(`_TintRefLuma` 0.1825 = 파랑 옷 영역 평균 휘도). 명암·주름은 원래 텍스처 휘도에서 온다.
- `M_Hero_Musa_Clothes_Tint.mat`: `M_Hero_Musa_Clothes` 복사본에 셰이더·마스크만 바꿈.

## 4. 앉기·앉아 걷기 상체 숙임 (둥근 등, 평균 20°) — DEC-181
- **4차(현재, 2026-12-10)**: 3차는 골반을 38~48° 더 돌려 "발이 꺾이고 허리가 앞으로 툭 튀어나온다"는 지적 → 원본 FBX 클립에서 다시 굽는다. 골반·다리·발은 원본 그대로 두고, Spine·Chest·UpperChest를 골반 좌우축으로 같은 각 d씩 앞으로 돌려 등을 둥글게 만다(위로 갈수록 마디 각이 d, 2d, 3d만큼 커짐). 머리는 원본 월드 방향을 유지하도록 목에서 되돌린다(앞을 봄). d는 상체 평균(엉덩이 → 목)이 20°가 되게 찾았다.

| 클립 | d | 상체 평균 (원본 → 후) | 발 위치 변화 |
|---|---|---|---|
| `A_Hero_Crouch_Idle_Lean` | 14.8° | -5.9° → 20.0° | 0.00cm |
| `A_Hero_Crouch_Walk_Lean` | 7.3° | 8.0° → 20.0° | 0.00cm |

- 머리 뼈 높이(평균): 대기 0.81 → 1.03m, 걷기 1.22 → 1.43m(원본 1.47m). 엄폐물(1.35m) 판정은 0.6m 높이라 규칙에는 영향 없지만 화면에서 머리가 엄폐물 위로 보일 수 있다(Play 확인 필요).
- **대기 팔(2026-12-10 Play 피드백 "앉아서 가만히 있으면 팔을 뒤로 쫙 핀다")**: 원본 `crouch_kneel_idle`이 팔을 뒤로 뻗는 자세다. 대기 클립을 다시 구울 때 팔 근육(어깨·위팔·아래팔·손, 18개)을 앉아 걷기 클립 한 걸음 평균값으로 고정하고, 팔을 바꿔 생기는 골반 이동은 원본 골반 위치·회전으로 되돌린다. 손(양손 평균)의 골반 앞 거리 -0.16m → +0.05m, 발 위치 변화 0.00cm, 상체 평균 20.0°(d 14.8°). 손가락 커브는 원본 그대로. 대기 ↔ 걷기 팔 자세가 같아 블렌드 때 팔이 튀지 않는다.
- `PlayerMusaModelTests.CrouchBlendClips_TorsoLeansAbout20DegreesWithHandsInFront`가 상체 20° ±5°와 손이 골반보다 앞인지를 검사한다.
- 아래 1~3차 기록은 이력이다.

### 이전 (1~3차, 대체됨)
- 1차(12°, 대기만): 실제 상체가 8°쯤만 숙여져 개발자가 "안 바뀌었다"고 함.
- 2차(엉덩이 2 : 척추 1로 나눠 숙임): 척추 마디가 아래 37° → 위 51°로 점점 더 꺾여 "배 쪽에서 꺾였다가 다시 들어간다"는 지적.
- 3차(개발자 "허리 일자로 세워"): 엉덩이에서만 숙이고 척추는 골반 방향과 한 줄로 편다.
- 클립 `Assets/Art/Animation/Stealth/A_Hero_Crouch_Idle_Lean.anim`, `A_Hero_Crouch_Walk_Lean.anim` — 원본 FBX 클립에서 30fps로 굽는다. 프레임마다 ① 원본 자세를 모델에 적용 ② 골반을 양 허벅지 관절 중점을 축으로 앞으로 돌리고 허벅지 방향은 되돌림(무릎·발 고정) ③ Spine·Chest·UpperChest를 차례로 옆에서 본 방향이 골반(엉덩이 → Spine) 방향과 같아지게 돌림(좌우 기울기·비틀기는 원본 유지) ④ 휴머노이드 값(RootT·RootQ·몸 근육)으로 저장. 손가락 커브·클립 설정·이벤트는 원본 그대로. 골반 각은 상체 평균이 45°가 되게 찾는다.
- 휴머노이드는 몸 방향을 몸 전체 평균으로 다시 풀어서 근육 값만 바꾸면 상체가 숙여지지 않는다 → 뼈를 돌린 자세를 다시 휴머노이드 값으로 읽는 방식.

| 클립 | 골반을 더 돌린 각 | 상체 평균 (전 → 후) | 척추 마디 각 (엉덩이 → 목, 0.3초) | 숙여서 생긴 발 위치 변화 |
|---|---|---|---|---|
| 앉기 대기 | 47.8° | -5.9° → 45.0° | -5 -5 -6 -9 → 45 45 45 45 | 최대 0.7cm |
| 앉아 걷기 | 38.3° | 8.1° → 45.0° | 9 10 12 10 → 44 43 43 43 | 최대 1.3cm |

- 모든 프레임에서 척추 마디 각 차이 0°(일자). 목 → 머리는 원본 상대 각을 유지해 고개는 숙인 채다(대기 81°, 걷기 68°).
- 앉기 대기의 왼쪽 허벅지 Front-Back이 최대 1.37로 근육 범위(±1)를 넘는다. 다시 적용해도 발 위치 차이는 위 표 그대로지만 실제 Animator 재생에서 잘리는지는 Play로 봐야 한다.
- 옷(도포) 메시는 골반이 크게 접혀 배 아래 주름이 앞으로 튀어 보일 수 있다 — 뼈 문제가 아니라 스킨 가중치 문제라 동작으로는 못 고친다.
- `AC_Player` `Crouch` 블렌드 두 자식이 이 클립을 쓴다. 원본 FBX 클립은 지우지 않았다.
- 각도를 다시 바꾸려면 같은 방법으로 다시 굽는다(굽는 도구는 남기지 않음). `PlayerMusaModelTests.CrouchBlendClips_TorsoLeansAbout20DegreesWithHandsInFront`가 Crouch 블렌드 클립 상체 평균 20° ±5°를 검사한다.

## 5. 방울 울릴 때 몸이 꺼짐
`A_Hero_Bell_Ring.fbx.meta` Root Y 기준을 Center of Mass → Original(`keepOriginalPositionY: 1`). 앉기 클립 두 개와 같은 원인·수정(Stealth_Lure.md §6). 이 에디터에서는 샘플링으로 높이를 잴 수 없어 Play 확인이 필요하다.

## 6. 검증
| 항목 | 결과 |
|---|---|
| 컴파일·콘솔 Error | PASS (0) |
| `PlayerMusaModelTests`(오행 비중 4, 프리팹: TeamMarker 없음·Humanoid·소켓 = 아바타 본·물들일 렌더러 재질에 `_TintColor`) | PASS |
| `AnimationSetDataTests`·`WeaponArtTests`·`StealthRulesTests` | PASS |
| 앉기 45°(허리 일자) 다시 굽기 뒤 `PlayerMusaModelTests`(앉기 기울기 테스트 포함)·`AnimationSetDataTests`·`StealthRulesTests` | PASS 39/39 |
| 앉기 옆모습 렌더(원본·숙임 비교) | 확인 |
| 오행 6가지 미리보기 렌더 | 확인 (목 청록, 화 적갈, 토 황토, 금 상아, 수 짙은 쪽빛, 목+화 회색) |
| Play 1인·2인 | NOT RUN |

### Play 체크리스트
1. 쌍검·활을 들었을 때 손에 제대로 쥐는지(칼날 방향, 활 손잡이).
2. 앉기·앉아 걷기에서 상체가 45°쯤 숙여지고 발이 미끄러지거나 땅에 묻히지 않는지, 앉은 채 활을 당길 때 상체 레이어가 숙인 모양을 펴지 않는지.
3. 방울(Q)을 서서·앉아서 울릴 때 몸이 땅으로 꺼지지 않는지.
4. 2인: 각자 차트에 맞는 옷 색이 양쪽 화면에 같게 보이는지, 차트를 바꾸면 색이 바뀌는지.
5. 머리 위 구가 없는지.

## 7. 위험·남은 것
- 색은 차트만 반영한다(장신구 기운 제외). 장신구로 오행이 바뀌어도 옷 색은 그대로.
- `PF_Enemy`는 아직 마네킹. `SM_Sword_Musa`는 쓰지 않았다(쌍검 메시 유지). 무사 `Sec_` 보조 본(옷자락)에는 천 물리가 없다.
- 임시 아트: 방울 클립은 여전히 `hammer` 대체 동작.

## 8. 무기 본 고정 각도 (활·화살통) — DEC-181
- 원인: 아처 클립은 활(`Bow_Root`)·화살통(`Hoster_Bone`)을 `root/pelvis/…/hand_l/Bow_Root` 경로로 움직인다. 무사 모델 뼈 경로는 `Hero_Musa_Rig/Hips/…/LeftHand`라 커브가 묶이지 않아, 활이 프리팹 기본 각도(270, 0, 0)로 손에 붙었다. 아처 원본 대비 활 축이 72~73° 틀어짐(대기 자세 수직에서 110°).
- 수정: `FAnimatedWeaponBone.bUseLocalPose`·`LocalPosition`·`LocalEulerAngles`. `PlayerEquipment`가 본을 인체 본 아래로 옮긴 뒤 이 값으로 둔다. 클립의 활 각도는 대기·달리기·당기기·패링에서 거의 고정(최대 1.2°)이라 잃는 동작은 없다.
- 값 구하는 법: 아처 모델(`SK_Archer.fbx` + `AV_Archer_Humanoid`)과 무사 모델에 같은 휴머노이드 자세를 넣고, 아처 손(hand_l/spine_03) × 클립 로컬 값의 월드 자세를 무사 손(LeftHand/UpperChest) 기준으로 바꾼다. 당기기 자세(Combo01_01) 값을 쓴다.

| 본 | 붙이는 인체 본 | 위치 | 각도(Euler) |
|---|---|---|---|
| `Bow_Root` | LeftHand | (-0.046, 0.0848, -0.0393) | (343.87, 344.27, 4.40) |
| `Hoster_Bone` | UpperChest | (0.0871, 0.0919, -0.2042) | (294.08, 57.33, 303.28) |

- 측정(에디터, `PF_Weapon_Bow_Musa`, 활 축과 아처 원본 활 축의 최대 각 차이): 당기기 72° → 1.7°, 패링 73° → 2.4°, 대기 73° → 3.5°. 당기기 끝 자세 활은 수직에서 23°(원본 22.7°, 아처 클립이 원래 활을 눕혀 쏨).
- 모델을 다시 바꾸면 값을 다시 계산해야 한다(코드에 `shortcut:` 표시). `WeaponAnimatedBoneTests.WeaponPrefabs_AnimatedBones_BoundOnPlayerModelOrHaveLocalPose`가 "클립이 이 모델에서 본을 못 움직이는데 고정 자세도 없음"을 잡는다.

## 9. 활 달리기 덜 숙임·패링 양손 잡기 — DEC-181
### 활 달리기
- `AC_Player_Bow`의 달리기 8개를 `Assets/Art/Animation/Hero/Clips/Archer/Locomotion/*_LessLean.anim`으로 바꿨다. 프레임마다 골반 마디 각 p를 기준으로 Spine·Chest·UpperChest 마디 각을 `p + 0.5 × (원래 - p)`로 줄이고 머리 방향은 유지, 휴머노이드 값으로 다시 저장. 활·화살 등 일반 본 커브·이벤트·클립 설정은 원본 그대로. 원본 FBX는 지우지 않았다.

| 클립 | 상체 평균 (전 → 후) |
|---|---|
| Run01·8Way FL·FR | 43.6~44.0° → 32.2~32.5° (칼 달리기 앞 31.2°) |
| 8Way L·R | 30.6~30.8° → 18.4~18.6° |
| 8Way B·BL·BR | 11.5~12.2° → 6.3~7.0° |

발 위치 변화 최대 0.01cm.

### 패링 양손 잡기 (`BowRig.ApplyParryHold`)
- 기본 레이어가 `ParryHoldActions`(기본 `Guard`·`Parry`) 상태 중 하나(또는 그리로 넘어가는 중)이면 가중치가 `ParryBlendSeconds`(0.08초)에 걸쳐 0 → 1.
- 활 축을 `ParryAxis(손잡이, 오른쪽 어깨, 45°)` = 손잡이 → 어깨 수평 방향에서 45° 세운 방향으로 돌리고, 오른팔을 `TwoBoneIK`로 손잡이에서 위 끝 쪽 0.3m 점에 붙인다(손 회전은 클립 그대로).
- 아처 패링 자세는 몸이 옆으로 81~98° 돌아서 있어, 처음 쓴 "캐릭터 기준 오른쪽 위" 방향은 오른손이 최대 22.2cm 못 닿았다 → 어깨 기준으로 바꿈.
- 측정(Block 클립 전 구간): 고치기 전 오른손-활 거리 33.7~45.0cm → IK 뒤 0.0cm, 활 기울기 45°. 데이터는 `BowRig` 직렬화 값(`bHoldBowOnParry`·`ParryAxisTowardBone`·`ParryAxisElevation`·`ParryGripDistance`·`ParryBlendSeconds`).
- **Guard 추가(2026-12-10 Play 피드백 "여전히 반대 손이 떼져 있음")**: 패링 키는 `EnterGuard` → `Guard` 상태를 재생하고 `Parry` 상태는 패링이 성공한 순간에만 나온다(`PlayerCombatController.Incoming.cs`). 처음엔 `Parry`에만 걸어 평소 막기 자세에서는 IK가 꺼져 있었다. 필드를 배열 `ParryHoldActions`로 바꿨다(프리팹에 직렬화된 적 없는 필드라 `FormerlySerializedAs` 불필요). `GuardBreak`는 넣지 않음. 측정(Guard 클립 0.1·0.3·0.6): 오른손-활 36.7~40.3cm → IK 뒤 0.0cm.
- 남은 위험: 손 회전은 클립 그대로라 손가락이 활을 감싸지 않을 수 있다. 활을 기울인 각도와 실제 막는 판정은 무관(판정은 DEC-047 전방 60°).

## 10. 화살통 (무사) — DEC-181
- 원인: 12/04 활 메시를 `Bow_Musa`로 바꿀 때 아처 활 메시(`SK_Archer_Bow`)에 같이 들어 있던 화살통이 사라졌다. 무사 화살통 모델 `SM_Quiver_Musa.fbx`·텍스처 3장은 들어와 있었지만 아무도 쓰지 않았다. 또 `Hoster_Bone` 크기가 프리팹에서 0이었다(아처 클립이 크기를 움직였던 것으로 보임 — 무사 모델에선 커브가 안 묶임).
- 수정: `PF_Weapon_Bow_Musa`의 `Hoster_Bone` 크기 1로 덮어쓰고, 그 아래에 `SM_Quiver_Musa`(MeshFilter + MeshRenderer, 위치·회전 0, 크기 1)를 자식으로 둠. 메시 +Z 끝이 입구, `Hoster_Bone` +Z가 위·뒤쪽이라 입구가 어깨 위로 온다(§8의 고정 자세 그대로). 새 재질 `Assets/Art/Weapons/Bow/Materials/M_Quiver_Musa.mat`(`M_Bow_Musa` 복사, URP Lit, `T_Quiver_Musa_BC`/`_N`/`_MASK`). `T_Quiver_Musa_N`을 노멀맵 타입으로, `_MASK`는 sRGB 끔으로 임포트 설정을 바꿨다.
- 확인: 대기 자세 뒷모습·옆모습 렌더에서 등 대각선(가슴 뒤 0.18m, 길이 0.55m, 입구가 왼쪽 어깨 위 — 아처 원본과 같은 쪽). 아처 화살통(0.82m)보다 짧다.
