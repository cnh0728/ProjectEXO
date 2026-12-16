using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking.Hud;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class BossHealthBarTests
    {
        private const string DataPath = "Assets/Data/UI/DA_BossHealthBar_MiniBoss01.asset";
        private const string BossPrefabPath = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab";

        private static BossGaugeDelayTracker NewTracker()
        {
            BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
            Tracker.Configure(0.5f, 1f);
            Tracker.Reset(1f);
            return Tracker;
        }

        [Test]
        public void Hit_FillDropsAtOnce_DelayHoldsThenDrains()
        {
            BossGaugeDelayTracker Tracker = NewTracker();
            Assert.IsTrue(Tracker.SetFill(0.9f, 10f), "피격으로 판정");
            Assert.AreEqual(0.9f, Tracker.Fill, 1e-5f, "채움은 즉시");
            Assert.AreEqual(1f, Tracker.Delay, 1e-5f);

            Tracker.Tick(10.49f);
            Assert.AreEqual(1f, Tracker.Delay, 1e-5f, "0.5초 대기 중에는 그대로");

            Tracker.Tick(11.0f);
            Assert.AreEqual(0.95f, Tracker.Delay, 1e-4f, "대기 뒤 1초의 절반 지점");

            Assert.IsFalse(Tracker.Tick(11.5f), "1.5초에 다 따라옴");
            Assert.AreEqual(0.9f, Tracker.Delay, 1e-5f);
            Assert.IsFalse(Tracker.bIsAnimating);
        }

        [Test]
        public void ConsecutiveHit_RestartsHold_KeepsCurrentDelay()
        {
            BossGaugeDelayTracker Tracker = NewTracker();
            Tracker.SetFill(0.9f, 0f);
            Tracker.Tick(1.0f);
            float DelayBeforeSecondHit = Tracker.Delay;
            Assert.Less(DelayBeforeSecondHit, 1f);

            Tracker.SetFill(0.8f, 1.0f);
            Assert.AreEqual(DelayBeforeSecondHit, Tracker.Delay, 1e-5f, "두 번째 피격 순간 딜레이바 위치 유지");
            Tracker.Tick(1.45f);
            Assert.AreEqual(DelayBeforeSecondHit, Tracker.Delay, 1e-5f, "대기 타이머가 다시 시작됨");
            Tracker.Tick(2.5f);
            Assert.AreEqual(0.8f, Tracker.Delay, 1e-5f);
        }

        [Test]
        public void Heal_SnapsBothUp_AndClampsRange()
        {
            BossGaugeDelayTracker Tracker = NewTracker();
            Tracker.SetFill(0.3f, 0f);
            Assert.IsFalse(Tracker.SetFill(1f, 0.1f), "회복은 피격이 아님");
            Assert.AreEqual(1f, Tracker.Fill, 1e-5f);
            Assert.AreEqual(1f, Tracker.Delay, 1e-5f);
            Assert.IsFalse(Tracker.bIsAnimating);

            Tracker.SetFill(-5f, 1f);
            Assert.AreEqual(0f, Tracker.Fill, 1e-5f);
            Tracker.Reset(3f);
            Assert.AreEqual(1f, Tracker.Fill, 1e-5f);
        }

        [Test]
        public void NoDelayTiming_HitDropsFillAndDelayTogether()
        {
            BossGaugeDelayTracker Tracker = new BossGaugeDelayTracker();
            Tracker.Configure(0f, 0f);
            Tracker.Reset(1f);
            Assert.IsTrue(Tracker.SetFill(0.6f, 5f), "피격으로 판정 (흔들림 발생)");
            Assert.AreEqual(0.6f, Tracker.Fill, 1e-5f);
            Assert.AreEqual(0.6f, Tracker.Delay, 1e-5f, "딜레이 없이 같이 내려감");
            Assert.IsFalse(Tracker.bIsAnimating, "갱신할 것이 남지 않음");
        }

        [Test]
        public void IsCombatState_ExcludesPreFightIntroDead()
        {
            Assert.IsFalse(BossHealthBarSource.IsCombatState(EEnemyState.PreFight));
            Assert.IsFalse(BossHealthBarSource.IsCombatState(EEnemyState.Intro));
            Assert.IsFalse(BossHealthBarSource.IsCombatState(EEnemyState.Dead));
            Assert.IsTrue(BossHealthBarSource.IsCombatState(EEnemyState.Normal));
            Assert.IsTrue(BossHealthBarSource.IsCombatState(EEnemyState.Groggy));
            Assert.IsTrue(BossHealthBarSource.IsCombatState(EEnemyState.PhaseChange));
        }

        [Test]
        public void MiniBoss01Data_HasNameSpritesAndView()
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.DisplayName), "보스 이름");
            Assert.IsNotNull(Data.Style.Back, "바 배경");
            Assert.IsNotNull(Data.Style.Fill, "채움");
            Assert.IsNotNull(Data.Style.Ink, "먹물");
            Rect R = Data.Style.GaugeRect;
            Assert.IsTrue(R.xMin >= 0f && R.yMin >= 0f && R.xMax <= 1f && R.yMax <= 1f && R.width > 0f && R.height > 0f, "게이지 영역은 프레임 안 (0~1)");
            Assert.IsNotNull(Data.ViewPrefab, "ViewPrefab");
            Assert.IsNotNull(Data.ViewPrefab.GetComponent<BossHealthBar>(), "ViewPrefab 루트에 BossHealthBar");
            Assert.Greater(Data.Timing.AppearSeconds, 0f);
            Assert.Greater(Data.Timing.DeathFadeSeconds, 0f);
        }

        [Test]
        public void MiniBoss01Prefab_HasSourceWithData()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            Assert.IsNotNull(Prefab, BossPrefabPath);
            BossHealthBarSource Source = Prefab.GetComponent<BossHealthBarSource>();
            Assert.IsNotNull(Source, "보스 프리팹 루트에 BossHealthBarSource");
            Assert.IsNotNull(Source.BarData, "BossHealthBarData 연결");
        }

        [TestCase("MiniBoss01")]
        [TestCase("MiniBoss02")]
        [TestCase("FinalBoss")]
        public void BossData_MatchesHudSpecLayout(string Boss)
        {
            string Path = $"Assets/Data/UI/DA_BossHealthBar_{Boss}.asset";
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(Path);
            Assert.IsNotNull(Data, Path);
            FBossHealthBarLayout L = Data.Layout;
            Rect Hp = Data.Style.GaugeRect;
            Rect P = Data.Style.PostureRect;
            // UI 명세서 8-4 폭·x는 그대로, 두께·높이는 개발자 조정(DEC-163): HP 1200×24, 태세 1200×14, 명세보다 70px 아래. 프레임은 막대 바깥에 붙는다.
            float FrameLeft = 960f - L.Width * 0.5f;
            Assert.AreEqual(1200f, Hp.width * L.Width, 1e-2f, "HP 폭");
            Assert.AreEqual(360f, FrameLeft + Hp.xMin * L.Width, 1e-2f, "HP 왼쪽 x 360");
            Assert.AreEqual(1200f, P.width * L.Width, 1e-2f, "태세 폭");
            Assert.AreEqual(360f, FrameLeft + P.xMin * L.Width, 1e-2f, "태세 왼쪽 x 360");
            Assert.AreEqual(24f, Hp.height * L.Height, 1e-3f, "HP 높이");
            Assert.AreEqual(14f, P.height * L.Height, 1e-3f, "태세 높이");
            Assert.AreEqual(1080f - 995f, L.BottomMargin + Hp.yMin * L.Height, 1e-3f, "HP 아래 끝 y 995");
            Assert.AreEqual(1080f - 1025f, L.BottomMargin + P.yMin * L.Height, 1e-3f, "태세 아래 끝 y 1025");
            Assert.IsNotNull(Data.Style.Frame, "프레임 그림");
            Assert.AreEqual(Data.Style.Frame.rect.width / Data.Style.Frame.rect.height, L.Width / L.Height, 0.02f, "프레임 비율 (찌그러지지 않음)");
            Assert.GreaterOrEqual(L.BottomMargin, 0f, "장식이 화면 아래로 잘리지 않음");
            Assert.IsNull(Data.Style.BarFrame, "막대 테두리 없음");
            Assert.LessOrEqual(P.yMax, Hp.yMin, "태세는 HP 아래");
            Assert.AreEqual(29f, L.NameHeight, 1e-3f, "이름 높이");
            Assert.GreaterOrEqual(L.BottomMargin + L.Height + L.NameGap, 1080f - 960f, "이름이 프레임 윗줄(y 960)과 겹치지 않음");
            Assert.AreEqual(360f, FrameLeft + L.NameLeftInset * L.Width, 1e-2f, "이름은 막대 왼쪽 끝 (x 360)");
            Assert.AreEqual(0.5f, Data.Timing.DelayHoldSeconds, 1e-4f, "줄어든 구간 0.5초");
            Assert.AreEqual(0.3f, Data.Timing.DelayDrainSeconds, 1e-4f, "줄어드는 시간 0.3초");
            Assert.IsNotNull(Data.Style.Delay, "줄어든 구간 스프라이트");
            Assert.AreEqual(0.5f, Data.Style.PostureRecoverSeconds, 1e-4f, "그로기 끝 복구 0.5초");
            Assert.AreNotEqual(Data.Style.PostureFillColor, Data.Style.PostureGroggyColor, "그로기 중 색이 바뀐다");
        }

        [TestCase("MiniBoss01")]
        [TestCase("MiniBoss02")]
        [TestCase("FinalBoss")]
        public void Bell_OnEveryBoss_AndStaysOnScreen(string Boss)
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>($"Assets/Data/UI/DA_BossHealthBar_{Boss}.asset");
            Assert.IsTrue(Data.Bell.Sprite != null, "보스 3종 모두 방울이 있다");
            float RingY = Data.Layout.BottomMargin + Data.Bell.Anchor.y * Data.Layout.Height;
            Assert.GreaterOrEqual(RingY - Data.Bell.Pivot.y * Data.Bell.Height, 0f, "방울이 화면 아래로 잘리지 않음");
            Assert.Greater(Data.Bell.Swing.HitKickDegrees, Data.Bell.Swing.AttackKickDegrees, "피격이 공격 직전보다 크게 흔들림");
        }

        [Test]
        public void BellSwing_StaysUnderMax_ThenStops()
        {
            FBellSwingConfig Config = FBellSwingConfig.Default;
            BellSwing Swing = new BellSwing();
            Swing.Configure(Config);
            Assert.IsFalse(Swing.Tick(0.016f), "평소에는 멈춰 있다");

            float Peak = 0f;
            for (int I = 0; I < 300; I++)
            {
                if (I % 5 == 0) Swing.Kick(Config.HitKickDegrees);
                Swing.Tick(1f / 60f);
                Peak = Mathf.Max(Peak, Mathf.Abs(Swing.Angle));
            }

            Assert.LessOrEqual(Peak, Config.MaxDegrees + 1e-3f, "연속 피격에도 최대 각도 안");
            Assert.Greater(Peak, Config.AttackKickDegrees, "연속 피격에서 흔들림이 상쇄되지 않음");

            float Seconds = 0f;
            while (Swing.Tick(1f / 60f) && Seconds < 10f) Seconds += 1f / 60f;
            Assert.Less(Seconds, 5f, "곧 멈춘다");
            Assert.AreEqual(0f, Swing.Angle, 1e-6f);
        }

        [Test]
        public void BellSwing_SameResultAtAnyFrameRate()
        {
            BellSwing Slow = new BellSwing();
            BellSwing Fast = new BellSwing();
            Slow.Configure(FBellSwingConfig.Default);
            Fast.Configure(FBellSwingConfig.Default);
            Slow.Kick(20f);
            Fast.Kick(20f);
            for (int I = 0; I < 15; I++) Slow.Tick(1f / 30f);
            for (int I = 0; I < 60; I++) Fast.Tick(1f / 120f);
            Assert.AreEqual(Slow.Angle, Fast.Angle, 0.01f);
        }

        [Test]
        public void Bell_RingsOnHitAndAttack_OnlyWhileShowing()
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>("Assets/Data/UI/DA_BossHealthBar_MiniBoss02.asset");
            BossHealthBarData NoBell = Object.Instantiate(Data);
            NoBell.Bell.Sprite = null;
            GameObject Instance = Object.Instantiate(Data.ViewPrefab);
            try
            {
                BossHealthBar Bar = Instance.GetComponent<BossHealthBar>();
                Bar.Init(Data, 1000f);
                Assert.IsTrue(Bar.bHasBell);
                Bar.HideImmediate();
                Bar.RingForAttack();
                Assert.IsFalse(Bar.enabled, "숨은 동안에는 흔들지 않음");

                Bar.ShowAppear(1000f);
                Bar.enabled = false;
                Bar.RingForAttack();
                Assert.IsTrue(Bar.enabled, "공격 직전: 갱신을 깨운다");

                Bar.Init(NoBell, 1000f);
                Assert.IsFalse(Bar.bHasBell, "같은 뷰를 방울 없는 보스가 다시 쓰면 숨김");
            }
            finally
            {
                Object.DestroyImmediate(NoBell);
                Object.DestroyImmediate(Instance);
            }
        }

        [Test]
        public void PostureGauge_DelaysDrop_RefillsDuringGroggy_HidesWithoutPosture()
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(DataPath);
            GameObject Instance = Object.Instantiate(Data.ViewPrefab);
            try
            {
                BossHealthBar Bar = Instance.GetComponent<BossHealthBar>();
                SerializedObject View = new SerializedObject(Bar);
                UnityEngine.UI.Image Fill = (UnityEngine.UI.Image)View.FindProperty("PostureFillImage").objectReferenceValue;
                UnityEngine.UI.Image Back = (UnityEngine.UI.Image)View.FindProperty("PostureBackImage").objectReferenceValue;
                Bar.Init(Data, 1000f);

                Bar.SetPosture(100f, 100f, false);
                Bar.SetPosture(40f, 100f, false);
                Assert.AreEqual(0.4f, Bar.PostureFillRatio, 1e-4f, "채움은 즉시");
                Assert.AreEqual(1f, Bar.PostureDelayRatio, 1e-4f, "줄어든 구간은 남는다");
                Assert.AreEqual(0.4f, Fill.fillAmount, 1e-4f);
                Assert.IsTrue(Fill.enabled && Back.enabled);
                Assert.AreEqual(Data.Style.PostureFillColor, Fill.color);

                Bar.SetPosture(0f, 100f, true, 8f);
                Assert.IsTrue(Bar.bPostureBroken);
                Assert.IsTrue(Fill.enabled, "그로기 중에도 채움이 보인다 (색만 바뀜)");
                Assert.AreEqual(Data.Style.PostureGroggyColor, Fill.color, "그로기 색");
                Assert.AreEqual(0f, Bar.PostureFillRatio, 1e-4f, "그로기 시작은 비어 있고 남은 시간만큼 차오른다");

                Bar.SetPosture(100f, 100f, false, 8f);
                Assert.IsFalse(Bar.bPostureBroken);
                Assert.AreEqual(Data.Style.PostureFillColor, Fill.color, "그로기 끝: 원래 색");

                Bar.SetPosture(0f, 100f, true, 8f);
                Bar.ResetToFull();
                Assert.IsFalse(Bar.bPostureBroken, "리셋하면 그로기 해제");
                Assert.AreEqual(1f, Bar.PostureFillRatio, 1e-4f);

                Bar.SetPosture(50f, 0f, false);
                Assert.IsFalse(Bar.bPostureVisible);
                Assert.IsFalse(Fill.enabled || Back.enabled, "태세 없는 보스: 게이지 숨김");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }
    }
}
