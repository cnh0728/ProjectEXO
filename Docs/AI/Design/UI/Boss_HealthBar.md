# 보스 체력바 (BossHealthBar)

> [2026-12-06, DEC-160] UI 명세서 2단계로 배치·게이지 규칙이 바뀌었다. 현재 사실은 `HUD_Spec.md`가 우선한다.

상태: implemented (2026-11-22, DEC-091) · 그로기(태세) 게이지 추가 (§10) · Play NOT RUN
관련: `Boss_Gauge_Handoff.md`(인수인계 원문), `Combat_HUD.md`, `UI_Batching.md`, `Design/Gameplay/Enemy_MiniBoss01.md`, `Design/Gameplay/Boss_Finisher_Victory.md`

## 1. 목적
화면 하단 가운데에 보스 이름과 HP 바를 보여 준다. 첫 적용 대상은 미니보스 1 "꽃자리 여령"이고, 미니보스 2·3은 데이터 에셋과 컴포넌트 하나를 추가해 붙인다.

## 2. 기존 동작
- 적 머리 위 HP 바(`EnemyHealthBarLayer`)만 있었고 보스 전용 바는 없었다.
- 보스 HP·상태는 `NetworkEnemy`의 `Health`·`StateValue`(호스트가 쓰고 모든 피어가 읽음)에 이미 동기화된다.

