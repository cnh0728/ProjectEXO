# 전투 이펙트 테스트 (트레일·히트·패링)

상태: `test` (2026-11-19, 레퍼런스 반영 2차. 최종 아트 아님)

## 1. 목적
개발자 요청: 검 트레일, 히트, 패링 이펙트의 **테스트 버전**을 빨리 보고 레퍼런스에 맞춰 다듬는다.

## 2. 결정 (개발자 승인)
- 제작 방식: Particle System + Trail Renderer (VFX Graph 미설치, 패키지 설치 안 함). 2026-11-19
- 위치: `Assets/Art/VFX/Combat/_Test/` (`Assets/Art/README.md` 규칙: 타격·스킬은 `VFX/Combat`). 2026-11-19
  - [2026-11-20 변경] `_Test` 해체 → `Assets/Art/VFX/Combat/`(프리팹·Materials·Textures), `Assets/Art/Shaders/FX/`(셰이더), `Assets/Scripts/Gameplay/Feedback/WeaponTrailEmitter.cs` (§6-23). 아래 §4~§6-22의 `_Test/...` 경로는 당시 기록.
- 기존 씬·프리팹·`DA_PlayerFeedbackCues`는 건드리지 않음. 실제 연결은 별도 승인
- 레퍼런스: 개발자 제공 영상 `G:\REF\gif\88b1b1a5...-hd.mp4` (9초, 1080p). 개발자 지시 "여기 나오는 거 다 따라하면 좋을 듯" (2026-11-19)

## 3. 레퍼런스 분석
| 구간 | 요소 | 색 | 형태 | 타이밍·밀도 |
|---|---|---|---|---|
| 0~3초 일반 검격 | 궤적 | 은회색 반투명, 바깥(칼끝) 가장자리가 밝음 | 칼날 면을 따라 넓게 펼쳐진 초승달, 결이 있는 붓질 줄무늬 | 0.15~0.25초 남고 꼬리부터 사라짐 |
| | 적중 | 주황·흰 섬광, 주황 불꽃, 검붉은 피 | 큰 블룸 + 위로 튀는 불꽃 + 피 방울·덩어리, 바닥 핏자국 | 섬광 0.1초, 불꽃·피 0.3~0.6초 |
| | 칼끼리 부딪힘(패링) | 흰→노란 섬광, 가로 렌즈 플레어 | 한 점에서 강하게 터지는 별, 방사형 불꽃 | 0.1~0.2초 섬광, 불꽃 0.5초 |
| 4~8초 얼음 스킬 | 궤적 | 옅은 청색 | 은빛 궤적 + 서리 반짝이·안개 | 동일 |
| | 폭발 | 청백색 | 방사형 빛줄기(별 모양), 얼음 파편, 서리 안개, 반짝이 | 섬광 0.1초, 안개 1초 이상 |
| | (범위 밖) | | 바닥 얼음 가시, 반구형 얼음 충격파, 색수차 | 스킬 전용, 이번 범위 아님 |

## 4. 에셋 (`Assets/Art/VFX/Combat/_Test/`)
> [2026-11-20 변경] 아래 표의 1차 시안(Trail_Slash·Trail_Ice·Hit_Slash·Parry_Test01·Hit_Ice, `M_FX_Test_*` 9개, `T_FX_Test_*_O` 8개, 미리보기 씬)은 프로젝트 밖 백업으로 옮겼다. 현재 남은 최종안은 §6-22.

| 파일 | 구성 | 길이 |
|---|---|---|
| `FX_Trail_Slash_Test01.prefab` | TrailRenderer 2개, **TransformZ 정렬**(칼날 면을 따름). 본체: 알파 블렌드 붓질 줄무늬(폭 0.9, 0.22초, 은회색) / Edge: 가산(0.13초) | 휘두르는 동안 |
| `FX_Trail_Ice_Test01.prefab` | 위와 같은 구조에 청색 + Frost(이동 거리당 반짝이 30) + Mist(이동 거리당 안개 6) | 휘두르는 동안 |
| `FX_Hit_Slash_Test01.prefab` | 루트 Flash(주황 블룸) + Flare(칼선) + Sparks 28 + Blood 22(늘어난 방울) + BloodChunks 7 + BloodMist 3 | 약 0.6초 |
| `FX_Parry_Test01.prefab` | 루트 Flash(흰→노랑) + Core + FlareH(가로 플레어) + Rays 8 + Sparks 45 + Embers 10 | 약 0.6초 (잔불 1초) |
| `FX_Hit_Ice_Test01.prefab` | 루트 Flash(청백) + Rays 10 + FlareH + Ring(옅게) + Shards 22 + Mist 8 + Sparkles 45 | 약 0.8초 (안개 1.4초) |
| `Materials/M_FX_Test_*.mat` 9개 | `Assets/VFX/Player/Materials`의 가산·알파 파티클 머티리얼 복사본 + 텍스처 교체. Smear 2종은 양면(Cull Off) | |
| `Textures/T_FX_Test_*_O.png` 8개 | 코드로 생성한 흰색+알파 마스크 (Glow, Streak, Ring, Trail, Smear, Smoke, Shard, Blood) | |
| `LV_VFX_CombatPreview.unity` | 미리보기 전용 씬 (프리팹 5개를 6m 간격으로 배치) | |

- 히트·패링 프리팹은 루트에 ParticleSystem이 있어 기존 `PlayerFeedbackPlayer`의 풀 재생(`Clear(true)`→`Play(true)`)과 맞는다.
- 수치는 모두 프리팹 직렬화 값이라 코드 하드코딩이 없다 (DEC-027). 얼음·일반은 프리팹 교체만으로 바뀐다.
- `M_FX_Test_Trail`·`T_FX_Test_Trail_O`는 1차 기본안의 것으로 지금은 쓰지 않는다 (정리 대상).

## 5. 나중에 연결하는 법 (승인 필요, 미실행)
- **히트·패링:** `DA_PlayerFeedbackCues`의 `AttackHit`(4)·`ParrySuccess`(2) 항목 `VfxPrefab`만 교체. `VfxLifetime`을 0.5→0.7(히트), 0.7→1.0(패링)으로 늘려야 꼬리가 안 잘린다. 주의: `GuardBlock`(11)도 지금 `PF_FX_HitSpark`를 같이 쓴다.
- **트레일:** 연결 자리가 없다. 무기 프리팹의 `BladeBase`~`BladeTip` 중간에 붙이고, **Z축을 칼날 면의 법선**(휘두르는 면의 법선)에 맞춘다. 폭은 칼날 길이. `WeaponTrace.BeginWindow`/`EndWindow`에 맞춰 `TrailRenderer.emitting`과 자식 파티클 방출을 켜고 끄는 작은 컴포넌트가 필요하다 (코드 추가 → 별도 승인).
- **피:** 바닥 핏자국은 URP Decal(렌더러 피처 추가 = ProjectSettings 변경 → 승인 필요). 이번엔 안 함.

## 6. 검증 (2026-11-19)
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일 에러 | PASS | 코드 변경 없음. 콘솔 Error 0 |
| 참조 누락 | PASS | 프리팹 5개의 렌더러 25개 모두 머티리얼·텍스처 있음 |
| 에디터 미리보기 | PASS | 미리보기 씬에서 `ParticleSystem.Simulate` + 트레일 점 주입 + 카메라 렌더로 0.03/0.08/0.16/0.3초 확인 |
| 이동 중 트레일 자식 파티클(Frost·Mist) 방출 | NOT RUN | 미리보기는 수동 Emit으로 근사. 실제 이동 방출은 Play Mode 필요 |
| Play Mode·실제 캐릭터 연결 | NOT RUN | 연결 안 함. Play Mode 진입은 질문 후 |

## 6-1. Play 1인 테스트 (2026-11-19, 개발자 승인 "AI가 테스트까지", 공용 에셋 무수정 — 개발자 지시 "테스트 씬에서만")
- 방식: `LV_NetSpike` Play 중에만 주입. `PlayerFeedbackPlayer.Data` → `_Test/Data/DA_PlayerFeedbackCues_VFXTest.asset`(AttackHit·ParrySuccess만 테스트 프리팹으로 교체한 복사본), 플레이어의 모든 `BladeBase`/`BladeTip` 쌍에 `FX_Trail_Slash_Test01` 인스턴스를 붙임(칼날 중점, Y = 칼날 방향, 폭 = 칼날 길이). `PF_Weapon_*`·`DA_PlayerFeedbackCues`는 수정 안 함.
- 추가 코드: `_Test/Scripts/WeaponTrailEmitter.cs`(2026-11-19 §6-10에서 이동, 원래 `Assets/Scripts/Gameplay/Feedback`) — 상위 `WeaponTrace.bIsWindowOpen`을 보고 트레일·자식 파티클을 켜고 끈다. 수치 없음. 트레일 프리팹 루트에만 붙어 있고 공용 프리팹에는 없다.

| 항목 | 상태 | 근거 |
|---|---|---|
| 트레일 켜짐/꺼짐 | PASS | 1타·2타 모두 판정 창 시작에 `trail ON`, 끝에 `OFF`, 점 47~73개. 캡처에 흰 스미어 확인 |
| 히트 이펙트 | PASS | `{CUE AttackHit}` 2회, `FX_Hit_Slash_Test01` 활성, 적 HP 300→235.7→163.3 (기존 기대값과 같음) |
| 패링 이펙트 | PASS (3회차) | 1·2회차는 테스트 조건 문제로 FAIL(피격 상태, 적을 등지고 17m — 후방 판정). 개발자 지시 "다시 해봐"로 적 정면 1.3m·정면 각 0°에 배치 후 재시도 → `{CUE ParrySuccess}`, 상태 Guard 유지, HP 45 그대로, `FX_Parry_Test01` 활성, 캡처 확인 |
| 마무리 | PASS | 콘솔 Error 0, Play 종료 후 `LV_NetSpike` 더티 없음, `LV_ART_Gyeongbokgung` 복귀 |
| 개발자 피드백 | 반영 | "트레일이 너무 겹친다" → 몸통 0.22→0.15초, 알파 0.8→0.5, 끝 폭 0.55→0.35, 칼끝 선 0.13→0.12초. 쌍검 왼손은 칼끝 선만 (Play 중 주입에서만) |

## 6-2. 게임 월드 확인용 자동 주입 도구 (2026-11-19)
- 개발자 지시 "우리 게임 월드에서 어떨지 확인하고 싶은데" + 문제 보고 "검기는 왜 자꾸 사라지는겨". 원인: 수동 주입은 Play 1회 한정이라, 개발자가 Play를 다시 켜면 사라진다(무기 교체·부활로 무기가 다시 만들어질 때도).
- 추가: `_Test/Editor/VfxTestInjector.cs`(에디터 전용, `[InitializeOnLoad]`), `_Test/Editor/VfxTestProfile.cs`, `_Test/Data/DA_VfxTestProfile.asset`(트레일 프리팹·테스트 큐 데이터 참조, 왼손 칼끝 선만 옵션).
- 동작: 메뉴 **`ProjectEXO/VFX Test/Play 때 테스트 이펙트 주입`**(체크 = 켬, 이 PC EditorPrefs에만 저장). 켜져 있으면 Play 중 0.5초마다 모든 `PlayerFeedbackPlayer`의 큐 데이터를 테스트용으로 바꾸고, 빠진 칼날(`BladeBase`/`BladeTip`)에 트레일을 붙인다. Play가 끝나면 모두 사라진다. 공용 프리팹·데이터·씬 무수정.
- 검증: 컴파일 Error 0. `LV_DEV_Gyeongbokgung`(LV_Game + LV_ART Additive) Play 1인 → 오른손·왼손 칼 모두 자동 주입, 큐 데이터 `DA_PlayerFeedbackCues_VFXTest` 확인 (PASS). 실제 타격 화면은 개발자가 직접 확인.
- 끄는 법: 같은 메뉴를 다시 눌러 체크 해제. 테스트 종료 시 `_Test/Editor` 폴더째 지우면 된다.

