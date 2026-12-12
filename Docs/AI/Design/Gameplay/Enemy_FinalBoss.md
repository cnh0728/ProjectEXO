# 최종보스 — 국무 (FinalBoss_ShamanGhost)

상태: **1~5단계 implemented** (규칙 코어·판정 모양·넋 소환·데이터/프리팹/임시 아트·근정전 배치/등장/엔딩, EditMode 751/751 PASS, **1인 Play PASS (결함 2건 수정 후 재확인 PASS), 2인 NOT RUN**). 결정: DEC-107.
기획 출처: 노션 "최종보스 기획" 7장 (2026-11-27 개발자 전달). 우선순위: 개발자 지시 > 기획 문서 > 기존 구현.

## 범위 (2026-11-27 개발자 결정)
- 모델·애니: 임시로 만들어 보스를 먼저 완성. 정식 모델은 개발자가 직접 만들어 넣는다 → 데이터·프리팹 교체만으로 바뀌게 둔다.
- 넋 소환(FB_S01): 여령(MB1_P05·P06·P08)만. 재인은 미니보스 2가 생기면 데이터로 추가.
- 등장: 시네마틱 없이 대체 연출(전원 진입 → 문 닫힘 → 조명 붉게 → 국무 등장). 재도전도 같은 흐름.
- 왕: 임시 앉은 휴머노이드(피격 없음) + 처치 시 고개 듦 → 기존 `LevelEndTrigger` 엔딩.
- 약점: 전 보스 공통 방식 그대로(원거리 활 약점, 무작위 본, DEC-083). 기획의 "고깔 꼭대기"는 따르지 않는다.

