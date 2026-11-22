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
            Assert.IsNotNull(Data.Style.Frame, "프레임");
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

        [Test]
        public void MiniBoss01Data_HasPostureGaugeAboveHp()
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsNotNull(Data.Style.PostureFill, "태세 채움");
            Assert.IsNotNull(Data.Style.PostureBroken, "태세 깨짐");
            Rect P = Data.Style.PostureRect;
            Rect Hp = Data.Style.GaugeRect;
            Assert.IsTrue(P.xMin >= 0f && P.yMin >= 0f && P.xMax <= 1f && P.yMax <= 1f && P.width > 0f && P.height > 0f, "태세 영역은 프레임 안 (0~1)");
            Assert.GreaterOrEqual(P.yMin, Hp.yMax, "태세 게이지는 HP 위");
            Assert.Less(P.height, Hp.height, "태세 게이지는 HP보다 얇다");

            SerializedObject View = new SerializedObject(Data.ViewPrefab.GetComponent<BossHealthBar>());
            foreach (string Field in new[] { "PostureGauge", "PostureBackImage", "PostureFillImage", "PostureBrokenImage" })
            {
                Assert.IsNotNull(View.FindProperty(Field).objectReferenceValue, Field);
            }
        }

        [Test]
        public void PostureGauge_FillsBreaksAndHidesWithoutPosture()
        {
            BossHealthBarData Data = AssetDatabase.LoadAssetAtPath<BossHealthBarData>(DataPath);
            GameObject Instance = Object.Instantiate(Data.ViewPrefab);
            try
            {
                BossHealthBar Bar = Instance.GetComponent<BossHealthBar>();
                SerializedObject View = new SerializedObject(Bar);
                UnityEngine.UI.Image Fill = (UnityEngine.UI.Image)View.FindProperty("PostureFillImage").objectReferenceValue;
                UnityEngine.UI.Image Broken = (UnityEngine.UI.Image)View.FindProperty("PostureBrokenImage").objectReferenceValue;
                UnityEngine.UI.Image Back = (UnityEngine.UI.Image)View.FindProperty("PostureBackImage").objectReferenceValue;
                Bar.Init(Data, 1000f);

                Bar.SetPosture(40f, 100f, false);
                Assert.AreEqual(0.4f, Bar.PostureFillRatio, 1e-4f);
                Assert.AreEqual(0.4f, Fill.fillAmount, 1e-4f);
                Assert.IsTrue(Fill.enabled && Back.enabled && !Broken.enabled, "평소: 채움만");

                Bar.SetPosture(0f, 100f, true);
                Assert.IsTrue(Bar.bPostureBroken);
                Assert.IsTrue(Broken.enabled && Back.enabled && !Fill.enabled, "그로기: 깨짐만");

                Bar.SetPosture(100f, 100f, false);
                Assert.IsTrue(Fill.enabled && !Broken.enabled, "그로기 끝: 다시 채움");
                Assert.AreEqual(1f, Fill.fillAmount, 1e-4f);

                Bar.SetPosture(0f, 100f, true);
                Bar.ResetToFull();
                Assert.IsFalse(Bar.bPostureBroken, "리셋하면 깨짐 해제");
                Assert.AreEqual(1f, Bar.PostureFillRatio, 1e-4f);

                Bar.SetPosture(50f, 0f, false);
                Assert.IsFalse(Bar.bPostureVisible);
                Assert.IsFalse(Fill.enabled || Broken.enabled || Back.enabled, "태세 없는 보스: 게이지 숨김");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
            }
        }
    }
}
