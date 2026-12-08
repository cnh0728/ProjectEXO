# 최종보스 16 — 근정전 조각 나누기 (개발자 직접 배치용)

상위 색인: [최종보스 — 국무](../Enemy_FinalBoss.md) · 결정: [DEC-168](../../../Decisions/EnemyFinalBoss/DEC-168.md)
상태: implemented (2026-12-07). 새 EditMode 테스트 2/2 PASS, 렌더 전·후 6시점 동일, Play NOT RUN. 이 조각 프리팹은 이제 넓히기 도구의 입력이고, 씬에는 넓힌 프리팹이 놓인다 → [17](17_HallWiden.md). 아래 "배치 뒤 할 일"은 17에서 처리했다.

## 목적
근정전 안이 싸우기 좁아 넓히려 했다(가로·세로 2배, 문·높이 그대로). AI가 늘리거나 칸을 복제하는 대신(B안 2~3시간, C안 반나절 추정), 건물을 부품별 조각으로 나눠 개발자가 직접 배치한다.

## 기존 상태
- 근정전 = `SM_BO_Z05.fbx` 안 메시 하나 `GJJ_Geunjeongjeon` (정점 1,348,457, 삼각형 1,146,763, 재질 113개, 같은 메시 MeshCollider). 월대 포함 x −42.8~19.0, z 212.8~270.0, 높이 0~26.
- 본체 x −15.9~5.5(앞뒤 21.4m), z 226~256.7(좌우 30.7m). 기둥 줄 x −15.6·−10.3·−6.8·−3.3·0·5.3, z 226.3·231.5·237.9·244.7·251.0·256.3. 입구는 −X 가운데 칸.

## 결과물
| 파일 | 내용 |
|---|---|
| `Assets/Art/Environment/Gyeongbokgung/Prefabs/Architecture/PF_LV_Geunjeongjeon_Parts.prefab` | 조각 143개. 원래 자리 그대로 놓여 있어 지금과 똑같이 보인다. 루트 (−11.9, 0, 241.4) |
| `.../Models/Architecture/GJJ_Parts/SM_GJJ_*.asset` | 조각 메시 143개 (텍스트 147.6MB, 가장 큰 것 월대 기단 41.4MB) |
| `.../Models/Architecture/DA_BuildingSplit_Geunjeongjeon.asset` | 나누는 규칙 (재질 → 묶음, 나누는 방식, 기둥 줄, 출력 위치) |
| `LV_ART_Gyeongbokgung` | 프리팹을 `BO_Gyeongbokgung` 다음에 놓고, `SM_BO_Z05/GJJ_Geunjeongjeon`을 끔(프리팹 인스턴스 수정 1줄). 원본 FBX는 그대로 |

### 조각 목록 (프리팹 안 묶음 → 조각)
| 묶음 | 조각 | 나누는 방식 |
|---|---|---|
| `Roof` | `Roof_Lower`, `Roof_Upper` | 높이 14m 기준 (기와·서까래·추녀·용마루·합각·잡상) |
| `Pillar` | `Pillar_01`~`_40`, `Pillar_Rest` | 기둥 하나씩 (기둥·장식 띠·초석). `_Rest` = 기둥 재질을 같이 쓰는 보 위 장식 띠·작은 조각 |
| `Wall1F` | `Wall1F_<Front·Back·South·North>_Bay1~5` (20개) | 4면 × 칸. 문짝·창·문틀. Front = −X(입구 쪽), Bay는 남(−Z)·앞(−X)부터 |
| `Wall2F` | `Wall2F_<면>` | 위층 창 4면 |
| `Bracket` | `Bracket_<면>`, `Bracket_Interior` | 공포·소로·화반·보·창방·현판 |
| `Ceiling` / `CeilingCenter` | 격자 천장 / 가운데 장식 | |
| `Throne` | 어좌·일월오봉도·닫집 한 세트 | |
| `Floor` | 실내 바닥 | |
| `WoldaeBase` | 돌 기단·디딤돌 | |
| `WoldaeRailing` | 4면 난간 | |
| `Stairs` | `Stairs_01`~`_12` | 계단 한 벌씩(난간 포함) |
| `Props` | `Props_01`~`_50` | 석상·드무·향로 하나씩 |

- 피벗: 조각마다 바닥 가운데. 회전 0, 크기 1, 월드 축 그대로(입구 = −X).
- 충돌체: 조각마다 같은 메시의 MeshCollider(원본 쿠킹 옵션 복사). 렌더 설정·정적 플래그(LightmapStatic)·레이어도 원본에서 복사.
- 조명: 모든 조각이 `ProbeAnchor`(원본 중심 (−11.9, 13.0, 241.4))의 프로브를 쓴다 → 아래 "발견".

## 도구
- `Assets/Editor/BuildingPartSplitter.cs:38` `Split` — 열린 씬에서 원본 메시를 쓰는 MeshFilter를 찾아 월드 좌표로 바꾼 뒤(법선은 역전치 행렬, `:51`), 연결된 정점 섬(`:169`)을 묶음 규칙대로 조각에 넣는다. 묶음 방식: Whole / Height / Side / SideBay / Cluster(섬 범위 상자가 가까우면 한 조각, `:211`). 이름 규칙 `:268`.
- 실행: Project 창에서 `DA_BuildingSplit_Geunjeongjeon` 선택 → 메뉴 `ProjectEXO/Art/Split Building Into Parts`.
- 다시 실행하면 같은 이름 메시는 GUID를 유지한 채 덮어쓰고(`:372`), 이번에 안 나온 이전 조각 메시는 지운다(`:401`). **프리팹은 새로 저장되어 씬에서 조각별로 옮긴 값이 끊긴다**(`:450` shortcut) — 배치를 시작한 뒤에는 다시 실행하지 않는다.
- 데이터 `BuildingSplitData` (`Assets/Editor/BuildingSplitData.cs`): 묶음별 재질·방식·`SplitHeight`·`MaxClusterWidth`·`ClusterTouchDistance`(기둥 0.3)·`MinClusterHeight`(기둥 1.0), 기둥 줄, 안쪽 판정 비율 0.6, `bKeepSourceProbeAnchor`.