## 6-3. 리본 반복 수정 (2026-11-19)
- 개발자 보고 "검기 휘두를 때 tessellation이 너무 높은 건지 리본이 너무 반복됨".
- 원인(주): `T_FX_Test_Smear_O`의 칼날 방향(V) 줄무늬가 촘촘해(Perlin 주파수 38, 대비 0.45~1.0) 겹겹 띠처럼 보임. 보조: 정점 간격 0.02m로 휘두름마다 점 44~73개.
- 수정: 줄무늬 주파수 38→7, 대비 0.45~1.0→0.75~1.0 (u=0.3 열 밝기 극대점 20→1). 트레일 2종(본체·Edge) `minVertexDistance` 0.02→0.06, `numCornerVertices` 2→0.
- 정점 수: 수정 전 실측 휘두름당 44~73점(Play 로그). 수정 후 Play 실측 NOT RUN — 간격이 3배라 약 1/3(15~25점)으로 추정.
- 미리보기 렌더로 띠 반복 사라짐 확인 (에디터, Play 아님).

## 6-4. 한 방향 그라데이션 + 휘두름 방향 맞춤 (2026-11-19)
- 개발자 피드백(레퍼런스 캡처 첨부): "중간에 선이 있고 양쪽 끝으로 블러가 있는데, 이런 식으로 그라데이션이 잘 되어야 함" → 칼끝 쪽 가장자리가 밝고 선명하며 손잡이 쪽으로 부드럽게 사라지는 형태.
- 텍스처 `T_FX_Test_Smear_O`: V(0 손잡이 → 1 칼끝) 알파 = v^2.2 + 칼끝 근처 밝은 테두리(0.93) + 끝 선명하게 자름, 잔결 대비 0.85~1.0, 꼬리는 노이즈로 흐트러지며 사라짐.
- 문제: TransformZ 리본은 휘두르는 방향이 바뀌면 V가 뒤집힌다(쌍검 콤보는 좌우 교대). 미리보기로 확인: 규칙 없이는 한 방향에서 밝은 쪽이 손잡이로 감.
- 수정: `WeaponTrailEmitter` — 창이 열린 뒤 처음 움직인 프레임에서 `Dot(Cross(이동, Z), Y) < 0`이면 트레일을 Y축 180° 회전(창마다 1회). 미리보기 2방향 × 규칙 켬/끔 렌더로 양방향 모두 칼끝 쪽이 밝음 확인 (PASS, 에디터).
- 컴파일 Error 0. 게임 월드 Play 확인은 NOT RUN (이번 Play 진입이 자동 권한 판정에서 거부됨 → 개발자가 직접 Play로 확인).

## 6-5. 그라데이션 깨짐 수정 (2026-11-19)
- 개발자 보고(미리보기 캡처 첨부): "왜 자꾸 이런 식으로 그라데이션이 이상하게 되는겨?"
- 원인 3가지: ① 폭 커브 1→0.35가 칼날 중심 기준으로 양쪽을 줄여 칼끝 가장자리가 꼬리에서 안쪽으로 말려 들어감 ② 별도 칼끝 선(Edge) 트레일이 텍스처 테두리 바깥에 한 줄 더 그려져 두 줄로 분리 ③ 회색 틴트(0.78)·알파 블렌드로 탁하고, 꼬리 페이드가 텍스처·정점 알파에 이중으로 걸림.
- 수정: 폭 커브 상수 1(칼끝 가장자리가 칼끝 궤적을 그대로 따름), Edge 트레일 끔, 몸통 재질 알파 블렌드 → 가산(`M_FX_Test_SmearAdd`), 틴트 흰색, 정점 알파 0.9→0.75(0.35)→0.3(0.75)→0, 시간 0.18초. 텍스처 V 알파 = v³ + 칼끝 테두리(0.965) — 측정값 v0.44=0.08, v0.69=0.25, v0.82=0.38, v0.94=0.93. 잔결 노이즈 제거, 꼬리만 노이즈로 흐트러짐.
- 프로필 `bOffHandEdgeOnly` 끔 (칼끝 선을 껐으므로 왼손도 몸통 궤적 표시).
- 검증: 미리보기 2방향 × 진행 50/100% 렌더 (후처리·블룸 없음). 게임 월드 Play NOT RUN.

## 6-6. R 마스크 전용 셰이더 + 깨끗한 그라데이션 (2026-11-19)
- 개발자 요청: "이상한 노이즈 없이 깔끔하게 mask R로만 이루어졌으면 좋겠는데, 그리고 너무 하얘".
- 노이즈 원인 확인: 이전 스미어 텍스처 생성식에서 `Mathf.SmoothStep(a, b, t)`를 HLSL `smoothstep(edge0, edge1, x)`처럼 썼다. Unity 함수는 a→b 보간이라, 꼬리용 노이즈 가중치가 머리부터 0.55 이상 걸려 전 구간에 얼룩이 생겼다. 생성식에 HLSL과 같은 smoothstep을 직접 정의해 고쳤다.
- 추가: `_Test/Shaders/SH_FX_TrailMask.shader` (`ProjectEXO/FX/TrailMask`, URP 언릿, R 채널 = 투명도, `_Color`·`_Opacity`·`_MaskPower`, 블렌드 선택 — 기본 알파 블렌드, 양면, ZWrite Off). Shader Graph·패키지 불필요. 셰이더 메시지 0, isSupported=True.
- 추가: `Textures/T_FX_Test_Trail_MASK.png` (단일 채널 R8, 선형, 노이즈 없음). 폭 방향(V, 0 손잡이→1 칼끝) = v^2.2, 칼끝 0.965~1 매끈하게 닫힘. 길이 방향(U) = 머리 0.03 페이드 인 × (1−u)^1.4. 실측: V(u=0.2) 0.44=0.12, 0.69=0.32, 0.94=0.64 / U(v=0.9) 0.06=0.73, 0.44=0.35, 0.94=0.02.
- 추가: `Materials/M_FX_Test_TrailMask_Silver`(색 0.82/0.86/0.92, 불투명도 0.55), `M_FX_Test_TrailMask_Ice`(0.62/0.82/1, 0.6). 두 트레일 프리팹 본체를 이 재질로 교체, 정점 색은 흰색·알파 1 고정(페이드는 마스크 하나로만).
- "너무 하얘": 가산(흰색 최대) → 알파 블렌드 + 회청색 + 불투명도 0.55~0.6.
- 검증: 컴파일·콘솔 Error 0, 미리보기 2방향 × 진행 50/100% 렌더 (후처리 없음). 게임 월드 Play NOT RUN.
- 정리 대상(미사용): `M_FX_Test_Smear`, `M_FX_Test_SmearAdd`, `M_FX_Test_Trail`, `T_FX_Test_Smear_O`, `T_FX_Test_Trail_O` (얼음 궤적 Frost·Mist 등은 그대로 사용).

## 6-7. 칼끝 테두리 HDR 배율 (2026-11-19)
- 개발자 요청: "가장 바깥이 멀티플 20 정도 더 밝아서 광선처럼 보였으면".
- `SH_FX_TrailMask`에 `_RimIntensity`(기본 20, 1~50)·`_RimStart`(0.9)·`_RimPeak`(0.96) 추가. UV V가 RimStart→RimPeak로 갈수록 색을 1→20배(HDR). 투명도는 R 마스크 그대로라 꼬리에서 테두리도 함께 사라진다. 은빛·얼음 머티리얼 모두 20.
- 전제 확인: `PC_RPAsset` HDR 켜짐(`m_SupportsHDR: 1`), 경복궁 무드 볼륨(`VP_LV_Z01_Mood` 등)에 Bloom 있음 → 게임 화면에서 테두리가 번져 광선처럼 보인다.
- 검증: 셰이더 메시지 0, 콘솔 Error 0. 미리보기 비교 렌더(배율 1 / 20 / 20 + 임시 블룸·ACES, 임시 볼륨은 저장 안 함). 게임 월드 Play NOT RUN.

## 6-8. 테두리 폭 1% + 지수 감쇠 (2026-11-19)
- 개발자 요청: "맨 바깥이 제일 밝은 부분이 전체에서 한 1퍼센트 비율이면 좋겠음, 그리고 자연스레 풀어지게".
- 셰이더: `_RimStart` 제거, `_RimWidth` 추가. 배율 = 1 + 19 × 2^(−(Peak − V)/Width) — 안쪽으로 Width마다 절반(지수 감쇠, 계단 없음). 머티리얼 Peak 0.99, Width 0.005, 배율 20.
- 마스크: 512(V) 해상도로 다시 생성, 칼끝에서 닫히는 구간 0.965~1 → 0.99~1 (바깥 1%가 보이게). 노이즈 없음 유지.
- 측정 (검은 배경·알파 블렌드 계산, u=0.2, 밝기 최대 대비 폭):

| 조건 | 최대 대비 ≥50% 폭 | ≥10% 폭 |
|---|---|---|
| 전 (smoothstep 0.9→0.96, 마스크 닫힘 0.965) | 5.2% | 8.4% |
| 후 (Width 0.01) | 1.54% | 4.8% |
| **후 (Width 0.005, 채택)** | **1.03%** | **2.9%** |

- 검증: 셰이더 메시지 0, 콘솔 Error 0. 미리보기 렌더는 개발자가 Play 중이라 건너뜀(NOT RUN). 머티리얼·텍스처는 에셋이라 실행 중인 Play 화면에 바로 반영된다.

## 6-9. 살짝 블러 + 더 밝게 (2026-11-19)
- 개발자 요청: "블러 처리 살짝만 더 — 지금 너무 선명한 것 같기도, 블룸이 더 들어오거나 제일 밝은 부분 더 밝아도 될 것 같기도".
- 셰이더: `_EdgeSoftness` 추가 — 바깥 가장자리 닫힘을 마스크에 굽지 않고 셰이더 smoothstep(1 → 1−Softness)으로 처리해 머티리얼에서 블러 정도를 바꾼다. 마스크는 닫힘 0.99 → 0.997(텍셀 경계만)로 재생성.
- 머티리얼(은빛·얼음): Peak 0.99→0.98, Half Width 0.005→0.008, Edge Softness 0.03, Rim Multiply 20→45.
- 블룸 세기는 아트 씬 볼륨(`VP_LV_Z01_Mood` 등, 아트 소유)에 있어 수정하지 않았다(DEC-049·072). 대신 HDR 배율을 올려 블룸이 더 번지게 했다.
- 측정 (같은 계산 조건, u=0.2):

