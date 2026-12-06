using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FJudgementAssist
    {
        public float LightComboGraceBonus;
        public float ParryWindowScale;
        public float PreciseDodgeWindowScale;

        public static FJudgementAssist None => new FJudgementAssist { ParryWindowScale = 1f, PreciseDodgeWindowScale = 1f };
    }
}
