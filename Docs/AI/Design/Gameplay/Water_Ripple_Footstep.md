# 상호작용 물결(파동 시뮬레이션) + 발소리 애님 노티파이 + 물 첨벙

- 상태: implemented (2026-11-10, 2026-11-11 무거운 충격·마른 바닥·테셀레이션 추가). 컴파일 PASS, **EditMode 322/322 PASS**, 실제 연못 마스크·반사·마른 바닥 편집 모드 판독 PASS, **Play NOT RUN**, 사운드 클립 비어 있음
- 계획 승인: 2026-11-10 개발자 (파동 RT, 같은 패스 include, 발소리 애님 이벤트, 물결 네트워크 동기화 없음)

## 1. 목적
물을 밟거나 치면 그 자리에서 물결이 퍼지게 한다(실제 물처럼 세기 비례·거리 감쇠·간섭·벽 반사). 발이 물에 닿는 순간 첨벙 튀고, 발소리는 물에 잠기면 다른 소리로 바꾼다. 보스전 잔해 낙하처럼 **위치·세기만으로 물결을 일으키는 API**를 둔다. 아트가 줄 정식 물 셰이더에 **이 물결을 include 한 줄로 붙인다.**

## 2. 쓰는 법
| 하고 싶은 것 | 방법 |
|---|---|
| 아무 위치에 물결 | `WaterRippleSystem.AddImpulse(월드위치, 세기m, 반경m)` — 세기 = 첫 충격 높이(양수면 아래로 누름). 영역 밖·물 없음이면 false |
| 무거운 충격 (돌·잔해, 얕은 물이면 바닥 노출) | `WaterRippleSystem.AddDisplacement(월드위치, 깊이m, 반경m)` — 충격 순간에 그 자리를 눌러 둔다 (§3.3) |
| 무거운 충격 시험 | Play 중 씬 뷰 중심을 수면 위에 두고 `Tools/EXO/Water/Heavy Impact at Scene View` (수치 `DA_WaterRipple` "시험 버튼") |
| 물 셰이더에 붙이기 (HLSL) | `#include "Assets/Art/Shaders/Water/WaterRipple.hlsl"` 후 `normalWS = ApplyWaterRipple(positionWS, normalWS);`. 마른 바닥: 물 깊이 계산 뒤 `col = lerp(col, 씬컬러 * _WaterRippleDry.y, WaterRippleDryAmount(positionWS, waterDepth));` |
| 물 셰이더에 붙이기 (Shader Graph) | Custom Function 노드(File) → `WaterRipple.hlsl`, 함수 `ApplyWaterRipple` (float 버전 래퍼 `ApplyWaterRipple_float`) |
| 씬에 물 영역 만들기 | 빈 오브젝트에 `WaterRippleSystem` → Data `DA_WaterRipple`, SurfaceRenderer = 수면 메시, SimShader = `SH_WaterRippleSim` |
| 새 캐릭터 발 물결 | 모델(Animator 오브젝트)에 `FootWaterEmitter` + Data `DA_FootWater` (+ 소리·물보라를 원하면 `PlayerFeedbackPlayer`) |
| 새 이동 클립에 발소리 | Project 창에서 애니메이션 FBX들 + 기준 캐릭터 프리팹(`PF_Player`)을 함께 선택 → `Tools/EXO/Bake Footstep Events (Selected Clips)` |
| 수치 조정 | `Assets/Data/Environment/DA_WaterRipple.asset`(속도·감쇠·해상도·노멀 세기), `DA_FootWater.asset`(발바닥 오프셋·진입 속도·세기·반경·베이크 임계) |

