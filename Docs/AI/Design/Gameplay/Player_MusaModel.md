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

## 4. 앉기·앉아 걷기 상체 숙임 (허리 일자, 평균 45°)
- 1차(12°, 대기만): 실제 상체가 8°쯤만 숙여져 개발자가 "안 바뀌었다"고 함.
- 2차(엉덩이 2 : 척추 1로 나눠 숙임): 척추 마디가 아래 37° → 위 51°로 점점 더 꺾여 "배 쪽에서 꺾였다가 다시 들어간다"는 지적.
- **3차(현재, 개발자 "허리 일자로 세워")**: 엉덩이에서만 숙이고 척추는 골반 방향과 한 줄로 편다.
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
- 각도를 다시 바꾸려면 같은 방법으로 다시 굽는다(굽는 도구는 남기지 않음). `PlayerMusaModelTests.CrouchBlendClips_TorsoLeansAbout45Degrees`가 Crouch 블렌드 클립 상체 평균 45° ±5°를 검사한다.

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