| 조건 | 최대 밝기(상대) | 최대 대비 ≥50% 폭 | ≥10% 폭 |
|---|---|---|---|
| 전 (P .99, W .005, x20) | 6.44 | 1.03% | 2.9% |
| 후 (P .98, W .008, E .03, x45) | 10.48 (×1.63) | 1.94% | 4.8% |

- 검증: 셰이더 메시지 0, 콘솔 Error 0, 미리보기 전·후 렌더(임시 블룸·ACES, 저장 안 함). 게임 월드 Play NOT RUN.

## 6-10. 테스트 코드 격리 + 크게·길게 (2026-11-19)
- 개발자 질문 "반경이 원래 이렇게 작나, 시원한 느낌" → 원인: 폭 = 실제 칼날(0.66m), 판정 창(약 0.2초)만 그림. 개발자 지시 "게임 개발에 방해 안 되는 방향"으로 진행.
- **격리**: `WeaponTrailEmitter.cs`를 `Assets/Scripts/Gameplay/Feedback` → `_Test/Scripts`로 `AssetDatabase.MoveAsset`(GUID `f4e76aa3…` 유지, 트레일 프리팹 2개 참조 정상·누락 스크립트 0). 네임스페이스 `ProjectEXO.Gameplay` → `ProjectEXO.VfxTest`, 어셈블리 `ProjectEXO.Gameplay` → `Assembly-CSharp`. 게임 코드 어셈블리에 테스트 타입 없음 확인. 이제 테스트 관련 파일은 모두 `_Test` 안(문서 제외) — 폴더째 지우거나 체크인에서 빼면 팀 영향 없음.
- **A안(크게)**: `VfxTestProfile`에 `WidthScale`(1.8)·`TipExtension`(0.35m) 추가. 주입 때 폭 = 칼날 × 1.8, 바깥 가장자리 = 칼끝 + 0.35m(월드), 중심을 그만큼 칼끝 쪽으로 옮긴다. 쌍검 기준 폭 0.66 → 1.19m, 바깥 반경 +0.35m.
- **B안(길게)**: `WeaponTrailEmitter`에 `LingerSeconds`(0.12초, 프로필에서 주입) — 판정 창이 닫힌 뒤에도 그만큼 더 그린다. 연장 중 다음 타 창이 열리면 휘두름 방향만 다시 판정. 트레일 잔상 `time` 0.18 → 0.28초.
- 검증: 컴파일·콘솔 Error 0, 미리보기 전·후 렌더(같은 손 위치·칼날 길이, 그리는 호 110° → 170° 가정, 임시 블룸). 게임 월드 Play NOT RUN.
- **되돌림 (같은 날, 개발자 "아까가 나은듯")**: 크기·길이 값만 이전으로 — 프로필 `WidthScale` 1.8→1, `TipExtension` 0.35→0, `LingerSeconds` 0.12→0, 트레일 `time` 0.28→0.18, 프리팹 `LingerSeconds` 0. 이 값이면 배치·동작이 A·B 이전과 같다(중심 = 칼날 중간, 폭 = 칼날, 판정 창만). 기능 코드와 `_Test` 격리는 유지 — 다시 키우려면 프로필 값만 바꾸면 된다.

## 6-11. 히트 이펙트 레퍼런스 다듬기 (2026-11-19)
- 개발자 요청: "히트 이펙트도 레퍼런스처럼 다듬어줘". 레퍼런스(영상 0~3초 검격 적중): 블룸으로 번지는 흰·주황 섬광, 위로 길게 튀는 가는 주황 불꽃, 가로 칼선 번쩍임, 가늘고 길게 흩뿌리는 검붉은 피.
- 추가 재질: `M_FX_Test_GlowHDR`(Glow 복사, `_BaseColor` ×4), `M_FX_Test_StreakHDR`(Streak 복사, ×5) — 파티클 색이 색조, 재질이 HDR 세기(블룸).
- `FX_Hit_Slash_Test01` 재구성(GUID 유지, 테스트 큐 데이터 참조 정상): 루트 Core(HDR 흰 중심 0.07초) / Halo(주황 후광 2.4, 0.15초) / Flare(HDR 가로 칼선 3.2×0.06, ±20°) / Sparks 36(HDR, 원뿔 60° 위·앞, 속도 6~14, 크기 0.012~0.025, 늘임 1.3, 중력 1.5) / Embers 10(HDR 잔불) / Blood 30(앞쪽 원뿔 35°, 속도 2~5.5, 늘임, 중력 2.5) / BloodChunks 8. 이전 BloodMist(탁한 연기) 제거.
- 테스트 큐 데이터 `AttackHit`: `bAlignToPlayerForward` 켬(피·불꽃이 플레이어 정면 쪽으로 튐), `VfxLifetime` 0.7 → 0.85.
- 검증: 콘솔 Error 0, 미리보기 전·후 렌더(임시 블룸·ACES·회색 바닥, 저장 안 함). 게임 월드 Play NOT RUN.

## 6-12. 패링 이펙트 같은 방식으로 다듬기 (2026-11-19)
- 개발자 요청: "패링도 같은 방식으로 다듬어줘". 레퍼런스(칼끼리 부딪힘): 아주 밝은 흰·노란 중심, 가로 렌즈 플레어, 사방으로 튀는 불꽃.
- `FX_Parry_Test01` 재구성(GUID 유지, 테스트 큐 데이터 참조 정상): 루트 Core(HDR 흰 중심 1.0, 0.09초) / Halo(금빛 후광 3.2, 0.2초) / FlareH(HDR 가로 플레어 5.5×0.07, 0.14초) / FlareV(HDR 세로 반짝임 2.0×0.05, 십자) / Rays 8(HDR 가는 빛줄기, 무작위 각도) / Sparks 50(HDR, 구 전방향, 속도 8~16, 크기 0.012~0.025, 늘임 1.3, 중력 1.2) / Embers 12(HDR, 서서히 떠오름). 이전 Ring·GlintH/V·굵은 Sparks 45 대체. 재질은 히트와 같은 `M_FX_Test_GlowHDR`·`M_FX_Test_StreakHDR`.
- 테스트 큐 데이터 `ParrySuccess` `VfxLifetime` 1.0 유지(잔불 0.9초 포함). 원래 게임의 `PF_FX_ParrySpark`·`DA_PlayerFeedbackCues`는 그대로.
- 검증: 콘솔 Error 0, 미리보기 전·후 렌더(임시 블룸·ACES·회색 바닥, 저장 안 함). 게임 월드 Play NOT RUN.

## 6-13. 언리얼 이펙트 이식 — 노란 검기 (2026-11-19)
- 개발자 요청: 언리얼 프로젝트(`G:\Backup_pj\RPG_sword`, UE 5.7)의 피·노란 검기·히트를 Unity로. 라이선스: 개발자 확인 "사용 가능 확인함"(RealisticBlood·SlashTrailElemental·V1_Pack). 히트 `Barbar/Particles/PS_Hit1`은 개발자 제작("내가 만든 거라 그냥 옮기면 됨").
- 내보내기: 열린 에디터를 건드리지 않고 `UnrealEditor-Cmd -run=pythonscript -EnablePlugins=PythonScriptPlugin -nullrhi`(읽기 전용 스크립트, 에셋·.uproject 무수정)로 의존 텍스처·머티리얼 파라미터를 `G:\Export_UE_VFX`에 저장. 검기·피: 텍스처 33개(TGA 28 + PNG 재시도 5), 머티리얼 11개(`export_report.json`). 히트: 패키지 45개, 텍스처 20개(2개 실패), 머티리얼 13개(`Hit\hit_report.json`). Niagara 이미터 구조·모듈 수치는 Python으로 읽히지 않음.
- 분담: 피(RealisticBlood)는 vfx-help 세션, 검기·히트는 이 세션.
- 검기 원본: `SlashTrailElemental/Niagara/NS_SlashTrail_Water`(캐릭터 블루프린트 `10week/.../skm_Blueprint`에 부착), 리본 재질 `MI_SlashTrail_Rock1`(basic `T_Trail04_1_PNG`, pow 1.16, emissive `T_Shape01`, refrac `T_Trail046_2_A`). 노란색은 재질이 아니라 Niagara/블루프린트 색 → 근사값.
- Unity: 텍스처 5개를 `_Test/Textures/UE/Trail/`에 복사(`T_Trail04_1_PNG`는 단일 채널 R8·sRGB). 재질 `M_FX_Test_UETrail_Yellow`(`SH_FX_TrailMask`, 마스크 V 뒤집기 — 원본 텍스처는 밝은 줄이 V 0.005~0.02, 가산, 색 HDR (1.6,1.15,0.45), Mask Power 1.16, 테두리 ×10·Peak 0.993·Width 0.008·Edge 0.004). 프리팹 `FX_Trail_UE_SlashWater_Test01`(은빛 검기 복사 + 재질 교체). 테스트 프로필 `TrailPrefab`을 이 프리팹으로 교체(되돌리려면 `FX_Trail_Slash_Test01`).
- 셰이더 수정: 마스크를 뒤집으면 테두리·가장자리 계산까지 손잡이 쪽으로 뒤집히던 문제 → 테두리·가장자리는 원래 리본 V(`uv.w`)로 계산. 기존 은빛·얼음 재질은 타일링이 기본값이라 결과 동일.
- 검증: 셰이더 메시지 0, 콘솔 Error 0, 미리보기 양방향 렌더(임시 블룸). 원본 언리얼 화면과의 나란히 비교·게임 월드 Play NOT RUN.

## 6-14. 언리얼 이펙트 이식 — 히트 PS_Hit1 (2026-11-19)
- 원본: `Barbar/Particles/PS_Hit1`(개발자 제작). 시퀀서 `LS_sword_1`의 `hit` 폴더에 `PS_Hit`·`PS_Hit2`·`PS_Hit3` 트랙(30fps, 약 35~80프레임에 짧게). Niagara 이미터 약 14개(System Overview 화면 확인): `Flare Hit` ×8(Flare Hit~Hit007), `Fountain` ×3, `sparks` ×2 등.
- 참고 영상: 개발자 제공 유튜브(FX 포트폴리오) 처음 8초를 yt-dlp 임시 실행(uvx, 시스템 무설치)으로 scratchpad에 받음. 히트 모습 = 짧고 선명한 흰 십자 별 섬광 + 사방 가는 빛줄기 + 앞으로 튀는 흰 불꽃·작은 파편, 링은 거의 안 보임, 0.2초 안팎.
- Unity: 텍스처 9개를 `_Test/Textures/UE/Hit/`에 복사(푸른 `Flare`·`T_flare03`은 회색 사본 `T_Flare_Gray`·`T_flare03_Gray`로 — 색은 파티클에서). 재질 9개 `M_FX_Test_UEHit_*`(URP Particles Unlit 가산, `_BaseColor` HDR 1.2~4). 프리팹 `FX_Hit_UE_PSHit1_Test01`: 루트 Star(`T_flare08` 2.4, 0.22초) / Glow / LensFlare / Flare03 / Burst(`T_Hit01`) / SpikeRing(알파 0.3) / Ring04(알파 0.15) / Wave(꺼짐 — 영상에 없음) / Rays 9(가는 빛줄기) / Sparks 36(늘어난 흰 점) / Bits 14(떠다니는 파편).
- 테스트 큐 데이터 `AttackHit` → `FX_Hit_UE_PSHit1_Test01`(되돌리려면 `FX_Hit_Slash_Test01`). 이 히트에는 피가 없음 — 피는 vfx-help 세션의 `FX_Blood_UE_*` 프리팹으로 따로.
- 검증: 렌더러 11개 누락 0, 참고 영상 프레임과 나란히 비교 렌더(임시 블룸). 콘솔 Error 10건은 vfx-help 세션 피 텍스처(`Textures/UE/Blood` BC4 지정)에서 발생 — 해당 세션에 전달, 이쪽 파일 아님. 게임 월드 Play NOT RUN.
- ~~미완: 파티클 개수~~ → 6-15에서 원본 수치로 재조립.