## 3. 구조와 데이터 흐름
```
클립 이벤트 Footstep(int) ─┐
매 프레임 발 본 vs 수면 ───┼─ FootWaterEmitter (SK_Mannequin) ─┬─ PlayerFeedbackPlayer.PlayReplicated(Footstep/FootstepWater/WaterSplash/WaterWade)  (전파 없음)
                           │                                    └─ WaterRippleSystem.AddImpulse
아무 코드(잔해 등) ────────┘
WaterRippleSystem (씬당 1개): LateUpdate 고정 스텝(1/60s, 프레임당 ≤3) → Graphics.Blit(SH_WaterRippleSim) RT ping-pong → 전역 _WaterRippleTex/_Rect/_Texel/_NormalStrength
물 셰이더 frag: ApplyWaterRipple(posWS, n) — 4탭 기울기로 노멀을 휜다 (패스·드로우콜 추가 0)
```
- **두 순간을 나눔:** 수면이 바닥보다 높으면 발이 물에 닿는 순간(수면 진입)이 뒤꿈치 착지(발소리)보다 먼저 온다.
  - 진입(위→아래, 속도 ≥ `EntryMinDownSpeed`) = `WaterSplash` + 강한 물결(세기 ∝ 속도).
  - **무거운 착지 (2026-11-10 추가, 점프):** 진입 속도 ≥ `HeavyEntryMinDownSpeed`(4 m/s)면 걸음 수치 대신 `HeavyEntry*`(세기 0.016/m/s, 상한 0.12, 반경 0.3)를 쓴다(`FFootWaterConfig.GetFootEntryImpulse`).
    - 걸음 진입은 0.5~3 m/s, 점프 착지는 약 7.7 m/s다(`PlayerMotor` JumpHeight 1.2, Gravity −25). 상태(점프 중인지)가 아니라 속도로 가르므로 높은 곳에서 떨어진 착지도 같이 커진다.
    - 편집 모드 측정(양발 0.2m 간격 충격, 1초 뒤 단면): 걸음 상한(0.08/0.22) 링 0.055m·도달 2.15m → 무거운 착지(0.12/0.3) 링 0.18m·도달 2.7m(약 3배). 0.19/0.45로 올리면 링 0.47m지만 기울기 7로 노멀이 포화돼 지글거릴 수 있어 기본값에서 뺐다.
    - 조절: `Assets/Data/Environment/DA_FootWater.asset` 인스펙터 "무거운 착지" 묶음. 커지는 정도는 대략 세기 × 반경²에 비례하므로 반경을 조금만 올려도 크게 변한다.
  - 발소리 이벤트 때 발이 잠겨 있으면 `FootstepWater`, 아니면 `Footstep`. 잠겨 있고 직전 `EntryGraceSeconds` 안에 진입이 없었으면(물속 보행) `WaterWade` + 약한 물결.
- **블렌드 트리 (2026-11-10 변경):** `Locomotion` 2D 블렌드의 이웃 클립 착지 위상이 반 주기 어긋난 쌍이 있다(아래 표). 이런 두 클립이 섞이면 A의 왼발과 B의 오른발 이벤트가 거의 동시에 와서 한 걸음이 두 번 울렸다. 그래서 `FootstepGate`가 다음 두 가지로 거른다.
  1. 기본 레이어 현재 상태에서 **비중이 가장 큰 클립**(동률이면 목록 앞쪽)의 이벤트만 받는다. 현재 상태에 없는 클립(전이 중)이나 Animator 밖 이벤트는 주도로 본다.
  2. 발 상관없이 마지막 발소리로부터 `MinStepInterval`(0.12s) 안이면 버린다. 주도 클립이 바뀌는 순간의 겹침을 막는다.

  이전의 `MinClipWeight` 필터와 같은 발 간격은 삭제했다.

  | 슬롯 (왼발 정규화 시각) | 이웃과 위상 |
  |---|---|
  | 앞 .36 ↔ 앞왼45 .88 | **반대** |
  | 앞왼45 .88 ↔ 왼 .28 | **반대** |
  | 앞오른45 .33 ↔ 오른 .85 | **반대** |
  | 뒤 .35 ↔ 뒤오른45 .85 | **반대** |
  | 앞 ↔ 앞오른45, 왼 ↔ 뒤왼45, 오른 ↔ 뒤오른45, 뒤 ↔ 뒤왼45 | 맞음 |
