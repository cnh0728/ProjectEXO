using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    public sealed partial class GameFlowController
    {
        private const byte SceneE = 3;

        private IntroMindStage MindStage;
        private bool bMindCutFading;
        private float MindFadeOutAt = -1f;

        private void BeginMindScene(IntroUiData Data, NetworkPlayer Local, float Now)
        {
            DestroyStage();
            // The stand-ins went away with the room; the camera only runs while it has a body to fall back to.
            IntroCamera?.SetFaces(Local.transform, null, null, null);
            SceneNumber = SceneE;
            SceneCuts = Data.Cuts != null ? Data.Cuts.SceneE : null;
            MindFadeOutAt = -1f;
            MindStage = SceneCuts != null && SceneCuts.Length > 0 ? FindFirstObjectByType<IntroMindStage>() : null;
            if (MindStage == null) return;

            MindStage.Begin(Data.Cuts.GutSound, Data.Cuts.GutVolume);
            View.DialogueScreen.Begin();
            View.DialogueScreen.ShowSkipHintOnly();
            bBlackOut = true;
            View.IntroFade?.FadeTo(Data.Cuts.FadeColor, 1f, 0f, Now);
            StartMindCut(Data.Cuts, 0, Now);
        }

        private void StartMindCut(IntroCutData Cuts, int Index, float Now)
        {
            CutIndex = Index;
            CutStartedAt = Now;
            bMindCutFading = false;
            bool bLast = Index == SceneCuts.Length - 1;
            float Tail = bLast ? Cuts.MindFadeOutSeconds : Cuts.MindCutFadeSeconds * 0.5f;
            PlayCutCamera(MindStage.transform, SceneCuts[Index], MindHoldSeconds(Cuts) + Tail, Now);
            View.IntroFade?.FadeTo(Cuts.FadeColor, 0f, Index == 0 ? Cuts.MindFadeInSeconds : Cuts.MindCutFadeSeconds * 0.5f, Now);
        }

        // Cut length before it starts to darken. The first cut's fade-in is part of its length, the others' is added (인트로 기획안 8-1).
        private float MindHoldSeconds(IntroCutData Cuts)
        {
            return SceneCuts[CutIndex].Seconds + (CutIndex == 0 ? 0f : Cuts.MindCutFadeSeconds * 0.5f);
        }

        // Returns true once the screen has been black long enough to start the game.
        private bool TickMindScene(IntroUiData Data, NetworkPlayer Local, float Now)
        {
            if (MindStage == null) return true;
            IntroCutData Cuts = Data.Cuts;
            if (MindFadeOutAt >= 0f) return Now - MindFadeOutAt >= Cuts.MindFadeOutSeconds + Cuts.MindBlackSeconds;

            int Count = CollectIntroSync(Local);
            bool bSkipped = IntroCutRules.IsEveryoneSkipping(IntroSkipBuffer, Count, SceneE);
            TickSkipKey(View.DialogueScreen.ReadInput(), Local, bSkipped);

            float Elapsed = Now - CutStartedAt;
            float Hold = MindHoldSeconds(Cuts);
            bool bLast = CutIndex == SceneCuts.Length - 1;
            if (bLast) MindStage.SetGutVolume(Cuts.GutVolume * Mathf.Lerp(1f, Cuts.GutEndScale, Hold > 0f ? Elapsed / Hold : 1f));
            if (bSkipped || (bLast && Elapsed >= Hold))
            {
                MindFadeOutAt = Now;
                View.DialogueScreen.Hide();
                View.IntroFade?.FadeTo(Cuts.FadeColor, 1f, Cuts.MindFadeOutSeconds, Now);
                MindStage.SetGutVolume(0f);
                MindStage.PlayOneShot(Cuts.BellSound, Cuts.BellVolume);
                return false;
            }

            if (Elapsed < Hold) return false;
            float Half = Cuts.MindCutFadeSeconds * 0.5f;
            if (!bMindCutFading)
            {
                bMindCutFading = true;
                View.IntroFade?.FadeTo(Cuts.FadeColor, 1f, Half, Now);
            }

            if (Elapsed >= Hold + Half) StartMindCut(Cuts, CutIndex + 1, Now);
            return false;
        }

        private void EndMindScene()
        {
            if (MindStage != null) MindStage.End();
            MindStage = null;
        }
    }
}
