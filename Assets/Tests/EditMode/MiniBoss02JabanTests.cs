using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss02JabanTests
    {
        private const string PrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss02.prefab";
        private const string CombatPath = "Assets/Data/Combat/DA_Enemy_MiniBoss02.asset";
        private const string SpinClip = "A_MB2_SpinSangmo";

        [Test]
        public void SpinSangmo_ClipRopeAndMove_ShareOneTimeline()
        {
            FEnemyAttackDefinition Attack = FindSpin();
            float Total = Attack.Windup + Attack.Active + Attack.Recovery;
            Assert.AreEqual(Attack.Clip.length, Total, 0.05f, "클립 길이와 공격 시간이 다르면 클립이 늘어나거나 줄어 뒤집기 박자가 판정과 어긋난다.");
            Assert.IsNotNull(Attack.ChainMotion, "끈 움직임");
            Assert.AreEqual(Total, Attack.ChainMotion.Duration, 0.05f, "끈 곡선 길이");
            Assert.IsFalse(Attack.ChainMotion.bLoop);
            Keyframe[] Move = Attack.MoveCurve.keys;
            Assert.AreEqual(Attack.Windup, Move[0].time, 0.01f, "이동은 판정과 함께 시작한다.");
            Assert.AreEqual(Attack.Windup + Attack.Active, Move[Move.Length - 1].time, 0.01f, "이동은 판정과 함께 끝난다.");
        }

        [Test]
        public void SpinSangmo_Clip_LeavesAndReturnsToTheRoot()
        {
            FEnemyAttackDefinition Attack = FindSpin();
            GameObject Boss = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            try
            {
                Boss.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                Animator Model = Boss.GetComponent<EnemyAnimatorDriver>().Animator;
                Transform Hips = Model.GetBoneTransform(HumanBodyBones.Hips);
                Transform LeftFoot = Model.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform RightFoot = Model.GetBoneTransform(HumanBodyBones.RightFoot);
                Attack.Clip.SampleAnimation(Model.gameObject, 0f);
                Vector3 Start = Hips.position;
                float StandFoot = Mathf.Min(LeftFoot.position.y, RightFoot.position.y);
                float Far = 0f, LowestFoot = float.MaxValue, HighestHips = 0f;
                for (float T = 0f; T <= Attack.Clip.length; T += 1f / 30f)
                {
                    Attack.Clip.SampleAnimation(Model.gameObject, T);
                    Vector3 Delta = Hips.position - Start;
                    Delta.y = 0f;
                    Far = Mathf.Max(Far, Delta.magnitude);
                    LowestFoot = Mathf.Min(LowestFoot, Mathf.Min(LeftFoot.position.y, RightFoot.position.y));
                    HighestHips = Mathf.Max(HighestHips, Hips.position.y);
                }

                Attack.Clip.SampleAnimation(Model.gameObject, Attack.Clip.length);
                Vector3 End = Hips.position - Start;
                End.y = 0f;
                Assert.Less(End.magnitude, 0.15f, "끝나면 시작 자리로 돌아와야 다음 동작으로 넘어갈 때 몸이 튀지 않는다.");
                Assert.Greater(Far, 1f, "원을 돌며 루트에서 벗어난다 — 피격 영역이 몸을 따라가야 하는 이유.");
                Assert.Greater(HighestHips, Start.y + 0.3f, "뒤집기는 뛰어오른다 (높이 이동이 임포트에서 빠지면 발만 뜬다).");
                Assert.Greater(LowestFoot, StandFoot - 0.15f, "발이 바닥 아래로 꺼지지 않는다.");
            }
            finally
            {
                Object.DestroyImmediate(Boss);
            }
        }

        [Test]
        public void MiniBoss02Prefab_HurtboxAndLockOnAim_FollowTheBody()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Transform Hips = Prefab.GetComponent<EnemyAnimatorDriver>().Animator.GetBoneTransform(HumanBodyBones.Hips);
            BodyOffsetFollow Hurt = Prefab.GetComponentInChildren<Hurtbox>(true).GetComponent<BodyOffsetFollow>();
            Assert.IsNotNull(Hurt, "자반뒤집기로 몸이 루트에서 벗어나므로 피격 영역이 몸을 따라가야 한다.");
            Assert.AreSame(Hips, Hurt.BodyBone);

            Transform Aim = new SerializedObject(Prefab.GetComponent<LockOnTarget>()).FindProperty("AimPoint").objectReferenceValue as Transform;
            Assert.IsNotNull(Aim, "락온 조준점");
            BodyOffsetFollow AimFollow = Aim.GetComponent<BodyOffsetFollow>();
            Assert.IsNotNull(AimFollow, "락온 조준점도 몸을 따라가야 한다.");
            Assert.AreSame(Hips, AimFollow.BodyBone);
        }

        [Test]
        public void BodyOffsetFollow_Offset_IgnoresHeightAndSmallSway()
        {
            Assert.AreEqual(Vector3.zero, BodyOffsetFollow.Offset(new Vector3(0.1f, 0.6f, 0.1f), 0.25f), "대기 흔들림·높이 변화에는 움직이지 않는다.");
            Vector3 Moved = BodyOffsetFollow.Offset(new Vector3(3f, 1f, 0f), 0.25f);
            Assert.AreEqual(2.75f, Moved.x, 1e-4f, "벗어난 만큼에서 여유를 뺀 거리 (경계에서 튀지 않는다).");
            Assert.AreEqual(0f, Moved.y, 1e-4f);
            Assert.AreEqual(0f, BodyOffsetFollow.Offset(new Vector3(0.25f, 0f, 0f), 0.25f).magnitude, 1e-4f);
        }

        private static FEnemyAttackDefinition FindSpin()
        {
            EnemyCombatData Combat = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(CombatPath);
            Assert.IsNotNull(Combat, CombatPath);
            foreach (FEnemyAttackDefinition Attack in Combat.Config.Attacks)
            {
                if (Attack.Clip != null && Attack.Clip.name == SpinClip)
                {
                    return Attack;
                }
            }

            Assert.Fail($"{SpinClip}을 쓰는 공격이 없다.");
            return null;
        }
    }
}