- **네트워크:** 동기화 없음(개발자 결정). 원격 플레이어도 각 피어의 애니메이터가 같은 클립을 재생해 이벤트·본 위치가 생긴다. 피어마다 물결이 조금 달라도 표시 전용.
- **시뮬레이션:** RGHalf 상태 RT(R 현재, G 이전). `h' = (2h − h_prev + kx·Δx + kz·Δz)·감쇠`, `k = (c·dt/dx)²`. 테두리 0 고정(벽 반사). 쿠랑 수 > 0.5면 계수를 잘라 발산을 막고 Error 로그.
  - 충격 모양은 단일 가우시안이 아니라 감쇠 코사인(가운데 골, 반경 간격 출렁임)이다. 분산이 없는 파동 방정식에서도 실제 잔물결처럼 여러 겹 링이 나가게 하려는 것.
- **영역:** 수면 Renderer 경계(XZ 사각·윗면 높이). 테스트 연못 = 102.8×113.2m, 1024² → 텍셀 약 0.10×0.11m.

### 3.1 몸 접촉 (2026-11-10 추가, 구르기)
- 구르기 때 등이 물에 닿아도 물결이 안 나던 문제. 애니메이션 이벤트·위상이 아니라 **접촉 계산**으로 처리한다.
  - `FFootWaterConfig.BodyProbes`: 본 + 반경 구. 기본값은 엉덩이·척추·가슴·머리·양손·양 정강이 + 양발(항적만).
  - 매 프레임 구 아래쪽(본 높이 − 반경)과 수면을 비교한다.
  - 위→아래로 지나면 `WaterSplash` + 물결(진입 수치 × `StrengthScale`).
  - 잠긴 채 수평 속도 ≥ `WakeMinSpeed`로 움직이면 `WakeSpacing`(0.3m)마다 항적 물결.
- PhysX 콜라이더·트리거를 쓰지 않은 이유:
  - 수면이 평면이라 구-평면 판정이 정확하다.
  - 접촉 지점·속도를 바로 얻는다. 트리거는 들어감/나감만 알려 줘서 움직이는 동안의 항적을 만들 수 없다.
  - 본마다 콜라이더와 Rigidbody를 붙이지 않아도 된다.
- 확인: `A_Hero_DualBlade_Roll_Front` 샘플링에서 엉덩이 −0.01, 척추 0.02, 가슴 0.05, 머리 0.04, 왼손 0.03m(바닥 기준 구 아래쪽 최저)까지 내려간다. 모두 수면(바닥 + 0.25m) 아래다.

### 3.2 섬·기단 반사 (2026-11-10 추가)
- 시작 때 `SH_WaterObstacleSlice`로 **수면 높이 단면 마스크**를 그린다.
  - 수면에서 위를 올려다보는 직교 카메라(수면 아래는 near에서 잘림)로 **수면을 뚫은 메시**를 그리고, 덮인 곳을 모두 벽(1)으로 칠한다.
  - 후보: `ObstacleLayers`의 켜진 MeshRenderer 중 영역과 겹치고 **경계가 수면 위아래에 걸친 것**(`min.y < 수면 < max.y`). 수면 위에 떠 있는 다리·정자 바닥·흙 덮개는 물이 아래로 흐르므로 제외. 움직이는 물체(캐릭터·잔해)는 장애물이 아니다.
  - 투영 좌우를 바꿔 마스크 u = +X, v = +Z로 맞췄다(테스트가 z 비대칭 상자로 두 축을 확인).
  - [2026-11-10 변경] 처음엔 앞/뒷면(`SV_IsFrontFace`, "물체 속에서 보이는 윗면의 뒷면 = 벽")으로 판정했으나 버렸다. 원인 조사 결과:
    - RT에 그릴 때 Y 뒤집힘으로 감김이 뒤집혀 판정이 반대로 나왔다(아래를 향한 면이 뒷면으로 판정 — 합성 평면으로 확인).
    - 아트 메시(석축·경회루 기단)는 같은 면이 반대 감김으로 두 장인 **양면 메시**라 앞/뒤 구분 자체가 없다. 실제 연못이 맞아 보였던 건 흙 덮개·정자 바닥 아랫면이 우연히 1로 찍힌 덕이었다.
    - 합성 상자(한 면씩) 테스트가 마스크 0으로 실패한 것이 이 때문이다.