## 3. 구조
| 역할 | 파일 | 내용 |
|---|---|---|
| 지연 게이지 계산 (순수 C#) | `Assets/Scripts/Combat/Core/BossGaugeDelayTracker.cs` | 채움 즉시 감소, 딜레이바 대기 → 감소, 연속 피격 시 대기 재시작, 회복 시 둘 다 즉시 올림 |
| 시간 값 | `Assets/Scripts/Combat/Core/FBossHealthBarTiming.cs` | 등장 0.8초·상승 24px, 대기 0.5초·감소 1초, 흔들림 0.1초·2.5px, 프레임 밝아짐 0.15초, 사망 유예 0.2초·먹물 페이드 1.2초(앞 60%가 먹물 번짐) |
| 데이터 | `Assets/Scripts/Combat/Data/BossHealthBarData.cs` → `Assets/Data/UI/DA_BossHealthBar_MiniBoss01.asset` | 이름·부제(한자)·뷰 프리팹·스프라이트·색·게이지 영역·위치·시간 |
| 화면 | `Assets/Scripts/Networking/Hud/BossHealthBar.cs` → `Assets/Prefabs/UI/PF_UI_BossHealthBar.prefab` | `Init(bossName, maxHp)`·`Init(data, maxHp)`, `ShowAppear`, `SetHealth`, `PlayDeath`, `ResetToFull`, `HideImmediate`. 이름 폰트 필드 `NameFont` |
| 연결 | `Assets/Scripts/Networking/Hud/BossHealthBarSource.cs` (보스 프리팹 루트) | 이벤트를 받아 화면에 전달. 뷰는 프리팹당 1개를 만들어 씬 전환에도 유지 |
| 디버그 | `BossFinisherDebugKeys` F1, `NetworkEnemy.ServerDebugDamage` | 호스트에서 최대 HP 10% 감소 (에디터·개발 빌드 전용) |

### 3.1 레이어 (아래 → 위)
`Gauge/Back`(바 배경) → `Gauge/Delay`(딜레이바, Filled) → `Gauge/Fill`(체력 채움, Filled 가로·왼쪽 기준 → 오른쪽부터 줄어듦) → `Posture/Back`·`Posture/Fill`·`Posture/Broken`(그로기 게이지, §10) → `Frame`(프레임 + 장식 한 장) → `Ink`(사망 먹물) · `Name`(이름)

장식(태극 원판·상단 꽃·양 끝 구름)은 게이지 영역과 겹치지 않아 프레임과 한 장으로 둔다. 장식이 게이지를 덮는 디자인이 오면 장식 칸을 따로 추가한다.

### 3.2 데이터 흐름
1. 보스 스폰(`OnNetworkSpawn`) → `Health`·`StateValue` 구독, 다음 프레임에 현재 상태로 한 번 맞춘다(호스트에서 `NetworkEnemy`가 초기값을 쓰기 전에 읽지 않도록).
2. 상태가 PreFight·Intro·Dead가 아닌 값이 되면(등장 컷씬 종료 = Intro → Normal) 뷰를 만들고 `Init` → `ShowAppear`.
3. `Health` 변경 → `SetHealth`. 줄었으면 흔들림·프레임 밝아짐·딜레이 대기 재시작.
4. `Dead` → `PlayDeath`: 0.2초 유예(호스트에서 상태 변경이 막타 RPC보다 먼저 오기 때문) → 컷씬(`CinematicScreen.bActive`)이 끝날 때까지 대기 → 1.2초 먹물 페이드 → 숨김.
5. 전멸 카운트다운 시작(`WipeRespawnAtServerTime ≥ 0`) → 숨김. 체크포인트 부활로 보스가 리셋되면(PreFight) 가득 찬 상태로 다음 전투에서 다시 등장.
6. 컷씬 중에는 Canvas를 끈다(HUD와 같은 규칙).

### 3.3 갱신 비용
- HP는 이벤트로만 받는다. `Update`는 등장·흔들림·딜레이·사망 연출 중에만 돌고, 끝나면 `enabled = false`로 멈춘다. 컷씬 시작·종료는 `CinematicScreen.ActiveChanged` 이벤트로 받아 Canvas를 끄고 켠다(바가 보이는 동안만 구독). 사망 대기 중 컷씬이 돌면 멈춰 있다가 컷씬 종료 이벤트로 깨어 먹물 페이드를 시작한다.
- 먹물 이미지는 사망 연출 때만 켠다(평소 `Image.enabled = false`).
- 뷰는 자기 Overlay Canvas(정렬 5)에 있어 흔들림 중 재배치가 전투 HUD Canvas에 번지지 않는다.
- 스프라이트 4장은 `Assets/Art/UI/Atlases/SA_UI_BossBar.spriteatlasv2` 한 장에 묶었다. 설정은 `SA_UI_Inventory`와 같되 **밉맵 켬·Trilinear·여백 16px**(§9 — 큰 프레임을 여러 해상도에서 줄여 그리기 때문). 이름 TMP는 다른 머티리얼이라 별도 배치다.
- 이름 문자열은 `Init`에서 한 번만 만든다. 피격 때 할당 없음(코드 기준, 프로파일러 측정 NOT RUN).

## 4. 에셋
> 프레임 그림은 2026-12-15에 바뀌었고 방울이 추가됐다. 현재 값은 `HUD_Spec.md` §12(DEC-224)가 우선이며, 아래 프레임 줄과 게이지 영역·화면 배치는 옛 기록이다.

| 파일 | 크기 | 만든 방법 |
|---|---|---|
| `Assets/Art/UI/BossHealthBar/T_UI_BossBar_Frame.png` | 1956×174 | 디자인 webp(2000×197)에서 배경 제거(가장자리에서 밝기 18 이하 영역을 지우고 경계 2px은 밝기 18~60을 투명도로) → 게이지 자리(원본 x 310~1816, y 88~129) 투명 → 양 끝에 남은 예시 빨강·검정 제거 → 내용 영역으로 자름 |
| `T_UI_BossBar_Fill.png` | 8×64 | 세로 그라데이션 위 #C93A2B → 아래 #A3201E (가운데가 조금 밝음). 가로로 같은 색이라 Filled로 잘려도 색이 변하지 않는다 |
| `T_UI_BossBar_Solid.png` | 8×8 | 흰색. 바 배경(#141210)·딜레이바(#D8C9A0)는 데이터 색으로 입힌다 |
| `T_UI_BossBar_Ink.png` | 512×64 | 노이즈로 만든 먹물 얼룩(흰색 + 알파). 색은 `InkColor` |
| `Assets/Art/UI/Fonts/DeogonPrincess.ttf` | 7.9MB | 원본 그대로 (바이트 비교 동일) |
| `Assets/Art/UI/Fonts/KR_Deogon SDF.asset` | — | TMP Dynamic SDF(원본 TTF를 실행 중에 읽어 필요한 글자만 그림), 샘플 48·여백 5·256²(§8에서 90·9·1024²에서 줄임), 빌드 시 동적 데이터 비움, 대체 `KR_Serif SDF`. [2026-11-22 21:44 복구] 이 에셋은 만든 뒤 머티리얼·아틀라스 하위 에셋과 최종 설정이 한 번도 파일로 저장되지 않았다 — 프로젝트의 `DynamicFontSaveGuard`(`Assets/Editor/DynamicFontSaveGuard.cs`, 11-04)가 `Assets/Art/UI/Fonts/` 안 Dynamic 폰트의 자동 저장을 막기 때문. Unity가 메모리 부족으로 꺼진 뒤 두 프리팹의 머티리얼 참조가 끊겨 `MissingReferenceException`이 났고, 같은 GUID로 다시 만들어 가드의 1회 통과로 저장, 두 프리팹(`PF_UI_VictoryBanner`·`PF_UI_BossHealthBar`) 라벨 머티리얼을 새 하위 에셋으로 다시 연결했다(개발자 승인 "1~3번 진행"). 이후 이 폰트를 다시 만들거나 설정을 바꾸면 메뉴 `ProjectEXO/UI/Save Dynamic Font Assets (Deliberate)`로 저장해야 한다. `VictoryBannerTests.DeogonFont_*`가 파일 저장·프리팹 참조를 검사한다. |

게이지 영역 `GaugeRect`(프레임 안, 왼쪽 아래 기준 0~1) = x 0.14213, y 0.32184, 폭 0.78016, 높이 0.24713. 프레임 구멍보다 가로 10px·세로 1px 크게 잡아 틈이 없게 했다.

화면 배치(1920×1080 기준, §9 조정 후): 폭 1100px, 높이 98px(프레임 비율), 아래 여백 18px. 이름은 **왼쪽 정렬**, 게이지 시작점(`NameLeftInset` 0.14724 = 태극 문양 바로 오른쪽)에서 시작하고 36px 칸·글자 30, 프레임 위 끝에서 14px 겹친다(`NameGap` -14) → 위 끝 약 138px. 연계 표식(중심 170px, 지름 56px → 아래 끝 142px)과 겹치지 않는다.

## 5. 이미지 품질 메모
- 원본이 손실 압축 webp이고 알파가 없어, 밝은 배경 위에서는 바 윗선 주변에 압축 잡티(짙은 점)가 보일 수 있다. 어두운 배경에서는 거의 보이지 않는다. **해결: 디자인 툴에서 투명 배경 PNG로 다시 내보내면** 배경 제거 단계 없이 같은 좌표로 다시 만든다.
- 원본 폭 2000px → 1080p에서 0.49배로 줄여 그리므로 선명하다. 4K(폭 1920px로 그림)에서도 원본 이하라 흐려지지 않는다. 더 크게 쓰려면 4000px 원본이 필요하다.
- 비율은 원본 그대로 약 11.2:1(프레임 잘라낸 뒤). 요청 비율 12:1과 조금 다르다 — 늘리면 장식이 찌그러져 원본 비율을 유지했다.
- 게이지 왼쪽 끝은 장식 경계를 따라 뾰족하게 비워져 있어, 채움이 그 모양대로 시작된다.

## 6. 검증
| 항목 | 결과 |
|---|---|
| 컴파일 Error | PASS (0건) |
| EditMode `BossHealthBarTests` 6개 (지연 게이지 3·상태 판정 1·데이터/프리팹 연결 2) | PASS |
| EditMode 전체 | PASS 679/679 (2026-11-22, 먹물·이름 간격 수정 전 실행 — 수정 뒤 재실행은 §6.2) |
| 오프스크린 렌더 (미리보기 씬, 16:9·21:9·4:3, 먹물 0·50·100%) | PASS — 하단 가운데·비율 유지·게이지가 프레임 구멍에 맞음. 이 확인에서 스타일 적용 시 먹물이 불투명으로 들어가는 버그를 찾아 고침(`ApplyStyle` 끝에서 `ResetVisuals`) |
| 1인 Play (등장·F1 피격·연속 피격·사망 먹물·전멸 리셋) | NOT RUN |
| 2인 (클라이언트에서 같은 표시) | NOT RUN |

### 6.1 Play 체크리스트 (개발자 확인용)
1. `LV_DEV_Gyeongbokgung` 1인 호스트 → 미니보스 1 전투 구역 진입 → 등장 컷씬이 끝나는 순간 바가 0.8초 동안 아래에서 올라오며 나타난다.
2. F1 → 빨강이 즉시 10% 줄어든다(미니보스 1은 딜레이바 없음, §9). 바가 아주 약하게 흔들리고 프레임이 잠깐 밝아진다.
3. F1 연타 → 누를 때마다 빨강이 바로 줄고 흔들림이 다시 난다.
4. F1로 0까지 → 막타 연출이 있으면 연출이 끝난 뒤, 없으면 0.2초 뒤에 먹물이 가운데부터 번지며 1.2초에 사라진다.
5. 전멸 → 카운트다운 시작과 함께 바가 사라지고, 부활 뒤 다시 전투에 들어가면 가득 찬 바로 등장한다.
6. 해상도·종횡비 변경(Game 뷰 16:9·21:9·4:3) → 하단 가운데, 비율 유지, 연계 표식과 안 겹침.

## 7. 미해결·위험
- 배경 제거 품질(§5) — 투명 PNG 필요.
- 그로기(태세) 게이지 배치는 기획 정보가 없어 개발자 기본안(HP 위·더 얇게·노랑)으로 넣었다(§10). 기획 배치가 오면 `PostureRect`·색만 바꾼다.
- 상태가 처음부터 Normal인 보스(PreFight 없음)는 스폰 즉시 바가 뜬다. 미니보스 2·3에 등장 조건이 다르면 Source에 조건을 추가해야 한다.
- 한 명만 죽었다 살아날 때 보스 HP를 회복시키는 규칙은 없다(기존 규칙: 전멸 → 체크포인트 부활 때만 리셋). 바꾸려면 게임 규칙 결정이 필요하다.
- 폰트 라이선스 문서가 압축 파일에 없다 — 국립한글박물관 공식 조건 문서를 받아 보관 권장.

## 8. 렌더링 최적화 (2026-11-22, 전·후 측정)
요구: 이미지 1콜 + 텍스트 1콜, 마스크·LayoutGroup·Raycast 없음, 전용 Canvas, 이벤트로만 갱신, 연출이 끝나면 갱신 정지, 이름 문자열 1회, 에셋 공유. 외형이 바뀌는 최적화는 하지 않는다.

측정: `UiBatchingBenchmarkTests.BossHealthBar_VisibleAfterHit_ReportsBatchCountAndIdleState` — 프리팹을 1920×1080 RenderTexture에 렌더하고 에디터 Profiler UI 데이터에서 체력바 Canvas의 배치를 읽는다. 조건: HP 70%로 맞은 뒤 연출이 끝난 상태(편집 모드는 `Time.unscaledTime`이 0에 고정이라 테스트가 등장·흔들림·딜레이 끝 상태로 맞춘다), 에디터, Sprite Atlas V2 켬. 피격 비용은 미리보기 씬에서 `SetHealth` 1,000회 평균.

| 항목 | 적용 전 | 적용 후 | 단위·비고 |
|---|---|---|---|
| UI 배치 (체력바 Canvas) | 2 | 2 | 이미지 1 + 텍스트 1, 끊김 이유는 TMP 머티리얼 1회뿐 |
| 정점 | 40 | 40 | 투명 먹물은 원래도 그리기 단계에서 걸러지고 있었음(추정) |
| 켜진 그래픽 / 그중 투명 | 6 / 1 | 5 / 0 | 먹물 이미지를 사망 연출 때만 켬 |
| 연출이 끝난 뒤 `Update` | 켜짐 (매 프레임 컷씬 bool 확인) | **꺼짐** | 측정 4프레임 중 실행 4회 → 1회 |
| `SetHealth` 1회 | 0 B, 0.19 µs | 변경 없음 | 할당·시간 (적용 전에만 측정, 코드 경로 동일) |
| 연출 중 `Update` 1회 | 0 B, 0.95 µs | NOT RUN | 적용 전만 측정 |
| 이미지 아틀라스 `SA_UI_BossBar` | 2048×256 RGBA32, 밉맵 없음, 약 2MB | 변경 없음 | 압축은 외형 변경이라 제안만(§8.1) |
| 이름 폰트 아틀라스 | 1024² Alpha8 = 1MB | **256² Alpha8 = 64KB** | 샘플 90→48·여백 9→5. 이름 렌더 차이 평균 0.8/255(1080p·4K, 눈으로 구분 안 됨) |
| 폰트 원본 TTF | 약 7.6MB (메모리) | 변경 없음 | 동적 방식에서는 원본 전체가 올라감 |

### 8.1 요구사항 대조
- 아틀라스: 프레임(음양 엠블럼·장식 포함)·배경·채움·먹물이 한 장(`SA_UI_BossBar`), 2048 이하. 밉맵은 처음에 껐다가 §9에서 켰다(작은 화면에서 계단 현상).
- 그리기 순서: 배경 → 딜레이 → 채움 → 프레임 → 먹물(모두 같은 텍스처·Default UI Material) → 이름(TMP). 사이에 다른 머티리얼이 끼지 않는다.
- 채움·딜레이: Image Filled + fillAmount. Mask·RectMask2D·LayoutGroup·GraphicRaycaster 0개, 모든 그래픽 Raycast Target 꺼짐.
- 갱신: HP는 NetworkVariable 이벤트, 컷씬은 `CinematicScreen.ActiveChanged` 이벤트. 흔들림은 RectTransform 위치만 바꾼다. 보스가 없으면 Canvas·컴포넌트를 끄고 오브젝트는 프리팹당 1개를 재사용한다.
- 메모리: 이름은 `Init`에서 1회 설정(피격 때 문자열 없음), 미니보스 2·3은 같은 뷰 프리팹·같은 아틀라스를 참조하면 추가 로드가 없다.
- 제안만(외형 변경 가능): 아틀라스 BC7 압축(2MB → 약 0.5MB, 금박 장식에 압축 흔적 가능). 폰트 정적 SDF(필요한 글자만 굽고 빌드에서 TTF 제외 → 약 7.6MB 절약, 폰트 변환이라 라이선스 확인 후에만).
- 위험: 256² 폰트 아틀라스에는 샘플 48 기준 글자 약 16개가 들어간다. 미니보스 2·3 이름과 한자를 합쳐 넘으면 두 번째 아틀라스 페이지가 생겨 텍스트 배치가 1 → 2가 된다. 그때는 512²로 올린다.

### 8.2 직접 확인하는 방법
- Frame Debugger: Window > Analysis > Frame Debugger > Enable → `UGUI.Rendering.RenderOverlays` 아래 `PF_UI_BossHealthBar`의 Draw 항목 수.
- Profiler: Window > Analysis > Profiler > UI 모듈 → Canvas 목록에서 `PF_UI_BossHealthBar`의 Batch Count.


## 9. 개발자 확인 후 조정 (2026-11-22)
개발자 Play 확인: "글자는 왼쪽정렬", "글자랑 ui 조금씩 키우고", "피 깎으면 팍팍 깎이는 거 보여지게, 노란색은 도트딜 같아서 별로", "너무 픽셀아트처럼 나왔는데 해상도 떨어져 보인다".

| 항목 | 전 | 후 |
|---|---|---|
| 바 폭 / 높이 (1080p) | 960 / 85px | 1100 / 98px (약 +15%) |
| 이름 글자 / 정렬 | 26 / 가운데 | 30 / 왼쪽 (게이지 시작점) |
| 딜레이바 (미니보스 1) | 미색, 0.5초 대기 후 1초 감소 | 없음 (`Style.Delay` 비움, 대기·감소 0초). 코드는 남아 다른 보스는 데이터로 켤 수 있음 |
| 아틀라스 밉맵 | 없음 (Bilinear, 여백 4) | 12단계 (Trilinear, 여백 16) |
| 아틀라스 메모리 | 약 2.0MB | 약 2.7MB (에디터 측정 4096 → 5483KB, 에디터는 CPU·GPU 사본을 함께 셈) |
| UI 배치 / 정점 (측정 테스트) | 2 / 40 | 2 / 36 (딜레이 이미지 빠짐) |
| 검증 | — | EditMode 683/684 — 실패 1건은 다른 세션 작업 중인 `VictoryBannerTests`(배너 문구), 체력바 테스트 7개 PASS. 1117×619·1920×1080 렌더 확인. Play NOT RUN |

- 픽셀처럼 보인 원인: 1956px 프레임을 작은 Game 창(약 1117×619)에서 554px로, 즉 3.5배 줄여 그리는데 밉맵이 없어 원본 픽셀을 건너뛰며 찍었다. 1080p 전체 화면에서도 2배 축소라 약하게 남는다. 같은 해상도 비교 렌더로 밉맵을 켜면 계단이 사라지는 것을 확인했다.
- 밉맵을 켜면 아틀라스 안 스프라이트끼리 색이 번질 수 있어 여백을 16px로 늘렸다(밉맵 4단계까지 1px 이상 유지).
- 처음 최적화 요구의 "UI라 밉맵 끄기"와는 다르다 — 화면 크기 그대로 그리는 UI에는 맞는 규칙이지만, 이 바처럼 큰 이미지를 여러 해상도에서 줄여 쓰는 경우에는 밉맵이 필요하다(개발자 승인 "둘 다 진행").

## 10. 그로기(태세) 게이지 (2026-11-22, 개발자 지시)
개발자 지시: "그로기체력도 표시. 정보가 없다면 체력 위에 체력보다 좀 더 작고 노란색으로, 다 달면 깨진 모양으로". 기획 문서에는 배치 정보가 없어(순서 "이름 → HP → 태세"만 있음) 지시의 기본안을 따랐다.

| 항목 | 내용 |
|---|---|
| 값 | 채움 = `NetworkEnemy.Posture / Config.MaxPosture`, 오른쪽부터 줄어든다. `Config.bUsesPosture`가 false면 게이지 전체를 숨긴다 |
| 깨짐 | 상태가 `Groggy`인 동안 채움 대신 `Posture/Broken`(금 간 조각)을 보여 준다. 깨지는 순간 기존 피격 흔들림·프레임 밝아짐을 한 번 낸다. 그로기가 끝나 태세가 회복되면 채움으로 돌아온다. 체크포인트 리셋(`ResetToFull`)도 깨짐을 푼다 |
| 연결 | `BossHealthBarSource`가 `Posture.OnValueChanged`를 구독하고, 등장·상태 변화 때 `BossHealthBar.SetPosture(현재, 최대, 그로기 여부)`를 부른다. 네트워크 변수·RPC 추가 없음 |
| 데이터 | `FBossHealthBarStyle`: `PostureFill`(= `T_UI_BossBar_Solid`), `PostureBroken`, `PostureRect`, `PostureBackColor`(#141210), `PostureFillColor`(#E8B83A), `PostureBrokenColor`(#F2C94C). 배경 스프라이트는 `Back`을 같이 쓴다 |
| 배치 | `PostureRect` = x 0.150, y 0.705, 폭 0.745, 높이 0.085 (프레임 기준). 1080p에서 HP 게이지(약 24px) 위 레일 바로 위, 두께 약 8px, 이름 아래 약 7px 여유. 프레임보다 먼저 그려 가운데 꽃 장식이 위를 덮는다 |
| 이미지 | `Assets/Art/UI/BossHealthBar/T_UI_BossBar_PostureBroken.png` 512×32, 흰색 + 알파. 코드로 생성(9조각, 조각 사이 비스듬한 2~3px 틈, 조각별 위아래 ±2px 어긋남, 잔금 14줄, 가장자리 이빠짐 10곳, 시드 7). 가져오기 설정은 `T_UI_BossBar_Ink`와 같다. `SA_UI_BossBar`가 폴더째 묶어 아틀라스에 자동 포함(스프라이트 4 → 5) |

### 10.1 검증
| 항목 | 결과 |
|---|---|
| 컴파일 Error | PASS (0건) |
| EditMode `BossHealthBarTests` 추가 2개 (데이터·프리팹 연결·HP 위 배치, 채움·깨짐·리셋·태세 없는 보스 숨김) | PASS |
| EditMode 전체 | PASS 689/689 |
| 오프스크린 렌더 1920×1080 (태세 60%, 깨짐) | PASS — 첫 배치(y 0.67)는 프레임 윗레일에 반쯤 가려 0.705로 올림 |
| 1인 Play (2026-11-22, 개발자 지시 "너가 테스트해주고" 1회) | PASS — 아래 §10.3 |
| 2인 (클라이언트에서 같은 표시) | NOT RUN |

배치 측정 (`UiBatchingBenchmarkTests.BossHealthBar_*`, 1920×1080 RenderTexture, HP 70%·연출 끝, 에디터, Sprite Atlas V2 켬. 첫 실행은 Profiler 데이터를 못 찾아 Inconclusive, 재실행 값):

| 항목 | 전 | 후 | 비고 |
|---|---|---|---|
| UI 배치 | 2 | 2 | 이미지 1 + 텍스트 1 유지 |
| 정점 | 36 | 44 | 태세 배경·채움 사각형 2개 |
| 켜진 그래픽 | 4 | 6 | 깨짐 이미지는 그로기 때만 켬 |
| 연출 끝난 뒤 `Update` | 꺼짐 | 꺼짐 | 태세 갱신도 이벤트로만 |

### 10.2 Play 체크리스트 (개발자 확인용)
1. 미니보스 1 등장 → HP 위에 노란 바가 가득 찬 상태로 함께 올라온다.
2. 두 사람이 연계를 완성할 때마다 노란 바가 오른쪽부터 줄어든다 (단독 적중으로는 줄지 않음 — DEC-067).
3. 0이 되는 순간 노란 바가 금 간 조각 모양으로 바뀌고 바가 살짝 흔들린다.
4. 그로기 4초가 끝나면 다시 가득 찬 노란 바로 돌아온다.
5. 전멸 → 부활 → 재전투 때 깨지지 않은 가득 찬 바로 등장한다.

### 10.3 1인 Play 확인 (2026-11-22, `LV_DEV_Gyeongbokgung` 호스트 자동 시작, AI 실행)
연계 완성은 1인으로 만들 수 없어 호스트 규칙 상태를 에디터 코드로 바꿔 넣었다: 태세 60 = `HostRules.Posture`·`Posture.Value` 쓰기, 그로기 = `CoopMarkRules.EnterGroggy` + `ServerEnterGroggy`(규칙 코어 진입을 직접 호출, 미니보스 1 연출 1단계 확인과 같은 방법). 플레이어는 보스 앞 5m로 순간이동해 전투를 시작했다.

| 항목 | 관찰 | 판정 |
|---|---|---|
| 등장 | 컷씬 종료(`Intro` → `Normal`) 뒤 바 표시, 태세 게이지 보임·비율 1·깨짐 아님 | PASS |
| 태세 60 | 비율 0.6, 게임 화면 캡처에서 노란 바가 60% 지점까지 | PASS |
| 그로기 | 상태 `Groggy`, 비율 0·깨짐 켜짐·흔들림 시작(`Update` 켜짐 → 끝나고 꺼짐). 캡처에서 노란 바가 금 간 조각으로 보임 | PASS |
| 그로기 종료 (4초) | 상태 `Normal`·태세 100 → 비율 1·깨짐 꺼짐, 캡처에서 가득 찬 노란 바 | PASS |
| 전멸 리셋 | 첫 시도 중 플레이어가 맞아 죽어 전멸 → 바 숨김, 보스 `PreFight`·태세 100으로 리셋 (재전투 때 가득 찬 바로 등장 확인) | PASS |
| 콘솔 / 씬 | Error 0, 종료 후 씬 3개 더티 없음 | PASS |

- 두 번째 시도는 플레이어 HP를 100000으로 올려 버텼다(실행 중 값만, 저장 안 함).
- Game 창이 약 1205px 폭이라 태세 바 두께가 약 4~5px로 보였다. 금은 보이지만 작은 창에서는 가늘다.
- 2인은 NOT RUN.

- 2026-12-11 DEC-188 확장: 보스 이름 #E6DCC3 → #D8D4CC(3종 모두). 자세 게이지 금색은 그대로.
