using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed partial class NetworkPlayer
    {
        [Header("오행주머니 (체력 표시, DEC-210)")]
        [SerializeField] private HealthPouch Pouch;

        private void BindHealthPouch()
        {
            if (Pouch != null) Pouch.Bind(transform, HealthRatio);
        }

        public void PlayHealthDemo(float Ratio, float Seconds)
        {
            if (Pouch != null) Pouch.PlayDemo(Ratio, Seconds);
        }
    }
}
