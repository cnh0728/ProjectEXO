using System.Diagnostics;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ProjectEXO.Tests.EditMode
{
    [Category("Benchmark")]
    public sealed class BoneChainMotionBenchmarkTests
    {
        private const string TestPrefabPath = "Assets/Prefabs/PF_MiniBoss02_RopeTest.prefab";
        private const int Warmup = 100;
        private const int Iterations = 1000;

        [Test]
        public void Apply_RopeTestPrefab_ReportsMicrosecondsAndGc()
        {
            Measure(null);
        }

        [Test]
        public void Apply_RopeTestPrefabWithTimeLag_ReportsMicrosecondsAndGc()
        {
            Measure(0.03f);
        }

        private static void Measure(float? TimeLag)
        {
            GameObject Instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefabPath));
            BoneChainMotionData LagCopy = null;
            try
            {
                BoneChainMotion Motion = Instance.GetComponentInChildren<BoneChainMotion>();
                if (TimeLag.HasValue)
                {
                    SerializedObject So = new SerializedObject(Motion);
                    SerializedProperty Standalone = So.FindProperty("StandaloneMotion");
                    LagCopy = Object.Instantiate((BoneChainMotionData)Standalone.objectReferenceValue);
                    LagCopy.TimeLag = AnimationCurve.Constant(0f, LagCopy.Duration, TimeLag.Value);
                    Standalone.objectReferenceValue = LagCopy;
                    So.ApplyModifiedPropertiesWithoutUndo();
                }

                for (int I = 0; I < Warmup; I++) Motion.Apply(I * 0.016f);

                long GcBefore = System.GC.GetAllocatedBytesForCurrentThread();
                Stopwatch Watch = Stopwatch.StartNew();
                for (int I = 0; I < Iterations; I++) Motion.Apply(10f + I * 0.016f);
                Watch.Stop();
                long GcBytes = System.GC.GetAllocatedBytesForCurrentThread() - GcBefore;

                double MicroPerApply = Watch.Elapsed.TotalMilliseconds * 1000.0 / Iterations;
                Debug.Log($"[Benchmark] BoneChainMotion.Apply bones={Motion.BoneCount} timeLag={(TimeLag.HasValue ? TimeLag.Value : 0f)} iterations={Iterations} editor: {MicroPerApply:F2} us/apply, GC {GcBytes} B total");
                Assert.AreEqual(0, GcBytes, "매 프레임 호출이라 할당이 없어야 한다");
            }
            finally
            {
                Object.DestroyImmediate(Instance);
                if (LagCopy != null) Object.DestroyImmediate(LagCopy);
            }
        }
    }
}
