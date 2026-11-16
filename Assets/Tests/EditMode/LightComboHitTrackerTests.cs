using NUnit.Framework;
using ProjectEXO.Combat.Core;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-16 추가] DEC-068: 일반공격 연계 조건 = 한 콤보의 1·2·3타를 같은 대상에게 모두 적중 (몬스터 기획안 3-3, 11/12 회의).
    /// 추적기는 "1타부터 이 타까지 빠짐없이 맞았는가"를 답하고, 마지막 타인지는 무기 전략(FActionSpec.bMarkCondition)이 정한다.
    /// </summary>
    public sealed class LightComboHitTrackerTests
    {
        private const int Boss = 100;
        private const int Mob = 200;

        [Test]
        public void RegisterHit_AllThreeLand_ThirdHitQualifies()
        {
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            Assert.IsTrue(T.RegisterHit(Boss, 1));
            Assert.IsTrue(T.RegisterHit(Boss, 2));
            Assert.IsTrue(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void RegisterHit_FirstTwoWhiff_ThirdHitDoesNotQualify()
        {
            // 이전 규칙에서는 이 경우에도 표식이 생겼다 (마지막 타만 조건)
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            Assert.IsFalse(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void RegisterHit_SecondWhiffs_ThirdHitDoesNotQualify()
        {
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            Assert.IsTrue(T.RegisterHit(Boss, 1));
            Assert.IsFalse(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void RegisterHit_FirstWhiffs_SecondAndThirdDoNotQualify()
        {
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            Assert.IsFalse(T.RegisterHit(Boss, 2));
            Assert.IsFalse(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void BeginCombo_ClearsPreviousComboHits()
        {
            // 앞 콤보의 1·2타가 맞았어도, 새 콤보에서 1·2타를 헛치고 3타만 맞히면 조건이 아니다
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            T.RegisterHit(Boss, 1);
            T.RegisterHit(Boss, 2);

            T.BeginCombo();
            Assert.IsFalse(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void RegisterHit_TracksEachTargetSeparately()
        {
            // 1·2타는 금군, 3타만 보스 → 보스에는 조건이 아니다. 금군에게 세 타를 다 맞혔으면 금군 쪽은 충족
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            T.RegisterHit(Mob, 1);
            T.RegisterHit(Mob, 2);
            Assert.IsFalse(T.RegisterHit(Boss, 3));
            Assert.IsTrue(T.RegisterHit(Mob, 3));
        }

        [Test]
        public void RegisterHit_SameHitReportedTwice_StaysQualified()
        {
            // 쌍검의 두 칼날이 같은 타에 같은 대상을 두 번 보고해도 진행이 깨지지 않는다
            LightComboHitTracker T = new LightComboHitTracker();
            T.BeginCombo();
            Assert.IsTrue(T.RegisterHit(Boss, 1));
            Assert.IsTrue(T.RegisterHit(Boss, 1));
            Assert.IsTrue(T.RegisterHit(Boss, 2));
            Assert.IsTrue(T.RegisterHit(Boss, 3));
        }

        [Test]
        public void RegisterHit_InvalidComboIndex_DoesNotQualify()
        {
            LightComboHitTracker T = new LightComboHitTracker();
            Assert.IsFalse(T.RegisterHit(Boss, 0));
            Assert.IsFalse(T.RegisterHit(Boss, -1));
        }
    }
}
