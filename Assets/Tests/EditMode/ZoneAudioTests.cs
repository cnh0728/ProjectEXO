using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ZoneAudioTests
    {
        private const string GameScene = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string ArtScene = "Assets/Scenes/LV_ART_Gyeongbokgung.unity";
        private const string Mb1Feedback = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss01.asset";
        private const string Mb1Music = "Assets/VFX/Enemy/PF_FX_MB1_BattleMusic.prefab";

        private static ZoneAudioData Load(string Zone)
        {
            string Path = $"Assets/Data/Audio/DA_ZoneAudio_{Zone}.asset";
            ZoneAudioData Data = AssetDatabase.LoadAssetAtPath<ZoneAudioData>(Path);
            Assert.IsNotNull(Data, Path);
            return Data;
        }

        private static FZoneAudioLayer Drum(string Zone)
        {
            return System.Array.Find(Load(Zone).Layers, L => L.Clip != null && L.Clip.name == "AMB_RitualDrum_Distant");
        }

        private static float Resolve(in FZoneAudioLayer Layer, bool bDoor, bool bFight, bool bDefeated, out float Fade)
        {
            return ZoneAudioRules.ResolveVolume(Layer.Reaction, Layer.Volume, Layer.FadeSeconds, bDoor, bFight, bDefeated, out Fade);
        }

        private static float Run(float From, float Target, float Speed, float Seconds)
        {
            for (int I = 0; I < Mathf.RoundToInt(Seconds * 100f); I++) From = ZoneAudioRules.StepVolume(From, Target, Speed, 0.01f);
            return From;
        }

        [Test]
        public void Fade_FullSpan_TakesGivenSeconds()
        {
            float Speed = ZoneAudioRules.FadeSpeed(0f, 0f, 0.94f, 2f);
            Assert.AreEqual(0.47f, Run(0f, 0.94f, Speed, 1f), 0.001f);
            Assert.AreEqual(0.94f, Run(0f, 0.94f, Speed, 2.01f));
        }

        [Test]
        public void Fade_Reversed_TakesOnlyRemainingShare()
        {
            float Speed = ZoneAudioRules.FadeSpeed(0.6f, 0f, 0.8f, 2f);
            Assert.AreEqual(0.8f, Run(0.6f, 0.8f, Speed, 0.51f), "4분의 1만 남았으면 0.5초");
            Assert.Less(Run(0.6f, 0.8f, Speed, 0.4f), 0.8f);
            Assert.AreEqual(0.2f, ZoneAudioRules.StepVolume(0.9f, 0.2f, ZoneAudioRules.FadeSpeed(0.9f, 0.9f, 0.2f, 0f), 0.01f), "0초는 즉시");
        }

        [Test]
        public void Drum_FollowsDoorFightAndDefeat()
        {
            FZoneAudioLayer Yard = Drum("Z04_Courtyard");
            FZoneAudioLayer Hall = Drum("Z05");
            float Fade;
            Assert.AreEqual(0.2f, Resolve(Yard, false, false, false, out Fade));
            Assert.AreEqual(0.6f, Resolve(Yard, true, false, false, out Fade));
            Assert.AreEqual(3f, Fade);
            Assert.AreEqual(1f, Resolve(Hall, true, false, false, out Fade));
            foreach (FZoneAudioLayer Layer in new[] { Yard, Hall })
            {
                Assert.AreEqual(0f, Resolve(Layer, true, true, false, out Fade));
                Assert.AreEqual(2f, Fade);
                Assert.AreEqual(0f, Resolve(Layer, true, false, true, out Fade));
                Assert.AreEqual(3f, Fade);
            }
        }

        [Test]
        public void BossFight_StartsWithIntroAndEndsAtDeathOrReset()
        {
            foreach (EEnemyState State in new[] { EEnemyState.Intro, EEnemyState.Normal, EEnemyState.Groggy, EEnemyState.PhaseChange })
            {
                Assert.IsTrue(ZoneAudioRules.IsBossFight(State), State.ToString());
                Assert.IsTrue(EnemyCueRules.IsSustainActive(EEnemySustain.IntroAndEngaged, State, false), State.ToString());
            }

            foreach (EEnemyState State in new[] { EEnemyState.PreFight, EEnemyState.Dead })
            {
                Assert.IsFalse(ZoneAudioRules.IsBossFight(State), State.ToString());
                Assert.IsFalse(EnemyCueRules.IsSustainActive(EEnemySustain.IntroAndEngaged, State, false), State.ToString());
            }
        }

        [Test]
        public void SharedLayers_SameClipAndOffset_ContinueAcrossZones()
        {
            foreach ((string From, string To, string Clip) in new[] { ("Z01", "Z02", "AMB_Wind_Desolate"), ("Z01", "Z02", "AMB_AshBed_Smoldering"), ("Z03", "Z04_Forest", "AMB_Crickets_Night"), ("Z04_Courtyard", "Z05", "AMB_RitualDrum_Distant") })
            {
                FZoneAudioLayer A = System.Array.Find(Load(From).Layers, L => L.Clip.name == Clip);
                Assert.IsTrue(System.Array.Exists(Load(To).Layers, L => L.Clip == A.Clip && L.StartOffset == A.StartOffset), $"{Clip}: {From} → {To}");
            }
        }

        [Test]
        public void ZoneData_ClipsAndSilenceFade_AreValid()
        {
            float Restart = AssetDatabase.LoadAssetAtPath<RespawnRuleData>("Assets/Data/Combat/DA_RespawnRules.asset").Config.RestartFadeSeconds;
            foreach (string Zone in new[] { "Z01", "Z02", "Z03", "Z04_Forest", "Z04_Courtyard", "Z05", "Z06" })
            {
                ZoneAudioData Data = Load(Zone);
                Assert.LessOrEqual(Data.SilenceFadeSeconds, Restart, Zone);
                foreach (FZoneAudioLayer Layer in Data.Layers)
                {
                    Assert.IsNotNull(Layer.Clip, Zone);
                    Assert.AreEqual(2f, Layer.FadeSeconds, Layer.Clip.name);
                    Assert.AreEqual(Layer.Clip.length > 60f ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, Layer.Clip.loadType, Layer.Clip.name);
                }
            }

            Assert.IsNotNull(Load("Z03").MusicPrefab.GetComponent<SustainedMusicPlaylist>());
        }

        [Test]
        public void LoopingMusic_SingleTrack_IsNotStreaming()
        {
            foreach (GameObject Prefab in new[] { AssetDatabase.LoadAssetAtPath<GameObject>(Mb1Music), Load("Z03").MusicPrefab })
            {
                SustainedMusicPlaylist List = Prefab.GetComponent<SustainedMusicPlaylist>();
                Assert.IsTrue(List.bLoops, Prefab.name);
                Assert.AreEqual(1, List.TrackList.Length);
                Assert.AreEqual(AudioClipLoadType.CompressedInMemory, List.TrackList[0].loadType);
            }
        }

        [Test]
        public void MiniBoss01_MusicAndBoneCracks_AreConnected()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(Mb1Feedback);
            GameObject Music = AssetDatabase.LoadAssetAtPath<GameObject>(Mb1Music);
            FEnemySustainCue[] Lines = System.Array.FindAll(Data.Sustains, S => S.Prefab == Music);
            Assert.AreEqual(1, Lines.Length);
            Assert.AreEqual(EEnemySustain.IntroAndEngaged, Lines[0].Sustain);
            Assert.AreEqual(6, Data.AudioVoices);

            List<FEnemyCueEntry> Entries = new List<FEnemyCueEntry> { Data.AttackCues[8].Active, Data.AttackCues[9].Windup };
            for (int I = 0; I < 8; I++) Entries.Add(Data.AttackCues[I].Windup);
            foreach (FEnemyCueEntry Entry in Entries) Assert.AreEqual(1f, Entry.MinInterval);
            Entries.Add(System.Array.Find(Data.OneShots, O => O.Cue == EEnemyCue.IntroJointSnap).Entry);
            foreach (FEnemyCueEntry Entry in Entries)
            {
                Assert.AreEqual(3, Entry.Clips.Length);
                CollectionAssert.AllItemsAreNotNull(Entry.Clips);
                Assert.IsFalse(Entry.bMuted);
            }
        }

        [Test]
        public void GameAndArtScenes_AreasCoverCheckpointsAndEmitters()
        {
            Scene Game = Open(GameScene, out bool bGameOpened);
            Scene Art = Open(ArtScene, out bool bArtOpened);
            try
            {
                List<ZoneAudioArea> Areas = Collect<ZoneAudioArea>(Game);
                Assert.AreEqual(7, Areas.Count);
                Assert.AreEqual(1, Collect<ZoneAudioDriver>(Game).Count);
                foreach (ZoneAudioArea Area in Areas)
                {
                    Assert.IsNotNull(Area.AudioData, Area.name);
                    SerializedObject So = new SerializedObject(Area);
                    foreach (FZoneAudioLayer Layer in Area.AudioData.Layers)
                    {
                        if (Layer.Reaction.bLouderAfterDoorOpens) Assert.IsNotNull(So.FindProperty("Door").objectReferenceValue, Area.name);
                        if (Layer.Reaction.bEndsWithBoss) Assert.IsNotNull(So.FindProperty("Boss").objectReferenceValue, Area.name);
                    }

                    if (Area.AudioData.MusicPrefab != null) Assert.IsNotNull(So.FindProperty("Boss").objectReferenceValue, Area.name);
                }

                string[] Zones = { "Z01", "Z02", "Z03", "Z04_Forest", "Z05", "Z05" };
                foreach (Checkpoint Point in Collect<Checkpoint>(Game))
                {
                    // 마지막 체크포인트는 근정전 문 앞이라 아직 Z05다.
                    AssertOnlyIn(Areas, Point.GetSpawnPosition(0), Zones[Point.CheckpointIndex], Point.name);
                }

                Dictionary<string, int> Counts = new Dictionary<string, int>();
                List<ZoneAudioEmitter> Emitters = Collect<ZoneAudioEmitter>(Game);
                Emitters.AddRange(Collect<ZoneAudioEmitter>(Art));
                foreach (ZoneAudioEmitter Emitter in Emitters)
                {
                    AudioSource Source = Emitter.GetComponent<AudioSource>();
                    Assert.IsNotNull(Source.clip, Emitter.name);
                    Assert.IsTrue(Source.loop && !Source.playOnAwake && Source.spatialBlend == 1f, Emitter.name);
                    ZoneAudioArea Home = Areas.Find(A => A.Contains(Emitter.transform.position));
                    Assert.IsNotNull(Home, $"{Emitter.transform.parent.name}: 구역 밖");
                    string Key = $"{Home.AudioData.name.Substring("DA_ZoneAudio_".Length)}/{Source.clip.name}";
                    Counts[Key] = Counts.TryGetValue(Key, out int Old) ? Old + 1 : 1;
                }

                CollectionAssert.AreEquivalent(new Dictionary<string, int>
                {
                    { "Z01/AMB_BrazierFire", 5 }, { "Z04_Forest/AMB_LanternCreak_Hanging", 12 },
                    { "Z04_Courtyard/AMB_LanternFlame_Faint", 6 }, { "Z05/AMB_BrazierFire", 4 }
                }, Counts);
            }
            finally
            {
                if (bArtOpened) EditorSceneManager.CloseScene(Art, true);
                if (bGameOpened) EditorSceneManager.CloseScene(Game, true);
            }
        }

        private static void AssertOnlyIn(List<ZoneAudioArea> Areas, Vector3 Position, string Zone, string Name)
        {
            foreach (ZoneAudioArea Area in Areas)
            {
                Assert.AreEqual(Area.AudioData.name == "DA_ZoneAudio_" + Zone, Area.Contains(Position), $"{Name} ↔ {Area.name}");
            }
        }

        private static Scene Open(string Path, out bool bOpened)
        {
            Scene Found = SceneManager.GetSceneByPath(Path);
            bOpened = !Found.isLoaded;
            return bOpened ? EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive) : Found;
        }

        private static List<T> Collect<T>(Scene Target)
        {
            List<T> Found = new List<T>();
            foreach (GameObject Root in Target.GetRootGameObjects()) Found.AddRange(Root.GetComponentsInChildren<T>(true));
            return Found;
        }
    }
}
