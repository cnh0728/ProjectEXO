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

        // [2026-11-14 추가] DEC-065: LV_DEV = 개발용 부트스트랩 + LV_Game Additive. 게임플레이 내용은 LV_Game에만 둔다.
        // - 아트 씬을 부르는 곳은 LV_Game의 로더 하나여야 한다 (LV_DEV가 아트 씬도 부르면 두 로더가 같은 씬을 요청한다)
        // - LV_DEV에 게이트·부활 관리자·적·카메라가 다시 생기면 LV_Game 것과 겹친다
        [Test]
        public void DevScene_LoadsOnlyGameScene_AndHasNoGameplayDuplicates()
        {
            const string DevPath = "Assets/Scenes/LV_DEV_Gyeongbokgung.unity";
            const string GamePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
            const string ArtPath = "Assets/Scenes/LV_ART_Gyeongbokgung.unity";

            var DevEntries = new List<string>();
            var GameEntries = new List<string>();
            foreach (FEntry Entry in CollectEntries())
            {
                if (Entry.OwnerScene == DevPath) DevEntries.Add(Entry.ScenePath);
                if (Entry.OwnerScene == GamePath) GameEntries.Add(Entry.ScenePath);
            }

            Assert.That(DevEntries, Is.EqualTo(new[] { GamePath }), "LV_DEV 로더는 LV_Game만 불러야 한다.");
            Assert.That(GameEntries, Does.Contain(ArtPath), "LV_Game 로더가 아트 씬을 불러야 한다.");

            string Dev = File.ReadAllText(DevPath);
            foreach (string Type in new[]
                     {
                         "::ProjectEXO.Networking.NetworkSessionGate", "::ProjectEXO.Networking.PartyRespawnManager", "::ProjectEXO.Networking.Flow.LevelEndTrigger",
                         "::ProjectEXO.Gameplay.Checkpoint", "::ProjectEXO.Networking.Hud.CombatHud"
                     })
            {
                Assert.That(Dev.Contains(Type), Is.False, $"LV_DEV에 {Type}가 있다 — LV_Game 것과 겹친다. 게임플레이 오브젝트는 LV_Game에 둔다.");
            }

            Assert.That(Dev.Contains("--- !u!20 &"), Is.False, "LV_DEV에 카메라가 있다 — 플레이 카메라는 LV_Game 것을 쓴다.");
            Assert.That(Regex.IsMatch(Dev, @"m_SourcePrefab: \{fileID: \d+, guid: "), Is.False, "LV_DEV에 프리팹 인스턴스(적·아이템 등)가 있다 — LV_Game에 둔다.");
            // [2026-11-14 추가] 플레이 카메라는 LV_Game 것 하나다 — 추적 카메라와 피격 연출이 거기 있어야 한다.
            // (전환 전 LV_Game 카메라에는 피격 연출이 없었고 LV_DEV 카메라에만 있었다. 2인 Play에서 "no HitFeedback in scene" 경고로 발견)
            string Game = File.ReadAllText(GamePath);
            Assert.That(Game.Contains("::ProjectEXO.Gameplay.ThirdPersonFollowCamera"), Is.True, "LV_Game 카메라에 ThirdPersonFollowCamera가 없다.");
            Assert.That(Game.Contains("::ProjectEXO.Gameplay.HitFeedback"), Is.True, "LV_Game 카메라에 HitFeedback이 없다 (피격 셰이크·비네팅이 나오지 않는다).");

            Assert.That(Dev.Contains("::ProjectEXO.Networking.NetworkSpikeBootstrap"), Is.True, "LV_DEV에 개발용 부트스트랩이 없다.");
            Assert.That(Regex.IsMatch(Dev, @"bAllowSoloForDebug: 1"), Is.True, "LV_DEV 부트스트랩의 1인 허용이 꺼져 있다 (혼자 테스트 불가).");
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
