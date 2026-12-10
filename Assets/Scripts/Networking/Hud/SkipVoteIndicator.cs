using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // Boss cutscene skip hint, drawn exactly like the intro dialogue's (SkipHintWidget, DEC-194).
    public sealed class SkipVoteIndicator
    {
        private const int StateHidden = 0;
        private const int StateSkip = 1;
        private const int StateWaiting = 2;

        private readonly Canvas LayerCanvas;
        private readonly SkipHintWidget Hint;
        private bool bLocalPressed;
        private int AppliedState = -1;

        public bool bIsValid => LayerCanvas != null;

        public SkipVoteIndicator(Transform Parent, Vector2 ReferenceResolution, int SortingOrder, IntroUiData Source, UiCommonData Common, TMP_FontAsset Font)
        {
            LayerCanvas = HudWidgets.CreateOverlayCanvas(Parent, "SkipVoteCanvas", ReferenceResolution, SortingOrder);
            LayerCanvas.enabled = false;
            if (Source != null)
            {
                Hint = new SkipHintWidget((RectTransform)LayerCanvas.transform, Source, Common, Font);
            }

            GameplayInputLock.SkipPressed += OnSkipPressed;
        }

        public void Dispose()
        {
            GameplayInputLock.SkipPressed -= OnSkipPressed;
        }

        public void Tick()
        {
            if (!CinematicScreen.bActive)
            {
                bLocalPressed = false;
            }

            // The host only counts votes for skippable cutscenes, so a count to reach is what makes the hint appear.
            bool bVoting = CinematicScreen.bActive && CinematicScreen.SkipNeeded > 0;
            bool bVisible = Hint != null && (bVoting || (CinematicScreen.bActive && CinematicScreen.bLocalSkip));
            // A press the host refused (too early) leaves no vote, so the hint goes back to asking.
            bool bWaiting = bVoting && bLocalPressed && CinematicScreen.SkipVotes > 0 && CinematicScreen.SkipVotes < CinematicScreen.SkipNeeded;
            int State = !bVisible ? StateHidden : bWaiting ? StateWaiting : StateSkip;
            if (State == AppliedState)
            {
                return;
            }

            AppliedState = State;
            LayerCanvas.enabled = bVisible;
            if (bVisible)
            {
                Hint.Show(bWaiting);
            }
        }

        private void OnSkipPressed()
        {
            if (CinematicScreen.bActive)
            {
                bLocalPressed = true;
            }
        }
    }
}
