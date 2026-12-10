---
id: DESIGN-UI-DEATH-WIPE
area: ui
type: design-rationale
status: implemented
related_decisions: [DEC-161, DEC-018, DEC-089, DEC-160]
last_verified: 2026-12-06
read_when:
  - "사망(잠식)·관전·전멸·보스 격파(퇴마 성공) 화면의 문구·위치·시간을 바꿀 때"
  - "사망·전멸·체크포인트 복귀·재도전 규칙(호스트)을 바꿀 때"
  - "사망 화면 적 이름(DisplayName)을 새 적에 넣을 때"
---

# 사망·관전·전멸·보스 격파 — UI 명세서 3단계 (DEC-161)

## 1. 목적
기획 "UI 명세서"(2026-12-03 초안) 12 사망 · 13 전멸 · 14 보스 격파를 맞춘다. 동료가 살려 주는 부활은 없다(DEC-018 ① 대체). **→ 2026-12-10 DEC-176으로 근접 부활 복원** (3m·4초·HP 50%, 물약 리필 없음, 게이지 문구는 이 화면 캔버스, `Gameplay/Respawn_Checkpoint.md` §10).

## 2. 기존 동작
- 쓰러진 사람 3m 안에 동료가 4초 머물면 제자리 부활(HP 50%, 물약 리필). 둘 다 쓰러지면 3초 뒤 자동 재시작.
- 화면은 디버그 IMGUI 글자(`CombatDebugHud`)뿐. 미니보스 1만 처치 컷신 뒤 "살이 풀리다" 배너(DEC-089).

## 3. 규칙과 흐름 (구현된 사실)
| 사건 | 호스트 (`PartyRespawnManager`) | 화면 (`CombatHud.Death` + `DeathScreenView`) |
|---|---|---|
| 한 명 쓰러짐 | 치명타를 준 적을 `NetworkPlayer.LastAttacker`에 기록 | `FallSeconds` 뒤 잠식: 덮개 60%를 1초 동안, "잠식", "[적]에게 정신이 잠식당했습니다.", 1초 뒤 버튼. 커서 풀림(`LocalUiFocus` 모달) |
| 동료 시점 확인하기 | — | 카메라 `SetSpectateTarget(동료)`, 덮개 사라짐, 게이지 = 동료 HP·기력, 위에 "동료 시점" |
| 체크포인트 열림 (보스 처치) | 쓰러진 사람을 새 체크포인트에 최대 HP로 (물약 그대로) | 복귀하면 카메라를 내 몸으로 |
| 둘 다 쓰러짐 | `WipeShowAtServerTime = 지금 + FallSeconds` | 그때까지 덮개만(관전 끝), 같은 서버 시각에 "전멸" + 부활하기 |
| 둘째가 `FallSeconds` 안에 쓰러짐 | (같음) | 사망 화면 없이 바로 전멸 |
| 부활하기 | `WipeReadyMask`에 슬롯 비트, 모두 누르면 `RestartAtServerTime = 지금 + RestartFadeSeconds` | 나만: 눌린 모습 "동료를 기다리는 중" / 동료만: 버튼 위 "동료가 준비했습니다" / 둘 다: 검은 화면 |
| 재시작 시각 | 물약 최대, 전원 체크포인트, 적 초기화, 상태 비움 | 검은 화면이 `LoadingRevealSeconds` 동안 걷힘 |
| 보스 처치 (보스 바가 붙은 적) | (체크포인트 열림 → 위 복귀) | 처치 컷신이 끝난 뒤 "퇴마 성공" 3초(0.5초 페이드), 조작 차단 없음, 쓰러진 사람도 봄 |
| 보스와 마지막 사람이 같은 순간 | 체크포인트 복귀로 살아난 사람이 있어 전멸을 취소(격파 우선) | — |

판정 규칙은 `Combat.Core/PartyDeathRules.cs`(전멸·준비 비트·화면 상태), `StaminaSyncRules`(1바이트, 2%), `ScreenFade`.

## 4. 데이터
- `Assets/Data/UI/DA_DeathScreen.asset` (`DeathScreenData`, `DA_Hud.DeathScreen`이 참조): 덮개, 문구, 피그마 좌표, 글자 크기, 버튼 지연, 격파 시간.
- `Assets/Data/Combat/DA_RespawnRules.asset`: `FallSeconds`, `RestartFadeSeconds`, 물약 리필, 적 초기화.
- 적 이름: `DA_Enemy_*`의 `DisplayName`(보스 3종 = 보스 바 이름, 금군). 새 적은 여기만 채우면 된다. 비어 있으면 `UnknownKillerName`.
- 글꼴: `CombatHud.TitleFont` = 덕온공주체(`LV_Game_Gyeongbokgung`·`LV_NetSpike` 연결), 나머지 `TextFont` 본명조.
- 관전 카메라 회전 빠르기: `DA_PlayerCamera.SpectateYawSharpness`.