- 시뮬레이션은 벽 쪽 이웃 높이를 자기 높이로 대신한다(기울기 0 = 단단한 벽 반사, 위상 반전 없음). 벽 칸은 0이고, 영역 밖도 벽으로 본다.
- 실제 연못(`LV_ART`)에서 확인한 것 (변경 후):
  - 마스크: 후보 5개(경회루 기단, 섬 동·서 석축, 정자 석축, 바닥). 기단·섬 = 1, 열린 물 = 0, 영역의 19.1%가 벽. 정자 석축은 대부분 연못 남쪽 경계 밖(석축 z 24.3~29.1, 연못 z 25.8~)이라 경계 쪽 기둥 몇 칸만 1.
  - 반사: 섬(서) 남쪽 벽에서 3m 떨어진 곳에 충격 → 2.5초 뒤 충격~벽 사이 에너지 섬 있음 1.23e-2, 없음 7.51e-3 (1.64배). 섬 안쪽 높이 0.
- shortcut: 수면을 뚫은 메시가 열린 물 위로 튀어나온 부분(같은 메시의 처마·가지)도 벽이 된다. 그런 메시가 생기면 `ObstacleLayers`로 장애물 전용 레이어를 분리한다.

### 3.3 무거운 충격 · 마른 바닥 (2026-11-11 추가, 1단계 픽셀 방식)
- 요청: 무거운 돌이 얕은 물에 떨어지면 순간 물이 빠져 바닥이 보여야 한다.
- 개발자 결정: 1단계는 픽셀 방식이다. 수면 메시를 실제로 꺼지게 하는 2단계는 카메라 주변 패치와 테셀레이션을 실측한 뒤 고른다.
- **마른 판정 (`WaterRipple.hlsl` `WaterRippleDryAmount`):**
  - 물 셰이더가 씬 깊이로 구한 수직 물 깊이 + 물결 높이 ≤ 0이면 1이다.
  - 경계는 `DryEdgeWidth`(0.05m)로 섞는다. 눌린 곳(높이 < 0)에서만 켜지므로 평소 물가는 그대로다.
  - 마른 곳은 굴절·반사·달빛 없이 씬 컬러 × `DryGroundBrightness`(0.75, 젖은 바닥)로 그린다.
  - 전역 `_WaterRippleDry`는 `WaterRippleSystem.PublishGlobals`가 매 프레임 넣는다. 그래서 Play 중 DA를 바꾸면 바로 반영된다.
  - 비용(추정, NOT RUN): 물 픽셀당 RT 샘플 1번 추가.
- **눌러 내리기 (`AddDisplacement`):**
  - 충격 반경 부호로 방식을 전달한다(음수 = 눌러 내리기).
  - `SH_WaterRippleSim`이 현재·이전 높이에 같은 가우시안(표준편차 = 반경)을 더한다. 속도 0인 구덩이가 충격 순간에 생긴다.
  - 기존 `AddImpulse`는 새 높이에만 더해 **속도를 주는** 방식이다. 측정 결과는 다음과 같았다.
    - 첫 스텝은 −세기이지만 구덩이가 0.15~0.9초 뒤에 더 깊어진다.
    - 반경이 크면 진폭이 세기의 약 10배로 커진다(0.3/0.5 → 중심 ±2.4m, 0.5/0.8 → ±5m).
    - 그래서 무거운 충격에는 맞지 않는다. 발·점프 물결은 그대로 `AddImpulse`를 쓴다.
- **측정 (열린 물 합성 평면, 마른 기준 깊이 0.25m):**

  | 방식 / 깊이(세기)·반경 | 중심 최저 | 마른 구간 (반경) | 솟음 최대 | 최대 기울기 |
  |---|---|---|---|---|
  | AddImpulse 0.05 / 0.8 | −0.50 (0.85초 뒤) | 0.85~0.95초 (0.44m), 1.75초 다시 | 0.44 | 1.1 |
  | AddDisplacement 0.4 / 0.4 | −0.39 (즉시) | 0.05~0.10초 (0.44m) | 0.28 | 0.6 |
  | AddDisplacement 0.5 / 0.6 | −0.49 | 0.05~0.15초 (0.76m), 1.0~1.1초 (0.31m) | 0.40 | 0.5 |
  | **AddDisplacement 0.6 / 0.8 (시험 기본값)** | −0.59 | 0.05~0.20초 (1.11m), 1.0~1.25초 (0.93m) | 0.51 | 0.5 |
  | AddDisplacement 0.8 / 1.0 | −0.79 | 0.05~0.25초 (1.58m), 1.0~1.35초 (1.45m) | 0.68 | 0.5 |

  - 약 1초 뒤 한 번 더 파이는 것은 가운데로 되돌아온 물이 넘쳐 다시 빠지는 출렁임이다. 감쇠가 0.993/스텝이라 약하게 남는다.
