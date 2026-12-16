# 승인된 설계 결정 — 색인

결정 하나 = 파일 하나: `Decisions/<기능 폴더>/DEC-NNN.md`. 작업할 기능의 섹션에서 필요한 ID만 골라 그 파일만 연다. 전체 결정을 읽지 않는다.
다른 기능에 걸친 결정은 주 기능 폴더에 한 번만 두고, 관련 기능 섹션에는 "관련" 줄로 링크만 건다.

## 기능별 목록

### 프로젝트·개발 원칙 — `Decisions/Project/`

- [DEC-008](Decisions/Project/DEC-008.md) 2026-10-30 코드 구조·네이밍·패키지
- [DEC-016](Decisions/Project/DEC-016.md) 2026-10-31 테스트 자동화 (MPPM·스모크 스킬)
- [DEC-027](Decisions/Project/DEC-027.md) 2026-11-03 하드코딩 지양·데이터 주도
- [DEC-036](Decisions/Project/DEC-036.md) 2026-11-04 VARCO Sound 플러그인 (로컬 전용·제거됨)
- [DEC-038](Decisions/Project/DEC-038.md) 2026-11-04 UVCS 상태 변경은 개발자 직접
- [DEC-039](Decisions/Project/DEC-039.md) 2026-11-04 최적화 전·후 비교 보고
- [DEC-070](Decisions/Project/DEC-070.md) 2026-11-17 구현 전 계획 상의
- [DEC-077](Decisions/Project/DEC-077.md) 2026-11-20 토큰 절약: 코드 주석 금지·문서 잘게 나누기
- [DEC-099](Decisions/Project/DEC-099.md) 2026-11-25 파일이 커지면 기능별로 나눈다 (문서 50KB·코드 600줄) + 미니보스 1 문서 분할
- [DEC-106](Decisions/Project/DEC-106.md) 2026-11-27 코드 주석 = 포니테일 규칙: 이유만 한 줄·`shortcut:` (DEC-077 1항 대체)
- 관련: [DEC-017](Decisions/WeaponControls/DEC-017.md) 전투 수치 ScriptableObject 분리 (Phase C)

### 네트워크·세션·씬 흐름 — `Decisions/Network/`

- [DEC-001](Decisions/Network/DEC-001.md) 2026-10-30 2인 협동·릴레이·호스트 중심·초대코드
- [DEC-005](Decisions/Network/DEC-005.md) 2026-10-30 Steam 대비 세션·전송 계층 교체 가능
- [DEC-022](Decisions/Network/DEC-022.md) 2026-11-02 닉네임·플레이어 슬롯 자동 지정·동기화
- [DEC-049](Decisions/Network/DEC-049.md) 2026-11-07 레벨 = 시스템 씬 + 아트 씬 Additive
- [DEC-057](Decisions/Network/DEC-057.md) 2026-11-08 게임 흐름·씬 구성 (메인→로비→로딩→게임→엔딩)
- [DEC-192](Decisions/Network/DEC-192.md) 2026-12-11 명식은 로비에서 둘이 모인 뒤 각자 적고, 둘 다 확정해야 시작 (로비 명식 메시지 `EXO.LobbySaju`)
- [DEC-165](Decisions/Network/DEC-165.md) 2026-12-07 바닥(아트 씬) 준비 뒤에 플레이어 생성·플레이어/적 중력 시작 (메뉴 시작 시 맵 아래 낙하 수정)
- [DEC-065](Decisions/Network/DEC-065.md) 2026-11-14 LV_DEV 부트스트랩 + LV_Game 단일 출처
- [DEC-069](Decisions/Network/DEC-069.md) 2026-11-17 거리별 볼륨 보이스챗 (Vivox)
- [DEC-133](Decisions/Network/DEC-133.md) 2026-12-02 적 투사체는 호스트가 쏘고 위치 동기화 (운반 프리팹, 맞는 판정은 맞는 사람 화면) — DEC-134로 대부분 대체
- [DEC-134](Decisions/Network/DEC-134.md) 2026-12-04 적 투사체 발사만 호스트, 비행은 각 피어 (늦은 발은 시간상 위치에서, 앞당긴 구간도 Sweep 판정)
- 관련: [DEC-023](Decisions/Inventory/DEC-023.md) 2인 공유 인벤토리, [DEC-045](Decisions/Animation/DEC-045.md) 상체 충전 레이어·충전 이벤트 동기화·활 왼손, [DEC-059](Decisions/Saju/DEC-059.md) 명식 출처: 본명 일주 + 무작위 운, [DEC-071](Decisions/EnemyMiniBoss01/DEC-071.md) 보스전 진입 컷씬 1단계 (뼈대)

### 전투 규칙 (표식·태세·그로기·넉백·백어택) — `Decisions/CombatRules/`

- [DEC-002](Decisions/CombatRules/DEC-002.md) 2026-10-30 협동 표식·태세 기본 규칙
- [DEC-003](Decisions/CombatRules/DEC-003.md) 2026-10-30 방어력 제외·일간 = 생년월일·임시 수치
- [DEC-004](Decisions/CombatRules/DEC-004.md) 2026-10-30 표식은 적당 최대 1개
- [DEC-006](Decisions/CombatRules/DEC-006.md) 2026-10-30 표식 쿨타임·패링 불가 공격·체크포인트
- [DEC-013](Decisions/CombatRules/DEC-013.md) 2026-10-30 일간 임시식·패링 실패 규칙
- [DEC-015](Decisions/CombatRules/DEC-015.md) 2026-10-31 Phase B 규칙 코어 구현 선택
- [DEC-051](Decisions/CombatRules/DEC-051.md) 2026-11-07 넉백·그로기 게이지·점프 기력
- [DEC-061](Decisions/CombatRules/DEC-061.md) 2026-11-13 백어택: 등 뒤 강공격 피해 배수
- [DEC-067](Decisions/CombatRules/DEC-067.md) 2026-11-16 태세: 보스별 감소 표·단독 적중 축적 끄기
- [DEC-068](Decisions/CombatRules/DEC-068.md) 2026-11-16 일반공격 표식 조건 = 1·2·3타 모두 적중
- [DEC-083](Decisions/CombatRules/DEC-083.md) 2026-11-22 강공격 = 백어택, 원거리 = 약점 부위 표식 조건 + 화면 하단 표식 UI
- [DEC-085](Decisions/CombatRules/DEC-085.md) 2026-11-22 약점: 30초 주기 중 10초만, 활을 들었을 때만, 적중 피해 ×1.5
- 관련: [DEC-007](Decisions/Progression/DEC-007.md) 표식 쿨타임 개인 적용 외 (전투·저장·진행), [DEC-050](Decisions/Saju/DEC-050.md) 사주 스탯 기여 규칙·DA_SajuStat, [DEC-060](Decisions/ParryGuard/DEC-060.md) 가드 추가·패링 강화 공격 (자동 반격 제거), [DEC-064](Decisions/EnemyMob01/DEC-064.md) 금군: 기획 대비 변경·MobRules, [DEC-066](Decisions/EnemyMiniBoss01/DEC-066.md) 보스 규칙 코어 BossRules·단계 진행

