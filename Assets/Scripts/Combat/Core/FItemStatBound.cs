using System;

namespace ProjectEXO.Combat.Core
{
    [Serializable]
    public struct FItemStatBound
    {
        public EItemStatField Field;
        public bool bHasMin;
        public float Min;
        public bool bHasMax;
        public float Max;
    }
}
