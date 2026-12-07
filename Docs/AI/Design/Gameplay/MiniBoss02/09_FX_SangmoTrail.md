# 미니보스 2 — 상모 끈 궤적 이펙트

상위 색인: [미니보스 2 — 상모 화랭이](../Enemy_MiniBoss02.md)
상태: implemented (2026-12-07). 끝 궤적 — 개발자 Play 확인. 끈 위로 흐르는 빛 — 컴파일 Error 0, EditMode 1152/1152 PASS (신규 4), 미리보기에서 약하게 보임, Play NOT RUN.

## 목적
상모 공격(P01~P04) 때 끈 끝을 따라 황토빛 궤적을 그려, 끈이 어디를 지나며 언제 맞는지 읽히게 한다.

## 개발자 결정 (2026-12-07)
- 에셋: Unity Asset Store 무료 "Trails VFX - URP"(Vefects)의 `VFX_Trail_Earth`. 색은 바꾸지 않는다 (황토 `#FFBF80` + 갈색 `#9C734A`).
- 켜는 시점: 공격 중(Active)만 (처음엔 끝난 뒤 0.15초 더 그렸으나 "꼬리 줄이기"에서 0초로). 전조·회복에는 켜지 않는다.
- 위치: 보이는 끈 끝(매직클로스 꼬리 끝 `Sangmo_Tail_03`). 판정 끝 `Sangmo_08`이 아니다.

## 구조
| 대상 | 파일 | 역할 |
|---|---|---|
| 데이터 | `Assets/Scripts/Combat/Data/EnemyFeedbackData.cs` `FEnemyChainTrailCue`, `EnemyFeedbackData.ChainTrail` | 트레일 프리팹, 켜는 단계(전조·공격 중·회복), 남는 시간 |
| 구동 | `Assets/Scripts/Gameplay/Feedback/EnemyChainTrail.cs` | 적 루트에 둔다. Awake에 프리팹을 `Tip` 아래 한 번만 만들고, LateUpdate에 `EnemyAttackPlayback`의 단계를 읽어 `TrailRenderer.emitting`을 켜고 끈다 |
| 생성 도구 | `Assets/Editor/SangmoRopeBuilder.cs` `AssignTrailTip` | 끈을 다시 만들면 `Sangmo_Root`가 새로 생기므로, 루트에 `EnemyChainTrail`이 있으면 `Tip`을 새 꼬리 끝으로 다시 채운다 |
| 값 | `Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset` | Prefab = `PF_FX_MB2_SangmoTrail`, Active만 켬, 0.15초 |
| 프리팹 | `Assets/Prefabs/PF_Enemy_MiniBoss02.prefab` | 루트에 `EnemyChainTrail` 추가, Tip = `Sangmo_Tail_03` |

- 켜는 공격: 현재 공격의 `ChainMotion`이 있는 공격만 켠다. 상모를 돌리는 P01~P04만 해당하고, 소고 공격(P05~P07)·물러나기·추적에서는 켜지 않는다. 새 상모 공격도 `ChainMotion`만 넣으면 코드 수정 없이 궤적이 붙는다.
- 네트워크: 공격 단계는 `NetworkEnemy.PlayAttackRpc`로 모든 피어가 같은 시간에 재생하는 신호다. 메시지를 새로 만들지 않았다. 각 피어가 자기 화면에서만 그린다.
- 끈 끝 본이 휴머노이드 본이 아니어서 기존 `FEnemyCueAnchor`(HumanBodyBones 기준)로는 붙일 수 없다. 그래서 별도 컴포넌트를 만들었다. `EnemyFeedbackPlayer.cs`(544줄)에는 덧붙이지 않았다.