### 패링·가드·회피 — `Decisions/ParryGuard/`

- [DEC-041](Decisions/ParryGuard/DEC-041.md) 2026-11-06 공격 중 패링 캔슬 (무기별 플래그)
- [DEC-047](Decisions/ParryGuard/DEC-047.md) 2026-11-06 패링 전방 범위 60°·활 크기·시위·날개 휨
- [DEC-060](Decisions/ParryGuard/DEC-060.md) 2026-11-13 가드 추가·패링 강화 공격 (자동 반격 제거)
- [DEC-062](Decisions/ParryGuard/DEC-062.md) 2026-11-13 적 투사체도 가드·패링 대상
- [DEC-063](Decisions/ParryGuard/DEC-063.md) 2026-11-14 가드 불가(잡기) 예고 빌보드
- [DEC-132](Decisions/ParryGuard/DEC-132.md) 2026-12-02 최종보스 나비 투사체 패링·가드 허용, 패링 성공 시 입력 기력 환불
- [DEC-157](Decisions/ParryGuard/DEC-157.md) 2026-12-06 패링 성공 직후 후딜 없이 다시 패링 (`bParryAgainOnSuccess`)
- 관련: [DEC-079](Decisions/Feedback/DEC-079.md) 받은 공격 세기별 효과음 단계, [DEC-006](Decisions/CombatRules/DEC-006.md) 표식 쿨타임·패링 불가 공격·체크포인트, [DEC-012](Decisions/WeaponControls/DEC-012.md) 전투 입력: 원거리 락온 불가·공격 중 입력 제한, [DEC-013](Decisions/CombatRules/DEC-013.md) 일간 임시식·패링 실패 규칙, [DEC-064](Decisions/EnemyMob01/DEC-064.md) 금군: 기획 대비 변경·MobRules

### 무기 구조·조작·락온·전투 데이터 — `Decisions/WeaponControls/`

- [DEC-009](Decisions/WeaponControls/DEC-009.md) 2026-10-30 Hero 에셋 이동·전투 구현 방식
- [DEC-010](Decisions/WeaponControls/DEC-010.md) 2026-10-30 조작 키·장비·락온·작업 절차
- [DEC-012](Decisions/WeaponControls/DEC-012.md) 2026-10-30 전투 입력: 원거리 락온 불가·공격 중 입력 제한
- [DEC-014](Decisions/WeaponControls/DEC-014.md) 2026-10-30 무기별 공격 로직 = 전략 패턴
- [DEC-017](Decisions/WeaponControls/DEC-017.md) 2026-11-01 전투 수치 ScriptableObject 분리 (Phase C)
- [DEC-042](Decisions/WeaponControls/DEC-042.md) 2026-11-06 일반공격 1·2타 후딜 캔슬
- 관련: [DEC-011](Decisions/Inventory/DEC-011.md) 슬롯·줍기(E)·사용(R)·락온 대상, [DEC-026](Decisions/Animation/DEC-026.md) 무기 세트 = 프리팹 + 수치 + 애니메이션 세트, [DEC-041](Decisions/ParryGuard/DEC-041.md) 공격 중 패링 캔슬 (무기별 플래그)

### 활 — `Decisions/Bow/`

- [DEC-032](Decisions/Bow/DEC-032.md) 2026-11-04 어깨 너머 조준·조준선
- [DEC-033](Decisions/Bow/DEC-033.md) 2026-11-04 한조식 활 전투 확장
- [DEC-035](Decisions/Bow/DEC-035.md) 2026-11-04 조준점 단순화 (롤백)
- [DEC-037](Decisions/Bow/DEC-037.md) 2026-11-04 차징 게이지 조준점·활시위 소리
- [DEC-043](Decisions/Bow/DEC-043.md) 2026-11-06 활 애니메이션 세트 (궁수 클립)
- [DEC-046](Decisions/Bow/DEC-046.md) 2026-11-06 쌍검 달리기 루프 튐·활 척추 보정·활 메시·시위
- [DEC-048](Decisions/Bow/DEC-048.md) 2026-11-07 활 당기는 손 IK
- [DEC-200](Decisions/Bow/DEC-200.md) 2026-12-12 화살은 촉만 박힌 채 30초 동안 꽂혀 있는다
- [DEC-220](Decisions/Bow/DEC-220.md) 2026-12-14 동료에게 쏜 화살은 동료 몸에 꽂힘 (피해 없음)
- 관련: [DEC-012](Decisions/WeaponControls/DEC-012.md) 전투 입력: 원거리 락온 불가·공격 중 입력 제한, [DEC-014](Decisions/WeaponControls/DEC-014.md) 무기별 공격 로직 = 전략 패턴, [DEC-044](Decisions/Animation/DEC-044.md) 상하체 분리·방향별 이동 블렌드, [DEC-045](Decisions/Animation/DEC-045.md) 상체 충전 레이어·충전 이벤트 동기화·활 왼손, [DEC-047](Decisions/ParryGuard/DEC-047.md) 패링 전방 범위 60°·활 크기·시위·날개 휨

### 사주 — `Decisions/Saju/`

- [DEC-050](Decisions/Saju/DEC-050.md) 2026-11-07 사주 스탯 기여 규칙·DA_SajuStat
- [DEC-059](Decisions/Saju/DEC-059.md) 2026-11-11 명식 출처: 본명 일주 + 무작위 운
- [DEC-190](Decisions/Saju/DEC-190.md) 2026-12-11 명식을 실행 사이에 남기지 않고 "게임 시작"마다 생년월일 입력 (DEC-059 ⑧ 저장 부분 대체)
- [DEC-191](Decisions/Saju/DEC-191.md) 2026-12-11 명식 입력 = 소지 올리기: 날을 적은 종이가 타서 일주·일간·점사가 차례로 드러남, 결과 창 "왜" 한 줄
- [DEC-104](Decisions/Saju/DEC-104.md) 2026-11-27 주스킬 전환: 장착 기운 포함 최고 배율 스킬 (일간 동점이면 일간)
- 관련: [DEC-003](Decisions/CombatRules/DEC-003.md) 방어력 제외·일간 = 생년월일·임시 수치, [DEC-013](Decisions/CombatRules/DEC-013.md) 일간 임시식·패링 실패 규칙

