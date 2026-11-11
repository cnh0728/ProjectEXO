# 결정 로그 — UI·HUD

[2026-11-04 분리] `../DECISIONS.md`(색인)에서 카테고리별로 나눈 파일이다. 승인된 결정만 기록한다. 새 결정은 `../DECISIONS.md`의 "기록 절차"를 따른다.

**범위:** 전투 HUD, 화면 표시 방식 (인벤토리 UI는 아이템·인벤토리)

| ID | 날짜 | 영역 | 결정 | 근거 | 상태 | 영향 문서/코드 |
|---|---|---|---|---|---|---|
| DEC-021 | 2026-11-02 | 전투 HUD | 1차 필수 전투 HUD 구현 방식. ① 코드는 `Assets/Scripts/Networking/Hud/`(기존 Networking asmdef, NGO 격리 유지). ② 프리팹 없이 `CombatHud` 컴포넌트가 런타임에 Canvas 계층 생성(인스펙터로 레이아웃·색 조정). ③ TMP 사용, 1차 텍스트는 숫자·영문만(한글 폰트 보류), TMP Essential Resources는 개발자가 임포트. ④ 적 HP 바는 스크린 캔버스 1개 + 월드→스크린 투영 + 풀링(적 프리팹 무변경). ⑤ `NetworkEnemy.Registry`(표시 전용 정적 레지스트리) 추가, 규칙 미사용. ⑥ `NetworkSpikeBootstrap` 패널을 세션 중 좌하단으로 이동. ⑦ Play·2인 검증은 개발자 직접 수행 | 개발자 승인("권장안대로 진행", AI 권장안 7항목) | approved | `Design/UI/Combat_HUD.md` |
| DEC-058 | 2026-11-11 | UI 배칭 | UI 드로우콜 감소. ① ProjectSettings Sprite Packer 모드 Disabled → **Sprite Atlas V2 - Enabled**(에디터·빌드 모두, 팀 전원 적용). ② 아틀라스 접두사 `SA_`, 위치 `Assets/Art/UI/Atlases/`. ③ `SA_UI_Inventory` 1장 = `Art/UI/Sprites` 9-slice 11장 + `Art/UI/Icons` 폴더(아이템 아이콘 포함, 폴더 단위라 새 아이콘은 자동 포함). `T_UI_InkWash`(2048×1152 전체 화면 배경)는 제외. 설정은 원본과 같게(무압축 RGBA32·Bilinear·sRGB·밉맵 없음), Rotation·Tight Packing 끔, Padding 4, 최대 2048. ④ 아이템 아이콘 별도 아틀라스 분리는 아이콘 ~100개 이상이거나 HUD 퀵슬롯 등 다른 화면에서도 쓰게 될 때 다시 판단. ⑤ 전투 HUD는 에셋 스프라이트가 없어(흰 텍스처·런타임 조준 링) 아틀라스 대상 없음. 매 프레임 움직이는 적 HP 바·동료 이름표는 하위 Canvas `WorldMarkers`로 분리(배치 +2 감수, 재배칭 범위 축소). ⑥ 프리팹 자식 순서 재배치(텍스트·이미지 교차 제거)는 비주얼 변경 위험으로 하지 않음 | 개발자 승인(질문 3항목: "V2 - Enabled", "SA_UI_Inventory 하나", "적 HP바·이름표 분리") | approved (구현됨, 인벤토리 25→4 배치, EditMode 299/299 PASS, Play 1인 PASS; 2인 NOT RUN) | `Design/UI/UI_Batching.md`, `Design/UI/Combat_HUD.md`, `CombatHud.cs` |