- **연못 깊이 주의 (`LV_ART`):**
  - 보이는 바닥 `Z03_PondBed`는 수면 아래 **1.62m**다.
  - 걷는 콜라이더 `Z03_Pond`는 0.25m다.
  - 실제로 얕은 곳은 물가 턱 `Z03_Ledge`(0.20m, 폭 약 2m)뿐이며, 연못의 9%다.
  - 그래서 연못 가운데에서는 0.6 깊이로 눌러도 바닥이 보이지 않는다. 턱에서는 확인했다(캡처: 서쪽 턱 x −169.8, z 104.8, 충격 0.05초 뒤 반경 약 1m 구멍).
  - 정식 물·아트에서 보이는 바닥을 걷는 깊이에 맞추면 어디서나 동작한다.
- **알려진 부작용 (개발자 확인: 그대로 둠):** 얕은 곳(0.25m)에서 점프 착지 물결(0.12/0.3)의 최저 높이가 −0.51m라서, 착지 약 0.45초 뒤 발 옆 반경 0.2m 바닥이 0.05~0.1초 비친다.
- **조절:**
  - `DA_WaterRipple.asset` "마른 바닥": `DryEdgeWidth`(경계 부드러움), `DryGroundBrightness`(바닥 어둡기)
  - "시험 버튼": `PreviewHeavyImpactDepth`·`Radius`
  - 실제 돌·잔해는 나중에 컴포넌트를 만들 때 자기 DA에 깊이·반경을 둔다.

### 3.4 수면 메시 꺼짐 — 테셀레이션 (2026-11-11 추가, 2단계)
- 개발자 결정: 정식 물 셰이더는 HLSL로 쓰고 테셀레이션으로 간다. 메인 화면 설정에서 켜고 끌 수 있고, 기본은 켬이다.
- **고른 근거 (편집 모드 시제품 실측, RTX 4060 Ti·D3D12·1080p, 수면 그리기만, 60회 묶음 9회 중앙값):**

  | 방식 | 낮은 3인칭 | 높은 3인칭 |
  |---|---|---|
  | 픽셀만 | 0.095 ms | 0.161 ms |
  | 연못 전체 0.25m 격자 (삼각형 37만) | 0.156 | 0.256 |
  | 카메라 앞 30m 패치 (2.9만) | 0.134 | 0.218 |
  | 테셀레이션 4m 격자 (출력 약 4만) | 0.116 | 0.200 |

  - 패치 방식은 Shader Graph에서도 쓸 수 있다는 장점이 있었다. HLSL로 가기로 해서 가장 싼 테셀레이션을 골랐다.
- **구조:**
  - `WaterRippleTessellation.hlsl`(공통, 체크인 대상)에 헐·도메인·변 분할 계수가 들어 있다. 물 셰이더는 매크로 3개(`WATER_TESS_ATTRIBUTES/VARYINGS/VERT`)만 정의하고 include 한다(사용법은 파일 머리 주석).
  - 변 분할: 카메라~변 중점 거리로 목표 간격을 정한다. `TessNearDistance`(15m)까지는 `TessNearSpacing`(0.25m)이고, 이후 `TessFalloffDistance`(40m)에 걸쳐 `TessFarSpacing`(4m)으로 바뀐다. 상한은 64조각이다.
  - 그래서 입력 메시 변 길이가 64 × 0.25 = 16m 이하면 된다. 테스트 연못의 기본 Plane(10m 칸, 대각선 15.3m)을 **메시 교체 없이** 그대로 쓴다(4m 격자보다 오히려 약간 쌌다).
  - 정점: `WaterRippleDisplacement` = 물결 높이 × `DisplacementScale`. 프래그먼트는 내린 양(`rippleOffset`)을 빼서 마른 판정을 한다(물결 높이를 두 번 빼지 않게).
