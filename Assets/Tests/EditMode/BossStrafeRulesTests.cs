using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEditor;
using UnityEditor.Animations;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossStrafeRulesTests
    {
        [Test]
        public void ChooseSide_WallCloseOnRight_GoesLeft()
        {
            Assert.AreEqual(-1, BossStrafeRules.ChooseSide(3f, 0.8f, 1, 0.5f));
        }

        [Test]
        public void ChooseSide_WallCloseOnLeft_GoesRight()
        {
            Assert.AreEqual(1, BossStrafeRules.ChooseSide(0.4f, 3f, -1, 0.5f));
        }

        [Test]
        public void ChooseSide_BothOpenOrWithinHysteresis_KeepsCurrentSide()
        {
            Assert.AreEqual(-1, BossStrafeRules.ChooseSide(3f, 3f, -1, 0.5f));
            Assert.AreEqual(1, BossStrafeRules.ChooseSide(2.8f, 2.5f, 1, 0.5f));
        }

        [Test]
        public void FinalBoss_StrafeEnabled_AndControllerBlendsStrafeX()
        {
            var Data = AssetDatabase.LoadAssetAtPath<EnemyCombatData>("Assets/Data/Combat/DA_Enemy_FinalBoss.asset");
            Assert.IsNotNull(Data);
            Assert.Greater(Data.Config.Boss.CooldownStrafeSpeed, 0f);

            var Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/Enemy/AC_Enemy_FinalBoss.controller");
            bool bFound = false;
            foreach (ChildAnimatorState State in Controller.layers[0].stateMachine.states)
            {
                if (State.state.name == "Locomotion" && State.state.motion is BlendTree Tree)
                {
                    bFound = Tree.blendParameter == "StrafeX" && Tree.blendParameterY == "Speed";
                }
            }

            Assert.IsTrue(bFound, "Locomotion 블렌드가 StrafeX·Speed 2D가 아니다");
        }
    }
}
