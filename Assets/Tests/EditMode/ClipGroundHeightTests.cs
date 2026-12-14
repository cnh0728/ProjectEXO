using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class ClipGroundHeightTests
    {
        private const int Samples = 8;
        // 공격·구르기에서 발이 잠깐 내려가는 것은 괜찮고, 클립 내내 이보다 낮으면 몸이 땅에 묻힌 것이다.
        private const float MaxSink = 0.05f;

        [TestCase("PF_Player")]
        [TestCase("PF_Enemy_Mob01")]
        [TestCase("PF_Enemy_MiniBoss01")]
        [TestCase("PF_Enemy_MiniBoss02")]
        [TestCase("PF_Enemy_FinalBoss")]
        public void ControllerClips_FeetNeverStayBelowIdle(string PrefabName)
        {
            Animator Source = FindHumanAnimator(PrefabName);
            Scene Preview = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject Body = Object.Instantiate(Source.gameObject);
                SceneManager.MoveGameObjectToScene(Body, Preview);
                Body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Animator Model = Body.GetComponent<Animator>();

                HashSet<AnimationClip> Clips = new HashSet<AnimationClip>(Source.runtimeAnimatorController.animationClips);
                AnimationClip Idle = null;
                foreach (AnimationClip Clip in Clips)
                {
                    if (Idle == null && Clip.name.Contains("Idle") && !Clip.name.Contains("Crouch")) Idle = Clip;
                }

                Assert.IsNotNull(Idle, $"{PrefabName}: 기준이 될 Idle 클립이 없습니다.");
                float Ground = HighestFootLevel(Model, Idle);
                List<string> Sunk = new List<string>();
                foreach (AnimationClip Clip in Clips)
                {
                    float Level = HighestFootLevel(Model, Clip);
                    if (Level < Ground - MaxSink) Sunk.Add($"{Clip.name} {Ground - Level:F2}m");
                }

                Assert.IsEmpty(Sunk, $"{PrefabName}: 땅으로 꺼지는 클립 (임포트 설정 Root Transform Position (Y)를 Original로, 남는 차이는 Offset으로): {string.Join(", ", Sunk)}");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(Preview);
            }
        }

        private static Animator FindHumanAnimator(string PrefabName)
        {
            foreach (string Guid in AssetDatabase.FindAssets($"{PrefabName} t:Prefab"))
            {
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Prefab.name != PrefabName) continue;
                foreach (Animator Candidate in Prefab.GetComponentsInChildren<Animator>(true))
                {
                    if (Candidate.isHuman && Candidate.runtimeAnimatorController != null) return Candidate;
                }
            }

            Assert.Fail($"{PrefabName}: Humanoid Animator를 찾지 못했습니다.");
            return null;
        }

        private static float HighestFootLevel(Animator Model, AnimationClip Clip)
        {
            Transform Left = Model.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform Right = Model.GetBoneTransform(HumanBodyBones.RightFoot);
            PlayableGraph Graph = PlayableGraph.Create(nameof(ClipGroundHeightTests));
            try
            {
                Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                AnimationClipPlayable Playable = AnimationClipPlayable.Create(Graph, Clip);
                Playable.SetApplyFootIK(false);
                AnimationPlayableOutput.Create(Graph, "Body", Model).SetSourcePlayable(Playable);
                Graph.Play();
                float Highest = float.MinValue;
                for (int I = 0; I <= Samples; I++)
                {
                    Playable.SetTime(Clip.length * (double)I / Samples);
                    Graph.Evaluate(0f);
                    float Offset = Model.transform.position.y;
                    Highest = Mathf.Max(Highest, Mathf.Min(Left.position.y, Right.position.y) - Offset);
                }

                return Highest;
            }
            finally
            {
                Graph.Destroy();
            }
        }
    }
}
