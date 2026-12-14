# 위험 및 개선 제안 목록

프로젝트 조사 전에는 위험이 확인됐다고 단정하지 않는다. 발견한 항목만 근거와 함께 추가한다.

| ID | 심각도 | 현상 및 근거 | 영향/발생 조건 | 대응안 | 예상 비용 | 승인 필요 | 상태 |
|---|---|---|---|---|---|---|---|
| R-001 | MEDIUM | 언리얼에서 가져온 에셋의 라이선스 미확인 (2026-11-03): ① `Assets/Art/Characters/Mannequin/`의 UE4 마네킹은 Epic 기본 콘텐츠로, Unreal EULA상 언리얼 엔진 외 사용이 제한될 수 있음 ② `Art/Animation/Hero/Clips/DualBlade/` 애니메이션 세트·`Art/Weapons/Sword/SM_Sword_DualBlade`의 판매 라이선스(엔진 외 사용 허용 여부) 확인 전 ③ (2026-11-04 추가) `Art/Characters/Archer/`(`SK_Archer`)·`Art/Animation/Hero/Clips/Archer/` 애니메이션 세트 — 언리얼용 `Frank RPG Archer` 팩(구매처 확인 필요), 엔진 외 사용 허용 여부 확인 전 ④ (2026-11-17 추가) `Art/Animation/Mob_01/Clips/Sword/` 애니메이션 31개 — 아트 담당 언리얼 프로젝트의 `Sword_Animations`(기획안상 Sword Animations Pack, Studio9CG), 구매 계정·엔진 외 사용 허용 여부 확인 전 | 출시·외부 공개 빌드에 포함되면 라이선스 위반 소지 | 마네킹은 테스트 전용으로만 쓰고 출시 전 자체 캐릭터로 교체. 애니메이션 세트는 구매처 라이선스 확인 후 유지/교체 결정 | 확인 0.5일, 교체 시 캐릭터 1종 | 개발자·아트 | 확인 필요 |
| R-002 | LOW | 경복궁 문화유산 3D 원본의 출처 표시 의무 (2026-11-06, 레벨 아트): `Assets/Art/Environment/Gyeongbokgung/`의 광화문(`SM_BO_Z01` 안 `SM_GHM_*`, `Textures/Gwanghwamun/` 41장)·경회루(`SM_BO_Z03` 안 `Gyeonghoeru`)·협생문(`SM_BO_Z02` 안 `Hyeopsaengmun`) 메쉬·텍스처. 보류 중인 흥례문·행각·근정문·근정전·수정전 원본(레벨 아트 PC `D:\Work\Unity\FBX\Level\`)도 같은 출처. **출처: 국가유산청. 이용 조건(아트 확인, 2026-11-06): "자료 출처 표시는 반드시 '국가유산청'으로 표기"** | 빌드·외부 공개물(게임 크레딧, 트레일러·스크린샷 게시물 등)에 출처 표시가 빠지면 이용 조건 위반 | 게임 크레딧에 "국가유산청" 출처 표기 항목을 넣는다(UI 담당과 위치 협의). 외부 공개 자료에도 같은 표기. 그 밖의 조건(상업 이용·변경 허용 범위)은 원본 이용 안내문에서 추가 확인되면 이 행에 기록 | 크레딧 1줄 | 아트·UI | 게임 안 표기 완료 (엔딩 크레딧, DEC-223, 2026-12-14). 외부 공개물(트레일러 등)은 따로 표기 필요 |
| R-003 | LOW | CC BY 4.0 외부 에셋의 제작자 표기 의무 (2026-12-06): 경회루 연못 섬 나무 `PF_LV_Z03_HillTree`(Sketchfab "Hill Top Tree" by Kadota, 원본을 합치고 크기를 줄여 수정). 2026-12-08 추가: 화톳불 `PF_Brazier`(Sketchfab "Brazier" by 국가유산청, 크기·텍스처 수정) — 크레딧에 "국가유산청" 표기. 출처·링크는 `Assets/Art/Environment/Gyeongbokgung/README.md` "외부 무료 에셋" 표 | 빌드·외부 공개물에 제작자·라이선스 표기가 빠지면 이용 조건 위반 | 게임 크레딧에 "Hill Top Tree by Kadota, CC BY 4.0 (modified)" 1줄. R-002 크레딧 항목과 함께 넣는다 | 크레딧 1줄 | 아트·UI | 게임 안 표기 완료 (엔딩 크레딧, DEC-223, 2026-12-14). 외부 공개물(트레일러 등)은 따로 표기 필요 |

## 분류
- `BLOCKER`: 안전하게 진행할 수 없거나 핵심 작업을 막는 문제
- `HIGH`: 큰 기능·데이터·통합 위험
- `MEDIUM`: 제한된 범위의 안정성·유지보수 위험
- `LOW`: 영향이 작고 우회 가능한 문제
- `IMPROVEMENT`: 필수 수정은 아니지만 개선 가치가 있는 항목

발견만으로 범위 밖 리팩터링을 실행하지 않는다. 긴급 위험은 작업을 중단하고 개발자에게 보고한다.