## 6-15. PS_Hit1 원본 수치 그대로 이식 (2026-11-19)
- 개발자 요청: "파티클 개수도 똑같이", "언리얼 MCP로 확인", "scalability로 파티클 제어하고 scale sprite size로 조절했는데 똑같이 옮겨올 수 있니?". 이 세션에 언리얼 MCP는 없음(등록 MCP: unityMCP·AfterEffectsMCP·comfyui·varco-3d, 프로젝트에 MCP 플러그인 없음) → 헤드리스 UE Python으로 `PS_Hit1`을 T3D 텍스트로 내보내(`G:\Export_UE_VFX\Hit\niagara_dump\`) 해석. 스크립트: scratchpad `ue_export/export_niagara_text.py`, `parse_rip.js`(RapidIterationParameters 바이트 → 값), `parse_curves.js`(커브 키·탄젠트).
- **Scalability**: 이 에셋에는 품질별 오버라이드가 저장돼 있지 않음 — 모든 이미터 `QualityLevelMask=31`(전 품질), 생성 수 배율 오버라이드·Effect Type 없음. 실제 파티클 양은 **이미터 14개 중 6개 비활성**(FlareHit·FlareHit001~003·sparks·Fountain006)과 이미터별 생성 수로 정해져 있다.
- **켜진 이미터 8개 원본값 → Unity**(UE cm ÷ 100 = m):

| 이미터 | 생성 수 | 수명(초) | 크기 | Scale Sprite Size 곡선 | 재질/텍스처 | Unity |
|---|---|---|---|---|---|---|
| FlareHit004 | 1 | 0.41 | 280.7cm | 0.3→1 (선형) | `M_btgD_flare22` / T_flare03, 색 (1,.86,.58), 알파 5→0 × 페이드 곡선 | 루트 PS |
| FlareHit005 | 1 | 0.344 | 225.3cm | 0.3→1 | `M_btgD_flare17` / T_Shockwave_03, 색 0.375 | FlareHit005 |
| FlareHit006 | 1 | 0.352 | 123.3cm | 0.3→1 | `M_ian_flare_Inst20` / T_Flare_03(컬러), 색 (5,3.38,2.95) | FlareHit006 |
| FlareHit007 | 1 | 0.454 | 300cm | 0.709→0 | `M_btgD_flare23` / Bloom_B_Beam_N2_B(EXR HDR), 색 10→1 (0.021~0.099) | FlareHit007 |
| Fountain001 | 1 | 0.25 | 283.3cm | 3→1.75(0.4)→0, 회전 100°/s | `Mi_FXSp01_ad_14` / T_flare08(+T_ring04) | Fountain001 (링 합성은 영상과 달라 별만 사용) |
| sparks001 | **15~20 랜덤** | 0.256~0.524 랜덤 | 랜덤 비균일 1.0~1.7 × 12.9~20.6cm | X 1.19→0.50→0.30 / Y 1.91→0.92→0 | `MI_Dot_Soft_a` / T_dot_soft, 속도 3~5.5m/s, 원뿔 50°(위), 구 12.7cm, HDR 랜덤 색 | sparks001 (Stretch) |
| Fountain | 1 | 0.2 | — | — | 라이트 렌더러, 반지름 287cm, 색 (5,4.92,3.85), 세기 5→1(0.08)→0 | Fountain_Light (Lights 모듈 + `PF_FX_Test_UEHitLight`) |
| Fountain005 | 1 | 0.46 | 142.7cm (가로 긴 선) | 비균일 곡선 | `Mi_FXM01_tr_9` 굴절(왜곡) | **미이식** — URP 기본 파티클로 굴절 불가 |

- 모드 판정: InitializeParticle `Lifetime Mode` NewEnumerator0=고정, 1=랜덤 / `Sprite Size Mode` 3=균일, 4=비균일, 2=랜덤 비균일(저장된 값과 대조해 확인).
- 이전 근사판의 Glow·LensFlare·Burst·SpikeRing·Ring04·Wave·Rays·Bits는 원본에 없어 제거. 재질 `M_FX_Test_UEHit_{FH004_flare03, FH005_shockwave, FH006_flare03color, FH007_beam, F001_star, sparks_dot}` 추가(가산, HDR `_BaseColor`). 텍스처 추가: `T_Flare_03.tga`, `Bloom_B_Beam_N2_B.exr`(TC_HDR_COMPRESSED라 EXR로 재내보내기), `T_flare08_ring04_Comp.png`(미사용).
- **원본과 다를 수 있는 부분**: UE 머티리얼 계산식(power·mult·CoreStr 등)은 노드 그래프라 그대로 옮기지 못해 밝기(HDR 배율)는 영상을 보고 맞춘 근사값. Fountain001의 두 번째 텍스처(링) 사용법 불명 → 별만. 커브 노이즈·드래그 세부값은 근사.
- 검증: 프리팹 GUID 유지, 파티클 시스템 7개, 영상 프레임과 나란히 비교 렌더. 게임 월드 Play NOT RUN.

## 6-16. 언리얼 이펙트 이식 — 피 NS_Slash_High1 / NS_Slash_Med1 (2026-11-19, vfx-help 세션 작업)
> vfx-help 세션 초안(노트 `blood-ue-port.md`, 원래 §6-15로 작성)을 옮겼다. 6-15는 히트가 먼저 써서 번호만 6-16으로 바꿨다. 셰이더(`SH_FX_LiquidBlood`·`SH_FX_BloodSmoke`) 1번 줄 주석도 vfx-help 세션이 §6-16으로 맞췄다.

- 개발자 지시: "언리얼 레벨 시퀀스의 피 이펙트를 그대로 유니티로". 라이선스(RealisticBlood 팩, 다른 엔진 사용 가능): 개발자 확인 (2026-11-19).
- 원본: `G:\Backup_pj\RPG_sword` `/Game/RealisticBlood/Slash/Niagara/NS_Slash_High1`, `NS_Slash_Med1`. 레벨 `_APO/Level_basic` 배치: High1 배율 1, Med1 배율 1.6375·위로 18°.
- 값 추출 (읽기 전용, 언리얼 저장·수정 없음): 헤드리스 `UnrealEditor-Cmd -run=pythonscript`로 ① 렌더러 속성(재질·정렬·피벗·플립북) ② 이미터를 T3D 텍스트로 내보내 RapidIterationParameters 바이트를 해석(생성 수·수명·크기·속도·중력·저항) ③ 커브 DI 키 ④ 재질 `M_LiquidBase`·`M_Smoke` 노드 그래프(T3D). 스크립트: vfx-help 세션 scratchpad `ue_blood/`.

| 이미터 (원본) | 개수 High/Med | 수명 | 재질 (원본 MI) | Unity |
|---|---|---|---|---|
| MainBloodBurst | 1 / 1 | 0.2초 | BloodSplash_04 | 루트, 빌보드 |
| DirectionalBurst | 2 / 1 | 0.4~0.6 | BloodDirection_11 | 늘인 빌보드 |
| DirectionalBurst001 | 2 / 2 | 0.4~0.6 | _08 / _10 | 늘인 빌보드 |
| Drip | 1 / 1 | 0.4~0.5 / 0.3~0.5 | _07 / BloodSplash_06 | 늘인 빌보드 |
| Spots | 250 / 150 | 0.4~2.0 | CellSpot_01 | 늘인 빌보드, 속도 비례 늘임 |
| Smoke | 1 / 1 | 0.6~0.7 | MI_Smoke | 8×8 플립북 |

- 단위·축: cm → m, UE (X 앞, Y 오른쪽, Z 위) → Unity (Z 앞, X 오른쪽, Y 위). 중력은 `gravityModifier` = 가속도 / 9.81, 저항은 Limit Velocity Drag, 알파·크기·Dissolve는 원본 커브 그대로(알파 배율 ×2·×1.2·×0.75 반영).
- 에셋 (`Assets/Art/VFX/Combat/_Test/`, 모두 새 파일): `FX_Blood_UE_SlashHigh_Test01.prefab`, `FX_Blood_UE_SlashMed_Test01.prefab`(루트 ParticleSystem), `Shaders/SH_FX_LiquidBlood.shader`(`ProjectEXO/FX/LiquidBlood` — `M_LiquidBase` 노드 순서대로: 노이즈 왜곡 + 회전 UV, 투명도 = 파티클 알파 × saturate((마스크 − Dissolve) / Softness), 색 = lerp(Main, Secondary) × lerp(Darkness, 1), 노멀 → 반사 하이라이트, Dissolve는 Custom1.x), `Shaders/SH_FX_BloodSmoke.shader`(`M_Smoke` 근사), `Materials/M_FX_UE_*.mat` 8개, `Textures/UE/Blood/*.png` 18개(TGA → 무손실 PNG 195MB → 23MB, 마스크 Single Channel R, 노멀 초록 반전, 최대 1024·Directional_06만 2048).
- 원본과 다르게 맞춘 것: Base Color `saturate`(반사 ×5~10 번짐 방지), 자동 노출 근사 `_Exposure` 3, 반사 `_SpecularScale` 0.01(분홍 픽셀 10,327 → 0, 480×320 같은 조건), `ScaleSpriteSizeBySpeed` 미이식 보정으로 DirectionalBurst 길이 ×0.5·Drip ×0.6.
- 미재현: Depth Fade, Sprite UV Scale 무작위, 원본 Lit 셰이딩(주 광원 × 0.5 + 환경광 근사), 속도 비례 크기 커브.
- vfx-help 검증: 셰이더 메시지 0·isSupported, 콘솔 Error 0(BC4 형식 오류 10건은 Single Channel로 해결), 렌더러 12개 누락 0, 원본 영상 6프레임 비교(PASS). 게임 월드 Play NOT RUN.
- **연결 (이 세션, 같은 날)**: 방법 ① 채택 — `FX_Hit_UE_PSHit1_Test01`의 자식으로 두 피 프리팹을 중첩 프리팹으로 넣음(언리얼 시퀀스에서 히트·High·Med가 같은 순간 재생, 코드 없이 데이터만). Med는 원본 배치대로 배율 1.6375·X −18°. 히트 쪽 렌더러 `sortingOrder` 10(피가 섬광을 덮지 않게 — 영상처럼 섬광이 위). 테스트 큐 `AttackHit` `VfxLifetime` 0.85 → 2.1초(피 Spots 수명 최대 2초). 히트 프리팹 파티클 시스템 7 → 19. 미리보기: 영상 프레임과 나란히 비교 렌더, 콘솔 Error 0. 게임 월드 Play NOT RUN.
- **피 안개 퍼짐 (vfx-help, 같은 날)**: 개발자 지적 "블러드 미스트가 너무 뭉쳐 있다". 원인: 플립북 그림이 칸 가운데 약 40%만 차지해 실제 보이는 크기 0.3~0.4m, 밝기 ×3과 투명도 식(연기^0.6 + 연기 × 노이즈 × 5)이 겹쳐 불투명 단색, 원본 Depth Fade(1m) 미재현. 수정: `SH_FX_BloodSmoke` 노이즈 UV를 원본 식(UV × 400 + 칸마다 난수 오프셋)으로 교체 + 전체 불투명도 `_Opacity` 추가. `M_FX_UE_BloodSmoke` `_Opacity` 0.45, `_Exposure` 3 → 1.5. 두 프리팹 `Smoke` 1개 → 3개(원뿔 25°, 위로 5°), 크기 ×2(High 0.8~1.2 × 1.6~2.4m), 수명 0.6~0.7 → 0.6~0.8초 — **원본(1개)과 다른 값**. 측정(같은 카메라·320×240, 안개만, 붉은 픽셀 수): t=0.25초 1,182 → 4,870, t=0.4초 955 → 4,557. 콘솔 Error 0. 게임 월드 Play NOT RUN.
- **피 질감 (vfx-help, 같은 날)**: 개발자 질문 "언리얼 질감이 유니티에서 안 나는 이유" → "질감도 고쳐줘". 확인(헤드리스 UE, 읽기 전용): `M_LiquidBase` 조명 = Volumetric PerVertex NonDirectional(노멀이 조명에 안 쓰임 → 질감은 반사 텍스처 하이라이트에서만 나옴), `T_LiquidReflection_01`·`T_SmokeBurst_01` sRGB = True(Unity는 선형으로 가져왔었음), 노멀맵 DirectX 방향. 원인: ① 노출을 색에만 먼저 곱해 색·반사 비율이 틀어졌고(분홍빛) ② 그걸 반사 0.01로 덮어 젖은 질감이 사라졌으며 ③ 반사 텍스처 sRGB 불일치 ④ 미리보기에 후처리 없음. 수정: `SH_FX_LiquidBlood` 최종 색 = saturate(색 + 반사 × `_SpecularScale`) × 조명 × `_Exposure`(원본 순서, HDR 출력 → 게임 볼륨 ACES), 반사 좌표용 노멀 Y를 원본 방향으로 되돌림, 두 텍스처 sRGB 켬(Default 형식). 미리보기는 게임 볼륨 `VP_LV_Z01_Mood`를 읽기 전용으로 쓴 지역 볼륨(ACES·노출 +0.35·블룸)으로 렌더. 보정(원본 영상 프레임 1~3과 같은 지표: 피 픽셀 중 밝은 픽셀 비율·피 평균 R): 원본 5.0%·0.29, 반사 원본 세기(1)·노출 3이면 16.5%·0.36, 반사 1·노출 2 13.5%·0.29 → **채택 노출 2·반사 0.1: 7.9%·0.29**(반사가 원본보다 작은 건 반사 좌표 밉맵 흐림·조명 근사 차이 때문, 원본과 다른 값). 안개는 sRGB로 옅어져 `_Opacity` 1·`_Exposure` 2.5로 이전 범위 복원(안개만 t=0.25 붉은 픽셀 4,870 → 4,820). 최종(안개 포함) 7.9% → 10.1%·0.29. 셰이더 메시지 0, 콘솔 Error 0. 게임 월드 Play NOT RUN.

## 6-17. 패링 — PS_Hit1 기반 (2026-11-19)
- 언리얼 백업 프로젝트 전체(`G:\Backup_pj`)에 패링 이펙트 없음: "parry" 검색 결과는 애니메이션(`RPG_apo` `23_Frank_ActionRPG_Sword_ParryingAtk`, `Frank_Damage_Parrying01~03` 등)뿐이고 이펙트 노티파이도 없음. 개발자 지시 "내가 준 히트 이펙트를 바탕으로 패링도 만들어봐".
- 히트와의 차이 원칙(개발자 질문 "패링이랑 히트는 뭐가 달라야 하나"에 대한 정리): 히트 = 적 몸·피·한쪽으로 뿌림·짧고 작게 / 패링 = 칼끼리 부딪힘·피 없음·사방으로 터짐 + 충격파 링 + 가로 플레어·더 크고 밝게·잔불. 가드(`GuardBlock`)는 패링의 작은 버전으로 나누는 것을 권장(미구현).
- 색: 개발자 미지정 → 원본 섬광과 어울리는 흰·금(따뜻한 쇠 불꽃)으로 정함.
- `FX_Parry_UE_Test01`(= `FX_Hit_UE_PSHit1_Test01` 복사 후 변형, 파티클 시스템 10): 피 2종 제거 / 섬광(FlareHit004~007·Fountain001) 크기 ×1.3 / sparks001 위쪽 원뿔 50° → 구(전방향), 15~20개 → 30~40개, 속도 3.5~7m/s, 금색, 중력 0.6 / `Embers` 10개 추가(0.6~1.0초, 천천히 떠오름) / `ShockRing`(`T_wave_hard`, 0.28초, 0.3→3.2m 퍼짐) / `LensFlareH`(`T_Flare_Gray`, 6×1.4m, 0.18초) / 라이트 반경 2.87 → 3.5m·세기 5 → 8. 렌더러 전부 `sortingOrder` 10. 재질 추가: `M_FX_Test_UEParry_wave_hard`, `M_FX_Test_UEParry_Flare_Gray`.
- 테스트 큐 `ParrySuccess`: `FX_Parry_Test01` → `FX_Parry_UE_Test01`, `VfxLifetime` 1.0 → 1.1초(되돌리려면 `FX_Parry_Test01`).
- 검증: 렌더러 재질 누락 0, 루트 ParticleSystem 있음, 콘솔 Error 0. 히트·패링 나란히 미리보기 렌더는 개발자 Play 중이라 NOT RUN. 게임 월드 Play NOT RUN.
- **게임 월드 확인·수정 (같은 날)**: Play 중 플레이어 앞에 임시로 띄워 시점별(0.03~0.8초) `Simulate` 후 정지 캡처(에디터가 뒤에 있으면 프레임이 느려 실시간 캡처로는 0.33초 이전 섬광이 안 찍힘) — 임시 오브젝트는 삭제. 개발자 피드백: "링보단 가운데 블룸이 너무 눈뽕", "언리얼 bloom 텍스처에 괜찮은 거 많은데", "패링은 색을 다르게 하거나 알록달록하게 섞어야 할 듯".
  - 언리얼 `Delight/texture/bloom` 15장 헤드리스 내보내기(`G:\Export_UE_VFX\Bloom\*.exr`, TC_HDR_COMPRESSED 2048). HDR이라 빛줄기 값이 매우 낮아 그대로 쓰면 안 보임 → `u·30/(1+u·30)` 톤 압축 PNG(1024)로 변환해 사용(`Textures/UE/Bloom/*_TM.png`, 원본 EXR 4장도 같은 폴더).
  - 가운데: Fountain001(큰 흰 별, ×1.3) → **`Bloom_B_Beam_N2_D`(무지갯빛 X자 빛줄기)**, 크기 원본으로. 원형 글로우 FlareHit004 ×1.3 되돌림 + 색 0.3. 링: 속이 찬 `T_wave_hard` → **`Bloom_X_Blossom_03`(무지갯빛 링)** 2.4m. 가로 플레어 → **`Bloom_X_Blossom_02`(아나모픽)** 4.5m. 불꽃·잔불 → 청록·흰·금·분홍 무작위. 라이트 세기 8 → 4. 패링 전용 재질 `M_FX_Test_UEParry_Bloom_*`만 추가(히트 재질 무변경).
  - 측정(같은 위치·카메라, 게임 화면 600×300 영역, 밝기 95% 이상 픽셀 비율 = 눈부심): 0.03초 2.03% → 0.75%, 0.08초 2.39% → 0.46%, 0.15초 1.25% → 0.21%, 0.25초 0.09% → 0.11%. 평균 채도 약 10~11%(무지갯빛은 빛줄기 가장자리에서만 보임 — 더 원하면 채도 조정 필요).
  - 콘솔 Error 0.

## 6-18. 불꽃 Curl Noise Force 이식 (2026-11-20)
- 개발자 요청: "파티클이 퍼지는 게 약간 노이즈 져서 사라지는 느낌", "언리얼의 scalability가 안 먹힌 모션" → 이어서 "노이즈는 텍스처가 아니라 noise force".
- 처음엔 텍스처 디졸브로 오해해 `Shaders/SH_FX_ParticleDissolve.shader`(`ProjectEXO/FX/ParticleDissolve`)와 재질 `M_FX_Test_UEParryDis_*` 9개를 만들었다가 패링 재질을 원래대로 되돌림. 셰이더·재질 파일은 미사용으로 남음(정리 대상).
- 원인: 원본 `PS_Hit1`의 sparks001에 **CurlNoiseForce**(Noise Strength 40.5547, Noise Frequency 50, Random Seed 11, Randomization Vector (0.65, 0.125, 0.37), 콘 마스크 45°/45°)와 Drag(회전 Drag 1)가 있었는데 6-15 이식 때 빠졌다.
- 수정: 히트·패링 프리팹의 `sparks001`에 Unity Noise 모듈(세기 0.41 — UE 40.55 cm/s² ÷ Drag 1/s = 흔들림 종단 속도 약 0.41 m/s, 주파수 2, 스크롤 0.3, 2옥타브, damping)과 Limit Velocity의 `drag` 1 적용(이전 `dampen` 0.1 대체). 패링 `Embers`에도 같은 방식(세기 0.5, 주파수 1.5). UE 노이즈 주파수(50)와 Unity 주파수의 정확한 대응은 확인 못 함 → 근사.
- 검증: 콘솔 Error 0. 미리보기 씬 프레임별 시뮬레이션 렌더로 영상(MP4·4배 슬로 GIF) 제작 — 개발자 Play가 꺼져 있어 게임 월드가 아닌 미리보기 씬. 게임 월드 Play NOT RUN.

## 6-19. 패링 불꽃 강약 대비 (2026-11-20)
- 개발자 요청: "스폰 크기가 더 랜덤", "Y축으로 사라지는 순간도 훨씬 랜덤", "너무 고르게 분포 — 이펙트에서 중요한 건 강약의 대비". 패링(`FX_Parry_UE_Test01`)에만 적용(히트 불꽃은 원본 이식값 유지).
- `sparks001`: 수명 0.12~0.7초(이전 0.256~0.524), 속도 1.5~9 m/s, 폭 0.5~2.2cm·길이 5~30cm, 밝기 대비 무작위 색(흐린 청회색 ~ 청록 ~ 흰 ~ 금 ~ 흐린 분홍), 크기 곡선 X·Y를 **두 곡선 사이 무작위**(일찍 꺼지는 곡선: Y가 0.45에서 0 / 늦게 꺼지는 곡선: 0.85까지 0.6 유지), 2차 폭발 0.04초에 8~14개 추가.
- `sparks_hero`(새): 주역 불꽃 3~5개, 폭 3~5cm·길이 45~80cm, 속도 6~11 m/s, 0.18~0.38초, 흰·금, 중력 0.8 — 강한 악센트.
- `Embers`: 수명 0.4~1.4초, 크기 0.8~5cm, 무작위 색, 2회 폭발(0초 6~10개 + 0.06초 3~6개).
- 검증: 콘솔 Error 0, 미리보기 씬 영상(시드 고정 777). 게임 월드 Play NOT RUN.
- **히트에도 적용 (같은 날, 개발자 "히트에도 적용")**: `FX_Hit_UE_PSHit1_Test01`의 `sparks001`에 같은 수명·속도(1.5~8)·크기·두 곡선 무작위, 색은 따뜻한 계열(흐린 갈색 ~ 주황 ~ 금 ~ 흰)로 패링과 구분, 원뿔(위 50°)은 원본 유지, 2차 폭발 0.04초. `sparks_hero` 추가(폭 3~4.5cm·길이 40~70cm, 5.5~10 m/s, 흰·금).
- **파티클 수 65% (같은 날, 개발자 "한 65퍼센트만")**: 버스트 개수 ×0.65(반올림, 최소 1). 히트 sparks001 15~20 → 10~13, 2차 6~10 → 4~6, hero 2~4 → 1~3 / 패링 sparks001 30~40 → 20~26, 2차 8~14 → 5~9, hero 3~5 → 2~3, Embers 6~10 → 4~6, 2차 3~6 → 2~4. 피(vfx-help 파일)는 제외.

## 6-20. 볼륨 글로우 이미터 + 피 방향 통일 (2026-11-20)
- 개발자 요청: "볼륨감 주는 원형 그라데이션 이미터 하나만 더 추가 … 블룸을 주던지", "피는 방향성 맞춰줘".
- `VolumeGlow` 자식 이미터를 히트·패링 프리팹에 1개씩 추가: 입자 1개, 수명 0.3초, 크기 히트 1.8m(따뜻한 주황 (1, 0.55, 0.3)) / 패링 2.2m(차가운 청백 (0.7, 0.82, 1)), 크기 곡선 0.6 → 1(0.3) → 1.15, 알파 0 → 0.7(0.08) → 0.35(0.4) → 0(1), sortingOrder 9(섬광 아래).
- 재질 `Materials/M_FX_Test_UEVolume_BlurMiddle.mat` (URP Particles/Unlit 가산, `M_FX_Test_Glow` 복사). 텍스처 `Textures/T_FX_Test_VolumeGradient.png`(256², 흰색 + 알파 원형 그라데이션, 절차 생성): 가운데 진한 core `(1−d)^2.4 × 0.55` + 넓은 body `(1−d)^1.1 × 0.45`, 바깥 15% smoothstep으로 0. 반경별 알파 0.99 / 0.66(20%) / 0.42(40%) / 0.22(60%) / 0.09(80%) / 0(끝).
  - 처음엔 언리얼 `Bloom_B_Blur_Middle`(HDR EXR)을 톤 압축 PNG로 썼으나 가운데 1픽셀만 남고 반경 50%에서 이미 0 → 렌더에서 안 보임. 절차 그라데이션으로 교체(언리얼 텍스처 PNG는 `Textures/UE/Bloom/`에 남아 있음, 미사용).
- 피 방향: 히트 안의 `FX_Blood_UE_SlashMed_Test01` 회전 (342, 0, 0) → (0, 0, 0). 언리얼 레벨 배치의 "위로 18°"를 따라 Med만 위로 들려 High와 줄기 방향이 갈라졌음. 이제 두 피가 같은 방향(히트 프리팹 앞쪽)으로 뿜어짐. 배율 1.6375는 유지.
- 측정 (미리보기 씬, 960×540, 같은 카메라·조명·시드 777, 후처리 Bloom 1/threshold 1 + ACES 임시 볼륨, 흰 픽셀 = 회색 95% 이상 비율 %):

| 프레임 | 히트 흰 픽셀 전 → 후 | 히트 평균 밝기 전 → 후 | 패링 흰 픽셀 전 → 후 | 패링 평균 밝기 전 → 후 |
|---|---|---|---|---|
| f007 (0.03초) | 0.162 → 0.182 | 15.67 → 16.18 | 0.186 → 0.178 | 12.76 → 14.79 |
| f009 (0.10초) | 0.135 → 0.145 | 15.29 → 15.83 | 0.107 → 0.104 | 12.88 → 14.92 |
| f012 (0.20초) | 0.004 → 0.006 | 13.91 → 14.17 | 0.009 → 0.007 | 11.72 → 13.18 |
| f016 (0.33초) | 0 → 0 | 13.41 → 13.26 | 0.003 → 0.001 | 11.13 → 11.12 |

  - 볼륨은 늘고(평균 밝기 +0.5 / +2.0) 눈부신 흰 영역은 거의 그대로(±0.02%p) — "눈뽕" 재발 없음. 0.33초 뒤엔 사라져 이전과 같음.
- 검증: 콘솔 Error 0, 미리보기 씬 영상·전후 비교 이미지. 게임 월드 Play NOT RUN.

## 6-21. 히트 플레어 bloom 교체 + 피 방향 바로잡기 + 미스트 볼륨화 (2026-11-20)
- 개발자 요청: "히트의 flare도 bloom 텍스쳐로 교체", "피는 (그림의 화살표처럼 히트 지점에서 위·앞 부채꼴로) 퍼져야 하는데 완전 다른 방향", "피 미스트는 농도가 짙어서 방해 — 히트의 볼륨 같은 역할".
- **플레어 → bloom**: 언리얼 bloom EXR을 로그 톤 압축(`log(1+2000u)/log(2001)`, 512², 회색 PNG)으로 바꿔 새 텍스처·새 재질(기존 재질은 남겨 둠, 되돌리기 쉬움).

| 이미터 | 이전 텍스처 | 새 텍스처 (`Textures/UE/Bloom/`) | 새 재질 |
|---|---|---|---|
| 루트 FlareHit004 | T_flare03_Gray | Bloom_B_Blossom_04_LOG | M_FX_Test_UEHit_FH004_bloomBlossom04 |
| FlareHit006 | T_Flare_03 | Bloom_B_Blossom_02_LOG | M_FX_Test_UEHit_FH006_bloomBlossom02 |
| Fountain001 | T_flare08 | Bloom_B_Blossom_03_LOG | M_FX_Test_UEHit_F001_bloomBlossom03 |

  (FlareHit007은 원래 Bloom_B_Beam_N2_B, FlareHit005 충격파는 그대로.) 이전 `*_TM.png`(`u·30/(1+u·30)`)는 가운데만 남아 점이 되는 문제가 있어 로그 압축으로 바꿈.
- **피가 엉뚱한 방향으로 나온 원인** (테스트 텍스처로 확인): Unity 늘인 빌보드(Stretched Billboard)는 ① 사각형이 입자 위치에서 **뒤쪽으로** 늘어나고 ② 텍스처 U=0이 진행 방향(머리), U=1이 꼬리다. 언리얼 Velocity Aligned는 입자 중심 기준이고 축도 달라, 그대로 옮긴 `_Rotation` 값으로는 물줄기가 옆으로 눕거나 끝(갈래)이 뒤를 향했고 몸통이 히트 지점 뒤에 그려졌다.
  - 재질 `_Rotation` = 0.25 − 원본값 (Unity 셰이더 UV는 V가 위로 → 회전 방향 반대 + 축 차이 0.25): `M_FX_UE_BloodDirection_11` −0.25 → 0.5, `_08` 0 → 0.25, `_10` −0.3 → 0.55, `_07` 0 → 0.25, `M_FX_UE_BloodSplash_06` 0 → 0.25. 결과: 굵은 뿌리는 히트 지점, 갈래는 앞쪽.
  - 렌더러 pivot: DirectionalBurst·DirectionalBurst001 (0, 0.5, 0) = 입자 위치에서 앞으로 펼쳐짐, Drip (0, 0.25, 0) = 입자 중심.
  - 방향(모양 원뿔, 프리팹 앞 = 공격자 정면 기준 위로): DirectionalBurst 위 38° ±15°, DirectionalBurst001 위 30° ±18°, Spots 위 35° ±25°, Drip 위 12° ±8° (이전 위 0~12°). 중력은 그대로라 포물선으로 떨어짐.
- **미스트(Smoke) → 볼륨**: 늘인 빌보드 → 일반 빌보드(히트 지점에 둥글게), 크기 High 0.9~1.3m / Med 0.6~0.85m(×1.64 배율), 무작위 회전, 속도 0.2~0.45 m/s(위 30°), 3개 → 2개, 알파 0.75 유지 → 0 → 0.32(0.1) → 0.16(0.45) → 0, 크기 곡선 0.7 → 1(0.3) → 1.25.
- 수정 파일: 피 프리팹 2개(`FX_Blood_UE_SlashHigh/Med_Test01`, 히트 안 중첩 인스턴스 덮어쓰기 0건 확인 → 그대로 반영), 피 재질 5개, 히트 프리팹 렌더러 3개, 새 텍스처 3·재질 3. 모두 `_Test` 안.
- 측정 (미리보기 씬, 960×540, 시드 777, 같은 카메라·후처리, 전 = 6-20 상태):

| 프레임 | 흰 픽셀 % 전 → 후 | 평균 밝기 전 → 후 |
|---|---|---|
| f007 (0.03초) | 0.182 → 0.173 | 16.18 → 17.13 |
| f009 (0.10초) | 0.145 → 0.094 | 15.83 → 17.17 |
| f012 (0.20초) | 0.006 → 0.002 | 14.17 → 15.64 |
| f016 (0.33초) | 0 → 0 | 13.26 → 14.50 |

  - bloom 플레어가 넓게 퍼져 평균 밝기는 오르고 눈부신 흰 영역은 줄었다(f009 −35%).
- 검증: 콘솔 Error 0, 피만 따로 옆에서 본 렌더(0.05/0.12/0.25/0.45초)로 방향 확인, 히트 영상. 게임 월드 Play NOT RUN.

## 6-22. 최종안만 남기고 미사용 에셋 백업 (2026-11-20)
- 개발자 지시 "테스트 한거는 없애고 최종적인건 뭔지 추려봐" → "백업으로 옮겨줘".
- 최종안 3종(테스트 데이터에 실제 연결된 것):

| 용도 | 프리팹 | 연결 |
|---|---|---|
| 검 트레일 | `FX_Trail_Slash_01` (노란 검기, 옛 `FX_Trail_UE_SlashWater_Test01`) | `DA_VfxTestProfile.TrailPrefab` |
| 히트 | `FX_Hit_Slash_01` (옛 `FX_Hit_UE_PSHit1_Test01`, + 중첩 `FX_Blood_SlashHigh_01`·`FX_Blood_SlashMed_01`, `FX_HitLight_01`) | `DA_PlayerFeedbackCues_VFXTest` AttackHit |
| 패링 | `FX_Parry_01` (옛 `FX_Parry_UE_Test01`, + `FX_HitLight_01`) | `DA_PlayerFeedbackCues_VFXTest` ParrySuccess |

- [2026-11-20 변경] 이름 규칙 정리 (개발자 지시 "vfx 이름 맞춰줘야할듯", `Assets/Art/README.md` §2): 프리팹 6·재질 22·텍스처 30개를 `AssetDatabase.RenameAsset`으로 변경(GUID 유지). `UE`·`Test` 표기 제거, 프리팹 `FX_<용도>_<이름>_NN`, 재질 `M_FX_<용도>_<부위>_NN`, 텍스처 `T_FX_<이름>_NN_<접미어>`(`_O` 단일 채널 모양·마스크, `_N` 노멀, `_E` 가산 발광, `_BC` 색). 노이즈 2장(`T_FX_Noise_02/03`)은 규칙 표에 맞는 접미어가 없어 접미어 없음. `Textures/UE/{Blood,Bloom,Hit,Trail}` → `Textures/{Blood,Bloom,Hit,Trail}`. 히트 프리팹 안 중첩 피 인스턴스 이름도 새 이름으로. 검증: 끊긴 GUID 0, 누락 스크립트 0, 프로필·큐 데이터 연결 정상, 콘솔 Error 0. 옛→새 전체 목록: `D:\Work\Unity\_backup_ProjectEXO_VFXTest_Unused_2026-11-20\RENAME_MAP.txt` (위 §4·§6-x의 옛 이름은 기록으로 남김).

- 판정: `AssetDatabase.GetDependencies`(재귀)로 위 3종·테스트 데이터 2개·스크립트 3개가 쓰는 파일만 남김. 133개 → 68개(58MB → 35MB).
- 옮긴 것 65개(+.meta, 약 23MB): 1차 시안 프리팹 5, `LV_VFX_CombatPreview.unity`, 재질 37(1차·은빛/얼음 TrailMask·교체된 UEHit/UEParry 중간본), `SH_FX_ParticleDissolve`, 텍스처 21(1차 `T_FX_Test_*`, 미사용 언리얼 원본).
- 위치: `D:\Work\Unity\_backup_ProjectEXO_VFXTest_Unused_2026-11-20\` (원래 경로 구조 그대로, 목록 `MOVED_FILES.txt`). 되살리려면 같은 경로로 .meta와 함께 복사(GUID 유지).
- 검증: Refresh 후 남은 프리팹·재질·데이터의 끊긴 GUID 0, 누락 스크립트 0, 프로필 TrailPrefab 연결 정상, 콘솔 Error 0. `Fountain_Light`(히트·패링)의 빈 재질 슬롯 1개는 렌더러가 꺼진 기존 상태(끊긴 GUID 아님). 게임 월드 Play NOT RUN.

## 6-23. `_Test` 폴더 해체 → 아트 폴더로 정리 (2026-11-20)
- 개발자 결정(질문 답변 세션 경유): "_Test 폴더를 없애고 이펙트를 아트 폴더로". 개발팀이 테스트 폴더를 번거로워해 정식 아트 위치에 두고, 개발자가 에셋을 직접 다듬는다. **전투 연결은 하지 않음**(개발 담당) — `DA_PlayerFeedbackCues`·`PF_Weapon_*` 등 공용 데이터·프리팹 무수정.
- 이동(`AssetDatabase.MoveAsset`, 14건 모두 GUID 전후 동일 확인):

| 대상 | 새 위치 |
|---|---|
| 프리팹 6 (`FX_Hit_Slash_01`, `FX_Parry_01`, `FX_Trail_Slash_01`, `FX_Blood_SlashHigh_01`, `FX_Blood_SlashMed_01`, `FX_HitLight_01`) | `Assets/Art/VFX/Combat/` |
| `Materials/` 폴더(재질 22) | `Assets/Art/VFX/Combat/Materials/` |
| `Textures/` 폴더(`Blood`·`Bloom`·`Hit`·`Trail`) | `Assets/Art/VFX/Combat/Textures/` |
| 낱개 텍스처 `T_FX_TrailEdge_01_O`, `T_FX_VolumeGradient_01_O` | 각각 `Textures/Trail/`, `Textures/Hit/` |
| 셰이더 3 (`SH_FX_BloodSmoke`, `SH_FX_LiquidBlood`, `SH_FX_TrailMask`) | `Assets/Art/Shaders/FX/` (요청은 `Shaders/VFX/`였으나 같은 `SH_FX_*` 셰이더가 이미 있는 기존 `FX` 폴더를 씀 — 새 폴더 안 만듦) |
| `WeaponTrailEmitter.cs` (GUID `f4e76aa3…`, `FX_Trail_Slash_01`이 사용) | `Assets/Scripts/Gameplay/Feedback/` (원래 자리, 어셈블리 ProjectEXO.Gameplay). 네임스페이스 `ProjectEXO.VfxTest` → `ProjectEXO.Gameplay` |

- 삭제(개발자 승인 "휴지통으로 삭제", Windows 휴지통에서 복구 가능): `Editor/VfxTestInjector.cs`, `Editor/VfxTestProfile.cs`, `Data/DA_VfxTestProfile.asset`, `Data/DA_PlayerFeedbackCues_VFXTest.asset`, 빈 `_Test` 폴더. → 메뉴 "ProjectEXO/VFX Test/Play 때 테스트 이펙트 주입"은 없어졌다. 게임에서 보려면 개발 쪽에서 큐 데이터·무기 프리팹에 연결해야 한다(§5).
- 히트 프리팹 안의 피 중첩(`FX_Blood_SlashHigh_01`·`FX_Blood_SlashMed_01`)은 그대로 둠. 피를 따로 재생할지(적 피격 큐 / 적중 큐)는 미결.
- 검증: 이동 전후 같은 검사 — 프리팹·재질 28개의 끊긴 참조 0 → 0, 누락 스크립트 0 → 0, 셰이더 오류 재질 0 → 0. 트레일 프리팹의 `WeaponTrailEmitter`가 ProjectEXO.Gameplay 어셈블리로 풀림. 콘솔 Error 0. 게임 월드 Play NOT RUN.

## 6-24. 피를 히트에서 분리 (2026-11-20)
- 개발자 지시 "피는 따로 분리해줘". 재생 시점 연결은 개발 담당(§6-23)이라 프리팹만 나눔.
- 새 프리팹 `Assets/Art/VFX/Combat/FX_Blood_Slash_01.prefab`: 루트 = 빈 ParticleSystem(방출·모양·렌더러 끔, `Play(true)`로 자식을 함께 재생하기 위한 묶음) + 중첩 `FX_Blood_SlashHigh_01`(배율 1) + `FX_Blood_SlashMed_01`(배율 1.6375). 위치·회전·배율은 히트 안에 있던 값 그대로라, 히트와 같은 위치·방향으로 띄우면 이전과 같은 모양.
- `FX_Hit_Slash_01`에서 중첩 피 2개 제거(GUID 유지, ParticleSystem 21 → 9). 중첩 인스턴스에 덮어쓴 값은 0건이라 잃은 설정 없음.
- 방향: 피 부채꼴은 루트의 +Z(앞)·+Y(위) 기준. 지금 값은 공격자 정면 기준으로 맞춘 것이므로 적 피격 큐(적의 정면 기준)에 붙이면 루트를 180° 돌려야 적 등 뒤로 뿜는다.
- 권장 수명(풀 반환 `VfxLifetime`): 약 2초 (시뮬레이션 입자 수 0.05초 415 / 1초 255 / 2초 0).
- 검증: Combat 프리팹 7개 끊긴 참조 0·누락 스크립트 0, 피·히트 각각 단독 재생 확인(위 입자 수, 히트 0.05초 20 / 1초 0), 콘솔 Error 0, 열린 씬 변경 없음. 화면 렌더·게임 월드 Play NOT RUN.

## 6-25. 피를 `VFX/Blood/`로 분리 (2026-11-20)
- 개발자 지시 "피는 폴더를 나누는게 낫지 않나?" → "아예 컴뱃 밖으로 빼도 괜찮을듯".
- 먼저 의존성 확인: 피 프리팹 3개가 쓰는 재질 9·텍스처 18은 히트·패링·검기와 공유 0건.
- 이동(`AssetDatabase.MoveAsset`, 12건 GUID 전후 동일): `FX_Blood_Slash_01`·`FX_Blood_SlashHigh_01`·`FX_Blood_SlashMed_01` → `Assets/Art/VFX/Blood/`, `M_FX_Blood_*` 9개 → `VFX/Blood/Materials/`, `Combat/Textures/Blood/` → `VFX/Blood/Textures/`. 피 셰이더 2개는 셰이더 공용 위치 `Assets/Art/Shaders/FX/`에 그대로.
- `Assets/Art/README.md` VFX 트리·변경 기록에 `Blood/` 추가.
- 검증: Combat·Blood 프리팹·재질 29개 끊긴 참조 0·누락 스크립트 0·셰이더 오류 0, 피 의존성 중 Combat 경로 0, 콘솔 Error 0. 게임 월드 Play NOT RUN.

## 6-26. 게임 연결 (2026-11-20, 개발 담당, DEC-082)
- `DA_PlayerFeedbackCues`: `AttackHit`·`HeavyHit` → `FX_Hit_Slash_01`(0.7초), `ParrySuccess` → `FX_Parry_01`(1.0초). 가드·가드 브레이크·화살 적중은 `PF_FX_HitSpark` 그대로.
- `PF_Weapon_DualBlade`·`_OffHand`에 `FX_Trail_Slash_01` 중첩: 칼날 중점, Y = 칼날 방향, 왼손은 몸통 트레일 끔(칼끝 선만). 코드 변경 없음.
- 검증: `WeaponTrailTests.BladeWeaponPrefabs_HaveTrailBetweenBladeMarkers` 추가, EditMode 618/618 PASS, 바뀐 에셋 Null 참조 0, 콘솔 Error 0. 게임 화면 Play·2인 NOT RUN.

## 7. 미해결
- 레퍼런스의 얼음 스킬 전용 요소(바닥 얼음 가시, 반구 충격파, 색수차)는 범위 밖
- 화면 블룸 세기에 따라 섬광 크기 재조정 필요 (미리보기는 후처리 없음)
- 검기는 소유자에게만 보임(판정 창이 소유자에서만 열림) — 2인 표시는 미결
- 피(`FX_Blood_Slash_01`, §6-24)를 어느 큐로 재생할지(적 피격 `EEnemyCue.Hit` / 적중 `AttackHit`와 함께)는 개발 쪽 결정

## 변경 이력
- 2026-11-19 (1차): 레퍼런스 없이 기본안 3종
- 2026-11-19 (2차): 레퍼런스 영상 반영 — 궤적을 칼날 면 정렬 붓질 스미어로, 히트에 피 추가, 패링을 섬광+플레어로, 얼음 궤적·얼음 히트 추가
- 2026-11-20: 최종안 3종(UE 검기·PS_Hit1 히트·UE 패링)만 남기고 미사용 65개를 프로젝트 밖 백업으로 이동 (§6-22)
- 2026-11-20: 남은 프리팹·재질·텍스처 58개 이름을 아트 이름 규칙에 맞춤 (`FX_Trail_Slash_01`·`FX_Hit_Slash_01`·`FX_Parry_01` 등, GUID 유지, §6-22)
- 2026-11-20: `_Test` 폴더 해체 — 이펙트는 `Assets/Art/VFX/Combat/`, 셰이더는 `Assets/Art/Shaders/FX/`, `WeaponTrailEmitter`는 `Assets/Scripts/Gameplay/Feedback/`로(GUID 유지), 테스트 주입 도구·데이터 삭제 (§6-23)
- 2026-11-20: 피를 히트에서 분리해 `FX_Blood_Slash_01`로 (§6-24)

## 2026-11-21 변경 — 공격 동작 전체 트레일 (개발자 지시 "중간에 끊기는 느낌, 애니메이션 동안 전부, 끝나도 자기 소멸시간까지")
- `WeaponTrailEmitter`: 켜짐 조건 = 판정 창 **또는** 상위 `PlayerCombatController.bIsAttacking`(약·강·회피공격 상태 전체). 콤보 사이에도 끊기지 않고 이어진다. 상위에 전투 컨트롤러가 없으면(적 무기 등) 판정 창만.
- 켜질 때·방향 뒤집기 때의 `TrailRenderer.Clear()` 제거 — 사라지는 중인 이전 궤적을 지우지 않고 트레일 `time`(0.18/0.12초) 동안 자연 소멸.
- 위험: 콤보 중 방향 뒤집기(Y 180°)와 직전 궤적이 이어지는 부분이 꺾여 보일 수 있다, 0.18초 안에 다시 켜지면 이전 끝점과 직선으로 이어질 수 있다 — 눈으로 확인 필요. 원격 피어는 여전히 안 보임(소유자 상태).
- 검증: 컴파일 Error 0, EditMode 618/618 PASS. Play NOT RUN.

## 2026-11-21 변경 — 일반 적중 이펙트 축소 (개발자 지시 "칼 휘두르는데 광휘가 나와 이상, 은은하게 반짝여도 됨")
- 새 프리팹 변형 `Assets/Art/VFX/Combat/FX_Hit_Slash_Light_01.prefab` (원본 `FX_Hit_Slash_01` 변형, 원본은 그대로): 모든 파티클의 Lights 모듈 끔(점광원 `FX_HitLight_01` 안 나옴), `VolumeGlow`·`FlareHit007`·`Fountain001` 끔, `FX_Hit_Slash_01`·`FlareHit005`·`FlareHit006`·`Fountain_Light` 시작 크기 ×0.35, 불꽃(`sparks001`·`sparks_hero`) 유지.
- `DA_PlayerFeedbackCues` AttackHit(4) → 변형, HeavyHit(14)은 원본 유지.
- 검증: 참조 로드 확인(AttackHit=FX_Hit_Slash_Light_01), 콘솔 Error 0, EditMode 618/618 PASS. 화면 확인 NOT RUN.

## 2026-11-22 변경 — 검기 빌보드 정렬 (개발자 지시 "2연격에서 각도 때문에 잘 안 보임, 빌보드로")
- `FX_Trail_Slash_01`의 TrailRenderer 2개(본체·Edge) `alignment` TransformZ(1) → View(0). 리본이 칼날 면 대신 카메라를 향한다. 폭 0.66·위치·코드 변경 없음. 무기 프리팹 쪽 덮어쓰기 없음 → `PF_Weapon_DualBlade`·`_OffHand`에 그대로 적용.
- 영향: `WeaponTrailEmitter`의 방향 뒤집기(Y 180°)는 View 정렬에선 효과 없음(남겨 둠, 해 없음). 리본 폭 방향은 화면상 이동 방향의 수직.
- 위험: 칼끝 밝은 테두리(마스크 V=1)가 휘두르는 방향에 따라 화면 위/아래로 바뀌어 좌우 교대 콤보에서 손잡이 쪽에 보일 수 있다 — 눈으로 확인 필요, 문제면 방향별 V 뒤집기 코드를 별도 상의.
- 검증: 콘솔 Error 0, EditMode 635/635 PASS. Play·화면 확인 NOT RUN.

## 2026-11-22 변경 — 동작별 트레일 구간 (개발자 지시 "3번째 콤보 시작·끝에 손 주위에서 원 그리며 도는 것 없애줘")
- 원인: 트레일이 공격 상태 전체에서 켜져 3타 클립의 칼 돌리기(준비·마무리)까지 그림. 판정 창 시간은 1~3타 공통값이라 타별로 자를 수 없음.
- `FActionAnimation.TrailStart`·`TrailEnd`(0~1, 동작 시간 비율 = `ActionSpeed`로 맞춘 클립 위치) 추가. `WeaponTrailEmitter`는 상위 `PlayerCombatController`가 있으면 `bIsAttacking && 구간 안`일 때만 켠다(세트·항목이 없으면 전체). 전투 컨트롤러가 없으면 기존처럼 판정 창만.
- `PlayerCombatController.CurrentActionAnim`·`ActionProgress`(읽기 전용) 추가.
- 값: `DA_AnimSet_DualBlade` Attack3 = 0.15~0.5, 나머지·`DA_AnimSet_Bow`는 0~1. 3타 클립(`A_Hero_DualBlade_Combo_01_3`, 1.7초) 오른손 샘플링: 0~0.10 손목 회전(시작 돌리기), 0.20~0.33 준비, 0.33~0.40 본 휘두름, 0.72~0.95 손목 회전(마무리 돌리기). 판정 창(진행 0.16~0.37)을 포함.
- 검증: `AnimationSetDataTests.AnimationSets_EachEntry_ClipMatchesControllerState`에 구간 범위 검사 추가, 콘솔 Error 0, EditMode 635/635 PASS. Play·화면 확인 NOT RUN.

## 2026-11-22 변경 — 화살 트레일 (개발자 지시 "활 쏘면 화살에도 트레일, 검보다 강조 덜하고 연하게 약하게", 계획 승인 "계획대로 진행")
- **플레이어 화살만**: 새 프리팹 변형 `Assets/Prefabs/Weapons/PF_Projectile_Arrow_Player.prefab`(원본 `PF_Projectile_Arrow`의 Variant)에 트레일 2줄을 붙이고, `PF_Weapon_Bow_Archer`의 `RangedWeaponDefinition.ProjectilePrefab`만 이 변형으로 바꿨다. 훈련 보스(`DA_Enemy_TrainingBoss`)는 원본 화살을 그대로 쓴다 — 적 화살에 붙이려면 플레이어와 구분되는 색을 권장.
- 상대 화면의 화살(`SpawnCosmeticProjectile`)도 같은 프리팹이라 2인에서도 보인다.
- 트레일 (화살 꼬리 z −0.78, 머티리얼은 검 칼끝 선 `M_FX_Trail_Edge_01`(가산) 공유 — 새 머티리얼 없음, 뷰 정렬):

  | 줄 | 폭 (끝 0) | 시간 | 색·알파 |
  |---|---|---|---|
  | `Trail_Core` | 0.06 (처음 0.04) | 0.15초 | 연한 금색 (1, 0.92, 0.7), 0.7 → 0.28(40%) → 0 (처음 0.45 → 0.18) |
  | `Trail_Halo` | 0.12 | 0.10초 | (1, 0.85, 0.55), 0.12 → 0.05 → 0 |
  | 참고: 검기 본체 | 0.66 | 0.18초 | HDR 노랑 ×1.6, 테두리 ×10 |

- 코드 `Assets/Scripts/Gameplay/Combat/Projectile.cs`: 직렬화 배열 `Trails`. `Launch`에서 위치를 옮긴 뒤 `Clear()`(생성 위치 → 발사 위치로 선이 그어지는 것 방지), 적에 맞아 화살이 지워질 때(`Finish`) 트레일을 떼어 `time`만큼 뒤에 지워 꼬리가 자연스럽게 사라지게, 벽에 꽂힐 때는 `emitting`만 끈다. 수치는 모두 프리팹.
- 검증: 컴파일 Error 0, EditMode 690/690 PASS (`WeaponTrailTests.PlayerBowArrow_HasRegisteredTrailsWeakerThanSword` 추가 — 자식 트레일이 모두 `Trails`에 등록, 머티리얼 있음, 검기보다 가늘고 짧음). 편집 모드 렌더(점 주입, 검기와 나란히)에서 가는 연금색 선으로 검기보다 확연히 약함 확인. Play는 아래 1인 확인.
- Play 체크리스트: ① 활 장착 → 당겨 쏘기 → 꼬리에 가는 금빛 선이 따라오는지 ② 적에 맞는 순간 꼬리가 툭 끊기지 않고 0.15초 안에 사라지는지 ③ 벽에 꽂힌 뒤 선이 남지 않는지 ④ 발사 순간 캐릭터 발밑 등 엉뚱한 곳에서 선이 그어지지 않는지 ⑤ 2인 상대 화면에서도 같은지.
- **1인 Play (2026-11-22, 개발자 지시 "AI가 실행" 1회, `LV_DEV_Gyeongbokgung`)**: 호스트 플레이어를 훈련 보스 12m 앞에 두고 입력 주입(`CombatController.Tick`)으로 활 장착 → 0.8초 당김 → 발사 2회(보스 조준 1, 오른쪽 55° 빈 곳 1). 콘솔 Error 0, 종료 후 씬 3개 더티 없음.

  | 항목 | 관찰 | 판정 |
  |---|---|---|
  | 프리팹 | 생성된 화살 `PF_Projectile_Arrow_Player(Clone)`, 트레일 2줄 `emitting` 켜짐 | PASS |
  | 엉뚱한 선 없음 | 0.12초 뒤 트레일 첫 점이 발사 지점 근처(z −3.6, 플레이어 z −4) — 월드 원점에서 그어진 선 없음 | PASS |
  | 적중 | 0.18초 뒤 적중(보스 HP 300 → 201), 화살 삭제와 동시에 트레일 2줄이 떨어져 남음 → 번짐 0.1초·심 0.14초 뒤 사라짐 | PASS |
  | 빈 곳 발사 | 1초 뒤 캡처에 남은 선 없음, 화살은 약 3초 뒤 사라짐(꽂힘 유지 시간) | PASS (꽂힘·수명 만료 중 어느 쪽인지는 로그로 구분 못 함) |
  | 화면 모습 | 1205px Game 창 캡처에서 가는 연금색 선이 희미하게 보임. 등 뒤 카메라에서 멀어지는 화살은 선이 짧게 겹쳐 거의 안 보이고, 옆으로 지나가는 화살은 보인다 | 요청대로 약함 — 세기는 개발자 판단 |

- 2인 NOT RUN.
- **조정 (같은 날, 개발자 "조금 더 진하게")**: `Trail_Core` 폭 0.04 → 0.06, 알파 0.45 → 0.7(40% 지점 0.18 → 0.28). `Trail_Halo`는 그대로. 프리팹 값만 바꿨고 코드 변경 없음. `WeaponTrailTests` 2개 PASS(검기보다 가늘고 짧음 유지), 편집 모드 비교 렌더에서 선이 이전보다 굵고 밝지만 검기보다는 확연히 약함. 조정 뒤 Play NOT RUN.
