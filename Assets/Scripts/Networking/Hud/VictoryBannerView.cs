using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectEXO.Networking
{
    [DisallowMultipleComponent]
    public sealed class VictoryBannerView : MonoBehaviour, IVictoryBannerView
    {
        private static readonly int InkSpreadId = Shader.PropertyToID("_Spread");
        private static readonly int InkAlphaId = Shader.PropertyToID("_InkAlpha");
        private static readonly int InkColorId = Shader.PropertyToID("_InkColor");
        private static readonly int InkReachId = Shader.PropertyToID("_Reach");
        private static readonly int InkNoiseId = Shader.PropertyToID("_EdgeNoise");
        private static readonly int InkNoiseScaleId = Shader.PropertyToID("_NoiseScale");
        private static readonly int InkSoftnessId = Shader.PropertyToID("_EdgeSoftness");
        private static readonly int InkFadeWidthId = Shader.PropertyToID("_FadeWidth");
        private static readonly int InkEdgeAlphaId = Shader.PropertyToID("_EdgeAlpha");

        [SerializeField] private Canvas BannerCanvas;
        [SerializeField] private Graphic InkImage;
        [SerializeField] private CanvasGroup TextGroup;
        [SerializeField] private TMP_Text Label;
        [SerializeField] private VolumeWeightDriver ScreenDim;
        [SerializeField] private AudioSource Audio;

        private VictoryBannerData Data;
        private FVictoryBannerTiming Timing;
        private Material InkMaterial;
        private float StartTime;
        private bool bPlaying;
        private bool bStingerPending;
        private bool bLocked;
        private bool bDucked;
        private bool bOwnsSlowMotion;
        private bool bWatchLocalPlayer;
        private float LastReveal = float.NaN;
        private byte TextAlphaByte = 255;
        private float TextMinX;
        private float TextWidth;

        public bool bIsPlaying => bPlaying;
        public float Elapsed => bPlaying ? Time.unscaledTime - StartTime : 0f;
        public TMP_Text TextLabel => Label;
        public Material InkRuntimeMaterial => InkMaterial;

        private void Awake()
        {
            if (InkImage != null && InkImage.material != null)
            {
                InkMaterial = new Material(InkImage.material) { name = InkImage.material.name + " (Runtime)" };
                InkImage.material = InkMaterial;
            }

            if (Label != null) Label.OnPreRenderText += OnLabelMeshRebuilt;
            SetHidden();
            enabled = false;
        }

        private void OnDestroy()
        {
            if (Label != null) Label.OnPreRenderText -= OnLabelMeshRebuilt;
            if (InkMaterial != null) Destroy(InkMaterial);
        }

        private void OnLabelMeshRebuilt(TMP_TextInfo Info)
        {
            LastReveal = float.NaN;
        }

        public void Play(VictoryBannerData InData, in FVictoryBannerOptions Options)
        {
            if (InData == null)
            {
                return;
            }

            if (bPlaying)
            {
                StopImmediately();
            }

            Data = InData;
            Timing = Data.Timing.Scaled(Options.DurationScale);
            StartTime = Time.unscaledTime;
            bPlaying = true;
            bStingerPending = Options.bPlaySound && Data.Stinger != null && Audio != null;
            bWatchLocalPlayer = NetworkPlayer.Local != null && !NetworkPlayer.Local.bIsDead;
            LastReveal = float.NaN;

            ApplyText(string.IsNullOrEmpty(Options.Text) ? Data.Text : Options.Text, Options.TextColor);
            ApplyInkStyle();

            if (BannerCanvas != null) BannerCanvas.enabled = true;

            if (Options.bLockInput)
            {
                GameplayInputLock.Acquire();
                bLocked = true;
            }

            if (Options.bSlowMotion)
            {
                SlowMotion.Begin(Data.SlowMotionScale, Data.SlowMotionSeconds);
                bOwnsSlowMotion = true;
                if (Options.bPlaySound && Data.SlowMotionImpact != null && Audio != null) Audio.PlayOneShot(Data.SlowMotionImpact, Data.SlowMotionImpactVolume);
            }

            BgmDuck.Begin(Data.BgmDuckVolume, Data.BgmDuckFadeSeconds);
            bDucked = true;
            enabled = true;
            ApplyFrame(VictoryBannerTimeline.Evaluate(Timing, 0f));
        }

        public void StopImmediately()
        {
            if (bOwnsSlowMotion)
            {
                SlowMotion.Cancel();
            }

            Finish(0f);
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            StopImmediately();
        }

        private void OnActiveSceneChanged(Scene From, Scene To)
        {
            StopImmediately();
        }

        private void LateUpdate()
        {
            if (!bPlaying)
            {
                enabled = false;
                return;
            }

            if (bWatchLocalPlayer && (NetworkPlayer.Local == null || NetworkPlayer.Local.bIsDead))
            {
                StopImmediately();
                return;
            }

            float Now = Time.unscaledTime - StartTime;
            FVictoryBannerFrame Frame = VictoryBannerTimeline.Evaluate(Timing, Now);
            if (bStingerPending && Frame.bTextStarted)
            {
                bStingerPending = false;
                Audio.PlayOneShot(Data.Stinger, Data.StingerVolume);
            }

            if (bDucked && Frame.bRestoreBgm)
            {
                bDucked = false;
                BgmDuck.End(Data.BgmRestoreSeconds);
            }

            ApplyFrame(Frame);
            if (Frame.bFinished)
            {
                Finish(Data.BgmRestoreSeconds);
            }
        }

        private void ApplyFrame(in FVictoryBannerFrame Frame)
        {
            if (ScreenDim != null) ScreenDim.SetWeight(Frame.ScreenDim * Data.DimWeight);

            if (InkMaterial != null)
            {
                InkMaterial.SetFloat(InkSpreadId, Frame.InkSpread);
                InkMaterial.SetFloat(InkAlphaId, Frame.InkAlpha);
            }

            if (InkImage != null)
            {
                bool bInkVisible = Frame.InkAlpha > 0f && Frame.InkSpread > 0f;
                if (InkImage.enabled != bInkVisible) InkImage.enabled = bInkVisible;
            }

            if (TextGroup != null) TextGroup.alpha = Frame.TextAlpha;
            ApplyReveal(Frame.TextReveal);
        }

        private void ApplyReveal(float Reveal)
        {
            if (Label == null || Reveal == LastReveal)
            {
                return;
            }

            LastReveal = Reveal;
            TMP_TextInfo Info = Label.textInfo;
            if (Info == null || TextWidth <= 0f)
            {
                return;
            }

            float Soft = Mathf.Max(0.0001f, Data.RevealSoftness);
            float Front = Reveal * (1f + Soft);
            for (int MeshIndex = 0; MeshIndex < Info.materialCount; MeshIndex++)
            {
                TMP_MeshInfo Mesh = Info.meshInfo[MeshIndex];
                Vector3[] Vertices = Mesh.vertices;
                Color32[] Colors = Mesh.colors32;
                if (Vertices == null || Colors == null)
                {
                    continue;
                }

                int Count = Mathf.Min(Mesh.vertexCount, Mathf.Min(Vertices.Length, Colors.Length));
                for (int Vertex = 0; Vertex < Count; Vertex++)
                {
                    float U = (Vertices[Vertex].x - TextMinX) / TextWidth;
                    float Visible = Mathf.Clamp01((Front - U) / Soft);
                    Colors[Vertex].a = (byte)(TextAlphaByte * Visible);
                }
            }

            Label.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private void CacheTextBounds()
        {
            TextMinX = 0f;
            TextWidth = 0f;
            Label.ForceMeshUpdate(true, true);
            TMP_TextInfo Info = Label.textInfo;
            float MinX = float.MaxValue;
            float MaxX = float.MinValue;
            for (int MeshIndex = 0; MeshIndex < Info.materialCount; MeshIndex++)
            {
                TMP_MeshInfo Mesh = Info.meshInfo[MeshIndex];
                for (int Vertex = 0; Vertex < Mesh.vertexCount; Vertex++)
                {
                    float X = Mesh.vertices[Vertex].x;
                    if (X < MinX) MinX = X;
                    if (X > MaxX) MaxX = X;
                }
            }

            if (MaxX > MinX)
            {
                TextMinX = MinX;
                TextWidth = MaxX - MinX;
            }
        }

        private void ApplyText(string Text, Color Color)
        {
            if (Label == null)
            {
                return;
            }

            Label.text = Text;
            Label.fontSize = Data.FontSize;
            Label.characterSpacing = Data.CharacterSpacing;
            Label.color = Color;
            TextAlphaByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(Color.a) * 255f);
            if (Label.fontSharedMaterial != null)
            {
                ApplyTextMaterial(Label.fontMaterial);
            }
            else
            {
                Debug.LogError($"[VictoryBannerView] {Label.name}의 폰트 머티리얼이 없다. 폰트 에셋의 머티리얼 하위 에셋이 저장됐는지 확인한다.", this);
            }
            CacheTextBounds();
        }

        private void ApplyTextMaterial(Material Face)
        {
            if (Face == null)
            {
                return;
            }

            if (Face.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                Face.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                Face.SetColor(ShaderUtilities.ID_UnderlayColor, Data.GlowColor);
                Face.SetFloat(ShaderUtilities.ID_UnderlaySoftness, Data.GlowSoftness);
                Face.SetFloat(ShaderUtilities.ID_UnderlayDilate, Data.GlowDilate);
                Face.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                Face.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
            }

            if (Face.HasProperty(ShaderUtilities.ID_FaceDilate))
            {
                Face.SetFloat(ShaderUtilities.ID_FaceDilate, Data.FaceDilate);
            }
        }

        private void ApplyInkStyle()
        {
            if (InkMaterial == null)
            {
                return;
            }

            InkMaterial.SetColor(InkColorId, Data.InkColor);
            InkMaterial.SetFloat(InkReachId, Data.InkReach);
            InkMaterial.SetFloat(InkNoiseId, Data.InkEdgeNoise);
            InkMaterial.SetFloat(InkNoiseScaleId, Data.InkNoiseScale);
            InkMaterial.SetFloat(InkSoftnessId, Data.InkEdgeSoftness);
            InkMaterial.SetFloat(InkFadeWidthId, Data.InkFadeWidth);
            InkMaterial.SetFloat(InkEdgeAlphaId, Data.InkEdgeAlpha);
        }

        private void Finish(float BgmRestoreSeconds)
        {
            if (!bPlaying)
            {
                return;
            }

            bPlaying = false;
            bOwnsSlowMotion = false;
            bStingerPending = false;
            bWatchLocalPlayer = false;
            if (bLocked)
            {
                bLocked = false;
                GameplayInputLock.Release();
            }

            if (bDucked)
            {
                bDucked = false;
                BgmDuck.End(BgmRestoreSeconds);
            }

            SetHidden();
            enabled = false;
        }

        private void SetHidden()
        {
            if (BannerCanvas != null) BannerCanvas.enabled = false;
            if (InkImage != null) InkImage.enabled = false;
            if (TextGroup != null) TextGroup.alpha = 0f;
            if (ScreenDim != null) ScreenDim.SetWeight(0f);
            if (InkMaterial != null)
            {
                InkMaterial.SetFloat(InkSpreadId, 0f);
                InkMaterial.SetFloat(InkAlphaId, 0f);
            }
        }
    }
}
