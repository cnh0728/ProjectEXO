using System.Text.RegularExpressions;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class MiniBoss01PavilionRuinTests
    {
        private const string RuinDataPath = "Assets/Data/Combat/DA_BossArenaRuin_MB1.asset";
        private const string MiniBoss01DataPath = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset";
        private const string SetPiecePath = "Assets/Data/Combat/DA_BossPhaseSetPiece_MB1.asset";
        private const string RuinPrefabPath = "Assets/Art/Environment/Gyeongbokgung/Ruin/PF_ENV_Z03_PavilionRuin.prefab";
        private const string PavilionFbxPath = "Assets/Art/Environment/Gyeongbokgung/_Blockout/SM_BO_Z03.fbx";
        private const string GameScenePath = "Assets/Scenes/LV_Game_Gyeongbokgung.unity";
        private const string ArtScenePath = "Assets/Scenes/LV_ART_Gyeongbokgung.unity";

        // 무너진 모습 예산 (42_Phase2_PavilionRuin.md "성능")
        private const int MaxExtraTriangles = 15000;

        [Test]
        public void IsRuined_FirstTransition_SwapsAtRelocate_RetryAndLaterStagesAtOnce()
        {
            Assert.IsFalse(BossArenaRuinRules.IsRuined(0, 1, false, 0f, 5.6f, false), "전환 전");
            Assert.IsFalse(BossArenaRuinRules.IsRuined(1, 1, true, 5.5f, 5.6f, false), "첫 전환, 이동 전");
            Assert.IsTrue(BossArenaRuinRules.IsRuined(1, 1, true, 5.6f, 5.6f, false), "첫 전환, 이동 순간");
            Assert.IsTrue(BossArenaRuinRules.IsRuined(1, 1, true, 0f, 5.6f, true), "재도전은 바로");
            Assert.IsTrue(BossArenaRuinRules.IsRuined(1, 1, false, 0f, 5.6f, false), "전환이 끝났거나 건너뜀");
            Assert.IsTrue(BossArenaRuinRules.IsRuined(2, 1, true, 0f, 5.6f, false), "다음 페이즈 전환 중에도 유지");
            Assert.IsTrue(BossArenaRuinRules.IsRuined(1, 1, true, 0f, -1f, false), "이동 시각이 없으면 바로");
            Assert.IsFalse(BossArenaRuinRules.IsRuined(1, 0, false, 0f, 5.6f, true), "단계 0은 쓰지 않음");
        }

        [Test]
        public void MiniBoss01Ruin_SwapsWhileScreenIsWashedOut()
        {
            FBossArenaRuinConfig Ruin = AssetDatabase.LoadAssetAtPath<BossArenaRuinData>(RuinDataPath).Config;
            FBossPhaseConfig Phase = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MiniBoss01DataPath).Config.Boss.Phases[Ruin.RuinStage - 1];
            FBossSetPieceScreenWash Wash = AssetDatabase.LoadAssetAtPath<BossPhaseSetPieceData>(SetPiecePath).Config.Wash;
            Assert.GreaterOrEqual(Phase.RelocateSeconds, 0f);
            Assert.GreaterOrEqual(Wash.GetAlpha(Phase.RelocateSeconds), 0.99f, "바꾸는 순간 화면이 덮여 있어야 한다");
        }

        [Test]
        public void MiniBoss01Ruin_HidesPavilionAndLanternsOnly()
        {
            FBossArenaRuinConfig Ruin = AssetDatabase.LoadAssetAtPath<BossArenaRuinData>(RuinDataPath).Config;
            Assert.IsNotEmpty(Ruin.HideMeshes);
            foreach (Mesh Hidden in Ruin.HideMeshes)
            {
                Assert.IsNotNull(Hidden);
                Assert.AreEqual(PavilionFbxPath, AssetDatabase.GetAssetPath(Hidden), "아트 씬의 경회루 메시");
            }

            foreach (Material Hidden in Ruin.HideMaterials) Assert.IsNotNull(Hidden);
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(PavilionFbxPath), System.IO.File.ReadAllText(ArtScenePath));
            Assert.IsTrue(Ruin.Area.Contains(new Vector3(-119.93f, 12f, 114.24f)), "경회루 중심");
            Assert.Greater(Ruin.Area.min.y, -0.4f, "연못 위 초롱(수면)은 남긴다");
            Assert.Greater(Ruin.LightMinHeight, 0f);
        }

        [Test]
        public void PavilionRuinPrefab_CollidersOnlyOnPondBlockers_StaysInBudget()
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RuinPrefabPath);
            Assert.IsNotNull(Prefab);
            // 정자 쪽은 원래 건물 충돌체를 그대로 쓴다 — 연못 구역 안 큰 잔해 더미만 직접 막는다
            foreach (Collider Each in Prefab.GetComponentsInChildren<Collider>(true))
            {
                Assert.AreEqual("Blockers", Each.transform.parent.parent.name, Each.name + " 충돌체는 BoundaryRubble/Blockers 아래만");
            }

            long Triangles = 0;
            int Draws = 0;
            foreach (MeshRenderer Renderer in Prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                Mesh Shared = Renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(Shared, Renderer.name);
                Assert.AreEqual(Shared.subMeshCount, Renderer.sharedMaterials.Length, Renderer.name);
                foreach (Material Mat in Renderer.sharedMaterials) Assert.IsNotNull(Mat, Renderer.name);
                for (int I = 0; I < Shared.subMeshCount; I++) Triangles += Shared.GetIndexCount(I) / 3;
                Draws += Shared.subMeshCount;
                if (Renderer.name == "Rubble" || Renderer.name == "FallenLanterns")
                {
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, Renderer.shadowCastingMode, Renderer.name);
                }
            }

            Mesh Original = null;
            foreach (Object Sub in AssetDatabase.LoadAllAssetsAtPath(PavilionFbxPath))
            {
                if (Sub is Mesh M && M.name == "Asset_Gyeonghoeru") Original = M;
            }

            long OriginalTriangles = 0;
            for (int I = 0; I < Original.subMeshCount; I++) OriginalTriangles += Original.GetIndexCount(I) / 3;
            TestContext.WriteLine($"무너진 모습 삼각형 {Triangles} (원래 {OriginalTriangles}), 그리기 {Draws} (원래 {Original.subMeshCount})");
            Assert.LessOrEqual(Triangles, OriginalTriangles + MaxExtraTriangles);
        }

        [Test]
        public void GameLevelScene_RuinSwitch_IsWired()
        {
            string Scene = System.IO.File.ReadAllText(GameScenePath);
            string[] Found = AssetDatabase.FindAssets("BossArenaRuinSwitch t:MonoScript");
            Assert.AreEqual(1, Found.Length);
            string SwitchGuid = Found[0];
            Match Block = Regex.Match(Scene, "guid: " + SwitchGuid + "[^\\n]*\\n(?:  [^\\n]*\\n)+");
            Assert.IsTrue(Block.Success, "LV_Game에 무너짐 전환 장치가 없습니다.");
            StringAssert.IsMatch("Boss: \\{fileID: [1-9]\\d*\\}", Block.Value);
            StringAssert.IsMatch("RuinRoot: \\{fileID: [1-9]\\d*\\}", Block.Value);
            StringAssert.Contains("guid: " + AssetDatabase.AssetPathToGUID(RuinDataPath), Block.Value);
            StringAssert.Contains("guid: " + AssetDatabase.AssetPathToGUID(RuinPrefabPath), Scene);
        }

        [Test]
        public void IsBuildingLight_KeepsGameplayAndPlayerLights()
        {
            Bounds Area = new Bounds(new Vector3(0f, 5f, 0f), new Vector3(20f, 20f, 20f));
            GameObject LampGo = new GameObject("TestBuildingLamp");
            GameObject PlayerGo = new GameObject("TestPlayer");
            try
            {
                LampGo.transform.position = new Vector3(0f, 5f, 0f);
                Light Lamp = LampGo.AddComponent<Light>();
                Lamp.type = LightType.Point;
                UnityEngine.SceneManagement.Scene LampScene = LampGo.scene;

                Assert.IsTrue(BossArenaRuinSwitch.IsBuildingLight(Lamp, default(UnityEngine.SceneManagement.Scene), Area, 3.5f), "다른 씬(아트 씬)의 범위 안 조명은 끈다");
                Assert.IsFalse(BossArenaRuinSwitch.IsBuildingLight(Lamp, LampScene, Area, 3.5f), "게임 씬(보스에 붙은 얼굴 조명 등)은 끄지 않는다");
                Assert.IsFalse(BossArenaRuinSwitch.IsBuildingLight(Lamp, default(UnityEngine.SceneManagement.Scene), Area, 6f), "최소 높이 아래");

                PlayerGo.AddComponent<PlayerCombatController>();
                LampGo.transform.SetParent(PlayerGo.transform, true);
                Assert.IsFalse(BossArenaRuinSwitch.IsBuildingLight(Lamp, default(UnityEngine.SceneManagement.Scene), Area, 3.5f), "플레이어에 붙은 조명은 끄지 않는다");
            }
            finally
            {
                Object.DestroyImmediate(LampGo);
                Object.DestroyImmediate(PlayerGo);
            }
        }
    }
}