## 에셋 (`Assets/VFX/Enemy/SangmoTrail/`)
| 파일 | 출처 | 비고 |
|---|---|---|
| `PF_FX_MB2_SangmoTrail.prefab` | `VFX_Trail_Earth.prefab` 복제 | AudioSource 삭제, 아래 임시값 |
| `M_FX_MB2_SangmoTrail_01/02/_Distortion.mat` | 원본 `M_VFX_URP_Trail_Earth_01/02`, `M_VFX_URP_Trail_Distortion_01`을 이동·이름 변경 (GUID 유지) | 값은 원본 그대로 |
| `SH_Vefects_VFX_URP_Trail_New.shader`, `SH_Vefects_VFX_URP_Trail_Distortion.shader` | 원본 이동 | 왜곡 셰이더는 URP Opaque Texture 필요 (`PC_RPAsset` 켜져 있음) |
| `T_VFX_*.tga` 9개 | 원본 이동 | Noise 04·07·08, Trail 01·03, Trail_Mask 02·03, Perlin_Noise 01·01_Normal |

- 라이선스: Unity Asset Store Standard EULA(무료). 상업 사용 가능, 크레딧 표기 의무 없음. 링크: https://assetstore.unity.com/packages/vfx/trails-vfx-urp-242574
- 원본 효과음 `Vefects_SFX_Trail_Earth.wav`는 옮기지 않았다. 적 소리는 큐 시스템으로만 낸다.
- 나머지 팩 `Assets/Vefects/`(50MB)는 삭제하기로 결정 (2026-12-07 개발자). 폴더 밖에서 그 안의 GUID 148개를 참조하는 곳 0건 확인. 체크인 대상이 아니다.

## 임시값 표 (Play에서 보기 좋게 조정)
| 항목 | 값 | 원본 |
|---|---|---|
| `Distortion` 지속·폭 | 0.08초 · 0.5 | 1초 · 1 |
| `Trail 01` 지속·폭 | 0.08초 · 0.5 | 1초 · 1 |
| `Trail 02` 지속·폭 | 0.12초 · 1.0 | 2초 · 2 |
| 정점 간격 `minVertexDistance` | 0.1m | 0.1m |
| 꺼진 뒤 남는 시간 | 0초 | — |
| 그림자·라이트 프로브·반사 프로브 | 모두 끔 | 그림자·라이트 프로브 끔 |

## 비용 (새 기능 측정, 비교 대상 없음)
| 항목 | 값 | 조건·방법 |
|---|---|---|
| 그리는 횟수 | 트레일 3개 → 켜져 있을 때 최대 +3 드로우콜 (머티리얼 3종) | 프리팹 구성으로 계산. 꺼져 있고 점이 다 사라지면 0 |
| 끈 끝 속도 | P01·P02 약 35m/s, P03·P04 약 57m/s | `DA_ChainMotion_MB2_P0x` Angle 곡선의 최대 각속도(450·720°/s) × 끈 4.5m. 추정치 |
| 정점 수 | 60fps에서 최대 약 144개, 144fps에서 약 346개 | 트레일은 한 프레임에 점을 최대 1개 추가하므로 점 수 ≤ fps × 지속시간. (18 + 18 + 36) × 2 정점 |
| GC | 매 프레임 할당 없음 | 인스턴스 1개를 Awake에 만들어 계속 씀 |
| 실제 프레임 시간 | NOT RUN | Play 필요 |

- 위험: 끈 끝이 57m/s일 때 60fps면 점 사이가 약 0.95m 벌어져 궤적이 각져 보일 수 있다. Play에서 보이면 지속 시간 대신 정점 간격·폭을 조정하거나, 꺼진 왜곡 트레일을 빼서 드로우콜을 +2로 줄이는 방안이 있다.

## 검증
- 컴파일 Error 0 (PASS).
- EditMode 1151/1151 PASS. 신규 `Assets/Tests/EditMode/MiniBoss02SangmoTrailTests.cs`
  - 트레일 프리팹: 충돌체·AudioSource 없음, 트레일 1~3개, 처음엔 꺼짐, 자동 파괴 꺼짐, 지속 ≤ 1초, 그림자 끔, 머티리얼·셰이더 정상.
  - 보스 프리팹: `EnemyChainTrail` 있음, Tip이 자식 없는 끈 끝 본.
  - 연출 데이터: ChainTrail이 트레일 프리팹을 가리키고 켜는 단계가 하나 이상.
