using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed partial class BossPhaseCutSustain
    {
        private readonly List<Renderer> PlayerRenderers = new List<Renderer>(64);
        private readonly List<Renderer> HiddenRenderers = new List<Renderer>(64);
        private readonly List<Renderer> RendererScratch = new List<Renderer>(32);
        private bool bPlayersHidden;

        public bool bArePlayersHidden => bPlayersHidden;

        private void CollectPlayerRenderers()
        {
            PlayerRenderers.Clear();
            for (int I = 0; I < Players.Count; I++)
            {
                if (Players[I] == null) continue;
                Players[I].GetComponentsInChildren(true, RendererScratch);
                PlayerRenderers.AddRange(RendererScratch);
            }

            RendererScratch.Clear();
        }

        private void SetPlayersHidden(bool bHide)
        {
            if (bPlayersHidden == bHide) return;
            bPlayersHidden = bHide;
            if (bHide)
            {
                HiddenRenderers.Clear();
                for (int I = 0; I < PlayerRenderers.Count; I++)
                {
                    Renderer Target = PlayerRenderers[I];
                    // 이미 다른 기능이 꺼 둔 렌더러는 되돌릴 때 켜지 않도록 건드리지 않는다
                    if (Target == null || Target.forceRenderingOff) continue;
                    Target.forceRenderingOff = true;
                    HiddenRenderers.Add(Target);
                }

                return;
            }

            for (int I = 0; I < HiddenRenderers.Count; I++)
            {
                if (HiddenRenderers[I] != null) HiddenRenderers[I].forceRenderingOff = false;
            }

            HiddenRenderers.Clear();
        }
    }
}
