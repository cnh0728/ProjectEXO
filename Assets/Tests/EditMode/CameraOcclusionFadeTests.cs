using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class CameraOcclusionFadeTests
    {
        private const string CameraDataPath = "Assets/Data/Camera/DA_PlayerCamera.asset";
        private const string EnvironmentFolder = "Assets/Art/Environment";
        private const string GhostPassName = "ExoHoleGhost";
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly List<Object> Spawned = new List<Object>();
        private Material LitMaterial;
        private Shader HoleShader;

        [SetUp]
        public void SetUp()
        {
            PlayerCameraData Data = AssetDatabase.LoadAssetAtPath<PlayerCameraData>(CameraDataPath);
            Assert.IsNotNull(Data, CameraDataPath);
            HoleShader = Data.Config.OcclusionFade.HoleShader;
            Assert.IsNotNull(HoleShader, "DA_PlayerCamera OcclusionFade.HoleShader가 비어 있다");
            LitMaterial = new Material(Shader.Find(CameraOcclusionFader.LitShaderName));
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

        private FCameraOcclusionFadeConfig InstantConfig()
        {
            return new FCameraOcclusionFadeConfig { bEnabled = true, HoleShader = HoleShader, HoleRadius = 1.2f, HoleEdge = 0.3f, FadeSpeed = 1000f, ProbeRadius = 0.1f, MaxUpNormal = 0.7f };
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
        public void CreateHoleMaterial_LitOpaque_KeepsLookAndQueue()
        {
            LitMaterial.EnableKeyword("_NORMALMAP");
            Material Hole = CameraOcclusionFader.CreateHoleMaterial(LitMaterial, HoleShader);
            Spawned.Add(Hole);

            Assert.AreSame(HoleShader, Hole.shader);
            Assert.AreEqual(LitMaterial.renderQueue, Hole.renderQueue);
            Assert.AreEqual(LitMaterial.GetColor(BaseColorId), Hole.GetColor(BaseColorId));
            Assert.IsTrue(Hole.IsKeywordEnabled("_NORMALMAP"));
            Assert.AreEqual(0f, Hole.GetFloat(CameraOcclusionFader.HoleStrengthId));
            Assert.AreEqual(CameraOcclusionFader.LitShaderName, LitMaterial.shader.name, "원본 머티리얼은 그대로여야 한다");
        }

        [Test]
        public void CanFade_TransparentNonLitOrHoled_False()
        {
            Material Transparent = new Material(LitMaterial);
            Transparent.SetFloat("_Surface", 1f);
            Material Sprite = new Material(Shader.Find("Sprites/Default"));
            Material Holed = CameraOcclusionFader.CreateHoleMaterial(LitMaterial, HoleShader);
            Spawned.Add(Transparent);
            Spawned.Add(Sprite);
            Spawned.Add(Holed);

            Assert.IsTrue(CameraOcclusionFader.CanFade(LitMaterial));
            Assert.IsFalse(CameraOcclusionFader.CanFade(Transparent));
            Assert.IsFalse(CameraOcclusionFader.CanFade(Sprite));
            Assert.IsFalse(CameraOcclusionFader.CanFade(Holed));
        }

        [Test]
        public void HoleShader_HasEveryLitProperty()
        {
            Shader Lit = Shader.Find(CameraOcclusionFader.LitShaderName);
            HashSet<string> HoleProperties = new HashSet<string>();
            for (int I = 0; I < HoleShader.GetPropertyCount(); I++) HoleProperties.Add(HoleShader.GetPropertyName(I));

            List<string> Missing = new List<string>();
            for (int I = 0; I < Lit.GetPropertyCount(); I++)
            {
                if (!HoleProperties.Contains(Lit.GetPropertyName(I))) Missing.Add(Lit.GetPropertyName(I));
            }

            Assert.IsEmpty(Missing, "URP Lit이 바뀌었다. SH_LitOcclusionHole을 새 Lit.shader로 다시 만든다: " + string.Join(", ", Missing));
            Assert.IsFalse(ShaderUtil.ShaderHasError(HoleShader), "SH_LitOcclusionHole 컴파일 에러");
        }

        [Test]
        public void Tick_WallBetweenPivotAndCamera_FadesThenRestores()
        {
            Renderer Wall = SpawnBox(new Vector3(0f, 1.6f, 2.5f), new Vector3(4f, 4f, 0.3f));
            CameraOcclusionFader Fader = new CameraOcclusionFader();
            FCameraOcclusionFadeConfig Cfg = InstantConfig();
            Vector3 Pivot = new Vector3(0f, 1.6f, 0f);

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, 5f), null, Cfg, false, 1f);

            Assert.AreSame(HoleShader, Wall.sharedMaterial.shader);
            Assert.AreEqual(1f, Wall.sharedMaterial.GetFloat(CameraOcclusionFader.HoleStrengthId), 0.001f);

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, -5f), null, Cfg, false, 1f);

            Assert.AreSame(LitMaterial, Wall.sharedMaterial);
            Assert.AreEqual(0, Fader.ActiveCount);
            Fader.Dispose();
        }

        [Test]
        public void Tick_DoorWithParentColliderAndChildLeaf_FadesLeafThenRestores()
        {
            Renderer Frame = SpawnBox(new Vector3(0f, 1.6f, 2.5f), new Vector3(4f, 4f, 0.3f));
            Frame.enabled = false;
            GameObject LeafObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(LeafObject.GetComponent<Collider>());
            LeafObject.transform.SetParent(Frame.transform, false);
            Renderer Leaf = LeafObject.GetComponent<Renderer>();
            Leaf.sharedMaterial = LitMaterial;
            CameraOcclusionFader Fader = new CameraOcclusionFader();
            FCameraOcclusionFadeConfig Cfg = InstantConfig();
            Vector3 Pivot = new Vector3(0f, 1.6f, 0f);

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, 5f), null, Cfg, false, 1f);

            Assert.AreSame(HoleShader, Leaf.sharedMaterial.shader, "충돌체 없는 자식 문짝도 뚫려야 한다");
            Assert.AreSame(LitMaterial, Frame.sharedMaterial, "꺼진 렌더러는 건드리지 않는다");

            Fader.Tick(Pivot, new Vector3(0f, 1.6f, -5f), null, Cfg, false, 1f);

            Assert.AreSame(LitMaterial, Leaf.sharedMaterial);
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

        [TestCase("Assets/Settings/PC_Renderer.asset")]
        [TestCase("Assets/Settings/Mobile_Renderer.asset")]
        public void Renderer_DrawsHoleGhostPass(string RendererPath)
        {
            Material Holed = CameraOcclusionFader.CreateHoleMaterial(LitMaterial, HoleShader);
            Spawned.Add(Holed);
            Assert.GreaterOrEqual(Holed.FindPass(GhostPassName), 0, "구멍 셰이더에 " + GhostPassName + " 패스가 없다");

            ScriptableRendererData Data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(RendererPath);
            Assert.IsNotNull(Data, RendererPath);
            bool bFound = false;
            foreach (ScriptableRendererFeature Feature in Data.rendererFeatures)
            {
                if (Feature is RenderObjects Objects && Feature.isActive && Objects.settings.filterSettings.RenderQueueType == RenderQueueType.Opaque
                    && System.Array.IndexOf(Objects.settings.filterSettings.PassNames, GhostPassName) >= 0)
                {
                    bFound = true;
                }
            }

            Assert.IsTrue(bFound, RendererPath + "에 " + GhostPassName + " 패스를 그리는 Render Objects(불투명 큐)가 없어 구멍 자리가 반투명으로 안 그려진다");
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
        public void VariantKeepers_CoverEveryEnvironmentHoleVariant()
        {
            PlayerCameraData Data = AssetDatabase.LoadAssetAtPath<PlayerCameraData>(CameraDataPath);
            Assert.IsNotNull(Data, CameraDataPath);

            HashSet<string> Kept = new HashSet<string>();
            foreach (Material Keeper in Data.VariantKeepers)
            {
                Assert.IsNotNull(Keeper, "DA_PlayerCamera.FadeVariantKeepers에 빈 칸이 있다");
                Assert.AreSame(HoleShader, Keeper.shader, Keeper.name + "는 구멍 셰이더 머티리얼이어야 한다");
                Kept.Add(VariantKey(Keeper));
            }

            SortedSet<string> Missing = new SortedSet<string>();
            foreach (string Guid in AssetDatabase.FindAssets("t:Material", new[] { EnvironmentFolder }))
            {
                Material Source = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(Guid));
                if (!CameraOcclusionFader.CanFade(Source)) continue;

                Material Hole = CameraOcclusionFader.CreateHoleMaterial(Source, HoleShader);
                string Key = VariantKey(Hole);
                Object.DestroyImmediate(Hole);
                if (!Kept.Contains(Key)) Missing.Add(Key + " (예: " + Source.name + ")");
            }

            Assert.IsEmpty(Missing, "구멍 셰이더 변형이 빌드에서 빠질 조합. 이 조합의 구멍 셰이더 머티리얼을 Assets/Art/Shaders/CameraFade에 만들어 FadeVariantKeepers에 넣는다:\n" + string.Join("\n", Missing));
        }

        private static string VariantKey(Material Target)
        {
            List<string> Keywords = new List<string>(Target.shaderKeywords);
            Keywords.Sort(System.StringComparer.Ordinal);
            return Target.shader.name + " | " + string.Join(" ", Keywords);
        }
    }
}