## 5. 측정 (DEC-039, EditMode, 에디터)
| 항목 | 전 | 후 |
|---|---|---|
| 동료 기력 동기화 (60초, 2.5초마다 기력 25 소모, 회복 20/s, 틱 30Hz) | 동기화 없음 0 msg · 0 B | 282 msg · 4512 B (≈75 B/s, 페이로드 1 B + 머리 추정 15 B). 매 변화 전송이면 918 msg · 14688 B |
| 사망 화면 그리기 | 화면 없음(디버그 IMGUI 글자) | 잠식 4 batch · 140 verts / 전멸(동료 준비) 4 batch · 104 verts / 퇴마 성공 2 batch · 24 verts. 숨김 때는 캔버스 꺼짐 |

메시지 머리 15 B는 추정치이며 2인 접속 실측은 NOT RUN. 기력이 가득·정지 상태면 전송 0.

## 6. 임시값 (명세에 없어 정한 값)
- `FallSeconds` 2초(쓰러지는 동작 길이·거의 동시 판정 창), `RestartFadeSeconds` 0.5초, `LoadingRevealSeconds` 0.5초.
- 빨간 글자 #C8322A, 큰 글자 최대 120(상자에 맞춰 줄어듦), 적 문구 32, "동료가 준비했습니다" 위치 760,696 · 400×40 · 26, "동료 시점" 810,24 · 300×48 · 30, 캔버스 순서 150, 관전 회전 빠르기 4, 적 이름 없을 때 "적".
- "동료 대기" 버튼은 Button01을 눌린 색으로 멈춰 표현(전용 그림 없음, 명세 아트 요청 TBD).

## 7. 검증
- 컴파일 Error 0. EditMode 전체 1114개 중 1112 PASS → 2개 실패: `BossFinisherTests` 배너 기대(이번 결정으로 기대값을 바꿔 9/9 PASS), `ProjectileAdvanceTests.Advance_LongerThanLifetime_StopsAtLifetimeEnd`(이번 변경과 무관, 단독 실행 5/5 PASS — 실행 순서에 따라 흔들림).
- `DeathScreenTests`(규칙·명세 수치·보스 이름 = 보스 바 이름·금군·덕온공주체/본명조 글자·씬 글꼴 연결·옛 배너 끔·재시작 수치), `StaminaSyncBandwidthBenchmarkTests`, `UiBatchingBenchmarkTests.DeathScreens_DeathWipeDefeat_ReportsBatchCount`(미리보기 `Temp/UiBatching/DeathScreen·WipeScreen·BossDefeat_*.png`).
- Play·2인 (2026-12-06, 개발자 지시 "AI가 실행", MPPM 2인 1회 진입): 아래 표. 이벤트는 호스트에서 `ServerApplyDamage`·`ServerDebugKill`로 넣고 게스트 버튼은 `onClick.Invoke()`로 눌렀다. 도중에 두 에디터가 일시정지 상태가 되어(에러 0건, 원인 미확인) 게스트 연결이 끊겼고, 이후 항목은 호스트 단독으로 확인했다.

| 체크리스트 | 결과 | 근거 |
|---|---|---|
| 1 사망 화면 | PASS | 게스트: `LastAttacker`=금군, "잠식"·"금군에게 정신이 잠식당했습니다."·버튼, 모달 열림·커서 해제 |
| 2 동료 시점 | PASS | 카메라 대상=호스트, 게이지 HP 1.0, 호스트 기력 5 → 게스트 `StaminaSync` 214·게이지 0.839(회복 중 값), "동료 시점" 표시·본문 숨김 |
| 3 격파 복귀 | PASS (2차) | 게스트 쓰러짐(사망 화면) → 물약 5→3으로 줄임 → MB2 처치 → 체크포인트 2, 게스트 HP 100·자리 이동, 물약 3 그대로, 양쪽 "퇴마 성공", 전멸 선언 없음 |
| 4 전멸·준비·재시작 | PASS (2차 포함) | 두 화면 "전멸"(관전 자동 해제·카메라 자기 자신), 준비 집계(서버 마스크) → 0.5초 뒤 재시작, HP 100, 전멸 상태 초기화, 물약 5개. 2차: 게스트만 누름 → 게스트 "동료를 기다리는 중"(버튼 비활성), 호스트 "동료가 준비했습니다" → 호스트도 누름 → 둘 다 HP 100, 슬롯마다 물약 5 |
| 5 동시 사망 | PASS (2차) | 둘을 같은 프레임에 쓰러뜨림. 화면 변화 기록(에디터 update 훅): 양쪽 모두 None → WipePending(쓰러짐 2초 뒤) → Wipe, Death 없음 |
| 6 MB2 처치 | PASS(호스트) | "퇴마 성공" 페이드 인·아웃 확인 |
| 콘솔 | PASS | Error 0, 종료 후 씬 dirty 없음 |

