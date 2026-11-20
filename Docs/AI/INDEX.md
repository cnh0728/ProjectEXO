# AI 문서 인덱스

이 인덱스는 문서 카탈로그다. 모든 문서를 매 작업마다 읽지 말고, 요청과 관련된 문서만 연다.

| 문서 | 영역 | 상태 | 읽어야 하는 경우 |
|---|---|---|---|
| `PROJECT_CONTEXT.md` | 프로젝트 개요 | 초기 초안 | 프로젝트 환경 조사, 작업 범위 파악 |
| `NAMING_CONVENTION.md` | 네이밍 | approved (DEC-008) | 새 코드·에셋 작성 또는 이름 변경 |
| `UVCS_WORKFLOW.md` | 형상관리 | 제안 + 체크인 제외 목록(DEC-036) + **역할 분담: Update·병합·체크인은 개발자 직접(DEC-038)** | Pending Changes, 충돌, Checkin 관련 작업 — AI는 조회·권장 목록 보고까지, **"체크인 제외" 목록 확인** |
| `QA_STRATEGY.md` | 검증 | 제안 | 테스트 계획·실행·결과 기록 |
| `DOCUMENTATION_GUIDE.md` | 문서화 | 제안 | 설계 문서 작성·갱신 |
| `REPORT_TEMPLATE.md` | 보고 | 템플릿 | 복잡하거나 위험한 작업의 상세 보고, **최적화 작업의 전·후 비교 표(DEC-039)** |
| `DECISIONS.md` | 승인 결정 색인·기록 절차 | DEC-001~070, [2026-11-04] 카테고리 분리 | 결정을 찾을 때 먼저 열어 카테고리·ID를 확인, 새 결정을 기록할 때 (번호 충돌 규칙 포함) |
| `Decisions/Combat.md` · `Inventory.md` · `Progression.md` · `Network.md` · `CharacterAnimation.md` · `UI.md` · `Project.md` | 승인 결정 본문 (카테고리별) | approved | 해당 영역의 결정 내용이 필요할 때 그 카테고리 파일만 연다 |
| `RISKS.md` | 위험·개선 | 초기화 | 알려진 위험 확인·새 위험 제안 |
| `HARNESS_BOOTSTRAP_PLAN.md` | 초기 구축 | 계획 | 하네스 초기 세팅만 수행할 때 |
| `Design/Networking/README.md` | 네트워크 | 구조(DEC-001)·라이브러리(DEC-008) 확정, 판정 세부 미확정 | 네트워크 구조 조사·설계 시 |
| `Design/Gameplay/README.md` | 게임플레이 | 미확정 | 전투 규칙·게임플레이 설계 시 |
| `Design/Gameplay/Combat_Player.md` | 플레이어 전투 | implemented (규칙 코어, EditMode PASS), **§7.3 넉백·그로기 축적량·점프 기력 (DEC-051, 2026-11-07)**, Play NOT RUN | 스킬·협동 표식·태세/그로기·피해 계산·사주 특화 코드를 추가하거나 변경할 때, **공격별 넉백·그로기 축적량 수치를 기입하거나 피격 넉백을 바꿀 때** |
| `Design/Networking/NetSpike_SessionMovement.md` | 네트워크 스파이크 | verified (1인·2인 Play Mode PASS), **§3.2 LV_DEV = 개발용 부트스트랩 + LV_Game Additive (DEC-065, 2026-11-14, 1인 Play PASS, 2인 접속·동기화 PASS — 클론은 로그 간접 확인)**, §3.1 개발 씬 `LV_DEV_Gyeongbokgung` = 시스템 씬 + 아트 씬 Additive (DEC-049, 2026-11-07, Play NOT RUN) | 세션 생성·참가, 플레이어 스폰, 이동·애니메이션 동기화, `LV_NetSpike` 2인 테스트, Steam용 세션 구현 교체, **경복궁 개발 씬에서 테스트하거나 다시 복사할 때** |
| `.claude/skills/combat-smoke/SKILL.md` | 자동 스모크 명령 | implemented | `/combat-smoke solo|coop|all` 실행·기대값 확인·보고할 때. 스크립트는 `scripts/` |
| `.claude/skills/hero-asset-swap/SKILL.md` | 캐릭터 모델 교체 명령 | procedure (2026-11-04 마네킹 교체에 사용 완료) | 캐릭터 모델을 다시 바꿀 때 — 참조 재연결·손가락 본 기반 장착 축·옛 모델 삭제 절차 |
| `Design/Gameplay/Feedback_Cues.md` | 플레이어 연출 큐 (사운드·이펙트, anim notify) | implemented, 1인 Play PASS (2026-11-02), 2인·청취 검수 NOT RUN | 점프·패링·회피·적중·아이템 연출을 바꾸거나 클립에 애니메이션 이벤트를 찍을 때, VARCO Sound 클립을 넣을 때 |
| `Design/Gameplay/Hit_Feedback.md` | 플레이어 피격 연출 (카메라 셰이크·피격 비네팅·저체력 비네팅, 로컬 전용, DEC-056), **§7 "호스트에서 안 나옴" 조사 = MPPM 클론 옛 씬** | implemented, 컴파일·EditMode 292/292·2인 Play 로그 검증 PASS (2026-11-09), 클론 화면 직접 관찰 NOT RUN | 피격 셰이크·비네팅 수치·색을 바꿀 때(`DA_HitFeedback`), 셰이크 옵션 슬라이더를 연결할 때, 화면 연출(Volume)을 더하거나 Cinemachine으로 카메라를 바꿀 때, **MPPM 2인 테스트에서 한쪽 화면에만 연출·HUD가 안 나올 때(§7)** |
| `Design/Gameplay/Respawn_Checkpoint.md` | 사망·부활·체크포인트 | implemented, 2인 Play PASS (2026-11-01) | 동료 부활 게이지·전멸 재시작·체크포인트 활성화·물약 리필을 수정할 때 (DEC-018) |
| `Design/Gameplay/Saju_StatContribution.md` | 사주 스탯 기여: 무작위 명식(8글자) 생성·스킬 5종 피해 배율·`DA_SajuStat` (DEC-050), **§8 명식 출처 절충안: 일주(본명) = 양력 생년월일, 연·월·시주(이번 생의 운) = 무작위 (DEC-059, 2026-11-11)** , **§8.2 명식 8바이트 동기화(호스트 검증)·스냅샷 저장** , **§8.3 전투 연결(주스킬 +20% → 스킬 5종 배율)** | implemented (데이터·규칙·동기화·저장·전투 배율, EditMode 307/307 PASS, Play NOT RUN), 입력 UI 미구현 | 사주 배율 수치를 바꾸거나, **생년월일 입력·명식 결과 UI를 만들거나 재생성 시점을 정할 때**, 명식이 정하는 새 스탯을 추가하거나, 명식을 전투·동기화·저장에 연결할 때 |
| `Design/Gameplay/Combat_Spike.md` | 전투 스파이크 | implemented, 1인 PASS, 2인 NOT RUN | 플레이어 전투 상태기계(공격·강공격·회피·패링), **무기 전략 패턴(WeaponDefinition/IWeaponStrategy, DEC-014)**, 검 판정, 락온, 적 AI·공격 재생, 적중·피격 보고 RPC, 애니메이션 클립 임포트 절차, **상태별 루트 모션(DEC-025)·무기별 애니메이션 세트·왼손 무기(DEC-026)** |
| `Design/Gameplay/Hero_DualBlade_Clips.md` | 주인공 쌍검 애니메이션 128개·공용 아바타·쌍검 무기 에셋 카탈로그, 상태별 연결 표 | implemented (cs:14 체크인, AC_Player/AC_Enemy 연결), Play NOT RUN | 주인공·적 애니메이션 클립을 찾거나 바꿀 때, 쌍검 무기 메시·프리팹을 찾을 때, 양손검 등 새 무기 애니 세트를 같은 구조로 추가할 때 |
| `Design/Gameplay/Enemy_Mob01.md` | 일반몹 금군(Mob01): 기획안 대비 확정 변경 표, 규칙 코어 `MobRules`(BT N00~N17 ↔ 코드), `DA_Enemy_Mob01`, 남은 단계 (DEC-064) | 1~5단계 implemented (컴파일 Error 0, EditMode 378/378 PASS, 1인 Play PASS 2026-11-14 — HP 바·가림 감지·NavMesh·2인 NOT RUN), 금군 프리팹 `PF_Enemy_Mob01`, 정식 레벨 배치·NavMesh(§3.5), 정식 레벨 Play NOT RUN (2026-11-14) | 금군·일반몹 행동·수치를 바꾸거나 다음 단계(전투 연결·정찰/절/재생성·배치)를 구현할 때, 새 몹 종을 추가할 때 |
| `Design/Gameplay/Enemy_MiniBoss01.md` | 미니보스 1 꽃자리 여령(MiniBoss01): 단계 계획(0~8), 공통 규칙(기획 3장) 점검 결과, 보스 규칙 코어 `BossRules`(공격 선택·타겟·페이즈) (DEC-066), 태세 감소 표·단독 축적 끄기 (DEC-067), `DA_Enemy_MiniBoss01`·`PF_Enemy_MiniBoss01`(임시 휴머노이드) | 1~4·5-A·5-B단계 implemented (컴파일 Error 0, EditMode 461/461 PASS 2026-11-16), 적 동작 연결(공격 선택·타겟·속도·페이즈 전환·진입 돌진, `EEnemyState.PhaseChange` = 8), `LV_Game` 경회루 1층에 배치(`MiniBoss01_Z03`, §5.6), **1인 Play 2026-11-16: PASS 11항목 + 문제 4건(돌진 미적중·단차에 갇힘·연격 일부 미적중·전투 시작 조건 없음, §6.2)** — 미적중 2건은 프리팹 판정 길이 2.4m·클립 참조로 수정(EditMode 463/463, 1인 Play 재확인 PASS: 연격 3타·근거리·돌진 적중, 사거리 끝 14회 중 13회), **6-A(전투 전 대기·구역 진입 시 전투 시작·`BossArena`·`EEnemyState.PreFight` = 9, EditMode 470/470, 1인 Play 체크리스트 PASS 15항목 §6.3) — `LV_Game`에 전투 구역 `MiniBoss01_Arena`(윗단 19.5 × 27m) 배치·보스 켬(씬 배치 뒤 Play NOT RUN)**, **6-B단계 implemented (플레이어 벽 `BossArena.ClampPlayerMotion`·꽃자리 `StageSize` 6 × 6m 임시·처치 후 리스폰 없음, EditMode 481/481, Play NOT RUN §5.8)**, 5-C(근거리 가드 풀림)·6-C(처치 체크포인트) 대기, **§5.10 적 연출 큐 구조(`EnemyFeedbackPlayer`·`DA_EnemyFeedback_MiniBoss01`)·임시 연출(전투 전 달빛 춤·가면·흑백 화면 효과 `ScreenColorZone`, DEC-070, 2026-11-18, EditMode 498/498, 1인 Play PASS 9항목 + 수정 3건 재확인 PASS, 2인 NOT RUN)**, **§5.11 꽃자리 표시 `BossStageVisual`(판정 영역에서 자동 생성, 벽은 표시 안 함 — EditMode 500/500, 1인 Play PASS, 2인 NOT RUN)** | 미니보스 1·보스 공통 규칙(공격 선택·타겟·태세·페이즈)을 구현하거나 바꿀 때, 새 보스를 추가할 때, **적(보스·몹)에 사운드·이펙트·유지 연출을 붙이거나 임시 연출을 정식 에셋으로 바꿀 때, 화면 흑백·컬러 구역 효과를 다른 곳에 쓸 때** |
| `Design/Gameplay/MiniBoss01_Spring.md` | [2026-11-20 추가] 미니보스 1(한복 귀신) 흔들림: 땋은 머리·댕기·치마·한삼 Verlet 체인 `SpringChain`/`SpringChainSolver`/`SpringChainData`, 몸 캡슐 충돌·치마 둘레 간격 유지·한삼 바닥(메시 극점)·선분 충돌·속도 상한·펄럭임 물결·천 옵션(굽힘·비틀림·면 수직 저항·시간 기준 감쇠·흔들림 세기) | test (테스트 프리팹 `PF_MiniBoss01_SpringTest`에만 연결, 개발 프리팹 미연결), EditMode 31/31 PASS, 1인 Play PASS (§5-11), 타입 이름 SpringChain* (§5-12, 2026-11-20), 2인 NOT RUN | 머리카락·치마·한삼 흔들림 수치(`DA_*Spring_MiniBoss01`)·충돌 캡슐을 바꿀 때, 다른 캐릭터에 흔들림 체인을 붙일 때, 개발 프리팹에 연결할 때 |
| `Design/Gameplay/Inventory_Shared.md` | 2인 공유 인벤토리·아이템 SO·인벤토리 UI (DEC-023), **§21 섹션 재구성: 물약/장비(10칸 격자, 칸 수 = `LootSlotCapacity`)·P1·P2 배지·우리 사주 탭 (DEC-052, 2026-11-08)** | implemented, 컴파일·EditMode 260·편집 모드 렌더·Play 1인·2인(잠금·호스트 되돌림) PASS (2026-11-09, §21.10~§21.11); 사망 중 점유·엽전 데이터 제거 미해결, §21 2인 NOT RUN; 2026-11-04 Play 1인·2인 PASS는 이전 레이아웃 기준. **§21.9 장비 점유 = 수량 기준(DEC-054, 장비 MaxStack 2·쌍검 2개 시작, 설명 문구 제거); 사망 중 점유·엽전 데이터 제거는 미해결(§21.5)** | 인벤토리·아이템 정의(DA_Item_*)·인벤토리 UI·장착 규칙을 바꾸거나 개인/혼합형으로 전환할 때, 섹션·배지·우리 사주 탭을 바꾸거나 장비 점유 규칙을 넣을 때 |
| `Design/Save/Checkpoint_Snapshot.md` | 체크포인트 스냅샷 저장·복원 (Phase F) | implemented, 1인 저장·이어하기 PASS (2026-11-01), 2인 사본 NOT RUN | 저장 형식·위치·항목을 결정하거나 세이브 코드(`Assets/Scripts/Save`)를 시작할 때, 호스트 이탈 후 재개를 설계할 때 |
| `Design/UI/Combat_HUD.md` | 1차 전투 HUD (닉네임·HP·기력, 동료 닉네임·HP·사망, 적 머리 위 HP, 동료 머리 위 이름표) | implemented, 컴파일 PASS, 2인 Play 부분 PASS·닉네임 NOT RUN (2026-11-02) | 전투 HUD를 수정하거나 보스·장비·스킬 UI를 추가할 때, HUD가 읽는 데이터 출처를 바꿀 때, MPPM 클론에서 HUD가 안 보일 때(§6.3) (DEC-021·021) |
| `Design/UI/Game_Flow.md` | 정식 게임 흐름: 메인 화면(설정)·로비(릴레이 참가 코드)·로딩 화면(글귀·시네마틱 자리)·엔딩·메인 복귀, 새 씬 `LV_MainMenu`(빌드 0)·`LV_Game_Gyeongbokgung` (DEC-057) , **§2.1 명식 입력·결과 창 `SajuSetupView`·`DA_SajuUi`, 메뉴 `Add Saju Panel To Main Menu`, §2.4 시안 톤 재구성·§2.7 연도 드롭다운·§2.8 오행 분포 레이더 차트·§2.10 색 토큰 확정 (DEC-059, 2026-11-11)** | implemented, 컴파일·EditMode 310/310 PASS, 명식 창 Play PASS(§2.3)·NetworkManager 프리팹 목록 중복 수정(§2.2), 메인→로비→게임 전체 흐름·2인 NOT RUN (2026-11-11) | **명식 입력·결과 창의 문구·색(오행 색 토큰 `DA_SajuUi`, §2.10)·연도 범위를 바꾸거나 다시 만들 때, 다른 화면에서 오행 색을 쓸 때**, 메인·로비·로딩·엔딩 UI나 씬 전환·플레이어 스폰 시점·종료 조건을 바꿀 때, 로딩 글귀(`DA_LoadingTips`)를 추가할 때, 정식 레벨 씬을 다시 만들 때 |
| `Design/UI/UI_Batching.md` | UI 배칭: Sprite Packer V2·`SA_UI_Inventory` 아틀라스(`SA_` 접두사)·HUD 적 HP 바·이름표 하위 Canvas `WorldMarkers`, 배치 측정 도구 `UiBatchingBenchmarkTests` (DEC-058), **§9 명식 창 배칭: 입력 5→2·결과 3→2 배치, `SA_UI_Inventory` 재사용 (2026-11-11)** | implemented, 인벤토리 25→4 배치·비주얼 동일·EditMode 299/299 PASS·Play 1인 PASS, 2인 NOT RUN (2026-11-11) | **UI 스프라이트를 추가할 때(어느 아틀라스에 넣을지)**, 인벤토리·HUD 프리팹 계층이나 Canvas 구성을 바꿀 때, HUD에 스프라이트 UI(보스 바·퀵슬롯)를 추가할 때, UI 드로우콜을 다시 잴 때 |
| `Design/Networking/Player_Nickname.md` | 플레이어 슬롯·닉네임 자동 지정·동기화, 로비 입력 확장 지점 | implemented, 컴파일·규칙 단정 PASS, 2인 Play NOT RUN (2026-11-02) | 닉네임·참가 순서를 바꾸거나 로비 닉네임 입력 UI를 추가할 때 (DEC-022) |
| `Design/Gameplay/Water_Ripple_Footstep.md` | 상호작용 물결(파동 시뮬레이션 RT, `AddImpulse`·`AddDisplacement` API, 물 셰이더 include)·마른 바닥·테셀레이션 수면 꺼짐(설정 토글)·발소리 애님 이벤트·수면 진입 첨벙 | implemented, 컴파일·EditMode 322/322·편집 모드 시뮬·화면 PASS, Play NOT RUN, 사운드 비어 있음 (2026-11-11) | 물결을 일으키는 코드(보스 잔해 등)를 넣을 때, 아트 물 셰이더에 물결·테셀레이션을 붙일 때, 이동 클립을 바꿔 발소리 이벤트를 다시 찍을 때, 발소리·물보라 큐를 바꿀 때 |
| `Design/Level/Z03_LakeWater.md` | 경회루 연못(Z03) 밤 호수 수면 셰이더 `SH_LV_LakeWater`(씬 깊이 색·달빛 반사·물결 include·테셀레이션)와 `LV_ART` 연결 | implemented, 편집 모드 캡처 PASS, Play NOT RUN (2026-11-11 체크인 제외 해제) | 연못 물 모양·색·반사를 바꿀 때, 연못 바닥 깊이를 손볼 때 |
| `Design/Architecture/InitialSetup_Handoff.md` | 코드 구조·세팅 인계 | approved, 단계 A·B·C·D·E 완료, F 대기 | 폴더·asmdef 추가, 테스트 세팅, 규칙 코어, 네트워크 스파이크를 시작할 때 |

## 경로별 규칙 (`.claude/rules/`)
| 파일 | paths |
|---|---|
| `unity-csharp.md` | `Assets/Scripts/**` |
| `tests.md` | `Assets/Tests/**` |
| `networking.md` | `Assets/Scripts/Networking/**`, `Assets/Scripts/Session/**` |

## 운영 규칙
- 문서 상태는 `proposed`, `approved`, `implemented`, `deprecated`를 사용한다.
- 제안 문서를 승인된 규칙으로 취급하지 않는다.
- 문서 내용이 실제 코드·테스트·승인 결정과 충돌하면 근거를 비교하고, 결정이 필요하면 개발자에게 질문한다.
- 새 문서는 기존 문서로 해결할 수 없을 때만 만든다.
- 관련 코드 경로는 실제 저장소에서 확인한 경로만 기록한다.
