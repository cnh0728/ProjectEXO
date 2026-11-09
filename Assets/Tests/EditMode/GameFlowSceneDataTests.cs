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