- **켜고 끄기:**
  - 물 셰이더 규약: 테셀레이션 SubShader는 LOD 300(`WaterRippleSystem.TessellationLod`), 픽셀만 SubShader는 LOD 200이다.
  - 끄면 `WaterRippleSystem`이 수면 셰이더의 `Shader.maximumLOD`를 299로 낮춘다. 그러면 테셀레이션 단계 자체가 빠지고 1단계(픽셀만)와 같아진다.
  - 테셀레이션을 지원하지 않는 기기는 `#pragma require tessellation tessHW`로 자동으로 LOD 200이 된다. 설정 토글도 꺼진 채 잠긴다.
  - 설정값: `GameFlowController` → PlayerPrefs `Settings.WaterTessellation`(기본 1) → `WaterRippleSystem.TessellationEnabled`(static). 레벨의 물 영역이 켜질 때(`EnsureResources`)와 값이 바뀔 때 적용한다. `Shutdown`에서 −1로 되돌려 편집 모드까지 남지 않는다.
  - 메인 화면을 거치지 않는 `LV_DEV` 직접 Play에서는 기본값(켬)이다.
- **실제 셰이더 측정 (같은 조건, 기본 Plane):** 끔 0.100/0.169 ms → 켬 0.111/0.182 ms, 수면 그리기당 **+0.011~0.013 ms**.
- **조절:** `DA_WaterRipple.asset` "수면 메시 꺼짐 (테셀레이션)" — `DisplacementScale`, `TessNearSpacing`, `TessFarSpacing`, `TessNearDistance`, `TessFalloffDistance`. Play 중에 바꾸면 바로 반영된다(전역 값을 매 프레임 넣음).

## 4. 파일
| 경로 | 내용 |
|---|---|
| `Assets/Editor/WaterImpactPreviewMenu.cs` | [2026-11-11] 무거운 충격 시험 메뉴 (Play 전용) |
| `Assets/Art/Shaders/Water/WaterRipple.hlsl` | `ApplyWaterRipple`·`SampleWaterRippleHeight`·[2026-11-11] `WaterRippleDryAmount`·`WaterRippleDisplacement` (아트 셰이더용) |
| `Assets/Art/Shaders/Water/WaterRippleTessellation.hlsl` | [2026-11-11] 물 셰이더용 헐·도메인·거리 기반 분할 (§3.4) |
| `Assets/Scripts/Networking/Flow/GameFlowController.cs`, `GameFlowView.cs`, `Assets/Editor/GameFlowSceneBuilder.cs`, `Assets/Scenes/LV_MainMenu.unity` | [2026-11-11] 설정 패널 토글 `WaterTessellationToggle` "물결 수면 입체 표현 (테셀레이션)" |
| `Assets/Art/Shaders/Water/SH_WaterRippleSim.shader` | `Hidden/EXO/WaterRippleSim` 1스텝 + 충격 ≤16 + 벽 반사(`_ObstacleMask`) |
| `Assets/Art/Shaders/Water/SH_WaterObstacleSlice.shader` | `Hidden/EXO/WaterObstacleSlice` 수면 단면 장애물 마스크 |
| `Assets/Tests/EditMode/WaterRippleSystemTests.cs` | 합성 상자로 마스크(축 방향·떠 있는 메시 제외)·반사 GPU 검증 3개 |
| `Assets/Scripts/Gameplay/Environment/WaterRippleSystem.cs` | RT·고정 스텝·충격 큐·전역 파라미터·`AddImpulse`·`TryGetSurfaceHeight`, ProfilerMarker `WaterRippleSystem.Simulate` |
| `Assets/Scripts/Gameplay/Environment/FootWaterEmitter.cs` | 애님 이벤트 `Footstep(AnimationEvent)` + 수면 진입 감지 |
| `Assets/Scripts/Gameplay/Environment/FootContactMath.cs` | 진입 판정·착지 시각(베이크) 순수 함수 |
| `Assets/Scripts/Gameplay/Environment/FootstepGate.cs` | 주도 클립 + 양발 공통 간격 발소리 거르기 (블렌드 위상 불일치 대응) |
| `Assets/Scripts/Combat/Data/WaterRippleData.cs`, `FootWaterData.cs` → `Assets/Data/Environment/DA_WaterRipple.asset`, `DA_FootWater.asset` | 수치 (DEC-027) |
| `Assets/Editor/FootstepEventBaker.cs` | 발소리 이벤트 베이크 메뉴 |
| `Combat/Core/EFeedbackCue.cs` | `Footstep=7, FootstepWater=8, WaterSplash=9, WaterWade=10` |
| `DA_PlayerFeedbackCues.asset` | 위 4개 항목 (사운드 비어 있음) |
| `Assets/VFX/Player/PF_FX_WaterSplash_L/S.prefab` | 물보라 파티클 (`M_FX_Water*`, DEC-201) |
| `PF_Player.prefab`, `PF_Enemy.prefab` | `SK_Mannequin`에 `FootWaterEmitter` (적은 Feedback 없이 물결만. 같은 클립을 써서 수신기가 없으면 이벤트마다 에러) |
| 이동 FBX 18개 `.meta` (`Hero/Models/DualBlade/Locomotion/A_Hero_DualBlade_Run_*`·`RunStrafe_*` 9, `Archer/Locomotion/A_Hero_Archer_Run01`·`8Way_Run_*` 9) | `Footstep` 이벤트 (클립당 왼발 1·오른발 1) |
| `Assets/Tests/EditMode/FootContactMathTests.cs`, `WaterRippleDataTests.cs` | 판정 수학, DA 범위·안정 조건, 큐 항목, 프리팹 연결, Locomotion 클립 양발 이벤트 |
| 연못 연결 ([2026-11-11] 체크인 제외 해제): `LV_ART_Gyeongbokgung`의 `Z03_WaterRipple`, `SH_LV_LakeWater.shader` include·테셀레이션, `Materials/Z03_dst/M_LV_LakeWater.mat` | `Design/Level/Z03_LakeWater.md` |

