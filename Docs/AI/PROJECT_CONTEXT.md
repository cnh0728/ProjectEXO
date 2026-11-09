# 프로젝트 컨텍스트

## 검증된 기획 입력
- 장르: 한국풍 3인칭 2인 협동 PvE 소울라이크
- 팀 규모: 4명
- 목표 기간: 8주
- 엔진: Unity
- 형상관리: Unity Version Control (UVCS)

## 전투 기획 요약 (기획 문서 기준, 구현·승인 전)
출처: 기획 문서 `플레이어 전투 기획.md` (조윤빈, 2026-10-26). 상세 규칙·계산식·미확정 수치는 `Design/Gameplay/Combat_Player.md` (`proposed`)에 있다. 아래는 구현에 직결되는 핵심만 요약한다.

- **보스(미니·최종)는 HP와 태세 게이지를 가진다.** 일반 잡몹은 HP만 사용한다.
- **태세 게이지는 두 플레이어의 협동 연계가 성공했을 때만 감소한다.** 0이 되면 그로기(적 행동 불가, 받는 HP 피해 증가)가 되고, 그로기 종료 시 태세가 완전히 복구된다. 그로기 중에는 태세 감소를 쌓지 않는다.
- **공통 스킬 5종:** 일반공격, 강공격, 반격(패링), 회피공격, 원거리 공격. 모두 **논타게팅**이며 기력을 소모한다. 근거리와 원거리는 무기로 선택하고 동시에 쓸 수 없다.
- **협동 표식 (DEC-004):** 적에게는 표식이 최대 1개다. 플레이어가 자신의 스킬 조건을 충족한 공격을 적중시키면 표식을 새기고(쿨타임 시작), **다른 플레이어가 조건을 충족하면 표식을 제거하며 협동 성공**으로 태세가 감소한다. 표식에는 유지 시간과 쿨타임이 있고, 그로기 진입·종료·적 사망 시 리셋된다. 조건을 충족하지 못한 공격은 HP 피해만 준다.
- **무기와 반격 (DEC-002, DEC-004):** 장비 교체로 근거리/원거리 공격 로직이 바뀌며, 반격·회피공격은 원거리 무기 장비 중에도 쓸 수 있다. 반격은 방어 없이 패링만 있고, 패링 성공 시 기본은 적 공격 피해 무효다. **패링 불가 공격을 둘 수 있으므로** 적 공격 데이터에 패링 가능 여부가 필요하다(패링 불가 공격은 시도 시 기력 소모·후딜이 있고 피해가 그대로 들어온다, DEC-006). 표식 쿨타임은 표식을 새기는 순간 시작한다(DEC-006). 반격 공격은 닿을 때만 피해를 준다. 방어력은 현재 제외한다 (DEC-003).
- **사주:** 플레이어가 입력한 생년월일로 일간을 계산하고(DEC-003, 현재 임시로 양력 기준이며 상대에게는 계산한 오행만 동기화한다), 일간 오행(목·토·화·금·수)이 주스킬(일반·원거리·강·반격·회피)을 정한다. 주스킬은 HP 피해가 늘고, 협동에 쓰이면 태세 감소 보너스가 붙는다. 특화 효과는 기획자의 "제안"이다.
- **네트워크 (DEC-001, DEC-005):** 2인 협동, 릴레이 + 호스트 중심, 초대코드 방, 2명일 때만 시작. PC 단독 빌드이지만 최종적으로 Steam 출시를 염두에 두고 세션·전송 계층을 교체 가능하게 한다. NGO 2.13.3 + Unity Multiplayer Services 2.4.1 + Multiplayer Play Mode 2.0.2가 승인(DEC-008)되어 2026-10-30에 설치되었다. Relay·세션 사용에는 Unity Gaming Services 프로젝트 연결(Project Settings → Services)이 필요하며 이는 개발자 계정 작업이다. 판정 분리안·호스트 이탈 정책은 `Design/Networking/README.md`에 있다.
- **계산식 (HP 피해와 태세 감소는 별도):**
  - HP 피해 = 공격력 × 공격 동작별 기본 배율 × 스킬 피해 보정 × 적 상태 배율 (같은 종류 증가율은 합산)
  - 태세 감소 = 기본 태세 감소량 × (1 + 시작자 주스킬 보너스 + 완성자 주스킬 보너스)

