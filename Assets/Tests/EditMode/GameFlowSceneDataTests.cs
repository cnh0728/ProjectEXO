using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ProjectEXO.Networking.Flow;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-08 추가] 정식 게임 흐름 씬·데이터 검증 (DEC-057, DEC-027). 씬 파일(YAML)만 읽으므로 에디터 상태를 바꾸지 않는다.
    /// - LV_MainMenu가 빌드 0번(부팅 씬)이고, 컨트롤러의 씬 항목(SceneAsset ↔ ScenePath)이 같은 씬을 가리키며 빌드 목록에 있는지
    /// - LV_Game에 NetworkManager·NetSpikeBootstrap이 없고(메인 씬 것이 살아남는다) LevelEndTrigger가 있는지
    /// - 다른 이름으로 저장한 LV_Game의 NetworkObject GlobalObjectIdHash가 0이 아니고 겹치지 않는지
    /// - 로딩 글귀 에셋이 있고 비어 있지 않은지
    /// </summary>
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
        private const string SajuStatPath = "Assets/Data/Combat/DA_SajuStat.asset";
        private const string FontPath = "Assets/Art/UI/Fonts/KR_Sans SDF.asset";

        [Test]
        public void SajuUiData_ArraysMatchRuleCounts_AndYearRangeIsValid()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            Assert.That(Ui, Is.Not.Null, $"{SajuUiPath}가 없다 (ProjectEXO/Flow/Add Saju Panel To Main Menu 미실행).");
            Assert.That(Ui.ElementPlateColors.Length, Is.EqualTo(5), "오행 판 색 5개");
            Assert.That(Ui.ElementGlyphColors.Length, Is.EqualTo(5), "오행 글자색 5개");
            Assert.That(Ui.ElementNames.Length, Is.EqualTo(5));
            Assert.That(Ui.ElementSkillNames.Length, Is.EqualTo(5));
            Assert.That(Ui.StemHanja.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.StemCount));
            Assert.That(Ui.StemHangul.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.StemCount));
            Assert.That(Ui.BranchHanja.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.BranchCount));
            Assert.That(Ui.BranchHangul.Length, Is.EqualTo(ProjectEXO.Combat.Core.SajuChartRules.BranchCount));
            Assert.That(Ui.PillarTitles.Length, Is.EqualTo(4), "기둥 제목은 시/일/월/연 4개");
            Assert.That(Ui.MinYear, Is.GreaterThan(0));
            Assert.That(Ui.MaxYear, Is.GreaterThanOrEqualTo(Ui.MinYear));
            Assert.That(Ui.DefaultYear, Is.InRange(Ui.MinYear, Ui.MaxYear));
            for (int I = 0; I < 5; I++)
            {
                Assert.That(Ui.ElementNames[I], Is.Not.Empty, "오행은 색만으로 구분하지 않는다 — 이름이 비면 안 된다");
                // 판 색과 글자색이 같으면 글자가 안 보인다 (水의 흑색 판 등)
                Assert.That(Ui.ElementPlateColors[I], Is.Not.EqualTo(Ui.ElementGlyphColors[I]), $"오행 {I}: 판 색과 글자색이 같다");
            }
        }

        [Test]
        public void SajuUiData_AllGlyphs_ExistInUiFont()
        {
            SajuUiData Ui = AssetDatabase.LoadAssetAtPath<SajuUiData>(SajuUiPath);
            // 테스트 asmdef는 TextMeshPro를 참조하지 않으므로 폰트 에셋의 직렬화 필드에서 원본 폰트를 꺼낸다
            UnityEngine.Object FontAsset = AssetDatabase.LoadMainAssetAtPath(FontPath);
            Assert.That(Ui, Is.Not.Null);
            Assert.That(FontAsset, Is.Not.Null, $"{FontPath}가 없다.");
            SerializedProperty SourceFont = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile");
            Assert.That(SourceFont, Is.Not.Null, "TMP 폰트 에셋에 m_SourceFontFile 필드가 없다 (TMP 버전 변경?).");
            var Source = SourceFont.objectReferenceValue as UnityEngine.Font;
            Assert.That(Source, Is.Not.Null, "동적 폰트의 원본 폰트 참조가 없다 (한자 글리프를 런타임에 만들 수 없다).");

            var Text = new System.Text.StringBuilder();
            foreach (string[] Group in new[] { Ui.StemHanja, Ui.StemHangul, Ui.BranchHanja, Ui.BranchHangul, Ui.ElementNames, Ui.ElementSkillNames, Ui.PillarTitles })
            {
                foreach (string S in Group) Text.Append(S);
            }

            Text.Append(Ui.InputTitle).Append(Ui.ResultTitle).Append(Ui.BirthDayPillarBadge);
            var Missing = new System.Text.StringBuilder();
            foreach (char C in Text.ToString())
            {
                if (!char.IsWhiteSpace(C) && !Source.HasCharacter(C)) Missing.Append(C);
            }

            Assert.That(Missing.ToString(), Is.Empty, "KR_Sans 원본 폰트에 없는 글자");
        }

        [Test]
        public void MainMenuScene_SajuPanel_IsWired_AndUsesCombatSajuStatAsset()
        {
            string Text = ReadScene(MenuScenePath);
            Match ViewRef = Regex.Match(Text, @"\n  SajuSetup: \{fileID: (\d+)\}");
            Assert.That(ViewRef.Success && ViewRef.Groups[1].Value != "0", Is.True, "GameFlowView.SajuSetup이 비어 있다 (명식 창이 씬에 없다).");
            Assert.That(Regex.IsMatch(Text, @"\n  LobbySajuText: \{fileID: [1-9]\d*\}"), Is.True, "GameFlowView.LobbySajuText가 비어 있다.");

            int Marker = Text.IndexOf("::ProjectEXO.Networking.Flow.SajuSetupView", System.StringComparison.Ordinal);
            Assert.That(Marker, Is.GreaterThan(0), "LV_MainMenu에 SajuSetupView가 없다.");
            int End = Text.IndexOf("\n--- !u!", Marker, System.StringComparison.Ordinal);
            string Block = End > 0 ? Text.Substring(Marker, End - Marker) : Text.Substring(Marker);
            Assert.That(Block.Contains("{fileID: 0}"), Is.False, "SajuSetupView에 비어 있는 참조가 있다:\n" + Block);

            // 화면에 보이는 배율과 실제 피해가 같으려면 전투(PF_Player)와 같은 DA_SajuStat를 써야 한다
            string StatGuid = AssetDatabase.AssetPathToGUID(SajuStatPath);
            string UiGuid = AssetDatabase.AssetPathToGUID(SajuUiPath);
            Assert.That(Block.Contains($"SajuStat: {{fileID: 11400000, guid: {StatGuid}"), Is.True, "SajuSetupView.SajuStat가 DA_SajuStat가 아니다.");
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
