using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Networking.Hud;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    public enum ESoziField
    {
        None,
        Year,
        Month,
        Day
    }

    // The paper the birth date is written on, and everything on it that burns with the shader front.
    internal sealed class SajuSoziPaper
    {
        private sealed class FBurnText
        {
            public TMP_Text Text;
            public Color Base;
            public Color Hot;
            public float Lead;
            public float[] Thresholds = Array.Empty<float>();
        }

        private sealed class FBurnLine
        {
            public Image Line;
            public float Threshold;
            public bool bGone;
        }

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private readonly SajuRitualData Data;
        private readonly Action SubmitRequested;
        private readonly Material PaperMaterial;
        private readonly TMP_InputField[] Fields = new TMP_InputField[3];
        private readonly Image[] Underlines = new Image[3];
        private readonly Image[] Carets = new Image[3];
        private float CaretPhaseStartedAt;
        private readonly List<FBurnText> Texts = new List<FBurnText>(8);
        private readonly List<FBurnLine> Lines = new List<FBurnLine>(3);
        private ESoziField FlashField;
        private float FlashStartedAt = -1f;

        public RectTransform Rect { get; }
        public FPaperBurnShape Shape { get; }
        private Color SelectionColor => new Color(Data.FreshInkHot.r, Data.FreshInkHot.g, Data.FreshInkHot.b, 0.35f);

        public SajuSoziPaper(Transform Stage, SajuRitualData RitualData, Action OnSubmitRequested)
        {
            Data = RitualData;
            SubmitRequested = OnSubmitRequested;
            Sprite PaperSprite = Data.PaperSprite;
            float Aspect = PaperSprite != null && PaperSprite.rect.height > 0f ? PaperSprite.rect.width / PaperSprite.rect.height : 0.73f;
            Rect = FlowUiParts.Rect(Stage, "SoziPaper", new Vector2(Data.PaperHeight * Aspect, Data.PaperHeight), Data.PaperOffset);
            Shape = Data.BuildShape(Aspect);

            Image Paper = HudWidgets.AddImage(Rect, Data.PaperTint);
            Paper.sprite = PaperSprite;
            if (Data.BurnMaterial != null)
            {
                PaperMaterial = new Material(Data.BurnMaterial) { hideFlags = HideFlags.DontSave };
                PaperMaterial.SetVector("_Ignition", Data.Ignition);
                PaperMaterial.SetFloat("_Aspect", Aspect);
                PaperMaterial.SetFloat("_NoiseScale", Data.NoiseScale);
                PaperMaterial.SetFloat("_NoiseAmount", Data.NoiseAmount);
                PaperMaterial.SetFloat("_GlowWidth", Data.GlowWidth);
                PaperMaterial.SetFloat("_CharWidth", Data.CharWidth);
                PaperMaterial.SetFloat("_ScorchWidth", Data.ScorchWidth);
                PaperMaterial.SetFloat(ProgressId, 0f);
                Paper.material = PaperMaterial;
            }

            AddPrinted("Header", Data.PaperHeader, Data.HanjaFont, Data.PaperHeaderSize, Data.PaperHeaderPosition, new Vector2(Rect.sizeDelta.x, Data.PaperHeaderSize * 1.6f));
            AddPrinted("Footer", Data.PaperFooter, Data.BrushFont, Data.PaperFooterSize, Data.PaperFooterPosition, new Vector2(Rect.sizeDelta.x, Data.PaperFooterSize * 1.6f));
            AddPrinted("YearSuffix", Data.YearSuffix, Data.BrushFont, Data.SuffixSize, Data.YearSuffixPosition, Vector2.one * Data.SuffixSize * 1.6f);
            AddPrinted("MonthSuffix", Data.MonthSuffix, Data.BrushFont, Data.SuffixSize, Data.MonthSuffixPosition, Vector2.one * Data.SuffixSize * 1.6f);
            AddPrinted("DaySuffix", Data.DaySuffix, Data.BrushFont, Data.SuffixSize, Data.DaySuffixPosition, new Vector2(Data.SuffixSize * 3.2f, Data.SuffixSize * 1.6f));

            Fields[0] = CreateField("YearField", Data.YearFieldPosition, Data.YearFieldSize, 4, 0);
            Fields[1] = CreateField("MonthField", Data.MonthFieldPosition, Data.ShortFieldSize, 2, 1);
            Fields[2] = CreateField("DayField", Data.DayFieldPosition, Data.ShortFieldSize, 2, 2);
        }

        public ESoziField Validate(int MinYear, int MaxYear, out int Year, out int Month, out int Day)
        {
            Month = 0;
            Day = 0;
            if (!int.TryParse(Fields[0].text, out Year) || Year < MinYear || Year > MaxYear) return ESoziField.Year;
            if (!int.TryParse(Fields[1].text, out Month) || Month < 1 || Month > 12) return ESoziField.Month;
            if (!int.TryParse(Fields[2].text, out Day) || !SajuChartRules.IsValidSolarDate(Year, Month, Day)) return ESoziField.Day;
            return ESoziField.None;
        }

        public void ResetPaper()
        {
            FlashStartedAt = -1f;
            if (PaperMaterial != null) PaperMaterial.SetFloat(ProgressId, 0f);
            for (int I = 0; I < Fields.Length; I++)
            {
                Fields[I].SetTextWithoutNotify(string.Empty);
                Fields[I].interactable = true;
                Underlines[I].color = Data.PrintedInk;
            }

            for (int I = 0; I < Lines.Count; I++) Lines[I].bGone = false;
            for (int I = 0; I < Texts.Count; I++)
            {
                Texts[I].Thresholds = Array.Empty<float>();
                Texts[I].Text.ForceMeshUpdate();
            }
        }

        public void ClearDigits()
        {
            for (int I = 0; I < Fields.Length; I++) Fields[I].SetTextWithoutNotify(string.Empty);
        }

        public void SetInputEnabled(bool bEnabled)
        {
            for (int I = 0; I < Fields.Length; I++)
            {
                // TMP keeps drawing a selection after deactivation (also when a button click already deselected it), and it would outlive the burnt paper.
                if (!bEnabled)
                {
                    Fields[I].DeactivateInputField(true);
                    Fields[I].ReleaseSelection();
                }

                Fields[I].selectionColor = bEnabled ? SelectionColor : Color.clear;
                Fields[I].interactable = bEnabled;
                if (!bEnabled) Carets[I].enabled = false;
            }

            if (!bEnabled && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        public void Focus(ESoziField Field)
        {
            int Index = Field == ESoziField.None ? 0 : (int)Field - 1;
            TMP_InputField Target = Fields[Index];
            if (!Target.interactable) return;
            Target.Select();
            Target.ActivateInputField();
            CaretPhaseStartedAt = Time.unscaledTime;
        }

        public void FlashInvalid(ESoziField Field, float Now)
        {
            FlashField = Field;
            FlashStartedAt = Now;
            Focus(Field);
        }

        public void Tick(float Now)
        {
            if (FlashStartedAt >= 0f)
            {
                int Index = (int)FlashField - 1;
                float T = Data.InvalidFlashSeconds > 0f ? Mathf.Clamp01((Now - FlashStartedAt) / Data.InvalidFlashSeconds) : 1f;
                if (Index >= 0 && Index < Underlines.Length) Underlines[Index].color = Color.Lerp(Data.InvalidColor, Data.PrintedInk, T * T);
                if (T >= 1f) FlashStartedAt = -1f;
            }

            TickCarets(Now);
            Keyboard CurrentKeyboard = Keyboard.current;
            if (CurrentKeyboard == null || !CurrentKeyboard.tabKey.wasPressedThisFrame) return;
            int Focused = FocusedIndex();
            if (Focused < 0) return;
            int Step = CurrentKeyboard.shiftKey.isPressed ? Fields.Length - 1 : 1;
            Focus((ESoziField)((Focused + Step) % Fields.Length + 1));
        }

        public void BeginBurn()
        {
            for (int I = 0; I < Texts.Count; I++)
            {
                FBurnText Entry = Texts[I];
                Entry.Text.ForceMeshUpdate();
                TMP_TextInfo Info = Entry.Text.textInfo;
                if (Entry.Thresholds.Length < Info.characterCount) Entry.Thresholds = new float[Info.characterCount];
                for (int C = 0; C < Info.characterCount; C++)
                {
                    TMP_CharacterInfo Char = Info.characterInfo[C];
                    Entry.Thresholds[C] = PaperBurnField.ProgressAt(Shape, LocalToUv(Entry.Text.rectTransform, (Char.bottomLeft + Char.topRight) * 0.5f)) + Data.InkBurnDelay;
                }
            }

            for (int I = 0; I < Lines.Count; I++)
            {
                FBurnLine Entry = Lines[I];
                Entry.Threshold = PaperBurnField.ProgressAt(Shape, LocalToUv(Entry.Line.rectTransform, Entry.Line.rectTransform.rect.center)) + Data.InkBurnDelay;
                Entry.bGone = false;
            }
        }

        public void ApplyBurn(float Progress)
        {
            if (PaperMaterial != null) PaperMaterial.SetFloat(ProgressId, Progress);
            for (int I = 0; I < Texts.Count; I++) BurnText(Texts[I], Progress);
            for (int I = 0; I < Lines.Count; I++)
            {
                FBurnLine Entry = Lines[I];
                bool bGone = Progress >= Entry.Threshold;
                if (bGone == Entry.bGone) continue;
                Entry.bGone = bGone;
                Entry.Line.color = bGone ? Color.clear : Data.PrintedInk;
            }
        }

        public Vector2 UvToLocal(Vector2 Uv, RectTransform Target)
        {
            Rect Area = Rect.rect;
            Vector3 World = Rect.TransformPoint(new Vector3(Area.xMin + Uv.x * Area.width, Area.yMin + Uv.y * Area.height, 0f));
            return Target.InverseTransformPoint(World);
        }

        public void Dispose()
        {
            if (PaperMaterial != null) UnityEngine.Object.Destroy(PaperMaterial);
        }

        private Vector2 LocalToUv(RectTransform Source, Vector2 Local)
        {
            Vector2 OnPaper = Rect.InverseTransformPoint(Source.TransformPoint(Local));
            Rect Area = Rect.rect;
            return new Vector2((OnPaper.x - Area.xMin) / Area.width, (OnPaper.y - Area.yMin) / Area.height);
        }

        private static void BurnText(FBurnText Entry, float Progress)
        {
            TMP_Text Text = Entry.Text;
            TMP_TextInfo Info = Text.textInfo;
            if (Info == null || Entry.Thresholds.Length < Info.characterCount) return;
            for (int C = 0; C < Info.characterCount; C++)
            {
                TMP_CharacterInfo Char = Info.characterInfo[C];
                if (!Char.isVisible) continue;
                float Threshold = Entry.Thresholds[C];
                Color Ink = Entry.Base;
                if (Progress >= Threshold)
                {
                    Ink.a = 0f;
                }
                else if (Entry.Lead > 0f && Progress > Threshold - Entry.Lead)
                {
                    Ink = Color.Lerp(Entry.Base, Entry.Hot, (Progress - (Threshold - Entry.Lead)) / Entry.Lead);
                }

                Color32 Packed = Ink;
                Color32[] Colors = Info.meshInfo[Char.materialReferenceIndex].colors32;
                int Vertex = Char.vertexIndex;
                if (Colors == null || Vertex + 3 >= Colors.Length) continue;
                Colors[Vertex] = Packed;
                Colors[Vertex + 1] = Packed;
                Colors[Vertex + 2] = Packed;
                Colors[Vertex + 3] = Packed;
            }

            Text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private void TickCarets(float Now)
        {
            bool bShown = Mathf.Repeat(Now - CaretPhaseStartedAt, Data.CaretBlinkSeconds * 2f) < Data.CaretBlinkSeconds;
            for (int I = 0; I < Fields.Length; I++)
            {
                TMP_InputField Field = Fields[I];
                bool bVisible = bShown && Field.isFocused && Field.interactable;
                if (Carets[I].enabled != bVisible) Carets[I].enabled = bVisible;
                if (!bVisible) continue;

                TMP_Text Text = Field.textComponent;
                RectTransform Root = (RectTransform)Field.transform;
                float X = 0f;
                TMP_TextInfo Info = Text.textInfo;
                if (Field.text.Length > 0 && Info != null && Info.characterCount > 0)
                {
                    float Right = Info.characterInfo[Info.characterCount - 1].topRight.x;
                    X = Root.InverseTransformPoint(Text.rectTransform.TransformPoint(new Vector3(Right, 0f, 0f))).x + Data.CaretGap;
                }

                Carets[I].rectTransform.anchoredPosition = new Vector2(X, Data.CaretOffsetY);
            }
        }

        private int FocusedIndex()
        {
            for (int I = 0; I < Fields.Length; I++)
            {
                if (Fields[I].isFocused) return I;
            }

            return -1;
        }

        private void AddPrinted(string Name, string Content, TMP_FontAsset Font, float Size, Vector2 Position, Vector2 Box)
        {
            TMP_Text Text = FlowUiParts.Text(Rect, Name, Content, Size, Data.PrintedInk, Font, Box, Position);
            if (Text != null) Texts.Add(new FBurnText { Text = Text, Base = Data.PrintedInk, Hot = Data.PrintedInkHot, Lead = Data.PrintedInkHeatLead });
        }

        private TMP_InputField CreateField(string Name, Vector2 Position, Vector2 Size, int Limit, int Index)
        {
            RectTransform Root = FlowUiParts.Rect(Rect, Name, Size, Position);
            Root.gameObject.SetActive(false);
            // Transparent but kept so the whole blank takes clicks.
            Image Hit = Root.gameObject.AddComponent<Image>();
            Hit.color = Color.clear;

            RectTransform Line = HudWidgets.CreateRect(Root, "Underline", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, Data.UnderlineThickness));
            Underlines[Index] = HudWidgets.AddImage(Line, Data.PrintedInk);
            Lines.Add(new FBurnLine { Line = Underlines[Index] });

            RectTransform Area = HudWidgets.CreateStretchRect(Root, "Text Area");
            // The brush digits stand taller than the blank; the clip area is padded so they are not cut.
            Area.offsetMin = new Vector2(0f, -Size.y * 0.3f);
            Area.offsetMax = new Vector2(0f, Size.y * 0.3f);
            Area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI Text = HudWidgets.AddText(HudWidgets.CreateStretchRect(Area, "Text"), Data.DigitSize, Data.FreshInk, TextAlignmentOptions.Center, 0f);
            TextMeshProUGUI Hint = HudWidgets.AddText(HudWidgets.CreateStretchRect(Area, "Placeholder"), Data.DigitSize, Color.clear, TextAlignmentOptions.Center, 0f);
            if (Data.BrushFont != null)
            {
                Text.font = Data.BrushFont;
                Hint.font = Data.BrushFont;
            }

            TMP_InputField Field = Root.gameObject.AddComponent<TMP_InputField>();
            Field.textViewport = Area;
            Field.textComponent = Text;
            Field.placeholder = Hint;
            Field.characterLimit = Limit;
            Field.lineType = TMP_InputField.LineType.SingleLine;
            Field.pointSize = Data.DigitSize;
            // TMP sizes its caret from the font's ascent-descent, which for the brush font is twice the digit height.
            Field.customCaretColor = true;
            Field.caretColor = Color.clear;
            Field.caretWidth = 1;
            Carets[Index] = HudWidgets.AddImage(FlowUiParts.Rect(Root, "Caret", new Vector2(Data.CaretWidth, Data.CaretHeight), Vector2.zero), Data.FreshInk);
            Carets[Index].enabled = false;
            Field.selectionColor = SelectionColor;
            Field.onFocusSelectAll = false;
            Field.onValidateInput = AcceptDigit;
            Field.onSubmit.AddListener(_ => OnFieldSubmit(Index));
            Field.onValueChanged.AddListener(Value => OnFieldChanged(Index, Value, Limit));
            Root.gameObject.SetActive(true);

            Texts.Add(new FBurnText { Text = Text, Base = Data.FreshInk, Hot = Data.FreshInkHot, Lead = Data.FreshInkHeatLead });
            return Field;
        }

        private static char AcceptDigit(string Text, int Index, char Character)
        {
            return Character >= '0' && Character <= '9' ? Character : '\0';
        }

        private void OnFieldSubmit(int Index)
        {
            if (Index < Fields.Length - 1) Focus((ESoziField)(Index + 2));
            else SubmitRequested?.Invoke();
        }

        private void OnFieldChanged(int Index, string Value, int Limit)
        {
            CaretPhaseStartedAt = Time.unscaledTime;
            if (Value.Length >= Limit && Index < Fields.Length - 1 && Fields[Index].isFocused) Focus((ESoziField)(Index + 2));
        }
    }
}
