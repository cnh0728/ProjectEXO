using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-10 추가] 물결 시뮬레이션 GPU 검증 (에디터 그래픽 장치 필요). 테스트 러너의 임시 씬에 100m 수면 평면과 수면을 뚫은 상자를 놓고
    /// 장애물 마스크가 상자 단면을 벽으로 잡는지, 상자 안은 물결이 0인지, 상자가 있으면 반사파로 충격~벽 사이 에너지가 커지는지 본다.
    /// 먼 좌표에 만들고 TearDown에서 지운다.
    /// </summary>
    public sealed class WaterRippleSystemTests
    {
        private static readonly Vector3 Origin = new Vector3(5000f, 0f, 5000f);
        private WaterRippleSystem System;
        private GameObject Surface;
        private GameObject Wall;

        [SetUp]
        public void SetUp()
        {
            Surface = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.DestroyImmediate(Surface.GetComponent<Collider>());
            Surface.transform.SetPositionAndRotation(Origin, Quaternion.identity);
            Surface.transform.localScale = new Vector3(10f, 1f, 10f); // 100 x 100 m → 1024² 기준 텍셀 약 0.1m

            Wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            // [2026-11-10 변경] z도 비대칭(z -2..4)으로 둬 마스크의 x·z 뒤집힘을 모두 잡는다
            Wall.transform.SetPositionAndRotation(Origin + new Vector3(3f, 0f, 1f), Quaternion.identity);
            Wall.transform.localScale = new Vector3(2f, 2f, 6f); // x 2..4, z -2..4 m, 수면을 위아래로 뚫음 (CreatePrimitive 상자는 한 면씩)

            GameObject Host = new GameObject("WaterRippleSystem_Test");
            System = Host.AddComponent<WaterRippleSystem>();
            SerializedObject So = new SerializedObject(System);
            So.FindProperty("Data").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WaterRippleData>("Assets/Data/Environment/DA_WaterRipple.asset");
            So.FindProperty("SurfaceRenderer").objectReferenceValue = Surface.GetComponent<Renderer>();
            So.FindProperty("SimShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/Water/SH_WaterRippleSim.shader");
            So.FindProperty("ObstacleSliceShader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/Water/SH_WaterObstacleSlice.shader");
            So.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            if (System != null)
            {
                System.Shutdown(); // 편집 모드에서는 OnDisable이 안 불리므로 직접 자원 해제 + Active 해제
                Object.DestroyImmediate(System.gameObject);
            }

            if (Wall != null) Object.DestroyImmediate(Wall);
            if (Surface != null) Object.DestroyImmediate(Surface);
        }

        private static float[] ReadR(RenderTexture Rt, TextureFormat Format)
        {
            RenderTexture Prev = RenderTexture.active;
            RenderTexture.active = Rt;
            Texture2D T = new Texture2D(Rt.width, Rt.height, Format, false);
            T.ReadPixels(new Rect(0, 0, Rt.width, Rt.height), 0, 0);
            T.Apply();
            RenderTexture.active = Prev;
            Color[] Px = T.GetPixels();
            Object.DestroyImmediate(T);
            float[] R = new float[Px.Length];
            for (int I = 0; I < Px.Length; I++) R[I] = Px[I].r;
            return R;
        }

        private static float At(float[] Data, int Res, float LocalX, float LocalZ)
        {
            int X = Mathf.Clamp(Mathf.FloorToInt((LocalX + 50f) / 100f * Res), 0, Res - 1);
            int Z = Mathf.Clamp(Mathf.FloorToInt((LocalZ + 50f) / 100f * Res), 0, Res - 1);
            return Data[Z * Res + X];
        }

        private double EnergyBetweenImpulseAndWall()
        {
            Assert.IsTrue(System.Rebuild());
            Assert.IsTrue(WaterRippleSystem.AddImpulse(Origin, 0.06f, 0.25f));
            System.Simulate(1 + 150); // 2.5s @1.5 m/s: 직진파 3.75m, 벽(2m)에서 되돌아온 반사파 1.75m
            float[] H = ReadR(System.StateTexture, TextureFormat.RGFloat);
            int Res = System.StateTexture.width;
            double E = 0;
            for (float X = 0.5f; X <= 1.9f; X += 0.1f)
            {
                for (float Z = -1f; Z <= 1f; Z += 0.1f)
                {
                    float V = At(H, Res, X, Z);
                    E += V * V;
                }
            }

            return E;
        }

        // [2026-11-10 변경] 실패 원인은 "같은 프레임 렌더러"가 아니라 앞/뒷면 판정이었다(SH_WaterObstacleSlice 주석) — 프레임 대기 제거
        [Test]
        public void ObstacleMask_MarksBoxCrossingSurface_NotOpenWater()
        {
            Assert.IsTrue(System.Rebuild());
            float[] M = ReadR(System.ObstacleMaskTexture, TextureFormat.RGBA32);
            int Res = System.ObstacleMaskTexture.width;
            Assert.That(System.ObstacleCandidateCount, Is.EqualTo(1), "후보 = 상자 하나 (수면 자신 제외)");
            Assert.That(At(M, Res, 3f, 0f), Is.GreaterThan(0.5f), "상자 중심 = 벽");
            Assert.That(At(M, Res, 3f, 3.5f), Is.GreaterThan(0.5f), "상자 +z 끝 안쪽");
            Assert.That(At(M, Res, 3f, -2.5f), Is.LessThan(0.5f), "상자 -z 밖 (z 뒤집히면 여기가 벽)");
            Assert.That(At(M, Res, -3f, 0f), Is.LessThan(0.5f), "상자 거울 위치 (x 뒤집히면 여기가 벽)");
            Assert.That(At(M, Res, 0f, 0f), Is.LessThan(0.5f), "열린 물");
        }

        [Test]
        public void ObstacleMask_IgnoresMeshFloatingAboveSurface()
        {
            Wall.transform.position = Origin + new Vector3(3f, 1.5f, 1f); // y 0.5..2.5: 다리처럼 수면 위에 떠 있음 → 물이 아래로 흐른다
            Assert.IsTrue(System.Rebuild());
            Assert.That(System.ObstacleCandidateCount, Is.EqualTo(0));
            float[] M = ReadR(System.ObstacleMaskTexture, TextureFormat.RGBA32);
            Assert.That(At(M, System.ObstacleMaskTexture.width, 3f, 0f), Is.LessThan(0.5f));
        }

        // [2026-11-11 추가] 눌러 내리기(무거운 충격): 충격 순간이 가장 깊고(바닥 노출), 이후 물이 채워진다. AddImpulse는 같은 높이에서 시작해 뒤에 더 깊어진다.
        [Test]
        public void AddDisplacement_DeepestAtImpact_ThenRefills()
        {
            Vector3 P = Origin + new Vector3(-20f, 0f, -20f); // 상자에서 먼 열린 물
            Assert.IsTrue(System.Rebuild());
            Assert.IsTrue(WaterRippleSystem.AddDisplacement(P, 0.6f, 0.8f));
            System.Simulate(1);
            int Res = System.StateTexture.width;
            float AtImpact = At(ReadR(System.StateTexture, TextureFormat.RGFloat), Res, -20f, -20f);
            Assert.That(AtImpact, Is.EqualTo(-0.6f).Within(0.05f), "충격 순간 = 눌러 내린 깊이");
            System.Simulate(20); // 0.33s
            float Later = At(ReadR(System.StateTexture, TextureFormat.RGFloat), Res, -20f, -20f);
            Assert.That(Later, Is.GreaterThan(AtImpact * 0.5f), "구덩이가 다시 채워진다");

            // 기존 방식(속도를 줌)은 같은 첫 높이에서 시작해 이후 더 깊어진다 — 두 방식이 섞이지 않았는지
            Assert.IsTrue(System.Rebuild());
            Assert.IsTrue(WaterRippleSystem.AddImpulse(P, 0.05f, 0.8f));
            System.Simulate(1);
            float ImpulseFirst = At(ReadR(System.StateTexture, TextureFormat.RGFloat), Res, -20f, -20f);
            System.Simulate(8); // 0.15s
            float ImpulseLater = At(ReadR(System.StateTexture, TextureFormat.RGFloat), Res, -20f, -20f);
            Assert.That(ImpulseLater, Is.LessThan(ImpulseFirst * 1.5f), $"AddImpulse는 첫 스텝 {ImpulseFirst:F3} 뒤 더 깊어진다 ({ImpulseLater:F3})");
        }

        [Test]
        public void Simulate_WithWall_ReflectsAndKeepsInsideZero()
        {
            double WithWall = EnergyBetweenImpulseAndWall();
            float[] H = ReadR(System.StateTexture, TextureFormat.RGFloat);
            Assert.That(Mathf.Abs(At(H, System.StateTexture.width, 3f, 0f)), Is.LessThan(1e-6f), "벽 안 높이는 0");

            Wall.SetActive(false);
            double WithoutWall = EnergyBetweenImpulseAndWall();

            Assert.That(WithoutWall, Is.GreaterThan(0.0), "직진파가 지나간 흔적");
            Assert.That(WithWall, Is.GreaterThan(WithoutWall * 1.3), $"반사파: 벽 있음 {WithWall:E3} vs 없음 {WithoutWall:E3}");
        }
    }
}
