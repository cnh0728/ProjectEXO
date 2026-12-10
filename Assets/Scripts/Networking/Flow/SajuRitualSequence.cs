using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    // Burn → embers gather into the day pillar → day master → omen, then hands over to the result page.
    internal sealed class SajuRitualSequence
    {
        private enum EPhase
        {
            Idle,
            Burning,
            AfterBurn,
            Reveal
        }

        private readonly SajuRitualData Data;
        private readonly SajuUiData Ui;
        private readonly SajuSoziPaper Paper;
        private readonly SajuEmberField Embers;
        private readonly AudioSource Sfx;
        private readonly Action Finished;
        private readonly Image HeatGlow;
        private readonly Image GlyphGlow;
        private readonly TMP_Text StemGlyph;
        private readonly TMP_Text BranchGlyph;
        private readonly TMP_Text DayLine;
        private readonly TMP_Text StemLine;
        private readonly TMP_Text Omen;
        private readonly SkipHintWidget SkipHint;
        private EPhase Phase;
        private float PhaseStartedAt;
        private bool bOmenPlayed;
        private Color StemColor;
        private Color BranchColor;

        public bool bRunning => Phase != EPhase.Idle;

        public SajuRitualSequence(RectTransform Stage, SajuRitualData RitualData, SajuUiData UiData, SajuSoziPaper SoziPaper, SajuEmberField EmberField, AudioSource Source, SkipHintWidget Skip, Action OnFinished)
        {
            Data = RitualData;
            Ui = UiData;
            Paper = SoziPaper;
            Embers = EmberField;
            Sfx = Source;
            Finished = OnFinished;
            SkipHint = Skip;

            HeatGlow = HudWidgets.AddImage(FlowUiParts.Rect(Stage, "SoziHeatGlow", Data.HeatGlowSize, Data.PaperOffset), Color.clear);
            HeatGlow.sprite = Data.EmberSprite;
            // Behind the paper: the room lights up, the paper itself is lit by the shader.
            HeatGlow.rectTransform.SetAsFirstSibling();

            Vector2 GlyphCenter = (Data.StemGlyphPosition + Data.BranchGlyphPosition) * 0.5f;
            GlyphGlow = HudWidgets.AddImage(FlowUiParts.Rect(Stage, "SoziGlyphGlow", Data.GlyphGlowSize, GlyphCenter), Color.clear);
            GlyphGlow.sprite = Data.EmberSprite;
            Vector2 GlyphBox = Vector2.one * Data.GlyphSize * 1.3f;
            StemGlyph = FlowUiParts.Text(Stage, "SoziStemGlyph", string.Empty, Data.GlyphSize, Color.clear, Data.HanjaFont, GlyphBox, Data.StemGlyphPosition);
            BranchGlyph = FlowUiParts.Text(Stage, "SoziBranchGlyph", string.Empty, Data.GlyphSize, Color.clear, Data.HanjaFont, GlyphBox, Data.BranchGlyphPosition);
            float LineWidth = Data.PaperHeight * 1.6f;
            DayLine = FlowUiParts.Text(Stage, "SoziDayLine", string.Empty, Data.LineSize, Color.clear, Data.BrushFont, new Vector2(LineWidth, Data.LineSize * 1.6f), Data.DayLinePosition);
            StemLine = FlowUiParts.Text(Stage, "SoziStemLine", string.Empty, Data.LineSize * 0.8f, Color.clear, Data.HanjaFont, new Vector2(LineWidth, Data.LineSize * 1.6f), Data.StemLinePosition);
            Omen = FlowUiParts.Text(Stage, "SoziOmen", string.Empty, Data.OmenSize, Color.clear, Data.BrushFont, new Vector2(LineWidth, Data.OmenSize * 1.6f), Data.OmenPosition);
            Stop();
        }

        public void Play(in FSajuChart Chart, bool bFate, float Now)
        {
            EFiveElement StemElement = Chart.DayMasterElement;
            EFiveElement BranchElement = SajuChartRules.GetElement(Chart.DayBranch);
            StemColor = Ui != null ? Ui.GetGlyphColor(StemElement) : Color.white;
            BranchColor = Ui != null ? Ui.GetGlyphColor(BranchElement) : Color.white;
            string StemHangul = Ui != null ? Ui.GetStemHangul(Chart.DayStem) : string.Empty;
            string BranchHangul = Ui != null ? Ui.GetBranchHangul(Chart.DayBranch) : string.Empty;
            SetText(StemGlyph, Ui != null ? Ui.GetStemHanja(Chart.DayStem) : string.Empty);
            SetText(BranchGlyph, Ui != null ? Ui.GetBranchHanja(Chart.DayBranch) : string.Empty);
            SetText(DayLine, string.Format(bFate ? Data.FateDayLineFormat : Data.DayLineFormat, StemHangul + BranchHangul));
            SetText(StemLine, string.Format(Data.StemLineFormat, Ui != null ? Ui.GetStemHanja(Chart.DayStem) : string.Empty, StemHangul, Data.GetElementPhrase(StemElement)));
            SetText(Omen, Data.GetElementOmen(StemElement));
            HideReveal();
            SkipHint?.Show(false);

            Paper.SetInputEnabled(false);
            Paper.BeginBurn();
            Embers.Begin(Paper);
            bOmenPlayed = false;
            Enter(EPhase.Burning, Now);
            PlayClip(Data.IgniteClip);
            PlayClip(Data.BurnClip);
        }

        public void Stop()
        {
            Phase = EPhase.Idle;
            Embers.Clear();
            HeatGlow.color = Color.clear;
            HideReveal();
            SkipHint?.Hide();
        }

        public void Tick(float Now, float DeltaTime)
        {
            if (Phase == EPhase.Idle) return;
            if (WantsSkip())
            {
                Complete();
                return;
            }

            float Elapsed = Now - PhaseStartedAt;
            switch (Phase)
            {
                case EPhase.Burning:
                    TickBurn(Elapsed, DeltaTime);
                    break;
                case EPhase.AfterBurn:
                    FadeHeat(Elapsed / Mathf.Max(0.01f, Data.AfterBurnSeconds));
                    if (Elapsed >= Data.AfterBurnSeconds) BeginReveal(Now);
                    break;
                case EPhase.Reveal:
                    if (TickReveal(Elapsed, Now))
                    {
                        Complete();
                        return;
                    }

                    break;
            }

            Embers.Tick(DeltaTime, Now);
        }

        private void TickBurn(float Elapsed, float DeltaTime)
        {
            float Progress;
            if (Elapsed < Data.IgniteSeconds)
            {
                float T = Data.IgniteSeconds > 0f ? Elapsed / Data.IgniteSeconds : 1f;
                Progress = Data.IgniteProgress * T * T;
            }
            else
            {
                float U = Mathf.Clamp01((Elapsed - Data.IgniteSeconds) / Data.BurnSeconds);
                Progress = Data.IgniteProgress + (1f - Data.IgniteProgress) * U * U * (3f - 2f * U);
            }

            Paper.ApplyBurn(Progress);
            Embers.SpawnUpTo(Paper, Progress);
            Embers.SpawnSmoke(Paper, Progress, DeltaTime);
            float Heat = Mathf.Sin(Progress * Mathf.PI);
            Color Glow = Data.HeatGlowColor;
            Glow.a *= Heat;
            HeatGlow.color = Glow;
            // The light follows the front up the paper.
            HeatGlow.rectTransform.anchoredPosition = Data.PaperOffset + new Vector2(0f, Paper.Rect.sizeDelta.y * (Progress * 0.6f - 0.3f));
            if (Progress >= 1f) Enter(EPhase.AfterBurn, PhaseStartedAt + Elapsed);
        }

        private void BeginReveal(float Now)
        {
            Enter(EPhase.Reveal, Now);
            Vector2 Extent = Vector2.one * Data.GlyphSize * 0.7f;
            Embers.Gather(Data.StemGlyphPosition, Data.BranchGlyphPosition, Extent);
            PlayClip(Data.RevealClip);
        }

        private bool TickReveal(float Elapsed, float Now)
        {
            float GlyphT = Mathf.Clamp01(Elapsed / Data.GlyphRevealSeconds);
            float Ease = 1f - (1f - GlyphT) * (1f - GlyphT);
            float DayLineAt = Data.GlyphRevealSeconds + Data.DayLineDelay;
            float StemAt = DayLineAt + Data.StemLineDelay;
            float OmenAt = StemAt + Data.OmenDelay;
            float StemT = Mathf.Clamp01((Elapsed - StemAt) / Data.LineFadeSeconds);

            // Glyphs come out of the ember glow: hot ember colour first, settling into their element colour.
            Color EmberHot = Data.EmberCore;
            Color Stem = Color.Lerp(EmberHot, StemColor, Ease);
            Color Branch = Color.Lerp(EmberHot, BranchColor, Ease);
            Stem.a = Ease;
            Branch.a = Ease * Mathf.Lerp(1f, Data.BranchDimAlpha, StemT);
            SetColor(StemGlyph, Stem);
            SetColor(BranchGlyph, Branch);
            float StemScale = Mathf.Lerp(1.15f, 1f, Ease) * Mathf.Lerp(1f, Data.StemHighlightScale, StemT);
            if (StemGlyph != null) StemGlyph.rectTransform.localScale = new Vector3(StemScale, StemScale, 1f);
            if (BranchGlyph != null) BranchGlyph.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, Ease);

            Color Glow = Data.GlyphGlowColor;
            Glow.a *= Ease * (0.8f + 0.2f * Mathf.Sin(Now * 3.1f));
            GlyphGlow.color = Glow;

            FadeLine(DayLine, Data.LineColor, Elapsed - DayLineAt);
            FadeLine(StemLine, Data.LineColor, Elapsed - StemAt);
            bool bOmenStarted = FadeLine(Omen, Data.OmenColor, Elapsed - OmenAt);
            if (bOmenStarted && !bOmenPlayed)
            {
                bOmenPlayed = true;
                PlayClip(Data.OmenClip);
            }

            return Elapsed >= OmenAt + Data.LineFadeSeconds + Data.HoldSeconds || (bOmenStarted && WantsAdvance());
        }

        private bool FadeLine(TMP_Text Line, Color Base, float Since)
        {
            if (Since < 0f)
            {
                SetColor(Line, Color.clear);
                return false;
            }

            Color Tint = Base;
            Tint.a *= Mathf.Clamp01(Since / Data.LineFadeSeconds);
            SetColor(Line, Tint);
            return true;
        }

        private void FadeHeat(float T)
        {
            Color Glow = HeatGlow.color;
            Glow.a *= 1f - Mathf.Clamp01(T);
            HeatGlow.color = Glow;
        }

        private void Complete()
        {
            Stop();
            if (Sfx != null) Sfx.Stop();
            Finished?.Invoke();
        }

        private void Enter(EPhase Next, float Now)
        {
            Phase = Next;
            PhaseStartedAt = Now;
        }

        private void HideReveal()
        {
            GlyphGlow.color = Color.clear;
            SetColor(StemGlyph, Color.clear);
            SetColor(BranchGlyph, Color.clear);
            SetColor(DayLine, Color.clear);
            SetColor(StemLine, Color.clear);
            SetColor(Omen, Color.clear);
            if (StemGlyph != null) StemGlyph.rectTransform.localScale = Vector3.one;
            if (BranchGlyph != null) BranchGlyph.rectTransform.localScale = Vector3.one;
        }

        private static bool WantsSkip()
        {
            Keyboard CurrentKeyboard = Keyboard.current;
            return CurrentKeyboard != null && CurrentKeyboard.escapeKey.wasPressedThisFrame;
        }

        private static bool WantsAdvance()
        {
            Keyboard CurrentKeyboard = Keyboard.current;
            Mouse CurrentMouse = Mouse.current;
            return (CurrentMouse != null && CurrentMouse.leftButton.wasPressedThisFrame)
                || (CurrentKeyboard != null && (CurrentKeyboard.enterKey.wasPressedThisFrame || CurrentKeyboard.spaceKey.wasPressedThisFrame));
        }

        private void PlayClip(AudioClip Clip)
        {
            if (Clip != null && Sfx != null) Sfx.PlayOneShot(Clip);
        }

        private static void SetText(TMP_Text Target, string Value)
        {
            if (Target != null) Target.text = Value ?? string.Empty;
        }

        private static void SetColor(TMP_Text Target, Color Value)
        {
            if (Target != null && Target.color != Value) Target.color = Value;
        }
    }
}