## 단계
| # | 단계 | 상태 |
|---|---|---|
| 1 | 공통 규칙 코어 확장 (구간별 가중치·행동 쿨타임·물러나기·다가가기·연결 공격·페이즈별 간격·넋 소환 규칙·전원 진입) | **implemented** ([01](FinalBoss/01_Stage1_ActionRules.md)) |
| 2 | 판정 모양 (원형·부채꼴·직사각형·경기장 전체, 관통·발마다 조준 투사체, 꽃비 공격력 배율 제외) | **implemented** ([02](FinalBoss/02_Stage2_HitShapes.md)) |
| 3 | 넋 소환 (여령, 비타겟 앞 2m, 무적 소환체) | **implemented** ([03](FinalBoss/03_Stage3_SpiritSummon.md)) |
| 4 | 데이터·프리팹·임시 아트 (`DA_Enemy_FinalBoss`, `PF_Enemy_FinalBoss`, 오행 임시 이펙트, 체력바 "국무") | **implemented** ([04](FinalBoss/04_Stage4_Data_Prefab_TempArt.md)) |
| 5 | 근정전 배치·등장·재도전·임시 왕·엔딩 | **implemented** ([05](FinalBoss/05_Stage5_Placement_Intro_Ending.md)), 1인 Play PASS (2026-11-28) |
| 6 | 정식 후보 모델(부위 분리)·부채·방울 교체 | **implemented** ([06](FinalBoss/06_Stage6_FormalModel_Weapons.md)), 1인 Play PASS (2026-11-30) |
| 7 | 천 물리 (소매·치마 MeshCloth, DEC-115) | **implemented** ([07](FinalBoss/07_Stage7_Cloth.md)), 1인 Play 부분 PASS (2026-12-01, 회전 큰 클립에서 소매 덮임) |
| 8 | 등장 시네마틱 (문 → 조명 → 등장, 전원 동의 건너뛰기, 첫 만남에만, DEC-116) | **implemented** ([08](FinalBoss/08_Stage8_IntroCinematic.md)), 1인 Play PASS (2026-12-01), 2인 NOT RUN |
| 9 | 정식 문 모델·문 닫힘 소리·전투 배경음악(반복 없음·페이드, DEC-118) | **implemented** ([09](FinalBoss/09_Stage9_Door_Sound_BGM.md)), 청취·Play NOT RUN |
| 10 | 원거리 투사체 불꽃 나비·초승달 경로·반짝임 소리 (DEC-119) | **implemented** ([10](FinalBoss/10_Stage10_ButterflyProjectile.md)), 1인 Play PASS (2026-12-02, 가속 r 0.1·p 3까지 — 현재 값 r 0.05·p 4는 Play NOT RUN), 청취·2인 NOT RUN |
| 11 | 애니메이션 1차 교체(한손검·KillerDoll), 부채질 클립 3종, 넋 소환 = 부채질 행동 (DEC-137) | **implemented** ([11](FinalBoss/11_Stage11_AnimSwap.md)), EditMode 914/914 PASS, Play NOT RUN |
| 12 | 등장 굿 춤을 참고 영상에서 따기 (색 마네킹 영상 → 관절 → 휴머노이드 클립, 뒷모습 시작, 3차: Blender에서 팔 다시 잡고 다듬기, DEC-139) | **implemented** ([12](FinalBoss/12_Stage12_IntroGutMocap.md), [12-3차](FinalBoss/12_Stage12_IntroGutBlender.md)), EditMode 959/960 (무관 1), Play NOT RUN |
| 13 | 원거리 2(P06) 부채 3연타를 참고 영상 보고 Blender 키 자세로, 영상 박자 2.8초 (DEC-141, DEC-144) | **implemented** ([13](FinalBoss/13_Stage13_RangedB_FanTriple.md)), EditMode 971/972 (무관 1), Play NOT RUN |
| 14 | 달려왔다 튕겨 물러나기 왕복 막기 + 적 위치 보간 Lerp (모든 적) | **implemented** ([14](FinalBoss/14_Fix_RetreatPingPong_Interp.md)), EditMode 1000/1000 PASS, Play NOT RUN |
| 15 | 걷기 몸 튐(Bake Into Pose XZ) 수정, 소매 천 풀기, 원거리 1·2를 휘두르기 클립으로 (DEC-158) | **implemented** ([15](FinalBoss/15_Fix_Walk_Sleeve_RangedSwing.md)), EditMode 1005/1005 PASS, 1인 Play 걷기·원거리 PASS · 소매 겉모습 BLOCKED |
| 16 | 근정전을 조각 프리팹 143개로 나눔 (DEC-168) | **implemented** ([16](FinalBoss/16_HallParts.md)), 새 테스트 2/2 PASS, 렌더 전·후 동일, Play NOT RUN |
| 17 | 근정전 9×11칸으로 넓히기(칸 반복)·마당·전투 구역·시네마틱·NavMesh (DEC-169) | **implemented** ([17](FinalBoss/17_HallWiden.md)), 새 테스트 4/4 PASS, 렌더 확인, Play NOT RUN |
| 18 | 보스 몸 1.5배(공격 범위 그대로)·근정전 1.5배(7×8칸)·오프닝 정면샷 다시 만듦·카메라 벽 당김·마무리 차렷·공통 회피 4m (DEC-170) | **implemented** ([18](FinalBoss/18_Boss3x_Hall1_5x.md)), 렌더 46장·물리 검사 확인, 1인 Play 오프닝 PASS · 루트 모션 회피도 4m에 맞춤, 쌍검·활 회피 탈출 Play PASS |
| 19 | 나비 유도 완화·등장 춤 절반(컷 1개 삭제)·적 공격 준비동작(5연격 첫 동작 0.5배속) + 미리보기 씬 (DEC-171) | **implemented** ([19](FinalBoss/19_Tune_Homing_DanceCut_ComboLead.md)), EditMode 1181/1184 (무관 3), 미리보기 Play 준비동작·Game 탭 PASS, 게임 안 Play NOT RUN |
| 20 | 공격 사이 쿨타임에 타겟 기준 횡이동, 가까운 벽 반대쪽 (DEC-174) | **implemented** ([20](FinalBoss/20_CooldownStrafe.md)), 대상 EditMode PASS, Play NOT RUN |