### 캐릭터·애니메이션·이동 — `Decisions/Animation/`

- [DEC-025](Decisions/Animation/DEC-025.md) 2026-11-03 상태별 루트 모션
- [DEC-026](Decisions/Animation/DEC-026.md) 2026-11-03 무기 세트 = 프리팹 + 수치 + 애니메이션 세트
- [DEC-028](Decisions/Animation/DEC-028.md) 2026-11-04 테스트 캐릭터 = UE4 마네킹·쌍검 메시
- [DEC-029](Decisions/Animation/DEC-029.md) 2026-11-04 루트 모션 적 앞 정지
- [DEC-030](Decisions/Animation/DEC-030.md) 2026-11-04 적 앞 정지: 회피 포함·벽 슬라이드
- [DEC-031](Decisions/Animation/DEC-031.md) 2026-11-04 적 앞 정지: 정면 정지·사선 슬라이드
- [DEC-040](Decisions/Animation/DEC-040.md) 2026-11-04 정지 대상 탐색 검토 (롤백, 물리 쿼리 유지)
- [DEC-044](Decisions/Animation/DEC-044.md) 2026-11-06 상하체 분리·방향별 이동 블렌드
- [DEC-045](Decisions/Animation/DEC-045.md) 2026-11-06 상체 충전 레이어·충전 이벤트 동기화·활 왼손
- [DEC-173](Decisions/Animation/DEC-173.md) 2026-12-09 플레이어 모델 SK_Hero_Musa(Humanoid), 머리 위 구 대신 오행 옷 색, 앉기 대기 상체 숙임, 방울 Root Y
- [DEC-181](Decisions/Animation/DEC-181.md) 2026-12-10 앉기 둥근 등 20°, 활 달리기 덜 숙임, 무기 본 고정 각도(무사 모델), 활 패링 양손 잡기, 앉기 대기 팔, 무사 화살통
- [DEC-221](Decisions/Animation/DEC-221.md) 2026-12-14 땅으로 꺼지던 클립 높이 수정·발 높이 자동 검사
- 관련: [DEC-009](Decisions/WeaponControls/DEC-009.md) Hero 에셋 이동·전투 구현 방식, [DEC-043](Decisions/Bow/DEC-043.md) 활 애니메이션 세트 (궁수 클립), [DEC-046](Decisions/Bow/DEC-046.md) 쌍검 달리기 루프 튐·활 척추 보정·활 메시·시위, [DEC-048](Decisions/Bow/DEC-048.md) 활 당기는 손 IK, [DEC-051](Decisions/CombatRules/DEC-051.md) 넉백·그로기 게이지·점프 기력, [DEC-074](Decisions/EnemyMiniBoss01/DEC-074.md) 등장 연출 묶음 3: 가면·관절 꺾임·조명, [DEC-076](Decisions/EnemyMiniBoss01/DEC-076.md) 본 체인 흔들림 SpringChain

### 사운드·이펙트·피격 연출 — `Decisions/Feedback/`

- [DEC-020](Decisions/Feedback/DEC-020.md) 2026-11-02 플레이어 연출 큐 EFeedbackCue
- [DEC-056](Decisions/Feedback/DEC-056.md) 2026-11-09 플레이어 피격 연출 (셰이크·비네팅)
- [DEC-079](Decisions/Feedback/DEC-079.md) 2026-11-20 받은 공격 세기별 효과음 단계 (가드·패링)
- [DEC-080](Decisions/Feedback/DEC-080.md) 2026-11-20 기준 소리 하나 + 피치·필터 대역으로 무거움/가벼움
- [DEC-081](Decisions/Feedback/DEC-081.md) 2026-11-20 전투·이동 효과음 큐 10개 + 무기별 연출 큐 데이터
- [DEC-082](Decisions/Feedback/DEC-082.md) 2026-11-20 아트 전투 이펙트(검기·히트·패링) 게임 연결
- [DEC-180](Decisions/Feedback/DEC-180.md) 2026-12-10 칼 트레일 제거·적 흰 트레일·타격 피·표식 스파크·드랍 템 상시 외곽선
- [DEC-201](Decisions/Feedback/DEC-201.md) 2026-12-12 물 튀김 파티클 자체 제작 (시뮬레이션 플립북)
- [DEC-203](Decisions/Feedback/DEC-203.md) 2026-12-13 정밀 회피 이펙트를 오행 색으로, 나머지는 이전 이펙트에 크기만 조정
- [DEC-206](Decisions/Feedback/DEC-206.md) 2026-12-13 패링 후·정밀 회피 후 공격, 약점 명중 때 화면 슬로우 (시험 적용, 제거 순서 포함)
- [DEC-211](Decisions/Feedback/DEC-211.md) 2026-12-12 표식·연계 스파크를 때린 사람의 오행 색으로
- [DEC-212](Decisions/Feedback/DEC-212.md) 2026-12-12 타격·패링·퍼펙트 회피 스탑모션 (철회)
- [DEC-213](Decisions/Feedback/DEC-213.md) 2026-12-13 구역 배경 사운드·Z03 BGM·인트로 환경음·미니보스 1 전투곡과 뼈 소리
- 관련: [DEC-034](Decisions/Inventory/DEC-034.md) 줍기 아이템 테두리 강조 [임시], [DEC-036](Decisions/Project/DEC-036.md) VARCO Sound 플러그인 (로컬 전용·제거됨), [DEC-037](Decisions/Bow/DEC-037.md) 차징 게이지 조준점·활시위 소리, [DEC-078](Decisions/EnemyMiniBoss01/DEC-078.md) 적 연출 큐 구조 + 미니보스 1 임시 연출

### 일반몹 금군 — `Decisions/EnemyMob01/`

- [DEC-064](Decisions/EnemyMob01/DEC-064.md) 2026-11-14 금군: 기획 대비 변경·MobRules
- [DEC-140](Decisions/EnemyMob01/DEC-140.md) 2026-12-04 유인/은신: 방울·앉기·금군 시야각 120°·소리 확인
- 관련: [DEC-063](Decisions/ParryGuard/DEC-063.md) 가드 불가(잡기) 예고 빌보드

### 미니보스 1 — `Decisions/EnemyMiniBoss01/`

