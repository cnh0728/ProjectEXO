using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BattleMusicTests
    {
        private const string MusicPrefabPath = "Assets/Art/VFX/FinalBoss/PF_FX_FB_BattleMusic.prefab";
        private const string FeedbackDataPath = "Assets/Data/Feedback/DA_EnemyFeedback_FinalBoss.asset";

        [Test]
        public void ShouldStartNext_NearEndWithNextTrack_True()
        {
            Assert.IsTrue(SustainedMusicPlaylist.ShouldStartNext(196.5f, 200f, 4f, true));
            Assert.IsFalse(SustainedMusicPlaylist.ShouldStartNext(195.9f, 200f, 4f, true));
        }

        [Test]
        public void ShouldStartNext_LastTrack_NeverLoops()
        {
            Assert.IsFalse(SustainedMusicPlaylist.ShouldStartNext(199.9f, 200f, 4f, false));
        }

        [Test]
        public void StepGain_FadeSeconds_ReachesTargetInThatTime()
        {
            float Gain = 0f;
            for (int I = 0; I < 30; I++) Gain = SustainedMusicPlaylist.StepGain(Gain, 1f, 3f, 0.1f);

            Assert.AreEqual(1f, Gain, 0.0001f);
            Assert.AreEqual(0.5f, SustainedMusicPlaylist.StepGain(0f, 1f, 3f, 1.5f), 0.0001f);
            Assert.AreEqual(0f, SustainedMusicPlaylist.StepGain(1f, 0f, 0f, 0.01f), "0초 페이드는 즉시");
        }

        [Test]
        public void FinalBossMusicPrefab_HasTracksInOrderWithoutLoop()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MusicPrefabPath);
            Assert.IsNotNull(Prefab, MusicPrefabPath);
            SustainedMusicPlaylist Playlist = Prefab.GetComponent<SustainedMusicPlaylist>();
            Assert.IsNotNull(Playlist);
            Assert.GreaterOrEqual(Playlist.TrackList.Length, 1);
            foreach (AudioClip Track in Playlist.TrackList)
            {
                Assert.IsNotNull(Track, "곡 목록에 빈 칸이 있다");
                Assert.AreEqual(AudioClipLoadType.Streaming, Track.loadType, Track.name + ": 10분 음악은 스트리밍으로 읽는다");
            }
        }

        [Test]
        public void FinalBossFeedback_EngagedSustain_PlaysBattleMusic()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackDataPath);
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MusicPrefabPath);
            Assert.IsNotNull(Data, FeedbackDataPath);

            bool bFound = false;
            foreach (FEnemySustainCue Sustain in Data.Sustains)
            {
                if (Sustain != null && Sustain.Prefab == Prefab)
                {
                    Assert.AreEqual(EEnemySustain.Engaged, Sustain.Sustain, "전투 중에만 켜져야 처치·전멸 때 줄어들고 재진입 때 처음부터 다시 튼다");
                    bFound = true;
                }
            }

            Assert.IsTrue(bFound, "DA_EnemyFeedback_FinalBoss 유지 연출에 전투 음악 줄이 없다");
        }
    }
}
