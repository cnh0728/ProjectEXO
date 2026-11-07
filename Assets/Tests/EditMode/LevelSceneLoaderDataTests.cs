using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-07 추가] LevelSceneLoader 데이터 ↔ 에셋 어긋남 검증 (DEC-027·049).
    /// 씬 파일(YAML)을 읽어 AdditiveScenes 항목의 SceneAsset GUID와 런타임 경로(ScenePath)가 같은 씬을 가리키는지,
    /// 그 씬이 빌드 설정에 켜져 있는지(NGO 씬 관리·빌드 로드 조건) 확인한다. 씬을 열지 않으므로 에디터 상태를 바꾸지 않는다.
    /// </summary>
    public sealed class LevelSceneLoaderDataTests
    {
        private static readonly Regex EntryPattern = new Regex(
            @"- SceneAsset: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}\r?\n\s+ScenePath: ?(.*)",
            RegexOptions.Compiled);

        private struct FEntry
        {
            public string OwnerScene;
            public string Guid;
            public string ScenePath;
        }

        private static List<FEntry> CollectEntries()
        {
            var Entries = new List<FEntry>();
            string[] SceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
            for (int I = 0; I < SceneGuids.Length; I++)
            {
                string OwnerPath = AssetDatabase.GUIDToAssetPath(SceneGuids[I]);
                string Text = File.ReadAllText(OwnerPath);
                if (!Text.Contains("AdditiveScenes:"))
                {
                    continue;
                }

                foreach (Match M in EntryPattern.Matches(Text))
                {
                    Entries.Add(new FEntry
                    {
                        OwnerScene = OwnerPath,
                        Guid = M.Groups[2].Success ? M.Groups[2].Value : string.Empty,
                        ScenePath = M.Groups[3].Value.Trim()
                    });
                }
            }

            return Entries;
        }

        private static HashSet<string> EnabledBuildScenes()
        {
            var Paths = new HashSet<string>();
            foreach (EditorBuildSettingsScene Scene in EditorBuildSettings.scenes)
            {
                if (Scene.enabled) Paths.Add(Scene.path);
            }

            return Paths;
        }

        [Test]
        public void AdditiveScenes_SceneAssetAndPath_PointToSameScene()
        {
            List<FEntry> Entries = CollectEntries();
            if (Entries.Count == 0) Assert.Ignore("LevelSceneLoader를 쓰는 씬이 없다.");

            foreach (FEntry Entry in Entries)
            {
                Assert.That(Entry.Guid, Is.Not.Empty, $"{Entry.OwnerScene}: SceneAsset 참조가 비어 있다.");
                Assert.That(AssetDatabase.GUIDToAssetPath(Entry.Guid), Is.EqualTo(Entry.ScenePath),
                    $"{Entry.OwnerScene}: SceneAsset과 ScenePath가 다른 씬을 가리킨다 (씬 이동·이름 변경 후 로더를 다시 저장해야 함).");
            }
        }

        [Test]
        public void AdditiveScenes_AndOwnerScene_AreEnabledInBuildSettings()
        {
            List<FEntry> Entries = CollectEntries();
            if (Entries.Count == 0) Assert.Ignore("LevelSceneLoader를 쓰는 씬이 없다.");

            HashSet<string> Enabled = EnabledBuildScenes();
            foreach (FEntry Entry in Entries)
            {
                Assert.That(Enabled.Contains(Entry.ScenePath), Is.True, $"{Entry.ScenePath}가 빌드 설정에 없다 ({Entry.OwnerScene}).");
                Assert.That(Enabled.Contains(Entry.OwnerScene), Is.True, $"{Entry.OwnerScene}가 빌드 설정에 없다.");
            }
        }
    }
}