- [DEC-066](Decisions/EnemyMiniBoss01/DEC-066.md) 2026-11-16 보스 규칙 코어 BossRules·단계 진행
- [DEC-071](Decisions/EnemyMiniBoss01/DEC-071.md) 2026-11-18 보스전 진입 컷씬 1단계 (뼈대)
- [DEC-072](Decisions/EnemyMiniBoss01/DEC-072.md) 2026-11-18 등장 연출 묶음 1: 근접 발동·달빛·StageMoodOverride
- [DEC-073](Decisions/EnemyMiniBoss01/DEC-073.md) 2026-11-18 등장 연출 묶음 2: 시네마틱 카메라·레터박스
- [DEC-074](Decisions/EnemyMiniBoss01/DEC-074.md) 2026-11-18 등장 연출 묶음 3: 가면·관절 꺾임·조명
- [DEC-075](Decisions/EnemyMiniBoss01/DEC-075.md) 2026-11-18 진입 컷씬 기획 맞춤 (꺾임 → 가면 → 붉은 달빛)
- [DEC-076](Decisions/EnemyMiniBoss01/DEC-076.md) 2026-11-20 본 체인 흔들림 SpringChain
- [DEC-078](Decisions/EnemyMiniBoss01/DEC-078.md) 2026-11-18 적 연출 큐 구조 + 미니보스 1 임시 연출
- [DEC-084](Decisions/EnemyMiniBoss01/DEC-084.md) 2026-11-22 근거리 가드 브레이크·처치 체크포인트 그대로·타겟 전환 2회
- [DEC-086](Decisions/EnemyMiniBoss01/DEC-086.md) 2026-11-22 정식 모델 SK_MiniBoss01 교체·키 3.6m·몸 크기 한 곳(BodyHeight)
- [DEC-087](Decisions/EnemyMiniBoss01/DEC-087.md) 2026-11-22 전투 시작 순간 컬러 전환(쇼크웨이브 — 임시)·비명·꺾임 피 흑백 예외·얼굴 조명
- [DEC-088](Decisions/EnemyMiniBoss01/DEC-088.md) 2026-11-22 한삼 = 숨긴 계산용 천(Unity Cloth) + 뼈 따라가기 + 원본 메시
- [DEC-089](Decisions/EnemyMiniBoss01/DEC-089.md) 2026-11-22 막타 컷씬(피니셔 동작)·사망 클립 Death02·승리 배너·사망 연출 개편(먹 번짐·자막)
- [DEC-090](Decisions/EnemyMiniBoss01/DEC-090.md) 2026-11-22 댕기머리 끝 강성 배율 → 뿌리도 풀기·뿌리 충돌 제외·속도 상한
- [DEC-092](Decisions/EnemyMiniBoss01/DEC-092.md) 2026-11-22 전투 중 경련 — 이동 클립 교체 + BossTwitch
- [DEC-093](Decisions/EnemyMiniBoss01/DEC-093.md) 2026-11-23 타격 피 — 평소는 적게, 합동 성공 때 1배
- [DEC-095](Decisions/EnemyMiniBoss01/DEC-095.md) 2026-11-23 발표용 협동공격 모드 치트 (F3, 보스 공격·추적 정지)
- [DEC-096](Decisions/EnemyMiniBoss01/DEC-096.md) 2026-11-23 협동공격 모드 = 화면 일시정지 (애니메이션 굳힘, 피격 때만 잠깐 재생)
- [DEC-097](Decisions/EnemyMiniBoss01/DEC-097.md) 2026-11-24 모델을 KillerDollUnity_BaseBody로 되돌림·SK_MiniBoss01·흔들림·천 코드 제거
- [DEC-098](Decisions/EnemyMiniBoss01/DEC-098.md) 2026-11-24 전투 중 경련 BossTwitch 제거
- [DEC-106](Decisions/EnemyMiniBoss01/DEC-106.md) 2026-11-29 기획 11/27판 반영 — 수치·클립 (1·2단계)
- [DEC-107](Decisions/EnemyMiniBoss01/DEC-107.md) 2026-11-29 보스가 다른 플레이어 몸에 막히면 옆으로 돌아감
- [DEC-108](Decisions/EnemyMiniBoss01/DEC-108.md) 2026-11-29 근거리 공격을 가드로 받으면 피해 0 + 가드만 풀림 (DEC-084 ① 대체) — DEC-110이 대체
- [DEC-109](Decisions/EnemyMiniBoss01/DEC-109.md) 2026-11-29 연타 공격만 플레이어 피격 경직 0.2초
- [DEC-110](Decisions/EnemyMiniBoss01/DEC-110.md) 2026-11-30 근거리 공격을 가드로 받으면 가드 뚫림 + 경직 0.8초, 피해 0 (임시, DEC-108 대체)
- [DEC-111](Decisions/EnemyMiniBoss01/DEC-111.md) 2026-11-30 물러나기 M01 · 도약 M02를 공격 목록의 이동 행동으로 (쿨다운·확률 추가)
- [DEC-112](Decisions/EnemyMiniBoss01/DEC-112.md) 2026-11-30 피격 들썩임 R04는 상체 가산 레이어, 강공격 경직 R05는 앞 0.3초 + 코드 밀기 0.9m
- [DEC-124](Decisions/EnemyMiniBoss01/DEC-124.md) 2026-12-02 기획 12/02판 연속 행동·세 갈래·물러나기 반응 R06 (브랜치 MB1_Chain1202)
- [DEC-127](Decisions/EnemyMiniBoss01/DEC-127.md) 2026-12-03 흑백 화면 연출 제거 (전투 시작 컬러 전환·쇼크웨이브 포함, DEC-078 ⑥·DEC-087 ①② 대체)
- [DEC-128](Decisions/EnemyMiniBoss01/DEC-128.md) 2026-12-03 정식 모델(여령)로 교체 + MagicaCloth2 한삼·치마 MeshCloth
- [DEC-129](Decisions/EnemyMiniBoss01/DEC-129.md) 2026-12-03 여령 치마·한삼을 렌더러로 나눠 천 2개로 따로 조정
- [DEC-130](Decisions/EnemyMiniBoss01/DEC-130.md) 2026-12-04 공격 판정을 양팔·한삼 소매를 따라가게 (DEC-086 5항 대체)
- [DEC-131](Decisions/EnemyMiniBoss01/DEC-131.md) 2026-12-04 P01 회전 발차기를 다리로 판정, 판정 시각을 발차기에 맞춤
- [DEC-149](Decisions/EnemyMiniBoss01/DEC-149.md) 2026-12-05 페이즈 2 연못 전장 — 전장 이동·전환 8초·건너뛰기·재도전 단축 (1단계)
- [DEC-150](Decisions/EnemyMiniBoss01/DEC-150.md) 2026-12-05 페이즈 2 전환 2단계 — 소유자 달리기 지시 RPC·보스 뛰어들기·컷 샷 형식 확장
- [DEC-151](Decisions/EnemyMiniBoss01/DEC-151.md) 2026-12-05 페이즈 2 전환 3단계 — 정자 붕괴 무대 연출·전환 10초·샷 흔들림·이동 전 구역 지점
- [DEC-152](Decisions/EnemyMiniBoss01/DEC-152.md) 2026-12-05 페이즈 2 — 무너진 경회루로 바꿔치기 (화이트아웃 순간, 아트 씬 수정 없음)
- 관련: [DEC-083](Decisions/CombatRules/DEC-083.md) 강공격 = 백어택, 원거리 = 약점 부위 표식 조건, [DEC-067](Decisions/CombatRules/DEC-067.md) 태세: 보스별 감소 표·단독 적중 축적 끄기

