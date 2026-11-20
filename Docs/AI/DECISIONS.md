# 승인된 설계 결정 — 색인

승인된 결정만 기록한다. 제안이나 미확정 선택은 승인된 결정처럼 기록하지 않는다.
[2026-11-04 변경] 결정 본문은 **카테고리 파일**(`Decisions/*.md`)에 있다. 이 파일은 카테고리 안내·전체 ID 색인·기록 절차만 둔다 (개발자 지시).

## 카테고리

| 카테고리 | 파일 | 범위 |
|---|---|---|
| 전투 | [`Decisions/Combat.md`](Decisions/Combat.md) | 전투 규칙(표식·태세·그로기·패링·반격·사주), 조작·입력, 락온, 무기 구조(전략 패턴), 전투 수치 데이터 |
| 아이템·인벤토리 | [`Decisions/Inventory.md`](Decisions/Inventory.md) | 아이템 줍기·사용·장비 해금, 공유 인벤토리, 인벤토리 UI |
| 사망·부활·저장·진행 | [`Decisions/Progression.md`](Decisions/Progression.md) | 사망·부활, 체크포인트, 저장·이어하기, 진행 단계 |
| 네트워크·세션 | [`Decisions/Network.md`](Decisions/Network.md) | 세션·릴레이·호스트 구조, Steam 대비, 플레이어 식별·동기화 |
| 캐릭터·애니메이션·연출 | [`Decisions/CharacterAnimation.md`](Decisions/CharacterAnimation.md) | 캐릭터 모델, 애니메이션 세트·루트 모션, 무기 장착 모양, 사운드·이펙트 연출 |
| UI·HUD | [`Decisions/UI.md`](Decisions/UI.md) | 전투 HUD, 화면 표시 방식 (인벤토리 UI는 아이템·인벤토리) |
| 프로젝트·개발 원칙 | [`Decisions/Project.md`](Decisions/Project.md) | 코드 구조·네이밍·패키지, 테스트 자동화, 하드코딩 지양 등 개발 원칙 |

## 전체 ID 색인