- Play NOT RUN.

### Play 체크리스트 (개발자)
1. 1인 호스트로 미니보스 2 전투 → P01~P04에서 끈 끝을 따라 황토빛 궤적이 그려지는지.
2. 전조에는 안 보이고, 끈이 맞는 순간부터 보였다가 공격이 끝나면 곧 사라지는지.
3. P05~P07(소고)·물러나기에서는 궤적이 없는지.
4. 궤적이 너무 넓거나 각져 보이는지 → 위 임시값 조정.
5. 2인 접속 시 클라이언트 화면에도 같은 때에 궤적이 보이는지.
6. 왜곡(일렁임)이 보이는지. 안 보이거나 거슬리면 `Distortion` 자식 삭제를 검토한다.

## 꼬리 줄이기 (2026-12-07, 개발자 "꼬리를 짧게 줄여주셈 … 착시현상마냥 안맞음" → "권장값으로 진행")
- 원인: 끈이 초당 450~720° 도는데 `Trail 02` 꼬리 0.6초가 270~432°를 감아 궤적이 끈과 따로 노는 원판처럼 보였다. 판정이 끝난 뒤 0.15초 더 그려서 맞지 않는 자리에도 궤적이 남았다.
- 변경: `Trail 02` 0.6 → 0.12초, `Trail 01`·`Distortion` 0.3 → 0.08초 (감는 각도 450°/s 기준 54°·36°, 720°/s 기준 86°·58°). `LingerSeconds` 0.15 → 0초.
- 버그 수정: `LingerSeconds` = 0이면 `Now < Now + 0`이 거짓이라 아예 켜지지 않았다. 판정 중인지(`IsWanted`)를 직접 함께 보도록 고침 (`EnemyChainTrail.cs` LateUpdate).
- 정점: 60fps 기준 최대 약 144 → 약 34 (꼬리 점 수 ≤ fps × 지속, (5 + 5 + 7) × 2).
- 위험: 끈 끝이 프레임당 0.6~0.95m 움직여 0.08초 꼬리는 점이 5개 정도라 각져 보일 수 있다. 그러면 폭을 줄이는 쪽으로 맞춘다.
- 결과: 개발자 Play 확인 "오호 지금 좋네요" (2026-12-07). 끈 위로 흐르는 빛의 세기는 따로 판단받지 않았다.