## 확인된 환경 (2026-10-30)
| 항목 | 값 | 근거 |
|---|---|---|
| Unity | `6000.3.27f1` | `ProjectSettings/ProjectVersion.txt` |
| 렌더 파이프라인 | URP `17.3.0` | `Packages/manifest.json` |
| 입력 | Input System `1.20.1`, 새 Input System만 (`activeInputHandler: 1`) | manifest, ProjectSettings |
| 테스트 | Test Framework `1.6.0`, EditMode 테스트는 Unity MCP `run_tests`로 실행 확인 | `QA_STRATEGY.md` |
| 네트워크 패키지 | **설치됨 (2026-10-30)**: `com.unity.netcode.gameobjects` 2.13.3, `com.unity.services.multiplayer` 2.4.1, `com.unity.multiplayer.playmode` 2.0.2. 종속으로 `com.unity.transport` 2.7.4, `com.unity.services.core` 1.18.0, `authentication` 3.8.0 등이 함께 설치됨 | `Packages/manifest.json`, `packages-lock.json` |
| 코드 구조 | `Assets/Scripts/{Combat/Core, Combat/Data, Gameplay/{Player,Combat,Enemy,Camera}, Networking, Networking/Hud, Session, Save}`, `Assets/Tests/EditMode`, asmdef 접두사 `ProjectEXO`. 아트는 `Assets/Art/Characters/Hero`. `Networking/Hud`는 1차 전투 HUD(uGUI+TMP, 2026-11-02, DEC-021) | `Design/Architecture/InitialSetup_Handoff.md` §5, `Design/UI/Combat_HUD.md` |
| 전투 스파이크 | `PF_Player`(Humanoid SK_Hero) + `PF_Enemy`(호스트 소유). 조작(DEC-010): LMB 탭 일반/홀드 강공격·활, RMB 패링, Shift 회피, T 락온(캐릭터 방향 고정), 1/2 무기, E 줍기, R 사용(재화 자동 흡수, 장비 줍기로 슬롯 해금). 장비 시스템(손 소켓+무기 프리팹), 한조식 투사체, 락온 시야각·사망 시 자동 전환, 검 궤적 판정, 공격자/피해자 클라이언트 판정 → 호스트 피해 반영. 클립은 SwordSlash 1개(VARCO 다운로드 대기). 1차 1인 스모크 PASS, DEC-010 개정분·2인은 NOT RUN | `Design/Gameplay/Combat_Spike.md` |
| 네트워크 스파이크 | `LV_NetSpike` 씬 + `PF_Player`. 세션(UGS Relay/Direct) → 2명 게이트 → 소유자 권한 이동·애니메이션 동기화. 1인 스모크 PASS, 2인 Multiplayer Play Mode PASS(개발자 수행, 2026-10-30) | `Design/Networking/NetSpike_SessionMovement.md` |
| 정식 게임 흐름 | `LV_MainMenu`(빌드 0: 설정·로비·로딩·엔딩 UI, NetworkManager, `GameFlowController`) → 호스트가 NGO 씬 관리로 `LV_Game_Gyeongbokgung`(LV_DEV 사본, NetworkManager 없음) 로드 → `LevelEndTrigger`로 엔딩 → 메인 복귀. 세션은 기존 UGS Relay/Direct. 컴파일·EditMode PASS, Play NOT RUN (2026-11-08, DEC-057) | `Design/UI/Game_Flow.md` |
| 네이밍 | `NAMING_CONVENTION.md` approved (Unreal 스타일) | DEC-008 |

## 아직 확인해야 할 항목
| 항목 | 상태 | 확인 방법 |
|---|---|---|
| 빌드 타깃 세부 | PC 단독(DEC-005), 플랫폼·아키텍처 세부 미확정 | 빌드 설정 확인 |
| 네트워크 Transport | UnityTransport 2.7.4 사용 중 (Direct: 127.0.0.1:7777, UGS: Relay 자동 설정) | `Design/Networking/NetSpike_SessionMovement.md` §2 |
| Authority 모델 / Relay / 전용 서버 | 미확정 | 기존 설계 조사 후 개발자 승인 |
| 사주 일간 계산 세부 | 임시 확정 | 생년월일 입력, 양력 기준 임시 적용(DEC-003·004). 음력·날짜 경계는 `Combat_Player.md` §10-1 |
| 주스킬(주특기) 결정 규칙 | 확정 | 일간 오행 → 주스킬 대응. `Combat_Player.md` §5 |
| 협동 표식 규칙 | 확정 (DEC-004) | `Combat_Player.md` §4. 쿨타임·패링 불가 공격·회피 규칙은 DEC-007로 확정. 남은 질문은 §10 |
| 협동 전투 수치 | 임시값 입력됨 | `[임시]`이며 기획자가 추후 기입. `Combat_Player.md` §9 |
| 네트워크 구조 | 확정 (DEC-001, DEC-005) | 릴레이 + 호스트 중심, 초대코드, 2인 시작, Steam 대비 |
| 네트워크 라이브러리 | 확정·설치 완료 (DEC-008: NGO 2.13.3 + Multiplayer Services 2.4.1 + Multiplayer Play Mode 2.0.2) | `Design/Networking/README.md` §7 |
| 전투 판정 Authority·동기화 | 방향 합의, 세부 미확정 | 클라이언트 판정 + 호스트 상태 소유 방향. 검토와 주의점은 `Design/Networking/README.md` §3 |
| 호스트 이탈 정책 | 방향 합의, 세부 미확정 | 체크포인트(게임 시작, 중간보스 처치, DEC-006)까지 저장 후 방 종료. 저장 대상 데이터와 접속자 이탈 정책은 미정. `Design/Networking/README.md` §6 |

## 작업 시 주의
- 위 미확정 항목을 추측으로 확정하지 않는다.
- 관찰한 사실에는 파일 경로, 설정 값, 테스트 결과 등 가능한 근거를 붙인다.
- 이 문서는 실제 프로젝트 조사 후 갱신한다. 조사 전에는 확정된 기술 스택이나 코드 구조를 추가하지 않는다.
