using System.Reflection;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossTwitchTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        [Test]
        public void Envelope_BeforeStart_IsZero()
        {
            Assert.AreEqual(0f, BossTwitchRules.Envelope(-0.01f, 0.05f, 0.15f, 0.3f, 0.35f));
        }

        [Test]
        public void Envelope_AtSnapEnd_OvershootsThenHoldsAtOne()
        {
            Assert.AreEqual(1.15f, BossTwitchRules.Envelope(0.05f, 0.05f, 0.15f, 0.3f, 0.35f), 1e-4f);
            Assert.AreEqual(1f, BossTwitchRules.Envelope(0.2f, 0.05f, 0.15f, 0.3f, 0.35f), 1e-4f);
            Assert.AreEqual(1f, BossTwitchRules.Envelope(0.4f, 0.05f, 0.15f, 0.3f, 0.35f), 1e-4f);
        }

        [Test]
        public void Envelope_AfterRelease_ReturnsToZero()
        {
            float End = BossTwitchRules.Duration(0.05f, 0.3f, 0.35f, 0f);
            Assert.AreEqual(0.75f, End, 1e-4f);
            Assert.Greater(BossTwitchRules.Envelope(0.55f, 0.05f, 0.15f, 0.3f, 0.35f), 0f);
            Assert.Less(BossTwitchRules.Envelope(0.55f, 0.05f, 0.15f, 0.3f, 0.35f), 1f);
            Assert.AreEqual(0f, BossTwitchRules.Envelope(End, 0.05f, 0.15f, 0.3f, 0.35f), 1e-4f);
        }

        [Test]
        public void MoveScale_LerpsToMovingScaleAtFullSpeed()
        {
            Assert.AreEqual(1f, BossTwitchRules.MoveScale(0f, 0.4444f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, BossTwitchRules.MoveScale(1f, 0.4444f, 0.5f), 1e-4f);
            Assert.AreEqual(0.75f, BossTwitchRules.MoveScale(0.2222f, 0.4444f, 0.5f), 1e-4f);
            Assert.AreEqual(1f, BossTwitchRules.MoveScale(1f, 0f, 0.5f), 1e-4f);
        }

        [Test]
        public void PickWeighted_SkipsExcludedAndZeroWeights()
        {
            float[] Weights = { 1f, 0f, 1f };
            for (int I = 0; I < 20; I++)
            {
                Assert.AreEqual(2, BossTwitchRules.PickWeighted(Weights, 3, I / 20f, 0));
            }

            Assert.AreEqual(0, BossTwitchRules.PickWeighted(new[] { 1f }, 1, 0.5f, 0), "자세가 하나뿐이면 같은 자세라도 고른다.");
            Assert.AreEqual(-1, BossTwitchRules.PickWeighted(new[] { 0f, 0f }, 2, 0.5f, -1));
        }

        [Test]
        public void MiniBoss01Prefab_Twitch_IsLinkedWithValidData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BossTwitch Twitch = Prefab.GetComponent<BossTwitch>();
            Assert.IsNotNull(Twitch, "미니보스 1 루트에 BossTwitch가 없습니다.");

            SerializedObject Serialized = new SerializedObject(Twitch);
            foreach (string Field in new[] { "Data", "BodyAnimator", "Playback", "Intro", "Finisher" })
            {
                Assert.IsNotNull(Serialized.FindProperty(Field).objectReferenceValue, "BossTwitch." + Field + "가 비어 있습니다.");
            }

            Assert.AreSame(Prefab.GetComponent<EnemyAnimatorDriver>().Animator, Twitch.Body, "경련은 보스 모델 Animator의 뼈를 꺾어야 한다.");

            FBossTwitchConfig Config = Twitch.TwitchData.Config;
            Assert.LessOrEqual(Config.IntervalMin, Config.IntervalMax);
            Assert.LessOrEqual(Config.HoldMin, Config.HoldMax);
            Assert.LessOrEqual(Config.ScaleMin, Config.ScaleMax);
            Assert.Greater(Config.Poses.Length, 1, "같은 자세가 연달아 나오지 않으려면 자세가 둘 이상이어야 한다.");
            Animator Body = Twitch.Body;
            foreach (FBossTwitchPose Pose in Config.Poses)
            {
                Assert.Greater(Pose.Bones.Length, 0, Pose.Note + ": 꺾을 부위가 없습니다.");
                foreach (FBossTwitchBone Bone in Pose.Bones)
                {
                    Assert.IsNotNull(Body.GetBoneTransform(Bone.Bone), Pose.Note + ": 보스 아바타에 " + Bone.Bone + " 뼈가 없습니다.");
                    Assert.LessOrEqual(Bone.Euler.magnitude, 45f, Pose.Note + ": 꺾임이 45°를 넘으면 관절이 부러진 것처럼 보인다.");
                }
            }
        }

        [Test]
        public void MiniBoss01Controller_PreFightIntroAndDeathStates_SuppressTwitch()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            BossTwitch Twitch = Prefab.GetComponent<BossTwitch>();
            string Tag = Twitch.TwitchData.Config.SuppressTag;
            Assert.IsFalse(string.IsNullOrEmpty(Tag), "끄는 상태 태그가 비어 있습니다.");
            AnimatorController Controller = Twitch.Body.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(Controller);

            int Checked = 0;
            foreach (AnimatorStateTransition Transition in Controller.layers[0].stateMachine.anyStateTransitions)
            {
                foreach (AnimatorCondition Condition in Transition.conditions)
                {
                    bool bQuiet = (Condition.parameter == EnemyAnimatorDriver.PreFightParameter && Condition.mode == AnimatorConditionMode.If)
                        || Condition.parameter == EnemyAnimatorDriver.DeathTrigger
                        || (Condition.parameter == BossIntroBodyDirector.PoseParameter && Condition.mode == AnimatorConditionMode.Equals);
                    if (!bQuiet) continue;
                    Assert.AreEqual(Tag, Transition.destinationState.tag, Transition.destinationState.name + ": 전투 전 춤·컷씬·사망 상태에서는 경련을 끈다 (태그 " + Tag + ").");
                    Checked++;
                }
            }

            Assert.GreaterOrEqual(Checked, 3, "전투 전 춤·컷씬·사망 상태를 찾지 못했습니다.");
            foreach (ChildAnimatorState Child in Controller.layers[0].stateMachine.states)
            {
                if (Child.state == Controller.layers[0].stateMachine.defaultState)
                {
                    Assert.AreNotEqual(Tag, Child.state.tag, "이동 상태에서는 경련해야 한다.");
                }
            }
        }

        [Test, Category("Benchmark")]
        public void Tick_MiniBoss01_Microseconds()
        {
            const int Frames = 20000;
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            GameObject Instance = Object.Instantiate(Prefab);
            Instance.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                BossTwitch Twitch = Instance.GetComponent<BossTwitch>();
                Twitch.Body.Rebind();
                Twitch.Body.Update(0f);
                typeof(BossTwitch).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Twitch, null);
                Assert.IsTrue(Twitch.bIsReady);

                float Now = 0f;
                int Twitching = 0;
                var Watch = System.Diagnostics.Stopwatch.StartNew();
                for (int F = 0; F < Frames; F++)
                {
                    Now += 1f / 60f;
                    Twitch.Tick(Now);
                    if (Twitch.bIsTwitching) Twitching++;
                }

                Watch.Stop();
                double Micro = Watch.Elapsed.TotalMilliseconds * 1000.0 / Frames;
                TestContext.WriteLine("BossTwitch.Tick: " + Micro.ToString("F2") + " µs/프레임 (" + Frames + "프레임, 경련 중 " + Twitching + "프레임)");
                Assert.Greater(Twitching, 0, "20,000프레임 동안 경련이 한 번도 일어나지 않았습니다.");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }
    }
}