## 끈 위로 흐르는 빛 (2026-12-07 추가, 개발자 "A 끈 위로 흐르는 빛" → "궤적과 같게 진행")
- 방식: 끈 띠 `Sangmo_Ribbon`에 빛 머티리얼을 하나 더 겹쳐 그린다. 같은 스킨드 메시라 끈 모양을 그대로 따라가고 스키닝 비용은 늘지 않는다. 켜는 시점은 궤적과 같다(Active + 0.15초). 밝아지는 데 0.08초, 어두워지는 데 0.25초.
- 셰이더 `Assets/VFX/Enemy/SangmoTrail/SH_FX_MB2_RopeFlow.shader` (URP 언릿, 가산, 양면, 깊이 Offset -1): 띠 UV(x = 폭, y = 뿌리 0 → 끝 1)에서 트레일 텍스처를 축을 바꿔 읽어 뿌리→끝으로 흘린다. 끝으로 갈수록 밝게(`_TipPower`), 폭 가장자리는 흐리게(`_EdgeSoftness`). `_Intensity`는 코드가 MaterialPropertyBlock으로 0~1 조절.
- 머티리얼 `M_FX_MB2_SangmoRopeFlow.mat`: 흐름 `T_VFX_Trail_01`(반복 2), 노이즈 `T_VFX_Noise_04`(반복 3), 색 HDR (4, 2.1, 0.86) = `#FFBF80` × 약 4, `_TipPower` 1, `_EdgeSoftness` 0.25. 임시값.
- 코드: `EnemyChainTrail`이 Awake에 끈 렌더러의 머티리얼 배열 끝에 빛 머티리얼을 붙인다(한 번 할당). 끈 생성 도구가 띠를 다시 만들면 프리팹에 넣은 추가 슬롯이 사라지므로 실행 중에 붙인다. 생성 도구 `AssignChainTrail`이 `Ribbon` 참조도 다시 채운다.
- 데이터: `FEnemyChainTrailCue.GlowMaterial`·`GlowFadeIn`·`GlowFadeOut`.
- 비용: 켜져 있을 때 드로우콜 +1, 정점 74(끈 메시). 매 프레임 할당 없음.
- **미리보기 결과 (블룸 없는 오프스크린 렌더):** 빛이 끈 가운데에 얇은 흰 줄로만 보였다. 끈 폭이 0.06~0.12m로 가늘고, 바탕이 밝은 흰색(`#D9D2C3`)이라 더한 황토빛이 흰색으로 포화된다. 전장 Z05에는 블룸(1.4, 기준 0.85)이 있어 게임 화면에서는 번져 보일 수 있으나 확인하지 못했다. 같은 문제로 2회 조정(기본값 → HDR ×4)해 규칙대로 중단했다.
- 개선 선택지: ① Play에서 블룸과 함께 확인 ② 가산 대신 덮어칠하기(알파 블렌드)로 바꿔 흐르는 부분을 황토빛으로 칠함 — 블룸 없이도 색이 보임 ③ 띠 메시에 폭 방향을 넣고 셰이더에서 빛을 끈 폭보다 넓게 펼침 — 생성 도구·메시 에셋 변경.

### 덮어칠하기 + HDR (2026-12-07, 개발자 "덮어칠했을때 성능차이" → "그럼 좀더 밝게가자" → "덮어칠하기+HDR")
- 블렌드: `One One`(가산) → `SrcAlpha OneMinusSrcAlpha`(덮어칠하기). 색은 HDR이라 블룸은 그대로 걸린다. 성능은 같다(드로우콜·정점·텍스처 읽기·블렌드 비용 동일). 덮어칠하기는 그리는 순서의 영향을 받아 뒤쪽 반투명 연출과 앞뒤가 어색할 수 있다.
- **진짜 원인 (HDR 렌더 텍스처로 측정):** 흐름 텍스처 `T_VFX_Trail_01`이 평균 0.064, 폭의 가운데 약 25%에만 값이 있는 가는 줄이었다. 그래서 밝기·블렌드와 상관없이 가운데 얇은 줄로만 보였다.
- 변경: 흐름 텍스처 → `T_VFX_Noise_07`(평균 0.256, 폭 전체에 분포, 반복 3 × 0.5), 노이즈 → `T_VFX_Perlin_Noise_01`(반복 2 × 1), 셰이더에 `_CoverageBoost`(덮는 비율 배수, 2.5) 추가, 색 HDR (3, 1.56, 0.65) = `#FFBF80` × 약 3.
- 미리보기 (블룸 없는 오프스크린, 톤매핑): 끈 폭 전체에 황토빛 무늬가 끝 쪽으로 진하게 보인다. 최대 밝기 R 2.60 (이전 1.73). Play(블룸 포함) NOT RUN.
- 검증: 셰이더 에러 0, `MiniBoss02SangmoTrailTests` 4/4 PASS, 콘솔 Error 0. C# 변경 없음이라 전체 EditMode는 다시 돌리지 않음.

## 남은 위험
- 원본 팩이 Unity 6.3에서 지원 버전으로 표시되는지는 확인하지 않았다. 셰이더는 컴파일 Error 0, `isSupported` 통과.
- 다른 품질 설정의 URP 에셋에서 Opaque Texture가 꺼져 있으면 왜곡 트레일이 안 보이거나 검게 보일 수 있다 (`PC_RPAsset`만 확인).
