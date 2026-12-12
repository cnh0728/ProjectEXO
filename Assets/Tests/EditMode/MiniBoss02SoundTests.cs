using System.Linq;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02SoundTests
    {
        private const string FeedbackPath = "Assets/Data/Feedback/DA_EnemyFeedback_MiniBoss02.asset";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string BattleMusicPath = "Assets/VFX/Enemy/PF_FX_MB2_BattleMusic.prefab";
        private const string PhaseTwoMusicPath = "Assets/VFX/Enemy/PF_FX_MB2_Phase2Music.prefab";

        private static EnemyFeedbackData LoadFeedback()
        {
            EnemyFeedbackData Data = AssetDatabase.LoadAssetAtPath<EnemyFeedbackData>(FeedbackPath);
            Assert.IsNotNull(Data, FeedbackPath);
            return Data;
        }

        [Test]
        public void GetNextTrack_LastTrack_LoopsOnlyWhenAsked()
        {
            Assert.AreEqual(1, SustainedMusicPlaylist.GetNextTrack(0, 2, false));
            Assert.AreEqual(-1, SustainedMusicPlaylist.GetNextTrack(1, 2, false));
            Assert.AreEqual(0, SustainedMusicPlaylist.GetNextTrack(1, 2, true));
            Assert.AreEqual(0, SustainedMusicPlaylist.GetNextTrack(0, 1, true));
            Assert.AreEqual(-1, SustainedMusicPlaylist.GetNextTrack(-1, 0, true));
        }

        [TestCase(BattleMusicPath)]
        [TestCase(PhaseTwoMusicPath)]
        public void MusicPrefab_LoopsWithClipThatCanOverlapItself(string Path)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            Assert.IsNotNull(Prefab, Path);
            SustainedMusicPlaylist Playlist = Prefab.GetComponent<SustainedMusicPlaylist>();
            Assert.IsTrue(Playlist.bLoops);
            Assert.AreEqual(1, Playlist.TrackList.Length);
            Assert.IsNotNull(Playlist.TrackList[0]);
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory, Playlist.TrackList[0].loadType);
        }

        [Test]
        public void FinalBossMusic_StillDoesNotLoop()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/VFX/FinalBoss/PF_FX_FB_BattleMusic.prefab");
            Assert.IsFalse(Prefab.GetComponent<SustainedMusicPlaylist>().bLoops);
        }

        [Test]
        public void Music_SwitchesAtPhaseChangeAndStopsOnDeath()
        {
            EnemyFeedbackData Data = LoadFeedback();
            FEnemySustainCue Battle = Data.Sustains.Single(S => S.Prefab == AssetDatabase.LoadAssetAtPath<GameObject>(BattleMusicPath));
            FEnemySustainCue PhaseTwo = Data.Sustains.Single(S => S.Prefab == AssetDatabase.LoadAssetAtPath<GameObject>(PhaseTwoMusicPath));

            Assert.AreEqual(EEnemySustain.Engaged, Battle.Sustain);
            Assert.AreEqual(EEnemyCue.PhaseChangeStart, Battle.EndOnCue);
            Assert.AreEqual(EEnemySustain.Enraged, PhaseTwo.Sustain);
            Assert.IsFalse(EnemyCueRules.IsSustainActive(PhaseTwo.Sustain, EEnemyState.PhaseChange, false));
            Assert.IsFalse(EnemyCueRules.IsSustainActive(PhaseTwo.Sustain, EEnemyState.Dead, true));
        }

        [TestCase(EEnemyCue.FightStart)]
        [TestCase(EEnemyCue.Hit)]
        [TestCase(EEnemyCue.Death)]
        [TestCase(EEnemyCue.GroggyEnter)]
        [TestCase(EEnemyCue.GroggyExit)]
        [TestCase(EEnemyCue.PhaseChangeStart)]
        [TestCase(EEnemyCue.PhaseChangeEnd)]
        [TestCase(EEnemyCue.IntroBeat)]
        [TestCase(EEnemyCue.IntroAccent)]
        [TestCase(EEnemyCue.IntroReveal)]
        public void OneShot_HasSound(EEnemyCue Cue)
        {
            FEnemyOneShotCue Line = LoadFeedback().OneShots.Single(O => O.Cue == Cue);
            Assert.IsTrue(Line.Entry.bHasSound);
            CollectionAssert.AllItemsAreNotNull(Line.Entry.Clips);
        }

        [Test]
        public void EveryAttack_HasItsOwnSounds()
        {
            EnemyFeedbackData Data = LoadFeedback();
            Assert.IsFalse(Data.OneShots.Any(O => O.Cue == EEnemyCue.AttackWindup && O.Entry.bHasSound), "공통 예고음은 추적·물러나기에도 울린다");
            for (int I = 0; I < Data.AttackCues.Length; I++)
            {
                FEnemyAttackCueSet Set = Data.AttackCues[I];
                foreach (FEnemyCueEntry Entry in new[] { Set.Windup, Set.Active, Set.Recovery }) CollectionAssert.AllItemsAreNotNull(Entry.Clips, $"공격 {I}");
                if (I <= 6) Assert.IsTrue(Set.Windup.bHasSound && Set.Active.bHasSound, $"공격 {I}");
                else Assert.IsTrue(Set.Windup.bHasSound || Set.Active.bHasSound, $"행동 {I}");
            }
        }

        // 판정음은 타격마다가 아니라 공격마다 한 번 나므로, 한 파일이 모든 회전을 덮어야 한다.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void SangmoSpin_SoundCoversWholeStrike(int Attack)
        {
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            FEnemyCueEntry Entry = LoadFeedback().AttackCues[Attack].Active;
            Assert.GreaterOrEqual(Entry.Clips[0].length, Combat.Config.Attacks[Attack].StrikeDuration);
            Assert.AreEqual(1f, Entry.PitchMin, "피치가 흔들리면 회전 박자가 어긋난다");
            Assert.AreEqual(1f, Entry.PitchMax);
        }

        [Test]
        public void DoubleSogo_SecondBeatMatchesSecondStrike()
        {
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            FEnemyAttackDefinition Attack = Combat.Config.Attacks[5];
            Assert.AreEqual(0.6f, Attack.GetHitStart(1) - Attack.GetHitStart(0), 0.01f, "SFX_MB2_SogoDouble의 두 번째 타는 0.6초에 구워져 있다");
        }
    }
}