- 2차 Play·2인 (2026-12-06, 개발자 지시 "ai가 진행 2인", MPPM 1회 진입): 위 표 3·4·5의 "2차". 양쪽 Error 0, 종료 후 씬 dirty 없음. 스크린샷을 찍은 직후 두 에디터가 함께 일시정지되는 일이 다시 있어(1차 연결 끊김의 원인으로 추정) 바로 풀고 이후 스크린샷 없이 진행했다.
- 발견: 튜토리얼 창("함께 무너뜨리기", `TutorialQuestHud`, 정렬 12)이 사망 화면(정렬 150) 덮개 너머로 비쳐 보였다. 두 화면이 같은 `LocalUiFocus.SetModalOpen`을 써서, 재시작으로 사망 화면이 닫히면 튜토리얼 창이 열린 채 모달 표시가 꺼졌다(재시작 후 `bModalOpen=False` 확인). 반대로 쓰러진 동안 튜토리얼 확인이 먼저 처리되면 사망 화면 위에서 커서가 잠길 수 있었다(코드 추론).
- 수정 (2026-12-06, 개발자 승인 A안): 사망 화면은 전용 표시 `LocalUiFocus.SetDeathScreenOpen`(`bAnyPanelOpen`에 포함)을 쓴다. 튜토리얼 창은 내 캐릭터가 쓰러져 있으면(관전 포함) 닫지 않고 숨기며 확인 입력도 받지 않고, 쓰러진 동안 새로 열리지 않는다. 살아나면 다시 보인다. EditMode `DeathScreenTests.DeathScreenFlag_*` 2개 추가, 전체 1116/1116 PASS. Play 1인 호스트 (2026-12-06, 개발자 지시 "AI가 실행") PASS: 튜토리얼 창 열림(`bModalPending` 주입) → 사망 → 전멸 화면에서 튜토리얼 창 숨김·두 표시 모두 켜짐·커서 풀림 → 부활하기 → 재시작 뒤 창 다시 보임(모달 표시 유지) → 확인으로 닫힘, 열린 창 없음. 커서는 창이 열리기 전 상태로 돌아감(에디터가 포커스 밖이라 None이었음 — 실제 게임 커서 잠김 복귀는 포커스 있는 Play에서 확인). Error 0.

### 7.1 Play 체크리스트 (2인)
1. 한 명이 금군에게 쓰러짐 → 2초 뒤 덮개가 1초 동안 어두워지고 "잠식", "금군에게 정신이 잠식당했습니다.", 1초 뒤 버튼. ESC 안 열림, 마우스로 버튼 클릭 가능.
2. 동료 시점 → 카메라가 동료 등 뒤, HUD 게이지가 동료 HP·기력(기력이 따라 움직이는지), "동료 시점".
3. 살아 있는 동료가 미니보스 처치 → 컷신 뒤 "퇴마 성공"(쓰러진 쪽도), 쓰러진 사람이 새 체크포인트에서 최대 HP로 복귀, 물약 개수 그대로.
4. 관전 중 동료도 쓰러짐 → 관전이 끝나고 2초 뒤 두 화면에 "전멸" 동시. 한 명만 누르면 "동료를 기다리는 중"/"동료가 준비했습니다", 둘 다 누르면 검은 화면 → 마지막 체크포인트, 물약 5개, 보스 HP·태세 가득, 보스 바 숨김.
5. 둘이 거의 동시에 쓰러짐 → 사망 화면 없이 전멸.
6. 미니보스 2·최종보스 처치 → 바로 "퇴마 성공"(컷신 없음).

## 8. 위험·미해결
- 관전 중 동료 연결 끊김·한 명만 누른 뒤 끊김·오래 안 누름은 명세 TBD. 지금은 남은 사람만 누르면 재시작(슬롯 비트로 셈), 제한 시간 없음.
- 쓰러진 동안 Tab 인벤토리(확인 전용)는 5단계.
- 처치 컷신이 없는 보스는 사망 RPC 순간 바로 "퇴마 성공". 컷신 중 다른 컷신이 이어지면 그 뒤로 밀린다.
- `VictoryBanner` 코드·`DA_VictoryBanner_MiniBoss01`은 쓰는 곳이 없어졌지만 남겨 둠(정리 후보).

## 재시작 로딩 (2026-12-06, DEC-162 ⑤)
메인 메뉴를 거쳐 들어온 게임이면 전멸 재시작의 검은 덮개 대신 로딩 화면 배경(`DA_StartFlowUi.LoadingBackground`)이 막대 없이 같은 알파로 덮인다(`CombatHud.Death` → `GameFlowController.SetRestartCover`). HUD가 꺼질 때 덮개를 0으로 되돌린다. `GameFlowController`가 없는 개발 씬은 예전 검은 덮개. 자세한 내용은 `Start_Loading.md`.

- 2026-12-11 DEC-188 확장: 안내 글자 3개 크림 → 회백 #D8D4CC. 사망 제목 #C8322A와 "퇴마 성공" 흰색은 그대로(흰색은 명세 수치 테스트 `DeathScreenTests.Data_MatchesSpecNumbers`가 지킴).
