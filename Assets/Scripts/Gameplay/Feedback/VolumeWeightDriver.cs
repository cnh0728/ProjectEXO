using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class VolumeWeightDriver : MonoBehaviour
    {
        [SerializeField] private Volume Target;

        public Volume Volume => Target;
        public bool bHasProfile => Target != null && Target.sharedProfile != null;

        private void Reset()
        {
            Target = GetComponent<Volume>();
        }

        private void Awake()
        {
            if (Target == null) Target = GetComponent<Volume>();
            SetWeight(0f);
        }

        public void SetWeight(float Weight)
        {
            if (Target == null)
            {
                return;
            }

            float Clamped = Mathf.Clamp01(Weight);
            Target.weight = Clamped;
            bool bWanted = Clamped > 0f;
            if (Target.enabled != bWanted) Target.enabled = bWanted;
        }
    }
}