### 미니보스 2 — `Decisions/EnemyMiniBoss02/`

- [DEC-120](Decisions/EnemyMiniBoss02/DEC-120.md) 2026-12-01 범위(임시 모델·주인공 클립·목 약점) + 공용 판정 규칙: 본 체인·피해 쿨타임·타별 패링·첫 접촉 가드·금지 조합
- [DEC-121](Decisions/EnemyMiniBoss02/DEC-121.md) 2026-12-01 상모 끈: 시간값 판정 체인 + 매직클로스 끝 더미, 움직임은 데이터 곡선
- [DEC-122](Decisions/EnemyMiniBoss02/DEC-122.md) 2026-12-01 두뇌: 물러나기 막힘 규칙 + 판정 공격의 곡선 이동
- [DEC-123](Decisions/EnemyMiniBoss02/DEC-123.md) 2026-12-01 데이터·프리팹: 생성 도구 + 전투 전 신호는 애니메이터 드라이버로
- [DEC-147](Decisions/EnemyMiniBoss02/DEC-147.md) 2026-12-05 v6 모델: 징·팔 분리, P2 감은 눈+피눈물 + 들썩임 셰이프 키(기획 변경), 옷자락 MeshCloth
- [DEC-148](Decisions/EnemyMiniBoss02/DEC-148.md) 2026-12-05 페이즈 2 컷(기획 추가)·전환 4초(수치 변경)·텍스처 번짐 셰이더·손 UV/손목 수리
- [DEC-153](Decisions/EnemyMiniBoss02/DEC-153.md) 2026-12-05 공격 판정 정확도: 소고 보조 막대 끔·쓸기·판정 시각, 상모 끈 바깥 구간 쓸기
- [DEC-154](Decisions/EnemyMiniBoss02/DEC-154.md) 2026-12-05 상모 끈 4.5m(기획 3m와 다름)·P01~P03 내림 각
- [DEC-155](Decisions/EnemyMiniBoss02/DEC-155.md) 2026-12-05 P04 판정을 착지로(1.95/.4/.25), 반격 불가 경고 미적용
- [DEC-156](Decisions/EnemyMiniBoss02/DEC-156.md) 2026-12-05 P03 피해 쿨타임 0.45초·타당 피해 16 (기획 1초·24와 다름)
- [DEC-175](Decisions/EnemyMiniBoss02/DEC-175.md) 2026-12-09 등장 컷씬: 줄타기 → 얼굴 → 프롭 → 뛰어내려 끈으로 땅 치기, 컷씬 때만 호스트가 보스를 줄 앞으로 옮김(2판), 컷씬 공용 확장(씬 기준점·박자 끈 곡선·시작 자리)
- [DEC-196](Decisions/EnemyMiniBoss02/DEC-196.md) 2026-12-12 페이즈 2 컷도 건너뛰기 가능(전원 동의·같은 안내) — DEC-148 "건너뛰기 없음" 변경
- [DEC-198](Decisions/EnemyMiniBoss02/DEC-198.md) 2026-12-13 배경음악 2곡(페이즈별·반복)·효과음 연결

### 보스 공통 — `Decisions/EnemyBoss/`

- [DEC-113](Decisions/EnemyBoss/DEC-113.md) 2026-11-30 보스 규칙 상속 구조 — 보스별 파일 분리
- [DEC-146](Decisions/EnemyBoss/DEC-146.md) 2026-12-05 전멸 리셋 뒤 보스는 전투 구역이 한 번 비어야 다시 시작
- [DEC-182](Decisions/EnemyBoss/DEC-182.md) 2026-12-10 미니보스 2 상급 보상·미니보스 약점 전신 무작위·미니보스 1 재도전 컷씬 없음·넋 미니보스 정식 모델·연희 넋·공격 중간 느린 구간
- [DEC-195](Decisions/EnemyBoss/DEC-195.md) 2026-12-12 보스 사망 연출 — 몸 표면에서 입자로 분해되어 사라짐 (미니보스 1·2, 최종보스)
- [DEC-218](Decisions/EnemyBoss/DEC-218.md) 2026-12-14 보스 타겟 = 누적 피해 비율 추첨, 같은 사람 3연속 뒤 강제 교체 (DEC-066 ④·DEC-084 ③ 일부 대체)

### 최종보스 — `Decisions/EnemyFinalBoss/`

