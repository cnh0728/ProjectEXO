using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class CameraOcclusionFadeTests
    {
        private const string CameraDataPath = "Assets/Data/Camera/DA_PlayerCamera.asset";
        private const string EnvironmentFolder = "Assets/Art/Environment";
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<Object> Spawned = new List<Object>();
        private Material LitMaterial;

        [SetUp]
        public void SetUp()
        {
            LitMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            LitMaterial.SetColor(BaseColorId, new Color(0.5f, 0.5f, 0.5f, 1f));
            Spawned.Add(LitMaterial);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object Item in Spawned)
            {
                if (Item != null) Object.DestroyImmediate(Item);
            }

            Spawned.Clear();
        }

        private static FCameraOcclusionFadeConfig InstantConfig()
        {
            return new FCameraOcclusionFadeConfig { bEnabled = true, FadeAlpha = 0.25f, FadeSpeed = 1000f, ProbeRadius = 0.1f, MaxUpNormal = 0.7f };
        }

        private Renderer SpawnBox(Vector3 Position, Vector3 Scale)
        {
            GameObject Box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Box.transform.position = Position;
            Box.transform.localScale = Scale;
            Renderer Target = Box.GetComponent<Renderer>();
            Target.sharedMaterial = LitMaterial;
            Spawned.Add(Box);
            Physics.SyncTransforms();
            return Target;
        }

        [Test]
        public void CreateFadeMaterial_LitOpaque_BecomesPremultipliedTransparent()
        {
            Material Fade = CameraOcclusionFader.CreateFadeMaterial(LitMaterial);
            Spawned.Add(Fade);

            Assert.IsTrue(Fade.IsKeywordEnabled(CameraOcclusionFader.TransparentKeyword));
            Assert.IsTrue(Fade.IsKeywordEnabled(CameraOcclusionFader.PremultiplyKeyword));
            Assert.AreEqual(3000, Fade.renderQueue);
            Assert.AreEqual(0f, Fade.GetFloat("_ZWrite"));
            Assert.IsFalse(LitMaterial.IsKeywordEnabled(CameraOcclusionFader.TransparentKeyword), "원본 머티리얼은 그대로여야 한다");
        }

        [Test]
        public void CanFade_TransparentOrNonLit_False()
        {
            Material Transparent = CameraOcclusionFader.CreateFadeMaterial(LitMaterial);
            Material Sprite = new Material(Shader.Find("Sprites/Default"));
            Spawned.Add(Transparent);
            Spawned.Add(Sprite);

            Assert.IsTrue(CameraOcclusionFader.CanFade(LitMaterial));
            Assert.IsFalse(CameraOcclusionFader.CanFade(Transparent));
            Assert.IsFalse(CameraOcclusionFader.CanFade(Sprite));
        }

        [Test]
        public void Tick_WallBetweenPivotAndCamera_FadesThenRestores()
        {
            Renderer Wall = SpawnBox(new Vector3(0f, 1.6f, 2.5f), new Vector3(4f, 4f, 0.3f));
            CameraOcclusionFader Fader = new CameraOcclusionFader();
            FCameraOcclusionFadeConfig Cfg = InstantConfig();
            Vector3 Pivot = new Vector3(0f, 1.6f, 0f);

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, 5f), null, Cfg, false, 1f);

            Assert.AreNotSame(LitMaterial, Wall.sharedMaterial);
            Assert.AreEqual(0.25f, Wall.sharedMaterial.GetColor(BaseColorId).a, 0.001f);

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, -5f), null, Cfg, false, 1f);

            Assert.AreSame(LitMaterial, Wall.sharedMaterial);
            Assert.AreEqual(0, Fader.ActiveCount);
            Fader.Dispose();
        }

        [Test]
        public void Tick_FloorBetweenPivotAndCamera_NotFaded()
        {
            Renderer Floor = SpawnBox(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            CameraOcclusionFader Fader = new CameraOcclusionFader();

            Fader.Tick(new Vector3(0f, 1.6f, 0f), new Vector3(0f, -1f, 5f), null, InstantConfig(), false, 1f);

            Assert.AreSame(LitMaterial, Floor.sharedMaterial);
            Fader.Dispose();
        }

        [Test]
        public void Tick_Suspended_RestoresFadedWall()
        {
            Renderer Wall = SpawnBox(new Vector3(0f, 1.6f, 2.5f), new Vector3(4f, 4f, 0.3f));
            CameraOcclusionFader Fader = new CameraOcclusionFader();
            FCameraOcclusionFadeConfig Cfg = InstantConfig();
            Vector3 Pivot = new Vector3(0f, 1.6f, 0f);
            Vector3 Camera = new Vector3(0f, 1.6f, 5f);

            Fader.Tick(Pivot, Camera, null, Cfg, false, 1f);
            Fader.Tick(Pivot, Camera, null, Cfg, true, 1f);

            Assert.AreSame(LitMaterial, Wall.sharedMaterial);
            Fader.Dispose();
        }

        [Test]
        public void VariantKeepers_CoverEveryEnvironmentFadeVariant()
        {
            PlayerCameraData Data = AssetDatabase.LoadAssetAtPath<PlayerCameraData>(CameraDataPath);
            Assert.IsNotNull(Data, CameraDataPath);

            HashSet<string> Kept = new HashSet<string>();
            foreach (Material Keeper in Data.VariantKeepers)
            {
                Assert.IsNotNull(Keeper, "DA_PlayerCamera.FadeVariantKeepers에 빈 칸이 있다");
                Kept.Add(VariantKey(Keeper));
            }

            SortedSet<string> Missing = new SortedSet<string>();
            foreach (string Guid in AssetDatabase.FindAssets("t:Material", new[] { EnvironmentFolder }))
            {
                Material Source = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(Guid));
                if (!CameraOcclusionFader.CanFade(Source)) continue;

                Material Fade = CameraOcclusionFader.CreateFadeMaterial(Source);
                string Key = VariantKey(Fade);
                Object.DestroyImmediate(Fade);
                if (!Kept.Contains(Key)) Missing.Add(Key + " (예: " + Source.name + ")");
            }

            Assert.IsEmpty(Missing, "투명 변형이 빌드에서 빠질 조합. 이 조합의 투명 머티리얼을 Assets/Art/Shaders/CameraFade에 만들어 FadeVariantKeepers에 넣는다:\n" + string.Join("\n", Missing));
        }

        private static string VariantKey(Material Target)
        {
            List<string> Keywords = new List<string>(Target.shaderKeywords);
            Keywords.Sort(System.StringComparer.Ordinal);
            return Target.shader.name + " | " + string.Join(" ", Keywords);
        }
    }
}