| ID | 날짜 | 제목(영역) | 카테고리 | 관련 카테고리 | 상태 |
|---|---|---|---|---|---|
| DEC-001 | 2026-10-30 | 네트워크 | [네트워크·세션](Decisions/Network.md) |  | approved |
| DEC-002 | 2026-10-30 | 전투 규칙 | [전투](Decisions/Combat.md) |  | approved (표식 모델은 DEC-004로 대체) |
| DEC-003 | 2026-10-30 | 전투 규칙 | [전투](Decisions/Combat.md) |  | approved |
| DEC-004 | 2026-10-30 | 전투 규칙 | [전투](Decisions/Combat.md) |  | approved |
| DEC-005 | 2026-10-30 | 네트워크 | [네트워크·세션](Decisions/Network.md) |  | approved (요구사항) |
| DEC-006 | 2026-10-30 | 전투·네트워크 | [전투](Decisions/Combat.md) | 네트워크 | approved |
| DEC-007 | 2026-10-30 | 전투·저장·진행 | [사망·부활·저장·진행](Decisions/Progression.md) | 전투 | approved |
| DEC-008 | 2026-10-30 | 코드 구조·네이밍·패키지 | [프로젝트·개발 원칙](Decisions/Project.md) |  | 개발자 답변 (이 세션 질문 §4-1~5 및 추가 2문항) |
| DEC-009 | 2026-10-30 | 전투 구현·에셋·조작 | [전투](Decisions/Combat.md) | 캐릭터·애니메이션 | approved |
| DEC-010 | 2026-10-30 | 조작·장비·락온·절차 | [전투](Decisions/Combat.md) | 아이템 | 개발자 지시 6항목 + 질문 3항목 답변 |
| DEC-011 | 2026-10-30 | 아이템·락온 | [아이템·인벤토리](Decisions/Inventory.md) | 전투(락온) | approved |
| DEC-012 | 2026-10-30 | 전투 입력 | [전투](Decisions/Combat.md) |  | approved (③ 패링 부분은 DEC-041로 대체) |
| DEC-013 | 2026-10-30 | 전투 규칙 (Phase B 준비) | [전투](Decisions/Combat.md) |  | approved (①②), deferred (③) |
| DEC-014 | 2026-10-30 | 전투 구조 | [전투](Decisions/Combat.md) |  | approved |
| DEC-015 | 2026-10-31 | Phase B 규칙 코어 | [전투](Decisions/Combat.md) |  | approved (착수), 선택 ①②⑤는 개발자 확인 대기 |
| DEC-016 | 2026-10-31 | 테스트 자동화 | [프로젝트·개발 원칙](Decisions/Project.md) | 네트워크 | approved |
| DEC-017 | 2026-11-01 | Phase C 데이터 분리 | [전투](Decisions/Combat.md) | 프로젝트 | approved |
| DEC-018 | 2026-11-01 | 사망·부활·체크포인트 | [사망·부활·저장·진행](Decisions/Progression.md) |  | approved (규칙), 수치·관전 카메라·부활 중 행동 제한은 확인 대기 |
| DEC-019 | 2026-11-01 | 체크포인트 스냅샷 (Phase F) | [사망·부활·저장·진행](Decisions/Progression.md) |  | approved |
| DEC-020 | 2026-11-02 | 플레이어 연출 (사운드·이펙트) | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) |  | approved (착수), 선택 ①~③은 개발자 확인 대기 |
| DEC-021 | 2026-11-02 | 전투 HUD | [UI·HUD](Decisions/UI.md) |  | approved |
| DEC-022 | 2026-11-02 | 플레이어 식별·HUD | [네트워크·세션](Decisions/Network.md) | UI | approved |
| DEC-023 | 2026-11-04 | 2인 공유 인벤토리 | [아이템·인벤토리](Decisions/Inventory.md) |  | approved (구현됨, Play 1인 PASS 2026-11-04), 2인 검증 NOT RUN, ⑥ 서버 권한 전환은 확인 대기 |
| DEC-024 | 2026-11-04 | 인벤토리 UI 리디자인 | [아이템·인벤토리](Decisions/Inventory.md) | UI | approved (구현됨), Play 검증 NOT RUN |
| DEC-025 | 2026-11-03 | 애니메이션·이동 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | approved |
| DEC-026 | 2026-11-03 | 무기·애니메이션 구조 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투(무기) | approved |
| DEC-027 | 2026-11-03 | 개발 원칙 | [프로젝트·개발 원칙](Decisions/Project.md) |  | approved |
| DEC-028 | 2026-11-04 | 캐릭터 모델 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) |  | approved |
| DEC-029 | 2026-11-04 | 애니메이션·이동 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | approved |
| DEC-030 | 2026-11-04 | 애니메이션·이동 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | approved (구현), 정지 방식은 DEC-031로 일부 대체 |
| DEC-031 | 2026-11-04 | 애니메이션·이동 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | approved |
| DEC-032 | 2026-11-04 | 활 조준 (어깨 너머) | [전투](Decisions/Combat.md) | 캐릭터·애니메이션(카메라), UI(조준선) | approved (구현), Play NOT RUN |
| DEC-033 | 2026-11-04 | 활 전투 확장 (한조식) | [전투](Decisions/Combat.md) | 캐릭터·애니메이션(카메라·화살 모델), UI(낙차 조준선) | approved (구현), Play NOT RUN |
| DEC-034 | 2026-11-04 | 줍기 아이템 테두리 강조 [임시] | [아이템·인벤토리](Decisions/Inventory.md) | 캐릭터·애니메이션·연출 | approved (임시), Play NOT RUN |
| DEC-035 | 2026-11-04 | 활 조준점 단순화 (롤백) | [전투](Decisions/Combat.md) | UI(조준점) | approved (구현), Play NOT RUN |
| DEC-036 | 2026-11-04 | VARCO Sound 플러그인 (로컬 전용) | [프로젝트·개발 원칙](Decisions/Project.md) | 캐릭터·애니메이션·연출(효과음) | approved, 플러그인 제거됨(규칙 유지) |
| DEC-037 | 2026-11-04 | 활 차징 게이지 조준점 + 활시위 소리 | [전투](Decisions/Combat.md) | UI(조준점), 캐릭터·애니메이션·연출(효과음) | approved (구현), 개발자 Play 테스트 |
| DEC-038 | 2026-11-04 | UVCS Update·병합·체크인은 개발자 직접 | [프로젝트·개발 원칙](Decisions/Project.md) | — | approved |
| DEC-039 | 2026-11-04 | 최적화 전·후 결과 비교 보고 | [프로젝트·개발 원칙](Decisions/Project.md) | — | approved |
| DEC-040 | 2026-11-04 | 적 앞 정지 대상 탐색 방식 검토 (레지스트리·격자 vs 물리 쿼리) | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | rolled back — 물리 쿼리 유지, 측정 기록 보존 |
| DEC-041 | 2026-11-06 | 공격 중 패링 캔슬 (무기별 플래그) | [전투](Decisions/Combat.md) | — | approved (구현), Play NOT RUN |
| DEC-042 | 2026-11-06 | 연타 후딜 캔슬 (무기 데이터) | [전투](Decisions/Combat.md) | — | approved (구현), Play NOT RUN |
| DEC-043 | 2026-11-06 | 활 애니메이션 세트 (궁수 클립) | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 | approved (구현), Play NOT RUN |
| DEC-044 | 2026-11-06 | 상하체 분리(충전 자세)·방향별 이동 블렌드 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투, 네트워크(파라미터 동기화) | approved (구현). 상체 레이어·충전 동기화·이동 방향값은 DEC-045로 대체 |
| DEC-045 | 2026-11-06 | 상체 충전 레이어 가중치 방식·충전 시작/끝 이벤트 동기화·활 왼손 장착 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투, 네트워크(NetworkVariable 추가·파라미터 제외) | approved (개발자 Play 피드백·지시), Play NOT RUN |
| DEC-046 | 2026-11-06 | 쌍검 달리기 루프 튐 수정·활 조준 척추 보정·아처 활 메시·시위 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투(발사 위치), 아트 임포트 설정(쌍검 클립 8개) | approved (개발자 지시), Play NOT RUN |
| DEC-047 | 2026-11-06 | 패링 전방 범위(기본 60°)·활 크기·시위 잡기·날개 휨·줍기 아이템 활 교체 | [전투](Decisions/Combat.md), [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투 규칙(패링 판정), 아이템 프리팹 | approved (개발자 지시), Play NOT RUN |
| DEC-048 | 2026-11-07 | 활 당기는 손 IK (시위를 잡고 당기기)·클립 자세 완료 비율·클립 날개 굽힘 무시 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 애니메이션 세트 데이터 | approved (개발자 플랜 승인), Play NOT RUN |
| DEC-049 | 2026-11-07 | 레벨 = 시스템 씬 + 아트 씬 Additive (각 피어 로컬 로드, NGO 클라이언트 동기화 Additive, 아트 씬 활성, 아트 카메라 런타임 끔, 에디터 자동 열기) | [네트워크·세션](Decisions/Network.md) | 프로젝트(씬 구성·빌드 설정), 아트(LV_ART_* 씬) | approved (개발자 선택 4문항), Play NOT RUN |
| DEC-050 | 2026-11-07 | 사주 스탯 기여: 명식 생성·스킬 5종 배율 규칙 + DA_SajuStat(산출 채널 목록), 전투 미연결 | [전투](Decisions/Combat.md) | 네트워크·저장(연결 시 명식 8바이트) | approved, 미연결 (EditMode PASS) |
| DEC-051 | 2026-11-07 | 모든 공격에 넉백·그로기 축적량 데이터(`FHitImpact`), 단독 적중도 그로기 게이지(태세) 축적, 적 공격 넉백(플레이어), 그로기 애니메이션 Any State 전이, 점프 기력 소모 | [전투](Decisions/Combat.md) | 캐릭터·애니메이션(AC_Enemy 전이), 네트워크(호스트 넉백 적용) | approved (구현), EditMode 230/230 PASS, Play NOT RUN. 구현 선택 ②③④ 확인 대기. 단독 적중 축적은 DEC-067로 적마다 끌 수 있게 일부 대체 |
| DEC-052 | 2026-11-08 | 인벤토리 UI 섹션 재구성 (탭·엽전 제거, 물약/장비/획득 아이템, P1·P2, 우리 사주 탭) | [아이템·인벤토리](Decisions/Inventory.md) | UI·HUD | approved (구현됨, Play 1인 PASS, 2인 NOT RUN; 장비 점유는 DEC-053) |
| DEC-053 | 2026-11-08 | 장비 점유 — `bExclusiveEquip` 장비만 한 번에 한 명 (DEC-023 ① 일부 변경) | [아이템·인벤토리](Decisions/Inventory.md) | 전투, 네트워크·세션 | DEC-054로 대체 (배타 플래그 폐기) |
| DEC-054 | 2026-11-08 | 장비 점유 = 수량 기준(장비 2개, 두 명이 하나씩) + 인벤토리 설명 문구 제거 | [아이템·인벤토리](Decisions/Inventory.md) | 전투, 네트워크·세션, UI·HUD | approved (구현됨, 2인 Play 잠금·되돌림 PASS 2026-11-09; 사망 중 점유 미정) |
| DEC-055 | 2026-11-09 | 인벤토리 아이템 드롭 (드래그 1개, 호스트 스폰, 장착 중 개수 드롭 불가) | [아이템·인벤토리](Decisions/Inventory.md) | UI·HUD, 네트워크·세션 | approved (구현됨, 컴파일·EditMode 274/274 PASS; Play·2인 NOT RUN) |
| DEC-056 | 2026-11-09 | 플레이어 피격 연출: 카메라 셰이크 + 피격 비네팅 + 저체력 비네팅 (로컬 전용, 전용 Volume weight 겹치기, `DA_HitFeedback`) | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 네트워크(소유자 분기), 전투(HP) | approved (구현됨, 컴파일·EditMode 292/292 PASS; 2인 Play 로그·픽셀 검증 PASS 2026-11-09, 클론 화면 직접 관찰 NOT RUN) |
| DEC-057 | 2026-11-08 | 게임 흐름·씬 구성 (메인→로비→로딩→게임→엔딩) | [네트워크·세션](Decisions/Network.md) | UI | approved (지시), Play NOT RUN |
| DEC-058 | 2026-11-11 | UI 배칭: Sprite Packer V2 켜기, `SA_UI_Inventory` 아틀라스(`SA_` 접두사), HUD 적 HP 바·이름표 하위 Canvas 분리 | [UI·HUD](Decisions/UI.md) | 아이템·인벤토리, 프로젝트(ProjectSettings·네이밍) | approved (구현됨, EditMode 299/299 PASS, Play 1인 PASS; 2인 NOT RUN) |
| DEC-059 | 2026-11-11 | 명식 출처 절충안: 일주(본명) = 양력 생년월일 계산, 연·월·시주(이번 생의 운) = DEC-050 무작위, 미입력 시 전부 무작위 , 게임 시작 1회 확정, 명식 8바이트 동기화·스냅샷 저장(호스트 검증) | [전투](Decisions/Combat.md) | UI(명식 입력·결과 창), 네트워크·저장(NetworkVariable 교체·스냅샷 필드) | approved (규칙·동기화·저장·전투 배율 연결 — 주스킬 +20% 대체, 메인 화면 명식 입력·결과 창 구현. EditMode 310/310 PASS, 전투 1인·2인 Play PASS, 명식 창 Play NOT RUN), 인게임 사주 화면·로비 동료 일주 미구현 |
| DEC-060 | 2026-11-13 | 가드 추가(우클릭 유지, 올린 직후 = 패링), 막은 피해 비례 기력 소모·초과분 HP + 가드 브레이크, 패링 자동 반격 제거 → 다음 공격 1회 강화(반격 역할 승계) | [전투](Decisions/Combat.md) | 네트워크(보고 메시지 필드), 캐릭터·애니메이션(AC_Player) |
| DEC-061 | 2026-11-13 | 백어택: 적 등 뒤(기본 90도) 강공격 적중 시 피해 배수(기본 1.5), 호스트 판정 | [전투](Decisions/Combat.md) | — | approved (구현, EditMode 344/344 PASS, Play NOT RUN) |
| DEC-062 | 2026-11-13 | 적 원거리 공격(투사체 프리팹이 있는 공격 정의)도 근접과 같은 피격 판정(회피·패링·가드) | [전투](Decisions/Combat.md) | — | approved (구현, EditMode 345/345 PASS, 원거리 패링은 적 경직 없음, 훈련 보스 시험용 Arrow, Play NOT RUN) |
| DEC-063 | 2026-11-14 | 가드 불가 공격(잡기) 예고: 준비 동작 동안 적 머리 위 임시 빌보드 이미지 (데이터 교체 가능) | [전투](Decisions/Combat.md) | 캐릭터·애니메이션(PF_Enemy 컴포넌트) | approved (구현, EditMode 349/349 PASS, Play NOT RUN) |
| DEC-064 | 2026-11-14 | 일반몹 금군(Mob01): 기획안 대비 변경(타겟·가드 브레이크·백어택 즉사·패링 경직 0초(데이터)·가드 가능 분리 등) + 규칙 코어 `MobRules` | [전투](Decisions/Combat.md) | 네트워크(EEnemyState 값 추가·호스트 끊김), 캐릭터·애니메이션(임시 에셋) | approved, 1~5단계 구현 (컴파일 Error 0, EditMode 378/378 PASS, 1인 Play PASS 2026-11-14), 금군 프리팹 `PF_Enemy_Mob01` 추가, 정식 레벨 배치 17마리·NavMesh, 정식 레벨 Play·2인 NOT RUN |
| DEC-065 | 2026-11-14 | 씬 구성: LV_DEV = 개발용 부트스트랩 + LV_Game Additive (LV_Game 단일 출처, 아트 씬 호출 1곳, 1인 허용은 부트스트랩이 런타임에 켬, 빌더의 LV_Game 재생성 삭제) | [네트워크·세션](Decisions/Network.md) | 프로젝트(씬 구성), 전투(금군 배치) | approved (구현, EditMode 379/379 PASS, Play 1인 PASS·2인(MPPM) 접속·동기화 PASS 2026-11-14 — 클론은 로그로 간접 확인, LV_Game 카메라 피격 연출 복원 후 Play NOT RUN) |
| DEC-066 | 2026-11-16 | 미니보스 1(꽃자리 여령): 보스 규칙 코어 `BossRules`(공통 규칙은 코어·데이터에), 0~8단계 분할 진행, 공격 선택·타겟 규칙(주기 전환 횟수 임시 3)·페이즈 전환, 넉백을 적마다 끔(미니보스 1 끔, DEC-051 일부 대체), `EEnemyState` 페이즈 전환 값 8 승인 | [전투](Decisions/Combat.md) | 네트워크(EEnemyState 값), 캐릭터·애니메이션(임시 휴머노이드 프리팹) | approved, 1·2·4·5-A·5-B단계 구현 (컴파일 Error 0, EditMode 460/460 PASS 2026-11-16, `EEnemyState.PhaseChange` = 8 추가), `DA_Enemy_MiniBoss01`·`PF_Enemy_MiniBoss01`, 씬 미배치, Play NOT RUN |
| DEC-067 | 2026-11-16 | 태세: 단독 적중 축적을 적마다 켜고 끔(기본 켬, 미니보스 1은 끔 — DEC-051 일부 대체), 보스별 태세 감소 표(주스킬 0·1·2명, 미니보스 1 = 10·20·50) | [전투](Decisions/Combat.md) | — | approved, 규칙 코어 구현 (컴파일 Error 0, EditMode 421/421 PASS 2026-11-16), 미니보스 1 데이터 적용은 5단계, Play NOT RUN |
| DEC-068 | 2026-11-16 | 일반공격 연계(표식) 조건: 마지막 타 적중 → 한 콤보의 1·2·3타를 같은 대상에게 모두 적중 (11/12 회의, 기획자 확인). 소유자 쪽 판정 `LightComboHitTracker` | [전투](Decisions/Combat.md) | — | approved (구현, EditMode 478/478 PASS·1인 Play PASS 2026-11-16, 2인 NOT RUN) |
| DEC-069 | 2026-11-17 | (예약) 보이스챗 — 팀원 cs:54 설명 "보이스챗(DEC-069): Vivox 패키지 추가"가 이 번호를 썼다. 서버 문서에는 아직 본문이 없다 — 기록은 해당 팀원이 한다 | — | — | 본문 없음 (번호만 사용됨) |
| DEC-070 | 2026-11-18 | [재번호: 로컬에서 069로 쓰다가 위 번호와 겹칠 수 있어 체크인 전에 070으로 바꿈 — 개발자 승인] 적 연출 큐 구조(`EEnemyCue`·`EEnemySustain`·`DA_EnemyFeedback_*`·`EnemyFeedbackPlayer`, 새 네트워크 메시지 없음) + 미니보스 1 임시 연출(전투 전 달빛 춤·가면·흑백 화면에 달빛 아래만 컬러, 전투 시작 즉시 전환), `PC_Renderer`에 전체 화면 패스 `ColorZone` 추가 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투(공용 `NetworkEnemy`·`EnemyAnimatorDriver` 연결), 프로젝트(렌더러 설정) | approved (구현, 컴파일 Error 0, EditMode 498/498 PASS, 1인 Play PASS 2026-11-18 — 달빛·전투 조명은 개발자 지적으로 제자리 고정(재확인 Play PASS), 2인 NOT RUN). 연출 2(같은 날): 꽃자리 표시 `BossStageVisual` 구현, 전투 구역 벽은 표시하지 않기로 결정(기획 "보이지 않는 벽" 그대로) — EditMode 500/500, 1인 Play PASS, 2인 NOT RUN. 반전 시퀀스·보스 게이지는 다음 단계 |
| DEC-071 | 2026-11-18 | 보스전 진입 컷씬 1단계(뼈대): `EEnemyState.Intro` = 10 추가(전투 전 대기 → 컷씬 → 전투), 순서·시간은 데이터(`DA_BossIntro_*`), 컷씬 중 두 플레이어 조작 잠금(`GameplayInputLock`), 누가 눌러도 건너뛰기(새 RPC 1개), 재도전은 생략 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 네트워크(EEnemyState 값·RPC), 전투(공용 `NetworkEnemy`·`PlayerInputReader`) | approved (1단계 구현, 컴파일 Error 0, EditMode 519/519 PASS, 1인 Play PASS 2026-11-18 — 컷씬 진입·14초 뒤 전투·건너뛰기·재도전 생략·컷씬 중 플레이어 무적, 실제 키 입력·2인 NOT RUN, cs:56). 카메라·내용은 DEC-072 묶음 2~4에서 |
| DEC-072 | 2026-11-18 | 미니보스 1 등장 연출 개정 (묶음 1): 발동 조건을 전투 구역 진입 → 보스 근접 반경(`FBossRuleConfig.EngageRadius`, 미니보스 1 = 7m)으로, 기본 조명을 따뜻한 달빛(#F2E2C0)으로, 흑백 화면 효과 끔(DEC-070 일부 대체), 아트 씬의 조명·앰비언트·후처리를 실행 중에만 덮어쓰는 `StageMoodOverride` | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 전투(공용 `NetworkEnemy` 발동 조건), 프로젝트(아트 씬 값 실행 중 덮어쓰기 — 아트 담당 고지 필요) | approved (묶음 1 구현 + 낮은 각도 달빛·컷씬 중 꽃잎 정지, 컴파일 Error 0, EditMode 519/519 PASS, 1인 Play PASS 2026-11-18 — 근접 발동·분위기 켜짐/복원, 2인 NOT RUN, cs:56). 묶음 2 시네마틱 화면(얕은 심도는 제외 — 개발자 결정)·3 가면/뒤틀림·4 마무리는 미구현 → 묶음 2는 DEC-073 |
| DEC-073 | 2026-11-18 | 미니보스 1 등장 연출 묶음 2 (시네마틱 화면): 컷씬 카메라는 새 카메라 없이 `ThirdPersonFollowCamera`를 넘겨받고(`SetCinematicPose`·`ReleaseCinematic`, 복귀는 카메라가 스스로), 컷은 데이터(`DA_BossIntroCamera_*`, 단계 번호 + 지연·`HumanBodyBones`·보스 정면 기준 각도), 레터박스·HUD 숨김은 정적 상태 `CinematicScreen`을 HUD가 읽는다. 새 RPC·동기화 변수 없음, 얕은 심도 제외 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | UI(`CombatHud` 숨김·레터박스 Canvas), 네트워크(각 피어 로컬 재생, 디버그 IMGUI 숨김) | approved (구현, 컴파일 Error 0, EditMode 534/534 PASS, 편집 모드 캡처로 컷 구도 확인, 1인 Play PASS 2026-11-18 — 재생·레터박스·HUD 숨김·복귀·건너뛰기, 레터박스 프레임 시간 상한 수정 뒤 재확인과 2인은 NOT RUN, cs:57). 묶음 3·4는 미구현 → 묶음 3은 DEC-074 |
| DEC-074 | 2026-11-18 | 미니보스 1 등장 연출 묶음 3 (가면 벗기·관절 뒤틀림·구간별 조명): `KillerDoll_Idle01` 복제 클립(0.4배속 6초) 위에 부위별 꺾임을 덧씌워 지시 순서(목 → 어깨 → 팔꿈치 → 손목 → 척추)를 낸다(클립 자체는 그 순서가 아님 — 실측). 단계 안 세부 시점은 컷씬 박자 데이터(`BossIntroData.Beats`), 가면은 유지 줄 `EndOnCue`·`EndEntry`, 달빛은 `BossIntroLightResponder`가 `LightIntensityDrift.Scale`에 곱함. 새 RPC·동기화 변수 없음 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 네트워크(애니메이터 Int `IntroPose` — 각 피어 동일 값; 보스 돌아보기는 공용 `NetworkEnemy` 보스 전용 분기), 프로젝트(Killer Doll 원본 무수정) | approved (구현, 컴파일 Error 0, EditMode 553/553 PASS, 편집 모드 캡처, Play·2인 NOT RUN → [2026-11-19 변경] 2026-11-19 체크인). [2026-11-18 변경] 같은 날 개발자 결정으로 큰 꺾임 3개(목·어깨·척추) + 숄더뷰(플레이어 어깨 너머 컷·걸음이 느려지며 멈춤·보스가 플레이어 쪽으로 돎·척추 인서트) — EditMode 556/556, 가림 0/48, Play NOT RUN |
| DEC-075 | 2026-11-18 | 미니보스 1 진입 컷씬을 몬스터 기획안(11-13) "반전 연출 순서"에 맞춤 (개발자 지시 "2,3,4를 기획에 맞추자"): ① 순서 = 멈춤·돌아봄 → **꺾임 → 직후 가면이 떨어지며 얼굴 공개**(손 포즈·정적 삭제, 13초) ② **얼굴 공개 순간 달빛이 기괴한 붉은 조명으로** 바뀌어 전투로 이어짐(`RevealBlend`·`MoonRevealColor`, 끝난 뒤 1.5초 유지) ③ **재도전은 꺾임부터 다시 재생**(`FBossIntroConfig.RetryStartStep`, 가면·달빛 처음 상태) — DEC-071 "재도전 생략"·DEC-072 묶음 3 순서·구간 조명 복귀를 대체 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 네트워크(재도전 시작 시각은 각 피어가 같은 규칙으로 — 새 메시지 없음), 기획(기획안 "시네마틱 없음"·회색 세상·발동 조건은 미반영 — 기획 확인 대기) | approved (구현, 컴파일 Error 0, EditMode 559/559 PASS, 편집 모드 캡처, Play·2인 NOT RUN → [2026-11-19 변경] 이후 조정(허리 정면·스캔·머리/발 크기·자세 멈춤·카메라 응시, 20초)까지 2026-11-19 체크인, EditMode 566/566 PASS, Play 재확인 NOT RUN) |
| DEC-076 | 2026-11-20 | 미니보스 1(한복 귀신) 본 체인 흔들림 `SpringChain`(땋은 머리·댕기·치마·한삼): Verlet 체인 + Humanoid 부위 캡슐 충돌, 치마 둘레·한삼 열린 띠 간격 유지, 한삼 바닥(메시 극점)·선분 충돌·속도 상한·펄럭임·천 옵션(비틀림·면 수직 저항·끝 감쇠·시간 기준 감쇠·흔들림 세기), 화면 연출 전용(새 RPC·동기화 없음), 테스트 프리팹에만 연결 | [캐릭터·애니메이션·연출](Decisions/CharacterAnimation.md) | 프로젝트(새 공개 타입·데이터 형식, EditMode 테스트 40개 추가) | approved (팀 확인 후 체크인 허락 2026-11-20, EditMode 41/41 PASS, 1인 Play PASS(v29 한삼 기준), 2인 NOT RUN. [2026-11-20 변경] 굽힘은 가운데 질점 방식(3차, 사용자 승인)으로 말림 해결·데이터는 끔, v30 한삼 좌우 Tick 약 1.7 ms. [2026-11-20] 한삼 흔들림 개선·비용 절감은 사용자 결정으로 보류 — Magica Cloth 2 검토) |

## 기록 절차
1. **카테고리 고르기**: 위 표의 범위로 주 카테고리 하나를 정한다. 여러 카테고리에 걸치면 본문은 주 카테고리 파일에만 쓰고, 색인의 "관련 카테고리" 칸에 나머지를 적는다. 맞는 카테고리가 없으면 새 파일을 만들기 전에 개발자에게 묻는다.
2. **번호 정하기**: ID는 카테고리와 상관없이 전체에서 하나인 일련번호 `DEC-NNN`이다. 기록 직전에 **서버 최신** 색인의 마지막 번호를 확인한다 (`cm cat "serverpath:/Docs/AI/DECISIONS.md#br:/main"` 또는 Update 후 확인). 체크인 권장 목록을 보고할 때 다시 확인한다(체크인은 개발자가 직접, DEC-038). 다른 사람이 같은 번호를 먼저 체크인했으면 **나중에 체크인하는 쪽이 재번호**하고 코드 주석·문서의 참조를 함께 고친다 (2026-11-04 사례: 로컬 023~028 → 025~030).
3. **두 곳에 기록**: 카테고리 파일 표에 본문 행을 추가하고, 이 파일의 전체 ID 색인에 한 줄을 추가한다. 관련 설계 문서에서 ID로 참조한다.
4. **변경·대체**: 결정이 바뀌면 기존 행을 지우지 말고 새 결정 행에 "DEC-NNN 대체/일부 대체"를 적고, 옛 행의 상태 칸에 대체 관계를 남긴다.
5. 결정 전에는 대안과 위험을 개발자에게 제시한다 (CLAUDE.md §3).