- [DEC-107](Decisions/EnemyFinalBoss/DEC-107.md) 2026-11-27 최종보스 국무: 개발 범위·단계 진행·보스 규칙 코어 확장
- [DEC-116](Decisions/EnemyFinalBoss/DEC-116.md) 2026-12-01 등장 시네마틱, 전원 동의 건너뛰기(보스 컷씬 공통, DEC-071 일부 대체), 첫 만남에만 재생
- [DEC-118](Decisions/EnemyFinalBoss/DEC-118.md) 2026-12-01 전투 배경음악(반복 없음·페이드), 정식 문 모델, 문 닫힘 소리
- [DEC-119](Decisions/EnemyFinalBoss/DEC-119.md) 2026-12-02 원거리 투사체 불꽃 나비·초승달 경로(타겟 거리 RPC 동기화)·Projectile 상속 구조
- [DEC-125](Decisions/EnemyFinalBoss/DEC-125.md) 2026-12-02 나비 투사체 유도탄화(타겟 RPC 동기화, 회전 속도 제한, 막판 직진)
- [DEC-126](Decisions/EnemyFinalBoss/DEC-126.md) 2026-12-02 보스 전투 시작 대기 시간(EngageGraceSeconds, 국무 3초)
- [DEC-137](Decisions/EnemyFinalBoss/DEC-137.md) 2026-12-02 넋 소환은 국무의 부채질 행동으로 (소환 회차에는 국무 공격 쉼)
- [DEC-142](Decisions/EnemyFinalBoss/DEC-142.md) 2026-12-04 등장 오프닝: 뒷모습에서 춤추며 돌아섬, 춤 구간 2컷, 인트로 12 → 24.5초
- [DEC-144](Decisions/EnemyFinalBoss/DEC-144.md) 2026-12-04 원거리 2(P06) 영상 박자 2.8초(발사 0.9·1.5·2.1), Blender 클립 수평 이동을 자세에 남김(`rootXZInPose`)
- [DEC-158](Decisions/EnemyFinalBoss/DEC-158.md) 2026-12-06 원거리 1·2를 칼 휘두르기 클립으로(발사 = 휘두름), 걷기 클립 수평 이동 빼기, 소매 천 풀기
- [DEC-168](Decisions/EnemyFinalBoss/DEC-168.md) 2026-12-07 근정전을 조각 프리팹으로 나눠 개발자가 직접 배치 (원본은 끔, MeshCollider 유지, 프로브 기준점 하나)
- [DEC-169](Decisions/EnemyFinalBoss/DEC-169.md) 2026-12-07 근정전을 칸 반복으로 9×11칸으로 넓히고 마당·전투 구역·시네마틱·NavMesh를 맞춤 (DEC-168 배치 주체 대체)
- [DEC-170](Decisions/EnemyFinalBoss/DEC-170.md) 2026-12-07 최종보스 몸 1.5배(공격 범위 그대로), 근정전 1.5배(DEC-169 크기 대체), 오프닝 등장은 정면샷·카메라 벽 당김, 마무리 차렷, 공통 회피 4m
- [DEC-171](Decisions/EnemyFinalBoss/DEC-171.md) 2026-12-08 적 공격 준비동작(클립 앞부분 느리게, `LeadClipSeconds`·`LeadSpeed`), 국무 5연격 첫 동작에 적용, 나비 유도 완화, 등장 춤 절반
- [DEC-174](Decisions/EnemyFinalBoss/DEC-174.md) 2026-12-09 공격 사이 쿨타임에 타겟 기준 횡이동, 가까운 벽 반대쪽
- [DEC-184](Decisions/EnemyFinalBoss/DEC-184.md) 2026-12-10 1 → 2페이즈 각성 연출 5초(컷·Blender 각성 클립·기운 폭발), 재도전 2초 짧은 폭발, 2페이즈 붉은 기운·눈빛 유지
- [DEC-187](Decisions/EnemyFinalBoss/DEC-187.md) 2026-12-10 넋은 나타나는 동안 대상 따라감(소환 메시지에 대상 ID), 연희 넋 좌우 상모 제외
- [DEC-208](Decisions/EnemyFinalBoss/DEC-208.md) 2026-12-12 돌진을 벽력일섬으로 (준비 자세 → 초고속 관통, 경로 판정, 패링·가드 가능)
- 관련: [DEC-132](Decisions/ParryGuard/DEC-132.md) 나비 투사체 패링·가드 허용, 패링 성공 시 입력 기력 환불, [DEC-133](Decisions/Network/DEC-133.md) 적 투사체 호스트 발사·위치 동기화, [DEC-134](Decisions/Network/DEC-134.md) 적 투사체 발사만 호스트·각 피어 비행

### 아이템·인벤토리 — `Decisions/Inventory/`

- [DEC-011](Decisions/Inventory/DEC-011.md) 2026-10-30 슬롯·줍기(E)·사용(R)·락온 대상
- [DEC-023](Decisions/Inventory/DEC-023.md) 2026-11-04 2인 공유 인벤토리
- [DEC-024](Decisions/Inventory/DEC-024.md) 2026-11-04 인벤토리 UI 리디자인 (한국풍)
- [DEC-034](Decisions/Inventory/DEC-034.md) 2026-11-04 줍기 아이템 테두리 강조 [임시]
- [DEC-052](Decisions/Inventory/DEC-052.md) 2026-11-08 인벤토리 UI 섹션 재구성
- [DEC-053](Decisions/Inventory/DEC-053.md) 2026-11-08 장비 점유 배타 플래그 (DEC-054로 대체)
- [DEC-054](Decisions/Inventory/DEC-054.md) 2026-11-08 장비 점유 = 수량 기준
- [DEC-055](Decisions/Inventory/DEC-055.md) 2026-11-09 아이템 드롭 (드래그 1개)
- [DEC-102](Decisions/Inventory/DEC-102.md) 2026-11-27 인벤토리 개인 소유 전환 (DEC-023·054 대체)
- [DEC-103](Decisions/Inventory/DEC-103.md) 2026-11-27 장신구 구조·체감 중첩·착용자 보정·구간 대체 규칙
- [DEC-105](Decisions/Inventory/DEC-105.md) 2026-11-27 미니보스 보상: 보스 자리 드랍·상급 15종·지급 기록 저장 (Version 4)
- [DEC-178](Decisions/Inventory/DEC-178.md) 2026-12-10 장신구 장착 칸 최대 3칸
- [DEC-217](Decisions/Inventory/DEC-217.md) 2026-12-13 체력이 가득하면 회복약을 쓰지 않음
- 관련: [DEC-010](Decisions/WeaponControls/DEC-010.md) 조작 키·장비·락온·작업 절차, [DEC-094](Decisions/UI/DEC-094.md) 퀵슬롯 1칸 (회복약·R)

### 사망·부활·저장 — `Decisions/Progression/`

- [DEC-007](Decisions/Progression/DEC-007.md) 2026-10-30 표식 쿨타임 개인 적용 외 (전투·저장·진행)
- [DEC-018](Decisions/Progression/DEC-018.md) 2026-11-01 사망·부활·체크포인트 규칙 (①③ 동료 부활·리필 → DEC-161로 대체, ① 부활은 DEC-176으로 복원)
- [DEC-019](Decisions/Progression/DEC-019.md) 2026-11-01 체크포인트 스냅샷 JSON
- [DEC-176](Decisions/Progression/DEC-176.md) 2026-12-10 동료 근접 부활 복원(3m·4초·HP 50%), 구역 입구 체크포인트(보스 처치로는 안 켬), 금군 HP 250·막기 4대·3연타 클립, 표식 12초, 약점 20초, 강공격 전진
- [DEC-186](Decisions/Progression/DEC-186.md) 2026-12-10 부활 범위 원(URP 데칼, Screen Space)·부활 중/완료 연출
- [DEC-215](Decisions/Progression/DEC-215.md) 2026-12-13 경회루 부활 자리를 다리 앞으로·연못 경사·길 안내 등롱
- [DEC-219](Decisions/Progression/DEC-219.md) 2026-12-14 보스를 처치하면 회복약을 가득 채움
- 관련: [DEC-006](Decisions/CombatRules/DEC-006.md) 표식 쿨타임·패링 불가 공격·체크포인트

### UI·HUD — `Decisions/UI/`

