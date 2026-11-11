# 경회루 연못(Z03) 얕은 밤 호수 수면

- 상태: implemented (2026-11-10). [2026-11-11 변경] 아트 블록아웃이 들어와 정식 물로 쓴다 — 테스트용 체크인 제외 해제(개발자 지시), 셰이더 컴파일·편집 모드 카메라 캡처 확인 PASS, Play NOT RUN
- 씬: `LV_ART_Gyeongbokgung` (`LV_DEV_Gyeongbokgung`이 Additive로 여는 아트 씬, DEC-049)

## 목적
경회루 주변 연못(`Z03_Pond` 영역)을 얕은 밤 호수로 보이게 한다. 달빛이 은은하게 비치고, 비스듬히 볼 때 달에 가까운 쪽 수면이 하얗게 반사되며, 물결은 아주 약하게 일렁인다.

## 기존 동작 (조사 결과)
- `BO_Gyeongbokgung/SM_BO_Z03/Z03_Pond`: FBX(`SM_BO_Z03.fbx`) 수면 슬래브, 윗면 y=-0.652, 블렌더 `Procedural eevee water` 재질(URP Lit, 흰색). MeshCollider = 연못 위 걷는 면.
- `BO_HorizonGround`: 3000×3000 Plane(y=-0.6)이 연못 전체를 덮어 **수면·바닥이 둘 다 안 보였다**. 다른 구역은 바닥(y=0)에 가려져 이 연못 구멍에서만 보이던 상태.
- `Z03_PondBed` 윗면 y=-2.02, `Z03_Ledge`(석축 테두리) 윗면 y=-0.6, `Z03_Floor` 윗면 y=0, 안쪽 구멍 = 월드 x -171.01..-68.18, z 25.81..139.01.

## 변경
| 대상 | 내용 |
|---|---|
| `Assets/Art/Environment/Gyeongbokgung/Shaders/SH_LV_LakeWater.shader` (`EXO/LV/LakeWater`) | 새 투명 수면 셰이더 |
| `Assets/Art/Environment/Gyeongbokgung/Materials/Z03/M_LV_LakeWater.mat` | 수면 머티리얼(셰이더 기본값) |
| 씬 `Z03_LakeWater` (BO_Gyeongbokgung 자식) | 내장 Plane, 위치 (-119.595, -0.4, 82.41), 스케일 (10.283, 1, 11.32) = Floor 구멍 전체(연못+석축). 콜라이더 제거, 그림자 캐스팅 끔 |
| `Assets/Art/Environment/Gyeongbokgung/_Blockout/SM_BO_HorizonGround_Z03Hole.asset` | 연못 구멍(위 월드 사각)만 뚫은 지평선 바닥 메시. `BO_HorizonGround`의 MeshFilter를 내장 Plane → 이 메시로 교체 (UV는 원래 Plane과 같은 식) |
| `Z03_Pond` MeshRenderer | **비활성** (콜라이더는 유지). 켜 두면 수면 25cm 아래 판 때문에 깊이 판정이 연못 전체를 "물가"로 본다 |

수면 높이 -0.4: 지평선·석축(-0.6) 위, 바닥(0) 아래. 석축 위는 수심 0.2m, 연못 안은 1.6m. 걷는 면(`Z03_Pond` 콜라이더 -0.652)은 그대로라 캐릭터 발이 약 25cm 물에 잠긴다.

## 셰이더 구성
- 깊이: `_CameraDepthTexture`로 수면 아래 수직 깊이(m) → `_ShallowColor`/`_DeepColor`(A=불투명도)를 `_DepthFade`로 섞고, `_CameraOpaqueTexture`(굴절 `_Refraction`)로 바닥을 비친다. PC_RPAsset의 Depth/Opaque Texture가 켜져 있어야 한다(현재 켜짐).
- 물결: 월드 XZ 사인파 3개로 노멀만 흔든다(`_WaveScale`/`_WaveSpeed`/`_WaveStrength`). 텍스처·정점 이동 없음.
- 달빛: 메인 라이트(`Z01_Moon`) 정반사 = 좁은 하이라이트(`_MoonSpec*`) + 넓은 광(`_MoonGlow*`), 그림자 안에서는 꺼짐. 반사 프로브/하늘 반사는 프레넬 × `_ReflectionStrength`.
- 비스듬한 광택(Sheen): 반사 벡터가 달 방향에 가까울수록(`_SheenPower`, 낮을수록 넓음) × 프레넬 × `_SheenIntensity` × `_SheenColor`(HDR). 낮은 각도로 달 쪽을 보면 수면이 은빛으로 하얗게 보이고, 물결 노멀을 따라 결이 생긴다. 그림자 안에서는 꺼짐.
- [2026-11-10 변경] 처음 넣은 물가 셀 반짝임·테두리 광은 "네모난 반짝임이 인위적"이라는 개발자 피드백으로 삭제했다.
- 한계: 수평 평면 전제(노멀 기준 = 월드 위). 투명 큐에서 씬 컬러를 직접 섞어 쓰므로 뒤의 다른 투명 오브젝트는 안 비친다.

## 검증
- PASS: 셰이더 컴파일 에러 없음, 콘솔 Error 0, 편집 모드 카메라 캡처(달빛 반사·경회루 그림자, 낮은 각도에서 달 쪽 수면 은빛 광택 확인).
- NOT RUN: Play Mode(시간에 따른 물결·반짝임 움직임, 플레이어가 물에 잠기는 모습), 다른 구역에서 지평선 바닥 모양 변화 확인.

## 미해결 위험
- `BO_HorizonGround` 메시 교체와 `Z03_Pond` 렌더러 비활성은 팀원 블록아웃 오브젝트 변경. 블록아웃 FBX를 다시 임포트·교체할 때 `Z03_Pond` 렌더러가 다시 켜지면 수면이 깨진다.
- Floor 구멍 좌표가 바뀌면 `SM_BO_HorizonGround_Z03Hole`과 `Z03_LakeWater` 크기를 다시 맞춰야 한다.
