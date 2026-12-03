# §5.34 흑백 화면 연출 제거 (DEC-127, 2026-12-03)

## 목적
개발자 결정으로 미니보스 1의 흑백 화면 연출(전투 전 대기·컷씬 동안 흑백, 전투 시작 순간 쇼크웨이브로 컬러 전환)을 없앤다.

## 기존 동작
- `DA_EnemyFeedback_MiniBoss01`의 `PreFight` 유지 연출 줄이 `PF_FX_Temp_ColorZone`(`ScreenColorZone`)을 띄웠다.
- `ScreenColorZone`이 `PC_Renderer`의 `ColorZone` 전체 화면 패스를 켜서 보스 주변을 뺀 화면을 흑백으로 만들고, 전투가 시작되면 `DA_ColorZone_MiniBoss01`의 쇼크웨이브 값으로 컬러를 퍼뜨린 뒤 꺼졌다 (§5.10, §5.19, DEC-078·087).

## 변경
- 연출 데이터에서 그 한 줄만 지웠다. 이제 패스를 켜는 곳이 없다.
- 코드·셰이더·프리팹·수치 에셋·렌더러 패스·흑백 예외 머티리얼은 남겼다. 켜는 곳이 없으므로 프레임 비용은 없다.

## 영향
- 흑백·쇼크웨이브 고리·화면 일렁임이 모두 사라진다.
- 비명(`FightStart`)·얼굴 조명·달빛·분위기 덮어쓰기는 그대로다.
- 연꽃잎·꺾임 피의 흑백 예외 스텐실 패스는 남아 있지만 효과가 없다.

## 검증
- 컴파일 Error 0 (2026-12-03).
- EditMode 907/908 PASS. 실패 1건은 이번 변경과 무관한 `FinalBossDataTests.ActionClips_StayNearGround`(DEC-124 때부터 있던 실패).
- 1인 Play PASS (2026-12-03, 개발자 요청으로 AI 실행 1회): 대기(PreFight, 카메라 약 34m)·컷씬(Intro)·전투 시작 뒤(Normal) 모두 `ScreenColorZone` 0개, `ColorZone` 패스 꺼짐, 캡처 3장 컬러. 비명 클립(`SFX_MB1_RevealScream`)은 전투 시작 뒤 소리 풀에 걸려 있었다 — 재생 순간 자체는 측정하지 않음. 재도전·2인은 NOT RUN.

## 미해결
- 흑백이 빠진 컷씬이 심심하게 보이면 다른 연출로 메울지 정해야 한다.