- [DEC-021](Decisions/UI/DEC-021.md) 2026-11-02 전투 HUD 구현 방식
- [DEC-058](Decisions/UI/DEC-058.md) 2026-11-11 UI 배칭 (아틀라스·Canvas 분리)
- [DEC-091](Decisions/UI/DEC-091.md) 2026-11-22 보스 체력바 (미니보스 1 디자인, 보스 공용 구조)
- [DEC-094](Decisions/UI/DEC-094.md) 2026-11-23 퀵슬롯 1칸: 회복약·R 키 표시·SA_UI_Inventory 재사용
- [DEC-143](Decisions/UI/DEC-143.md) 2026-12-04 스폰 구역 튜토리얼 퀘스트: 오른쪽 카드·각자 진행·실전 금군·시작 지점 이동 — 카드·Z01 단계·연습 금군은 DEC-145로 대체
- [DEC-145](Decisions/UI/DEC-145.md) 2026-12-04 튜토리얼 기획안 적용: Z02 남쪽 TUT01~06·왼쪽 튜토리얼 창·인벤토리 Tab·ESC 메뉴·스테이터스와 TUT05·TUT06 보스 전 모달
- [DEC-159](Decisions/UI/DEC-159.md) 2026-12-06 UI 명세서 1단계: Button01·확인 팝업·키 안내·창 규칙(Esc 순서·사망 시 닫기·0.15초), 시작 화면·ESC 메뉴 적용, 메뉴 인벤토리 버튼 복구
- [DEC-160](Decisions/UI/DEC-160.md) 2026-12-06 UI 명세서 2단계 HUD: 게이지 줄어든 구간, 보스 바 명세 배치(옛 프레임 제거), 전투 중 몹 HP, 보스 연계 표식, 알림 3개, 줍기 안내 1m, 퀵슬롯
- [DEC-161](Decisions/UI/DEC-161.md) 2026-12-06 UI 명세서 3단계: 사망(잠식)·관전·전멸(둘 다 부활하기)·퇴마 성공, 동료 부활 제거·보스 처치 때 체크포인트 복귀
- [DEC-162](Decisions/UI/DEC-162.md) 2026-12-06 UI 명세서 4A: 시작 화면(요무 로고)·로딩 화면(실제 진행률)·16:9 해상도·재시작 로딩, 보스·플레이어 통합 테두리
- [DEC-163](Decisions/UI/DEC-163.md) 2026-12-06 게이지 두께 24/14·통합 테두리 제거·보스 바 70px 내림·보스 바 채도 35% 낮춤 (DEC-162 ⑦ 대체)
- [DEC-164](Decisions/UI/DEC-164.md) 2026-12-06 연계 표식 모양을 DEC-083 초안(남은 시간 원·마름모·글자·소유자 색)으로, 위치(보스에 붙음)·보스만은 명세대로 (DEC-160 ⑤ 모양 대체)
- [DEC-166](Decisions/UI/DEC-166.md) 2026-12-07 UI 명세서 4B: 로딩 뒤 다이얼로그·사주 확인(둘 다 준비해야 시작), 오행 색 명세값으로 교체
- [DEC-167](Decisions/UI/DEC-167.md) 2026-12-07 UI 명세서 5단계: 인벤토리·스테이터스 명세대로 교체, 창을 연 채 플레이, 보관함 개수 기준 20칸
- [DEC-172](Decisions/UI/DEC-172.md) 2026-12-09 튜토리얼을 스폰 장소에서 시작: Z01 전용 엄폐물·튜토리얼 금군(튜토리얼 뒤 퇴장), Z02 금군 반납
- [DEC-177](Decisions/UI/DEC-177.md) 2026-12-10 튜토리얼 마무리 조정: 돌진 제자리 재시도·흥례문 안내·물약 5개 시작·시작 대사 제거·동료 깨우기 안내
- [DEC-179](Decisions/UI/DEC-179.md) 2026-12-10 게임 중 ESC 설정 = 메인 메뉴 설정 패널 재사용 (설정 위 타이틀 겹침 수정)
- [DEC-183](Decisions/UI/DEC-183.md) 2026-12-10 인트로 시네마틱: 게임 씬 먼 곳의 침전 세트 프리팹 + 기획안 컷·대사, 대사·스킵 같이 보기 (DEC-166 ②·DEC-177 ④ 대체)
- [DEC-185](Decisions/UI/DEC-185.md) 2026-12-10 ESC 메뉴(스테이터스 포함)가 열린 동안 이동·전투 입력 차단, 인벤토리는 플레이 가능 유지 (DEC-167 일부 대체)
- [DEC-188](Decisions/UI/DEC-188.md) 2026-12-11 인벤토리·스테이터스·공용 팝업 어두운 톤(무채색 바탕·회백 글자·주사색 강조), 대비 하한 테스트 — 대화·사주 확인·튜토리얼·사망·HUD·보스 이름·로딩까지 확장
- [DEC-189](Decisions/UI/DEC-189.md) 2026-12-11 로비·끝 화면 굿판 톤: 검은 한지 바탕·붓 버튼·부적 글자 칸·끝 도장(終·斷), 문구를 `DA_LobbyUi`로
- [DEC-193](Decisions/UI/DEC-193.md) 2026-12-11 명식 결과 창: 부적 기둥·일주 인장·붓선, 오행 색은 먹을 섞은 안료 색 (DEC-166 색 값 대체)
- [DEC-194](Decisions/UI/DEC-194.md) 2026-12-11 스킵 안내 통일: 소지 의식·보스 컷씬도 인트로 대사와 같은 [ESC] 스킵하기(오른쪽 아래, `SkipHintWidget`)
- [DEC-202](Decisions/UI/DEC-202.md) 2026-12-12 튜토리얼 맨 앞에 체력·기력 확인 안내
- [DEC-204](Decisions/UI/DEC-204.md) 2026-12-13 인트로 장면 E: 근정전 어좌의 왕 3컷·페이드 전부 검은색·상궁의 보따리 대사 (DEC-183 ②⑤ 일부 대체)
- [DEC-205](Decisions/UI/DEC-205.md) 2026-12-13 엔딩 시네마틱: 근정전 컷씬 → 수묵화 6장 → 타이틀 (DEC-107 왕 고개 드는 연출 대체)
- [DEC-207](Decisions/UI/DEC-207.md) 2026-12-13 인트로 대화: 형제가 고개만 돌려 상궁을 보고 부탁 대사에 끄덕임
- [DEC-197](Decisions/UI/DEC-197.md) 2026-12-13 보스 안내 창: 미니보스 1·2·최종보스에 연결, 카테고리 한 장씩 넘기기 (DEC-145 TUT06 모달 대체)
- [DEC-199](Decisions/UI/DEC-199.md) 2026-12-13 인벤토리·스테이터스 막대: 단색 사각형 대신 먹 붓획 (DEC-167 빗금 부분 대체)
- [DEC-209](Decisions/UI/DEC-209.md) 2026-12-12 왼쪽 위 체력·기력 바 제거, 기력은 캐릭터 옆 원형 게이지
- [DEC-210](Decisions/UI/DEC-210.md) 2026-12-12 체력 = 따라다니는 오행주머니의 끈 길이
- [DEC-214](Decisions/UI/DEC-214.md) 2026-12-13 튜토리얼: 빗나간 회피도 실패로 세기·락온·점프 안내·F1 안내
- [DEC-216](Decisions/UI/DEC-216.md) 2026-12-13 화면 밝기 슬라이더·기본 밝기 조금 올림 (감마)
- [DEC-222](Decisions/UI/DEC-222.md) 2026-12-14 튜토리얼 금군이 멈춰도 막히지 않게: 원인 수정·재배치·자동 통과
- [DEC-223](Decisions/UI/DEC-223.md) 2026-12-14 엔딩 컷마다 크레딧 하나 (DEC-205 ⑥ 일부 대체)
- [DEC-224](Decisions/UI/DEC-224.md) 2026-12-15 보스 체력바 프레임(피 묻은 제단)·공격 직전과 피격 때 소리 없이 흔들리는 방울 (DEC-163 ① 대체)
- [DEC-225](Decisions/UI/DEC-225.md) 2026-12-17 미니보스 1(여령) 체력바에도 방울 (DEC-224 4항 대체)
- 관련: [DEC-022](Decisions/Network/DEC-022.md) 닉네임·플레이어 슬롯 자동 지정·동기화, [DEC-024](Decisions/Inventory/DEC-024.md) 인벤토리 UI 리디자인 (한국풍), [DEC-032](Decisions/Bow/DEC-032.md) 어깨 너머 조준·조준선, [DEC-035](Decisions/Bow/DEC-035.md) 조준점 단순화 (롤백), [DEC-037](Decisions/Bow/DEC-037.md) 차징 게이지 조준점·활시위 소리, [DEC-052](Decisions/Inventory/DEC-052.md) 인벤토리 UI 섹션 재구성, [DEC-055](Decisions/Inventory/DEC-055.md) 아이템 드롭 (드래그 1개), [DEC-057](Decisions/Network/DEC-057.md) 게임 흐름·씬 구성 (메인→로비→로딩→게임→엔딩), [DEC-059](Decisions/Saju/DEC-059.md) 명식 출처: 본명 일주 + 무작위 운, [DEC-069](Decisions/Network/DEC-069.md) 거리별 볼륨 보이스챗 (Vivox), [DEC-073](Decisions/EnemyMiniBoss01/DEC-073.md) 등장 연출 묶음 2: 시네마틱 카메라·레터박스, [DEC-089](Decisions/EnemyMiniBoss01/DEC-089.md) 보스 처치 승리 배너

