using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectEXO.Gameplay
{
    // Gamma, not exposure: every zone volume overrides exposure, so a higher-priority exposure would flatten their mood.
    [DisallowMultipleComponent]
    public sealed class ScreenBrightness : MonoBehaviour
    {
        [SerializeField] private ScreenBrightnessData Data;

        private VolumeProfile Profile;
        private LiftGammaGain Grade;

        public float DefaultValue => Data != null ? Data.DefaultValue : 0f;

        public void Apply(float Value)
        {
            if (Data == null)
            {
                Debug.LogError($"{name}: ScreenBrightnessData(DA_ScreenBrightness)가 비어 있습니다.", this);
                return;
            }

            if (Grade == null)
            {
                Profile = ScriptableObject.CreateInstance<VolumeProfile>();
                Grade = Profile.Add<LiftGammaGain>();
                Volume Target = gameObject.AddComponent<Volume>();
                Target.isGlobal = true;
                Target.priority = Data.VolumePriority;
                Target.sharedProfile = Profile;
            }

            Grade.gamma.Override(new Vector4(1f, 1f, 1f, Data.ResolveGamma(Value)));
        }

        private void OnDestroy()
        {
            if (Profile != null) Destroy(Profile);
        }
    }
}