## 5. 검증
| 항목 | 상태 | 근거 |
|---|---|---|
| 컴파일·셰이더 | PASS | 콘솔 Error 0, `ShaderUtil` 에러 없음 (sim·lake) |
| EditMode | PASS 322/322 | 신규 `FootContactMathTests` 6, `WaterRippleDataTests` 8(무거운 착지·마른 바닥·테셀레이션 범위 포함), `FootstepGateTests` 6, `WaterRippleSystemTests` 4(눌러 내리기 포함), `GameFlowSceneDataTests` 메인 메뉴 토글 연결 포함 |
| 테셀레이션 화면 (편집 모드) | PASS | 물가 턱 충격 0.4초 뒤 낮은 시점: 켬 = 되튀어 오른 물이 실제로 솟아 윤곽이 보임, 끔(maximumLOD 299) = 평평한 수면(1단계와 같음). 끈 직후 첫 렌더 한 번은 수면이 빠졌다가 다음 렌더부터 정상(편집기 변형 첫 사용으로 보임, Play NOT RUN) |
| 설정 토글 Play (메인 화면 → 끄기/켜기 → 게임 진입) | NOT RUN | 진입 전 질문 |
| 마른 바닥 화면 (편집 모드) | PASS | 테스트 연못 턱에서 `AddDisplacement` 0.6/0.8 → 0.05초 뒤 반경 약 1m가 마른 바닥으로 그려짐 (진단: 밝기 0으로 검게 칠해 위치 확인). 기본 밝기 0.75에서는 반사가 사라지고 약간 어두운 원이 보인다. 이 연못은 얕은 물이 거의 투명해 차이가 은은하다 |
| 마른 바닥 Play (시험 버튼) | NOT RUN | 진입 전 질문 |
| 편집 모드 시뮬레이션 | PASS | 충격 2개 → 100스텝: 링 반경 ≈ 속도×시간(1.5 m/s × 1.5s ≈ 2.3m), 두 링 겹친 곳 높이 합(0.0372 > 단일), 여러 겹 동심원, 약한 충격은 작은 링 (캡처) |
| 베이크 | PASS | 18클립 모두 왼발 1·오른발 1 (예: Run_Front L 0.36·R 0.84, 정규화) |
| Play 1인/2인 (걷기·뛰기·점프 착지, 발소리 전환, 상대 발 물결) | **NOT RUN** | 아래 체크리스트 |
| 사운드 청취 | NOT RUN | 클립 없음 |
| 시뮬레이션 GPU 비용 | NOT RUN | Play 중 프로파일러 `WaterRippleSystem.Simulate`·프레임 디버거 Blit 확인 필요 |

