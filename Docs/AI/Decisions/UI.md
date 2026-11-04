# 결정 로그 — UI·HUD

[2026-11-04 분리] `../DECISIONS.md`(색인)에서 카테고리별로 나눈 파일이다. 승인된 결정만 기록한다. 새 결정은 `../DECISIONS.md`의 "기록 절차"를 따른다.

**범위:** 전투 HUD, 화면 표시 방식 (인벤토리 UI는 아이템·인벤토리)

| ID | 날짜 | 영역 | 결정 | 근거 | 상태 | 영향 문서/코드 |
|---|---|---|---|---|---|---|
| DEC-021 | 2026-11-02 | 전투 HUD | 1차 필수 전투 HUD 구현 방식. ① 코드는 `Assets/Scripts/Networking/Hud/`(기존 Networking asmdef, NGO 격리 유지). ② 프리팹 없이 `CombatHud` 컴포넌트가 런타임에 Canvas 계층 생성(인스펙터로 레이아웃·색 조정). ③ TMP 사용, 1차 텍스트는 숫자·영문만(한글 폰트 보류), TMP Essential Resources는 개발자가 임포트. ④ 적 HP 바는 스크린 캔버스 1개 + 월드→스크린 투영 + 풀링(적 프리팹 무변경). ⑤ `NetworkEnemy.Registry`(표시 전용 정적 레지스트리) 추가, 규칙 미사용. ⑥ `NetworkSpikeBootstrap` 패널을 세션 중 좌하단으로 이동. ⑦ Play·2인 검증은 개발자 직접 수행 | 개발자 승인("권장안대로 진행", AI 권장안 7항목) | approved | `Design/UI/Combat_HUD.md` |