## 문서 지도
| § | 파일 | 내용 |
|---|---|---|
| 1 | [01_Stage1_ActionRules.md](FinalBoss/01_Stage1_ActionRules.md) | 1단계 — 규칙 코어 확장 |
| 2 | [02_Stage2_HitShapes.md](FinalBoss/02_Stage2_HitShapes.md) | 2단계 — 판정 모양·관통 투사체·공격 중 조준·배율 제외 |
| 3 | [03_Stage3_SpiritSummon.md](FinalBoss/03_Stage3_SpiritSummon.md) | 3단계 — 넋 소환 (로컬 소환체·보고 넘김·예외) |
| 4 | [04_Stage4_Data_Prefab_TempArt.md](FinalBoss/04_Stage4_Data_Prefab_TempArt.md) | 4단계 — 행동 표·임시값·임시 아트 목록 |
| 5 | [05_Stage5_Placement_Intro_Ending.md](FinalBoss/05_Stage5_Placement_Intro_Ending.md) | 5단계 — 배치·등장·재도전·왕·엔딩, Play 체크리스트 |
| 6 | [06_Stage6_FormalModel_Weapons.md](FinalBoss/06_Stage6_FormalModel_Weapons.md) | 6단계 — 모델 제작 경로·부위 분리·프리팹 교체·크기 주의 |
| 7 | [07_Stage7_Cloth.md](FinalBoss/07_Stage7_Cloth.md) | 7단계 — 천 물리 구성·마스크 규칙·Play 체크리스트 |
| 8 | [08_Stage8_IntroCinematic.md](FinalBoss/08_Stage8_IntroCinematic.md) | 8단계 — 등장 시네마틱·건너뛰기 투표·임시 항목·Play 체크리스트 |
| 9 | [09_Stage9_Door_Sound_BGM.md](FinalBoss/09_Stage9_Door_Sound_BGM.md) | 9단계 — 문 모델·문 소리·전투 음악(곡 이음 방법·고른 근거)·Play 체크리스트 |
| 10 | [10_Stage10_ButterflyProjectile.md](FinalBoss/10_Stage10_ButterflyProjectile.md) | 10단계 — 나비 투사체·초승달 경로·Projectile 상속·소리·Play 체크리스트 |
| 11 | [11_Stage11_AnimSwap.md](FinalBoss/11_Stage11_AnimSwap.md) | 11단계 — 클립 배정표·시간 매핑·부채질 키 포즈·소환 부채질 규칙·Play 체크리스트 |
| 12 | [12_Stage12_IntroGutMocap.md](FinalBoss/12_Stage12_IntroGutMocap.md) | 12단계 — 영상 → 마네킹 영상 → 관절 → 클립 흐름·굽기 규칙·다시 만들기·Play 체크리스트 |
| 12-3 | [12_Stage12_IntroGutBlender.md](FinalBoss/12_Stage12_IntroGutBlender.md) | 12단계 3차 — Blender 원본 파일·팔 IK·JSON 자동 굽기·다듬는 법 |
| 13 | [13_Stage13_RangedB_FanTriple.md](FinalBoss/13_Stage13_RangedB_FanTriple.md) | 13단계 — 원거리 2 영상 → 키 자세 박자표·Blender 원본·수평 이동 굽기·Play 체크리스트 |
| 14 | [14_Fix_RetreatPingPong_Interp.md](FinalBoss/14_Fix_RetreatPingPong_Interp.md) | 14 — 왕복 원인·물러나기 금지 규칙·보간 변경·Play 체크리스트 |
| 15 | [15_Fix_Walk_Sleeve_RangedSwing.md](FinalBoss/15_Fix_Walk_Sleeve_RangedSwing.md) | 15 — 걷기 측정 전·후, 소매 값, 원거리 휘두름 시각표·Play 체크리스트 |
| 16 | [16_HallParts.md](FinalBoss/16_HallParts.md) | 16 — 근정전 조각 목록·나누기 도구·프로브 기준점 |
| 17 | [17_HallWiden.md](FinalBoss/17_HallWiden.md) | 17 — 칸 반복 넓히기 방법·칸 범위 값·씬 변경 목록·성능·용량 |
| 18 | [18_Boss3x_Hall1_5x.md](FinalBoss/18_Boss3x_Hall1_5x.md) | 18 — 1.5배 몸 수치·원래 공격 범위·회피 거리 표·정면샷 컷 목록·벽 당김·1.5배 칸 값 |
| 19 | [19_Tune_Homing_DanceCut_ComboLead.md](FinalBoss/19_Tune_Homing_DanceCut_ComboLead.md) | 19 — 유도 값 전·후·원인, 춤 단계·컷, 준비동작 배속 계산·데이터 표·미리보기 씬·Play 체크리스트 |
| 20 | [20_CooldownStrafe.md](FinalBoss/20_CooldownStrafe.md) | 20 — 횡이동 방향 고르기·트인 거리 재기·데이터·2D 블렌드·Play 체크리스트 |
| 21 | [21_Fix_SpiritAssets_ComboSlow.md](FinalBoss/21_Fix_SpiritAssets_ComboSlow.md) | 21 — 넋 정식 모델·연희 넋·빌더, 3연격 중간 느린 구간 계산, 미니보스 보상·약점·상모 측정·재도전 컷씬 |
| 22 | [22_PhaseAwaken.md](FinalBoss/22_PhaseAwaken.md) | 22 — 1→2페이즈 각성 연출 시각표·재도전 짧은 폭발·데이터 위치·Blender 다듬기·임시 아트·Play 체크리스트 |
| 23 | [23_SpiritFollow.md](FinalBoss/23_SpiritFollow.md) | 23 — 넋이 나타나는 동안 대상 따라가기, 연희 좌우 상모 제외, 재현 결과·Play 체크리스트 |
| 24 | [24_FlashDash.md](FinalBoss/24_FlashDash.md) | 24 — 벽력일섬 돌진 시각표·경로 판정·패링 방향·Play 체크리스트 (DEC-208) |
| 99 | [99_OpenIssues.md](FinalBoss/99_OpenIssues.md) | 나중에 할 일 (체크포인트·연출·구역) |