### 카메라 — `Decisions/Camera/`
- [DEC-117](Decisions/Camera/DEC-117.md) 2026-12-01 카메라를 가리는 벽 반투명화 (3·4항은 DEC-136로 대체)
- [DEC-136](Decisions/Camera/DEC-136.md) 2026-12-02 벽 투명화를 캐릭터 주변 구멍(디더 셰이더) + 구멍 자리 90% 반투명 덧그리기로
- 관련: [DEC-032](Decisions/Bow/DEC-032.md) 어깨 너머 조준·조준선, [DEC-073](Decisions/EnemyMiniBoss01/DEC-073.md) 등장 연출 묶음 2: 시네마틱 카메라·레터박스

### 아트 방향·3D 에셋 제작 — `Decisions/Art/`
- [DEC-100](Decisions/Art/DEC-100.md) 2026-11-27 실사·톤앤매너·3D 에셋 제작 규칙·프롬프트 템플릿
- [DEC-101](Decisions/Art/DEC-101.md) 2026-11-27 아트 담당 부재 — 기능 작업 계획·구현에 아트를 함께 넣는다
- [DEC-114](Decisions/Art/DEC-114.md) 2026-11-30 캐릭터 본체는 힉스필드 멀티뷰 + Meshy 리깅, 소품은 VARCO
- [DEC-115](Decisions/Art/DEC-115.md) 2026-11-30 보스 천 물리는 MagicaCloth2 MeshCloth + 규칙으로 만든 페인트맵
- [DEC-135](Decisions/Art/DEC-135.md) 2026-12-04 일반몹 천 물리는 부위 분리 없이 한 메시 + 마스크, 깃털은 뼈를 넣어 BoneSpring
- [DEC-138](Decisions/Art/DEC-138.md) 2026-12-04 주인공 활은 나무 장궁, 기존 아처 활 리그를 쓰는 프리팹 베리언트
- [DEC-139](Decisions/Art/DEC-139.md) 2026-12-04 영상 동작은 색 구분 마네킹 영상(Kling) → MediaPipe → 휴머노이드 클립 (국무 굿 춤) — 1항은 DEC-141로 대체
- [DEC-141](Decisions/Art/DEC-141.md) 2026-12-04 애니메이션은 동세 추출 없이 Blender 키 자세 + IK → 뼈 회전 JSON → Unity 자동 굽기

## 기록 절차
1. **기능 폴더 고르기**: 위 목록에서 주 기능 하나를 정한다. 맞는 폴더가 없으면 기능 단위가 분명할 때만 새 폴더와 섹션을 만들고, 애매하면 개발자에게 묻는다.
2. **번호 정하기**: ID는 폴더와 상관없이 전체에서 하나인 일련번호 `DEC-NNN`이다. 기록 직전에 **서버 최신** 색인의 마지막 번호를 확인한다 (`cm cat "serverpath:/Docs/AI/DECISIONS.md#br:/main"`, 새 구조 체크인 전이면 서버의 옛 색인 표). 다른 사람이 같은 번호를 먼저 체크인했으면 나중에 체크인하는 쪽이 재번호하고 문서 참조를 함께 고친다. 체크인 직전에도 다시 확인한다 (`UVCS_WORKFLOW.md` "체크인 직전 — 결정 번호 확인").
3. **두 곳에 기록**: `Decisions/<기능>/DEC-NNN.md` 파일을 만들고(제목 → 기능·관련 → 날짜·영역 → 결정·근거·상태·영향 문서/코드), 이 색인의 해당 섹션에 **한 줄**(링크·날짜·짧은 제목)만 추가한다. 긴 설명·상태는 색인에 쓰지 않는다. 관련 기능 섹션의 "관련" 줄에도 링크를 추가한다.
4. **변경·대체**: 결정이 바뀌면 기존 파일을 지우지 말고 새 결정 파일에 "DEC-NNN 대체/일부 대체"를 적고, 옛 파일 상태에 대체 관계를 한 줄 남긴다.
5. 결정 전에는 대안과 위험을 개발자에게 제시한다 (CLAUDE.md §3).