**Play 체크리스트 (`LV_DEV_Gyeongbokgung`, 경회루 연못):**
1. 뛰어 들어가기 → 발마다 큰 물보라와 여러 겹 물결이 퍼지는지
2. 연못 안에서 걷기·뛰기 → 진입/물속 보행 물결이 과하지 않은지
3. 점프 착지 → 양발 큰 첨벙
4. 두 플레이어 물결이 겹쳐 간섭하고, 연못 벽에서 되돌아오는지
5. 2인: 상대 캐릭터 발에도 물결·물보라가 생기는지 (각 피어 로컬)
6. 콘솔에 `AnimationEvent 'Footstep' has no receiver` 에러가 없는지

## 6. 미해결·위험
- **사운드 없음:** VARCO 웹 로그인이 없어 `Footstep`·`FootstepWater`·`WaterSplash` 클립이 비어 있다. 클립만 넣으면 동작한다.
- **블렌드 클립 위상 (발소리는 해결, 시각은 남음):** 발소리 중복은 `FootstepGate`로 막았다(EditMode 시뮬레이션: 50:50·60:40·비중 전환에서 주기당 2번, 간격 ≥ 0.12s).
  - 주도 클립이 바뀌는 순간 한 걸음이 빠질 수 있다.
  - **같은 원인으로 대각선 이동 때 다리 동작이 섞여 발이 미끄러지거나 뭉개지는 문제는 그대로다.** 근본 수정은 클립별 FBX 임포트 `Cycle Offset`으로 왼발 착지를 맞추는 것이다(활 오버라이드와 위상 관계가 달라 블렌드 트리 자식 오프셋으로는 하나로 못 맞춘다). 애니메이션 에셋 변경이고 Play 확인이 필요해 별도 결정으로 남긴다.
- **[2026-11-11 해결] 수면 메시 꺼짐 (2단계):** 테셀레이션으로 구현했다(§3.4).
  - 정식 물 셰이더가 Shader Graph로 오면 테셀레이션을 쓸 수 없다(URP Shader Graph 미지원). 그때는 카메라 앞 패치 방식으로 바꿔야 한다.
  - 테셀레이션 비용은 화면 크기와 무관하게 GPU 세대에 따라 다르다. 측정은 RTX 4060 Ti 한 대뿐이다.
- **[2026-11-11] 테스트 연못 보이는 바닥 1.62m vs 걷는 깊이 0.25m:** 마른 바닥은 보이는 바닥 기준이라 연못 가운데에서는 안 보인다. 정식 아트에서 맞출 것.
- **씬당 물 영역 1개** (`shortcut:` 주석, 개발자 확인: 씬에 물 하나라 괜찮음).
- **[2026-11-10 해결] `WaterRippleSystemTests` FAIL:** 원인은 "씬 로드 타이밍"이 아니라 앞/뒷면 판정이었다(§3.2). 판정을 "수면을 뚫은 메시가 덮는 곳"으로 바꿔 3개 PASS. 렌더러를 만든 같은 프레임에도 마스크가 그려진다(편집 모드 확인)는 것도 확인했으므로 시작 지연은 필요 없다. 단, Play 중 씬 로드 직후 마스크는 아직 NOT RUN.
- **FBX `.meta`:** `/hero-asset-swap` 등으로 이동 클립을 바꾸면 베이크를 다시 해야 한다(테스트가 잡는다).
- `PlayerFeedbackPlayer` 보이스가 3개라 빠른 발소리가 다른 큐 소리를 끊을 수 있다(필요하면 `AudioVoices` 증가).
