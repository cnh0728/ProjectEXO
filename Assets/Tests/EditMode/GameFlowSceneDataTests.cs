using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Flow;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class GameFlowSceneDataTests
    {
        private const string MenuScenePath = "Assets/Scenes/LV_MainMenu.unity";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string TipsPath = "Assets/Data/UI/DA_LoadingTips.asset";

        private static readonly Regex SceneEntryPattern = new Regex(
            @"(MainMenuScene|GameScene):\r?\n\s+SceneAsset: \{fileID: -?\d+(?:, guid: ([0-9a-f]{32}), type: \d+)?\}\r?\n\s+ScenePath: ?(.*)",
            RegexOptions.Compiled);

        // 줄 시작에 붙여 InScenePlacedSourceGlobalObjectIdHash(항상 0)와 구분한다
        private static readonly Regex HashPattern = new Regex(@"\n\s+GlobalObjectIdHash: (\d+)", RegexOptions.Compiled);

        private static string ReadScene(string Path)
        {
            if (!File.Exists(Path)) Assert.Ignore($"{Path}가 없다 (ProjectEXO/Flow/Build Game Flow Scenes 미실행).");
            return File.ReadAllText(Path);
        }

        [Test]
        public void MainMenuScene_IsFirstEnabledBuildScene()
        {
            ReadScene(MenuScenePath);
            EditorBuildSettingsScene[] Scenes = EditorBuildSettings.scenes;
            Assert.That(Scenes.Length, Is.GreaterThan(0));
            Assert.That(Scenes[0].enabled && Scenes[0].path == MenuScenePath, Is.True, "부팅 씬(빌드 0번)은 LV_MainMenu여야 한다.");
        }

        [Test]
        public void GameFlowController_SceneEntries_PointToEnabledBuildScenes()
        {
            string Text = ReadScene(MenuScenePath);
            var Enabled = new HashSet<string>();
            foreach (EditorBuildSettingsScene S in EditorBuildSettings.scenes)
            {
                if (S.enabled) Enabled.Add(S.path);
            }

            MatchCollection Matches = SceneEntryPattern.Matches(Text);
            Assert.That(Matches.Count, Is.EqualTo(2), "GameFlowController의 MainMenuScene·GameScene 항목을 찾지 못했다.");
            foreach (Match M in Matches)
            {
                string Guid = M.Groups[2].Value;
                string Path = M.Groups[3].Value.Trim();
                Assert.That(Guid, Is.Not.Empty, $"{M.Groups[1].Value}: SceneAsset 참조가 비어 있다.");
                Assert.That(AssetDatabase.GUIDToAssetPath(Guid), Is.EqualTo(Path), $"{M.Groups[1].Value}: SceneAsset과 ScenePath가 다른 씬을 가리킨다.");
                Assert.That(Enabled.Contains(Path), Is.True, $"{Path}가 빌드 설정에 없다.");
            }
        }

        [Test]
        public void MainMenuScene_SettingsHasWaterTessellationToggle()
        {
            string Text = ReadScene(MenuScenePath);
            Match M = Regex.Match(Text, @"WaterTessellationToggle: \{fileID: (\d+)\}");
            Assert.That(M.Success && M.Groups[1].Value != "0", Is.True, "GameFlowView.WaterTessellationToggle이 비어 있다.");
        }

        [Test]
        public void MainMenuScene_SettingsHasBrightness()
        {
            string Text = ReadScene(MenuScenePath);
            Assert.IsTrue(Regex.IsMatch(Text, @"BrightnessSlider: \{fileID: [1-9]\d*\}"), "GameFlowView.BrightnessSlider가 비어 있다.");
            Assert.IsTrue(Regex.IsMatch(Text, @"\n  Brightness: \{fileID: [1-9]\d*\}"), "GameFlowController.Brightness가 비어 있다.");
            ScreenBrightnessData Data = AssetDatabase.LoadAssetAtPath<ScreenBrightnessData>("Assets/Data/UI/DA_ScreenBrightness.asset");
            Assert.IsNotNull(Data, "DA_ScreenBrightness");
            StringAssert.Contains(AssetDatabase.AssetPathToGUID("Assets/Data/UI/DA_ScreenBrightness.asset"), Text, "ScreenBrightness.Data 연결");
            Assert.Less(Data.ResolveGamma(0f), Data.ResolveGamma(1f), "오른쪽이 더 밝다");
            Assert.Greater(Data.ResolveGamma(Data.DefaultValue), 0f, "기본값은 원본보다 조금 밝다");
        }

        [Test]
        public void GameScene_HasNoNetworkManagerOrBootstrap_AndHasEndTrigger()
        {
            string Text = ReadScene(GameScenePath);
            Assert.That(Text.Contains("::Unity.Netcode.NetworkManager"), Is.False, "LV_Game에 NetworkManager가 있으면 메인 씬 것과 중복된다.");
            Assert.That(Text.Contains("::ProjectEXO.Networking.NetworkSpikeBootstrap"), Is.False, "LV_Game에 스파이크 부트스트랩이 남아 있다.");
            Assert.That(Text.Contains("::ProjectEXO.Networking.Flow.LevelEndTrigger"), Is.True, "LV_Game에 LevelEndTrigger가 없다 (엔딩 조건 없음).");
        }

        [Test]
        public void GameScene_NetworkObjects_HaveUniqueNonZeroHashes()
        {
            string Text = ReadScene(GameScenePath);
            var Seen = new HashSet<string>();
            MatchCollection Matches = HashPattern.Matches(Text);
            Assert.That(Matches.Count, Is.GreaterThan(0));
            foreach (Match M in Matches)
            {
                Assert.That(M.Groups[1].Value, Is.Not.EqualTo("0"), "GlobalObjectIdHash가 0인 NetworkObject가 있다 (씬을 다시 열어 저장).");
                Assert.That(Seen.Add(M.Groups[1].Value), Is.True, $"GlobalObjectIdHash {M.Groups[1].Value}가 중복된다.");
            }
        }

        // ---------- [2026-11-11 추가] 명식 입력·결과 창 (DEC-059 ⑧) ----------

        private const string SajuUiPath = "Assets/Data/UI/DA_SajuUi.asset";
        // 명식 창은 KR_Serif, 로비의 일주 줄은 KR_Sans를 쓴다
        private static readonly string[] FontPaths = { "Assets/Art/UI/Fonts/KR_Serif SDF.asset", "Assets/Art/UI/Fonts/KR_Sans SDF.asset" };

        [Test]
        public void SajuUiData_ArraysMatchRuleCounts_AndYearRangeIsValid()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.That(Ui, Is.Not.Null, $"{SajuUiPath}가 없다 (ProjectEXO/Flow/Add Saju Panel To Main Menu 미실행).");
            Assert.That(Ui.ElementGlyphColors.Length, Is.EqualTo(5), "오행 글자색 5개");
            Assert.That(Ui.ElementHanja.Length, Is.EqualTo(5), "오행 한자 5개");
            Assert.That(Ui.ElementHangul.Length, Is.EqualTo(5), "오행 한글 5개");
            Assert.That(Ui.RadarAxisMax, Is.GreaterThan(0));
            Assert.That(Ui.ElementNames.Length, Is.EqualTo(5));
            Assert.That(Ui.ElementSkillNames.Length, Is.EqualTo(5));
            Assert.That(Ui.StemHanja.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.StemCount));
            Assert.That(Ui.StemHangul.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.StemCount));
            Assert.That(Ui.BranchHanja.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.BranchCount));
            Assert.That(Ui.BranchHangul.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.BranchCount));
            Assert.That(Ui.PillarTitles.Length, Is.EqualTo(4), "기둥 제목은 시/일/월/연 4개");
            // [2026-11-11 변경] 연도 범위 = MinYear ~ 현재 연도(MaxYear 0 이하) 또는 MaxYear
            Assert.That(Ui.MinYear, Is.GreaterThan(0));
            int MaxYear = Ui.ResolveMaxYear(System.DateTime.Now.Year);
            Assert.That(MaxYear, Is.GreaterThanOrEqualTo(Ui.MinYear));
            Assert.That(Ui.DefaultYear, Is.InRange(Ui.MinYear, MaxYear));
            Assert.That(Ui.ResolveMaxYear(2026), Is.EqualTo(Ui.MaxYear > 0 ? Ui.MaxYear : 2026), "MaxYear가 0 이하면 현재 연도까지");
            Assert.That(Ui.ResolveMaxYear(Ui.MinYear - 50), Is.GreaterThanOrEqualTo(Ui.MinYear), "시계가 잘못돼도 범위가 뒤집히지 않는다");
            // 먹을 섞은 안료 색 (DEC-193, DEC-166 대체). 밸런스 수치가 아니라 약속된 값이라 그대로 고정한다.
            string[] Expected = { "6F8C5E", "B04A3C", "9A6E4C", "B8AC7A", "557497" };
            for (int I = 0; I < 5; I++)
            {
                Assert.That(UnityEngine.ColorUtility.ToHtmlStringRGB(Ui.ElementGlyphColors[I]), Is.EqualTo(Expected[I]), $"오행 {I} 색 토큰");
                // 오행 색은 UI 글자색·선 색과 겹치면 안 된다 (金의 백색 ↔ 본문 글자 등)
                foreach (UnityEngine.Color Other in new[] { Ui.TitleText, Ui.BodyText, Ui.LineColor, Ui.SealRed })
                {
                    Assert.That(UnityEngine.ColorUtility.ToHtmlStringRGB(Other), Is.Not.EqualTo(Expected[I]), $"오행 {I} 색이 UI 색과 같다");
                }
            }

            Assert.That(Ui.AbsentElementAlpha, Is.InRange(0.05f, 1f));
            Assert.That(Ui.WeakMultiplierAlpha, Is.InRange(0.05f, 1f));
            Assert.That(Ui.PrimaryLabelScale, Is.GreaterThanOrEqualTo(1f));

            for (int I = 0; I < 5; I++)
            {
                Assert.That(Ui.ElementNames[I], Is.Not.Empty, "오행은 색만으로 구분하지 않는다 — 이름이 비면 안 된다");
                // [2026-11-11 변경] 어두운 판 위의 색 글자: 글자색이 먹빛 바탕보다 충분히 밝아야 읽힌다 (水를 흑색 그대로 쓰면 안 보인다)
                float Glyph = Ui.ElementGlyphColors[I].grayscale;
                Assert.That(Glyph - Ui.InkBlack.grayscale, Is.GreaterThan(0.25f), $"오행 {I}: 글자색이 바탕과 너무 가깝다 (밝기 {Glyph:0.00})");
            }
        }

        [Test]
        public void SajuUiData_TalismanStyle_HasArt_AndElementColorsStayApart()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.That(Ui, Is.Not.Null);
            Assert.That(Ui.TalismanSprite, Is.Not.Null, "부적 종이 그림");
            Assert.That(Ui.SealSprite, Is.Not.Null, "일주 인장 그림");
            Assert.That(Ui.StripRuleSprite, Is.Not.Null, "일간 요약 줄 붓선");
            Assert.That(Ui.ReinputRuleSprite, Is.Not.Null, "다시 입력 밑줄");
            Assert.That(Ui.DaySealText, Is.Not.Empty);
            Assert.That(Ui.BirthDaySealText, Is.Not.Empty);
            Assert.That(Ui.SealSize.x, Is.GreaterThan(0f));
            Assert.That(Ui.SealSize.y, Is.GreaterThan(0f));

            // Muted pigments drift toward each other; keep every pair far enough apart to tell at a glance.
            for (int A = 0; A < 5; A++)
            {
                for (int B = A + 1; B < 5; B++)
                {
                    UnityEngine.Color Ca = Ui.ElementGlyphColors[A], Cb = Ui.ElementGlyphColors[B];
                    float Distance = new UnityEngine.Vector3(Ca.r - Cb.r, Ca.g - Cb.g, Ca.b - Cb.b).magnitude;
                    Assert.That(Distance, Is.GreaterThan(0.12f), $"오행 {A}·{B} 색이 너무 비슷하다 ({Distance:0.000})");
                }
            }
        }

        // [2026-11-11 추가] 연도 드롭다운: 최신순 목록 번호 ↔ 연도, 펼쳤을 때 고른 항목이 보이는 스크롤 위치
        [Test]
        public void YearDropdown_NewestFirstIndexMapping_RoundTripsAndClamps()
        {
            const int Min = 1900, Max = 2026;
            Assert.That(SajuSetupView.YearToIndex(2026, Min, Max), Is.EqualTo(0), "현재 연도가 맨 위");
            Assert.That(SajuSetupView.YearToIndex(2000, Min, Max), Is.EqualTo(26));
            Assert.That(SajuSetupView.YearToIndex(1900, Min, Max), Is.EqualTo(126), "1900이 맨 아래");
            Assert.That(SajuSetupView.YearToIndex(2100, Min, Max), Is.EqualTo(0), "미래 연도는 현재 연도로");
            Assert.That(SajuSetupView.YearToIndex(1800, Min, Max), Is.EqualTo(126));
            for (int Year = Min; Year <= Max; Year++)
            {
                Assert.That(SajuSetupView.IndexToYear(SajuSetupView.YearToIndex(Year, Min, Max), Min, Max), Is.EqualTo(Year));
            }

            // 연도를 바꾸면 일 목록 길이가 달라져야 한다: 윤년 2월 29일, 평년 28일, 100으로만 나뉘는 해는 평년
            Assert.That(ProjectEXO.Combat.Core.SajuChartRules.GetDaysInSolarMonth(SajuSetupView.IndexToYear(26, Min, Max), 2), Is.EqualTo(29), "2000년 2월");
            Assert.That(ProjectEXO.Combat.Core.SajuChartRules.GetDaysInSolarMonth(SajuSetupView.IndexToYear(25, Min, Max), 2), Is.EqualTo(28), "2001년 2월");
            Assert.That(ProjectEXO.Combat.Core.SajuChartRules.GetDaysInSolarMonth(SajuSetupView.IndexToYear(126, Min, Max), 2), Is.EqualTo(28), "1900년 2월");
        }

        [Test]
        public void DropdownScroll_SelectedItem_IsInsideViewport()
        {
            // 연도 127개 × 46 = 5842 높이, 보이는 영역 322(7칸). 기본값 2000년(번호 26)이 화면 안에 들어와야 한다.
            const int Count = 127;
            const float ItemHeight = 46f, Content = Count * ItemHeight, Viewport = 322f;
            foreach (int Selected in new[] { 0, 3, 26, 63, 120, 126 })
            {
                float Normalized = DropdownScrollToSelected.ComputeNormalizedPosition(Selected, Count, Content, Viewport);
                Assert.That(Normalized, Is.InRange(0f, 1f));
                float Top = (1f - Normalized) * (Content - Viewport); // 보이는 영역의 위쪽 끝 (내용 기준)
                float ItemTop = Selected * ItemHeight;
                Assert.That(ItemTop, Is.GreaterThanOrEqualTo(Top - 0.01f), $"항목 {Selected}의 위쪽이 화면 밖");
                Assert.That(ItemTop + ItemHeight, Is.LessThanOrEqualTo(Top + Viewport + 0.01f), $"항목 {Selected}의 아래쪽이 화면 밖");
            }

            Assert.That(DropdownScrollToSelected.ComputeNormalizedPosition(0, Count, Content, Viewport), Is.EqualTo(1f), "첫 항목이면 맨 위");
            Assert.That(DropdownScrollToSelected.ComputeNormalizedPosition(126, Count, Content, Viewport), Is.EqualTo(0f).Within(0.0001f), "마지막 항목이면 맨 아래");
            Assert.That(DropdownScrollToSelected.ComputeNormalizedPosition(5, 12, 12 * ItemHeight, 12 * ItemHeight), Is.EqualTo(1f), "스크롤할 것이 없으면 맨 위");
            Assert.That(DropdownScrollToSelected.ComputeNormalizedPosition(0, 0, 0f, Viewport), Is.EqualTo(1f));
        }

        [Test]
        public void SajuUiData_AllGlyphs_ExistInUiFont()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.That(Ui, Is.Not.Null);

            var Text = new System.Text.StringBuilder();
            foreach (string[] Group in new[] { Ui.StemHanja, Ui.StemHangul, Ui.BranchHanja, Ui.BranchHangul, Ui.ElementNames, Ui.ElementSkillNames, Ui.ElementHanja, Ui.ElementHangul, Ui.PillarTitles })
            {
                foreach (string S in Group) Text.Append(S);
            }

            Text.Append(Ui.InputEyebrow).Append(Ui.InputTitle).Append(Ui.ResultEyebrow).Append(Ui.ResultTitle).Append(Ui.DayPillarTag).Append(Ui.BirthDayPillarBadge).Append(Ui.DaySealText).Append(Ui.BirthDaySealText);
            Assert.That(string.IsNullOrWhiteSpace(Ui.PrivacyNotice), Is.False, "DA_SajuUi.PrivacyNotice");
            Text.Append(Ui.PrivacyNotice);
            // 차트 문구: 형식 문자열의 자리 표시({0} 등)를 뺀 글자 (× · □ — 등)
            foreach (string Format in new[] { Ui.ChartSectionTitle, Ui.AxisLabelFormat, Ui.MultiplierFormat, Ui.PrimaryMultiplierFormat })
            {
                Text.Append(Regex.Replace(Format, @"\{[^}]*\}", string.Empty));
            }

            foreach (string FontPath in FontPaths)
            {
                // 테스트 asmdef는 TextMeshPro를 참조하지 않으므로 폰트 에셋의 직렬화 필드에서 원본 폰트를 꺼낸다
                UnityEngine.Object FontAsset = AssetDatabase.LoadMainAssetAtPath(FontPath);
                Assert.That(FontAsset, Is.Not.Null, $"{FontPath}가 없다.");
                SerializedProperty SourceFont = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile");
                Assert.That(SourceFont, Is.Not.Null, "TMP 폰트 에셋에 m_SourceFontFile 필드가 없다 (TMP 버전 변경?).");
                var Source = SourceFont.objectReferenceValue as UnityEngine.Font;
                Assert.That(Source, Is.Not.Null, $"{FontPath}: 동적 폰트의 원본 폰트 참조가 없다 (한자 글리프를 런타임에 만들 수 없다).");

                var Missing = new System.Text.StringBuilder();
                foreach (char C in Text.ToString())
                {
                    if (!char.IsWhiteSpace(C) && !Source.HasCharacter(C)) Missing.Append(C);
                }

                Assert.That(Missing.ToString(), Is.Empty, $"{FontPath} 원본 폰트에 없는 글자");
            }
        }

        [Test]
        public void MainMenuScene_SajuPanel_IsWired_AndUsesCombatSajuStatAsset()
        {
            string Text = ReadScene(MenuScenePath);
            Match ViewRef = Regex.Match(Text, @"\n  SajuSetup: \{fileID: (\d+)\}");
            Assert.That(ViewRef.Success && ViewRef.Groups[1].Value != "0", Is.True, "GameFlowView.SajuSetup이 비어 있다 (명식 창이 씬에 없다).");
            // [2026-11-11 변경] 로비의 일주 줄과 차트 범례는 없앴다 — 씬에 남아 있으면 안 된다
            Assert.That(Text.Contains("m_Name: LobbySajuText"), Is.False, "로비에 일주 표시 줄(LobbySajuText)이 남아 있다.");
            Assert.That(Text.Contains("m_Name: AbsenceLegend"), Is.False, "오행 분포 차트에 범례 오브젝트(AbsenceLegend)가 남아 있다.");

            int Marker = Text.IndexOf("::ProjectEXO.Networking.Flow.SajuSetupView", System.StringComparison.Ordinal);
            Assert.That(Marker, Is.GreaterThan(0), "LV_MainMenu에 SajuSetupView가 없다.");
            int End = Text.IndexOf("\n--- !u!", Marker, System.StringComparison.Ordinal);
            string Block = End > 0 ? Text.Substring(Marker, End - Marker) : Text.Substring(Marker);
            Assert.That(Block.Contains("{fileID: 0}"), Is.False, "SajuSetupView에 비어 있는 참조가 있다:\n" + Block);

            // 차트 축 라벨의 배율과 실제 피해가 같으려면 전투(PF_Player)와 같은 DA_SajuStat를 써야 한다
            string StatGuid = AssetDatabase.AssetPathToGUID("Assets/Data/Combat/DA_SajuStat.asset");
            Assert.That(Block.Contains($"SajuStat: {{fileID: 11400000, guid: {StatGuid}"), Is.True, "SajuSetupView.SajuStat가 DA_SajuStat가 아니다.");
            string UiGuid = AssetDatabase.AssetPathToGUID(SajuUiPath);
            Assert.That(Block.Contains($"UiData: {{fileID: 11400000, guid: {UiGuid}"), Is.True, "SajuSetupView.UiData가 DA_SajuUi가 아니다.");
        }

        [Test]
        public void LoadingTips_AssetExists_AndHasAtLeastOneTip()
        {
            LoadingTipsData Tips = AssetDatabase.LoadAssetAtPath<LoadingTipsData>(TipsPath);
            Assert.That(Tips, Is.Not.Null, $"{TipsPath}가 없다.");
            Assert.That(Tips.Count, Is.GreaterThan(0), "로딩 글귀가 비어 있다.");
            Assert.That(Tips.PickRandom(), Is.Not.Empty);
        }
    }
}
