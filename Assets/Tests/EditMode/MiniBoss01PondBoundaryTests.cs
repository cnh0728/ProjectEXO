using NUnit.Framework;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01PondBoundaryTests
    {
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string RuinPrefabPath = "Assets/Art/Environment/Gyeongbokgung/Ruin/PF_ENV_Z03_PavilionRuin.prefab";
        private const string RubbleMeshPath = "Assets/Art/Environment/Gyeongbokgung/Ruin/SM_ENV_Z03_BoundaryRubble.asset";
        private const float IslandNorthEdgeZ = 59.85f;
        private const float ArenaSouthEdgeZ = 65.5f;
        private const string PlayerCameraPath = "Assets/Data/Camera/DA_PlayerCamera.asset";
        private const int RubbleTriangleBudget = 15000;
        private const string DustMaterialPath = "Assets/VFX/Enemy/M_FX_MB1_CollapseDust.mat";
        private const int DustParticleBudget = 72;

        // 섬 위로 올라간 플레이어를 보스가 못 따라가므로 섬은 구역 밖이어야 한다
        [Test]
        public void GameLevelScene_MiniBoss01PondArena_ExcludesIslands()
        {
            UnityEngine.SceneManagement.Scene Scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneByPath(GameScenePath);
            bool bOpened = !Scene.isLoaded;
            if (bOpened) Scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(GameScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                BossArena Pond = null;
                foreach (GameObject Root in Scene.GetRootGameObjects())
                {
                    foreach (BossArena Each in Root.GetComponentsInChildren<BossArena>(true))
                    {
                        if (Each.name == "MiniBoss01_Arena_Pond") Pond = Each;
                    }
                }

                Assert.IsNotNull(Pond, "MiniBoss01_Arena_Pond");
                float Y = Pond.transform.position.y;
                foreach (float X in new[] { -133f, -128f, -122.5f, -117.5f, -112f, -106.5f })
                {
                    Assert.IsFalse(Pond.Contains(new Vector3(X, Y, IslandNorthEdgeZ)), "섬 북쪽 끝 x " + X + "는 구역 밖");
                    Assert.IsFalse(Pond.Contains(new Vector3(X, Y, 55f)), "섬 가운데 x " + X + "는 구역 밖");
                }

                Assert.IsFalse(Pond.Contains(new Vector3(-120f, Y, ArenaSouthEdgeZ - 0.2f)), "남쪽 경계 z 65.5 바로 앞은 밖");
                Assert.IsTrue(Pond.Contains(new Vector3(-120f, Y, ArenaSouthEdgeZ + 0.2f)), "남쪽 경계 z 65.5 바로 뒤는 안");

                // 경계에 붙어 북쪽을 보면 카메라가 뒤로 Distance만큼 물러난다 — 그 자리가 섬 위면 섬 윗면이 화면 아래를 가린다
                float EdgeMargin = new SerializedObject(Pond).FindProperty("PlayerEdgeMargin").floatValue;
                ProjectEXO.Combat.Data.PlayerCameraData CameraData = AssetDatabase.LoadAssetAtPath<ProjectEXO.Combat.Data.PlayerCameraData>(PlayerCameraPath);
                Assert.IsNotNull(CameraData, PlayerCameraPath);
                float CameraZ = ArenaSouthEdgeZ + EdgeMargin - CameraData.Config.Normal.Distance;
                Assert.Greater(CameraZ, IslandNorthEdgeZ, "경계에 선 플레이어 뒤 카메라 자리가 섬 밖(물 위)");
            }
            finally
            {
                if (bOpened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(Scene, true);
            }
        }

        [Test]
        public void RuinPrefab_BoundaryRubble_IsAssignedVisualOnlyAndInBudget()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RuinPrefabPath);
            Assert.IsNotNull(Prefab, RuinPrefabPath);
            Transform Rubble = Prefab.transform.Find("BoundaryRubble");
            Assert.IsNotNull(Rubble, "BoundaryRubble 자식");

            MeshFilter Filter = Rubble.GetComponent<MeshFilter>();
            MeshRenderer Renderer = Rubble.GetComponent<MeshRenderer>();
            Assert.IsNotNull(Filter, "MeshFilter");
            Assert.IsNotNull(Renderer, "MeshRenderer");
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Mesh>(RubbleMeshPath), Filter.sharedMesh, "경계 잔해 메시 참조");

            Mesh Mesh = Filter.sharedMesh;
            Assert.AreEqual(Mesh.subMeshCount, Renderer.sharedMaterials.Length, "서브메시 수 = 머티리얼 수");
            foreach (Material Each in Renderer.sharedMaterials) Assert.IsNotNull(Each, "머티리얼 누락");

            long Triangles = 0;
            for (int I = 0; I < Mesh.subMeshCount; I++) Triangles += Mesh.GetIndexCount(I) / 3;
            Assert.LessOrEqual(Triangles, RubbleTriangleBudget, "삼각형 예산");

            // 잔해는 보이기만 한다 — 막는 건 BossArena 경계가 한다
            Assert.AreEqual(0, Rubble.GetComponentsInChildren<Collider>(true).Length, "콜라이더 없음");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Renderer.shadowCastingMode, "그림자 끔");
        }

        [Test]
        public void BoundaryRubbleMesh_StaysNorthOfIslandsAndInsidePond()
        {
            Mesh Mesh = AssetDatabase.LoadAssetAtPath<Mesh>(RubbleMeshPath);
            Assert.IsNotNull(Mesh, RubbleMeshPath);
            Bounds B = Mesh.bounds;
            Assert.GreaterOrEqual(B.min.z, ArenaSouthEdgeZ - 1f, "경계 앞에 깔린다 — 섬 쪽으로 넘어가지 않는다");
            Assert.LessOrEqual(B.max.z, 77f, "정자 앞 전투 공간 깊숙이 들어오지 않는다");
            Assert.GreaterOrEqual(B.min.x, -170f, "연못 서쪽 끝 안");
            Assert.LessOrEqual(B.max.x, -70f, "연못 동쪽 끝 안");
        }

        [Test]
        public void RuinPrefab_BoundaryDust_IsCappedCulledAndOffTheEntryChannel()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RuinPrefabPath);
            Transform Dust = Prefab.transform.Find("BoundaryRubble/BoundaryDust");
            Assert.IsNotNull(Dust, "BoundaryRubble/BoundaryDust");
            Material DustMaterial = AssetDatabase.LoadAssetAtPath<Material>(DustMaterialPath);

            ParticleSystem[] Emitters = Dust.GetComponentsInChildren<ParticleSystem>(true);
            Assert.Greater(Emitters.Length, 0, "먼지 발생기");
            int TotalMax = 0;
            foreach (ParticleSystem Each in Emitters)
            {
                ParticleSystem.MainModule Main = Each.main;
                TotalMax += Main.maxParticles;
                Assert.AreEqual(ParticleSystemCullingMode.Pause, Main.cullingMode, Each.name + " 화면 밖이면 멈춤");
                Assert.IsTrue(Main.loop && Main.prewarm, Each.name + " 무너지는 순간 이미 피어 있게");
                ParticleSystemRenderer Renderer = Each.GetComponent<ParticleSystemRenderer>();
                Assert.AreEqual(DustMaterial, Renderer.sharedMaterial, Each.name + " 재질");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Renderer.shadowCastingMode, Each.name + " 그림자 끔");

                // 도착 지점·달리기 길·물 높이 컷이 지나는 섬 사이 물길은 비운다
                Vector3 P = Each.transform.position;
                Assert.IsFalse(P.x > -126.5f && P.x < -116.5f, Each.name + " 섬 사이 물길 밖");
                Assert.GreaterOrEqual(P.z, ArenaSouthEdgeZ - 1f, Each.name + " 경계 앞");
            }

            Assert.LessOrEqual(TotalMax, DustParticleBudget, "먼지 입자 총 상한");
        }
    }
}
