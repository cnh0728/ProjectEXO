using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class VictoryBannerTests
    {
        private const string BannerPath = "Assets/Data/Feedback/DA_VictoryBanner_MiniBoss01.asset";
        private const string FontPath = "Assets/Art/UI/Fonts/KR_Deogon SDF.asset";
        private const string InkShaderName = "EXO/UI/InkSpread";
        private const string InkTexturePath = "Assets/Art/UI/Sprites/T_UI_InkWash.png";

        private static VictoryBannerData Banner => AssetDatabase.LoadAssetAtPath<VictoryBannerData>(BannerPath);

        [Test]
        public void Timeline_FollowsRequestedBeats()
        {
            FVictoryBannerTiming T = FVictoryBannerTiming.Default;

            FVictoryBannerFrame Start = VictoryBannerTimeline.Evaluate(T, 0f);
            Assert.AreEqual(0f, Start.ScreenDim, 1e-4f);
            Assert.AreEqual(0f, Start.InkSpread, 1e-4f);
            Assert.AreEqual(0f, Start.InkAlpha, 1e-4f);
            Assert.AreEqual(0f, Start.TextAlpha, 1e-4f);

            Assert.AreEqual(1f, VictoryBannerTimeline.Evaluate(T, 0.8f).ScreenDim, 1e-4f, "0.8초까지 채도를 낮추며 어두워진다");
            Assert.AreEqual(0f, VictoryBannerTimeline.Evaluate(T, 0.8f).InkSpread, 1e-4f, "먹 번짐은 0.8초부터");
            Assert.Greater(VictoryBannerTimeline.Evaluate(T, 1.2f).InkSpread, 0f);
            Assert.AreEqual(1f, VictoryBannerTimeline.Evaluate(T, 2.3f).InkSpread, 1e-4f, "1.5초에 걸쳐 다 번진다");

            Assert.IsFalse(VictoryBannerTimeline.Evaluate(T, 1.49f).bTextStarted, "자막은 1.5초부터");
            FVictoryBannerFrame TextStart = VictoryBannerTimeline.Evaluate(T, 1.5f);
            Assert.IsTrue(TextStart.bTextStarted);
            Assert.AreEqual(0f, TextStart.TextReveal, 1e-4f);
            Assert.That(VictoryBannerTimeline.Evaluate(T, 2.4f).TextReveal, Is.InRange(0.3f, 0.7f), "좌→우로 서서히");
            Assert.AreEqual(1f, VictoryBannerTimeline.Evaluate(T, 3.3f).TextReveal, 1e-4f, "1.8초에 걸쳐 다 드러난다");

            Assert.AreEqual(1f, VictoryBannerTimeline.Evaluate(T, 5.0f).TextAlpha, 1e-4f, "5.0초까지 유지");
            Assert.IsFalse(VictoryBannerTimeline.Evaluate(T, 4.99f).bRestoreBgm);
            Assert.IsTrue(VictoryBannerTimeline.Evaluate(T, 5.0f).bRestoreBgm, "BGM은 5.0초부터 원복");
            Assert.AreEqual(0f, VictoryBannerTimeline.Evaluate(T, 6.5f).TextAlpha, 1e-4f, "1.5초에 걸쳐 사라진다");

            FVictoryBannerFrame ExitStart = VictoryBannerTimeline.Evaluate(T, 6.5f);
            Assert.AreEqual(1f, ExitStart.InkAlpha, 1e-4f, "먹 번짐은 6.5초까지 유지");
            Assert.AreEqual(1f, ExitStart.ScreenDim, 1e-4f);

            FVictoryBannerFrame End = VictoryBannerTimeline.Evaluate(T, T.TotalSeconds);
            Assert.IsTrue(End.bFinished);
            Assert.AreEqual(0f, End.ScreenDim + End.InkAlpha + End.TextAlpha, 1e-4f, "원래 화면으로 복귀");
            Assert.That(T.TotalSeconds, Is.InRange(6.9f, 7.1f), "총 약 7초");
        }

        [Test]
        public void Timeline_DurationScale_StretchesEveryBeat()
        {
            FVictoryBannerTiming T = FVictoryBannerTiming.Default.Scaled(2f);
            Assert.AreEqual(3f, T.TextInAt, 1e-4f);
            Assert.AreEqual(FVictoryBannerTiming.Default.TotalSeconds * 2f, T.TotalSeconds, 1e-3f);
            Assert.AreEqual(FVictoryBannerTiming.Default.TotalSeconds, FVictoryBannerTiming.Default.Scaled(0f).TotalSeconds, 1e-4f, "0 이하는 원래 길이");
        }

        [Test]
        public void Timeline_Evaluate_DoesNotAllocate()
        {
            FVictoryBannerTiming T = FVictoryBannerTiming.Default;
            VictoryBannerTimeline.Evaluate(T, 1f);
            long Before = System.GC.GetAllocatedBytesForCurrentThread();
            float Sum = 0f;
            for (int Index = 0; Index < 1000; Index++)
            {
                Sum += VictoryBannerTimeline.Evaluate(T, Index * 0.007f).InkSpread;
            }

            long After = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, After - Before, "매 프레임 평가에 할당 없음");
            Assert.Greater(Sum, 0f);
        }

        [Test]
        public void BgmDuck_FadesBetweenScales()
        {
            Assert.AreEqual(1f, BgmDuck.Evaluate(1f, 0.3f, 10f, 0.4f, 10f), 1e-4f);
            Assert.AreEqual(0.65f, BgmDuck.Evaluate(1f, 0.3f, 10f, 0.4f, 10.2f), 1e-4f);
            Assert.AreEqual(0.3f, BgmDuck.Evaluate(1f, 0.3f, 10f, 0.4f, 11f), 1e-4f);
            Assert.AreEqual(0.3f, BgmDuck.Evaluate(1f, 0.3f, 10f, 0f, 10f), 1e-4f, "페이드 0이면 바로");
        }

        [Test]
        public void MiniBoss01Banner_DataAndPrefab_AreWired()
        {
            VictoryBannerData Data = Banner;
            Assert.IsNotNull(Data, BannerPath);
            Assert.AreEqual("살이 풀리다", Data.Text);
            Assert.AreEqual((Color)new Color32(0xE6, 0xDC, 0xC3, 0xFF), Data.TextColor);
            Assert.IsFalse(Data.bSlowMotion, "막타 컷씬이 슬로모션을 맡으므로 배너는 끈다");
            Assert.That(Data.BgmDuckVolume, Is.EqualTo(0.3f).Within(1e-4f));
            Assert.Less(Data.Timing.TextInAt, Data.Timing.TextOutAt);
            Assert.LessOrEqual(Data.Timing.TextOutAt + Data.Timing.TextOutSeconds, Data.Timing.ExitAt + 1e-4f, "자막이 다 사라진 뒤 먹 번짐이 걷힌다");
            Assert.Less(Data.FaceDilate, 0f, "덕온공주체는 얇게 (굵기 보정 음수)");
            Assert.LessOrEqual(Data.GlowDilate, 0f, "글로우가 글자를 두껍게 만들지 않게");

            Assert.IsNotNull(Data.ViewPrefab, "ViewPrefab");
            VictoryBannerView View = Data.ViewPrefab.GetComponent<VictoryBannerView>();
            Assert.IsNotNull(View, "프리팹 루트에 VictoryBannerView");
            SerializedObject So = new SerializedObject(View);
            foreach (string Field in new[] { "BannerCanvas", "InkImage", "TextGroup", "Label", "ScreenDim", "Audio" })
            {
                Assert.IsNotNull(So.FindProperty(Field).objectReferenceValue, $"VictoryBannerView.{Field}");
            }

            VolumeWeightDriver Dim = (VolumeWeightDriver)So.FindProperty("ScreenDim").objectReferenceValue;
            Assert.IsTrue(Dim.bHasProfile, "화면 어둡게 Volume 프로필");
            Assert.IsTrue(Dim.Volume.isGlobal);

            Component Ink = (Component)So.FindProperty("InkImage").objectReferenceValue;
            Assert.AreEqual("RawImage", Ink.GetType().Name, "먹 번짐은 RawImage 한 장");
            SerializedObject InkSo = new SerializedObject(Ink);
            Assert.AreEqual(InkTexturePath, AssetDatabase.GetAssetPath(InkSo.FindProperty("m_Texture").objectReferenceValue), "인벤토리와 같은 먹 이미지 1장");
            Material InkMaterial = InkSo.FindProperty("m_Material").objectReferenceValue as Material;
            Assert.IsNotNull(InkMaterial);
            Assert.AreEqual(InkShaderName, InkMaterial.shader.name);
            Assert.IsFalse(InkSo.FindProperty("m_RaycastTarget").boolValue);
            RectTransform InkRect = (RectTransform)Ink.transform;
            Assert.AreEqual(1f, InkRect.anchorMin.x + InkRect.anchorMax.x, 1e-4f, "먹은 화면 가운데 (가로)");
            Assert.AreEqual(1f, InkRect.anchorMin.y + InkRect.anchorMax.y, 1e-4f, "먹은 화면 가운데 (세로)");
            Assert.Less(InkRect.anchorMin.x, InkRect.anchorMax.x, "비율 앵커");
            Assert.Less(InkRect.anchorMin.y, InkRect.anchorMax.y);
            RectTransform LabelArea = (RectTransform)((Component)So.FindProperty("Label").objectReferenceValue).transform;
            Assert.GreaterOrEqual(LabelArea.anchorMin.y, InkRect.anchorMin.y, "자막이 먹 영역 안");
            Assert.LessOrEqual(LabelArea.anchorMax.y, InkRect.anchorMax.y);

            Component Label = (Component)So.FindProperty("Label").objectReferenceValue;
            Component Group = (Component)So.FindProperty("TextGroup").objectReferenceValue;
            Assert.IsTrue(Label.transform.IsChildOf(Group.transform), "자막은 페이드 그룹 안");
            RectTransform LabelRect = (RectTransform)Label.transform;
            Assert.AreNotEqual(LabelRect.anchorMin.x, LabelRect.anchorMax.x, "자막 영역은 비율 앵커");
            SerializedObject LabelSo = new SerializedObject(Label);
            Assert.AreEqual(FontPath, AssetDatabase.GetAssetPath(LabelSo.FindProperty("m_fontAsset").objectReferenceValue), "덕온공주체 (원본 TTF를 읽는 Dynamic SDF)");
            Assert.IsFalse(LabelSo.FindProperty("m_RaycastTarget").boolValue);

            Canvas BannerCanvas = (Canvas)So.FindProperty("BannerCanvas").objectReferenceValue;
            Assert.IsFalse(BannerCanvas.enabled, "평소에는 Canvas를 꺼 둔다 (그리기 0)");
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, BannerCanvas.renderMode);
            Assert.AreEqual(0, Data.ViewPrefab.GetComponentsInChildren<Collider>(true).Length, "연출 프리팹에 충돌체 없음");
            Assert.AreEqual(0, Data.ViewPrefab.GetComponentsInChildren<ParticleSystem>(true).Length, "이미지·파티클 추가 없음");
        }

        [Test]
        public void MiniBoss01Banner_FontHasEveryGlyph()
        {
            VictoryBannerData Data = Banner;
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            Assert.IsNotNull(FontAsset, FontPath);
            Font Source = new SerializedObject(FontAsset).FindProperty("m_SourceFontFile").objectReferenceValue as Font;
            Assert.IsNotNull(Source, "Dynamic 폰트는 원본 TTF를 참조해야 한다");
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Source, 48));
            foreach (char Character in Data.Text)
            {
                if (char.IsWhiteSpace(Character)) continue;
                Assert.IsTrue(FontEngine.TryGetGlyphIndex(Character, out uint Glyph) && Glyph != 0, $"덕온공주체에 '{Character}' 글리프");
            }
        }

        [Test]
        public void DeogonFont_MaterialAndAtlas_AreSavedInFile()
        {
            ScriptableObject FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            Assert.IsNotNull(FontAsset, FontPath);
            SerializedObject FontSo = new SerializedObject(FontAsset);

            Object FontMaterial = FontSo.FindProperty("m_Material").objectReferenceValue;
            Assert.IsNotNull(FontMaterial, "폰트 머티리얼이 파일에 저장돼 있어야 한다 (메모리에만 있으면 재시작 뒤 프리팹 참조가 끊긴다)");
            Assert.AreEqual(FontPath, AssetDatabase.GetAssetPath(FontMaterial), "머티리얼은 폰트 에셋의 하위 에셋");

            SerializedProperty Atlases = FontSo.FindProperty("m_AtlasTextures");
            Assert.Greater(Atlases.arraySize, 0);
            Object Atlas = Atlases.GetArrayElementAtIndex(0).objectReferenceValue;
            Assert.IsNotNull(Atlas, "아틀라스 텍스처가 파일에 저장돼 있어야 한다");
            Assert.AreEqual(FontPath, AssetDatabase.GetAssetPath(Atlas), "아틀라스는 폰트 에셋의 하위 에셋");
        }

        [TestCase("Assets/Prefabs/UI/PF_UI_VictoryBanner.prefab")]
        [TestCase("Assets/Prefabs/UI/PF_UI_BossHealthBar.prefab")]
        public void DeogonFontLabels_SharedMaterial_IsSavedFontMaterial(string PrefabPath)
        {
            GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(Prefab, PrefabPath);
            Object FontAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(FontPath);
            int Count = 0;
            foreach (MonoBehaviour Behaviour in Prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (Behaviour == null) continue;
                SerializedObject So = new SerializedObject(Behaviour);
                SerializedProperty Font = So.FindProperty("m_fontAsset");
                if (Font == null || Font.objectReferenceValue != FontAsset) continue;

                Object Material = So.FindProperty("m_sharedMaterial").objectReferenceValue;
                Assert.IsNotNull(Material, $"{PrefabPath} {Behaviour.name}: 폰트 머티리얼 참조가 끊겼다");
                Assert.AreEqual(FontPath, AssetDatabase.GetAssetPath(Material), $"{Behaviour.name}: 덕온 폰트 에셋의 머티리얼");
                Count++;
            }

            Assert.Greater(Count, 0, "덕온 폰트를 쓰는 라벨이 있어야 한다");
        }
    }
}