## 발견
1. **조명이 달라짐 → 프로브 기준점으로 해결.** 원본은 렌더러가 하나라 월대·계단까지 건물 중심(높이 13m) 프로브 하나(붉은 실내 빛, up 0.131/0.019/0.007)를 받았다. 조각마다 제 위치 프로브를 받으면 월대는 회색(0.060/0.055/0.060), 실내 바닥은 거의 검정(0.011/0.001/0.000)이 된다. 뒤쪽 시점 픽셀 18%가 달라졌다. 원본 중심 한 점을 쓰게 해 같게 만들었다. 넓힌 뒤 위치별로 자연스럽게 하려면 데이터에서 끄고 다시 나누거나, 조각의 `Probe Anchor`를 비운다(라이트 프로브 재굽기 필요할 수 있음).
2. **다시 나눌 때 기둥이 사라져 보임 → 수정.** 기존 메시에 `CopySerialized`로 덮으면 충돌체는 새 데이터, 렌더는 예전 GPU 버퍼(번호가 바뀌기 전 작은 장식)를 썼다. 기존 메시에 직접 써 넣게 바꿨다.
3. 원본 변환에 비균일 스케일(월드 y 0.0094, x·z 0.01)이 있어 법선을 역전치 행렬로 옮겼다.

## 검증
| 항목 | 결과 | 근거 |
|---|---|---|
| 컴파일 (Error) | PASS | 콘솔 Error 0 (작업 중) |
| 재질 113개가 모두 한 묶음에 | PASS | 데이터 생성 시 113/113 |
| 재질별 삼각형 수 = 원본 | PASS | `GeunjeongjeonPartsTests.Parts_TrianglesPerMaterial_MatchSource` |
| 조각마다 같은 메시 충돌체·프로브 기준점 | PASS | `GeunjeongjeonPartsTests.Parts_EachPart_HasColliderOnSameMeshAndSharedProbeAnchor` |
| EditMode 전체 | 1156/1158. FAIL 2 = `LV_NetSpike` 씬의 제목 글꼴·보관함 칸 검사(이번에 건드리지 않은 씬) | 테스트 러너 |
| 렌더 전·후 (960×540, 편집 모드, 정면·옆·뒤·위·실내·천장) | PASS — 평균 차이 0.00, 크게 다른 픽셀 0~6개 | `Temp/GJJSplitShots/before_*·after_*.png` |
| 씬 저장 후 `LV_Game`·`LV_DEV` 변경 없음 | PASS | 씬 dirty 조회 |
| Play (이동·충돌·카메라 투명화·NavMesh) | NOT RUN | |

## 성능·용량 (같은 장면, 편집 모드 집계)
| 항목 | 전 | 후 |
|---|---|---|
| 렌더러 | 1 | 143 |
| 서브메시(그리기 호출, 배칭 전) | 113 | 566 |
| 정점 / 삼각형 | 1,348,457 / 1,146,763 | 같음 |
| 디스크(새로 생긴 것) | – | 메시 147.6MB(텍스트) + 프리팹 0.5MB. 원본 FBX는 그대로 남음 |
| 프레임 시간 | NOT RUN | NOT RUN |

그리기 호출이 약 5배다. SRP Batcher가 켜져 있으면 CPU 부담은 크지 않을 것으로 보지만 재지 않았다. 배치가 끝나면 Play에서 프레임을 비교한다.

## 달라지는 동작
- 카메라 벽 투명화(`CameraOcclusionFader`)는 맞은 충돌체의 렌더러만 투명하게 한다. 전에는 근정전 전체가 한꺼번에 반투명해졌지만(DEC-117 기록), 이제 가린 조각만 투명해진다.
- NavMesh: 조각이 원래 자리라 지금은 다시 굽지 않았다. 배치를 바꾸면 다시 구워야 한다.

## 배치 뒤 할 일 (개발자 배치 완료 후 요청)
전투 구역 `FinalBoss_Arena` 크기·위치, 닫히는 문 `FinalBoss_Door_Closed`·아트 문짝 `SM_LV_G05_Door_L/R`, 국무 `FinalBoss_Z06`·임시 왕·후광 판·어좌 앞 등롱, 시네마틱 문 컷 `LookOffset`(국무–문 거리), 실내 조명·붉은 조명·안개·분위기 볼륨, 블록아웃 `SM_BO_Z06`(바닥·대기 구역), NavMesh 다시 굽기, 마당을 넓히면 행각·바닥.

## 체크인 (개발자가 직접)
포함: 위 결과물 표의 파일 + `.meta`, `Assets/Editor/BuildingPartSplitter.cs`·`BuildingSplitData.cs`, `Assets/Tests/EditMode/GeunjeongjeonPartsTests.cs`, `LV_ART_Gyeongbokgung.unity`, 이 문서·DEC-168·색인. 메시 147.6MB가 크다 — 배치를 마친 뒤 한 번에 체크인하는 것을 권장.
