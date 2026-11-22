using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public struct FVictoryBannerOptions
    {
        public string Text;
        public Color TextColor;
        public float DurationScale;
        public bool bPlaySound;
        public bool bLockInput;
        public bool bSlowMotion;

        public static FVictoryBannerOptions FromData(VictoryBannerData Data)
        {
            return new FVictoryBannerOptions
            {
                Text = Data != null ? Data.Text : string.Empty,
                TextColor = Data != null ? Data.TextColor : Color.white,
                DurationScale = 1f,
                bPlaySound = true,
                bLockInput = Data != null && Data.bLockInput,
                bSlowMotion = Data != null && Data.bSlowMotion,
            };
        }
    }

    public interface IVictoryBannerView
    {
        bool bIsPlaying { get; }
        void Play(VictoryBannerData Data, in FVictoryBannerOptions Options);
        void StopImmediately();
    }

    public static class VictoryBanner
    {
        private static readonly Dictionary<GameObject, IVictoryBannerView> Views = new Dictionary<GameObject, IVictoryBannerView>(2);

        public static bool Play(VictoryBannerData Data)
        {
            return Play(Data, FVictoryBannerOptions.FromData(Data));
        }

        public static bool Play(VictoryBannerData Data, in FVictoryBannerOptions Options)
        {
            if (Data == null || Data.ViewPrefab == null)
            {
                Debug.LogError("[VictoryBanner] 배너 데이터 또는 ViewPrefab이 비어 있다.");
                return false;
            }

            IVictoryBannerView View = GetOrCreateView(Data.ViewPrefab);
            if (View == null)
            {
                Debug.LogError($"[VictoryBanner] {Data.ViewPrefab.name} 루트에 IVictoryBannerView 컴포넌트가 없다.", Data.ViewPrefab);
                return false;
            }

            View.Play(Data, Options);
            return true;
        }

        public static void StopAll()
        {
            foreach (IVictoryBannerView View in Views.Values)
            {
                if (View is Object Unity && Unity != null) View.StopImmediately();
            }
        }

        private static IVictoryBannerView GetOrCreateView(GameObject Prefab)
        {
            if (Views.TryGetValue(Prefab, out IVictoryBannerView Existing) && Existing is Object Alive && Alive != null)
            {
                return Existing;
            }

            GameObject Instance = Object.Instantiate(Prefab);
            Instance.name = Prefab.name;
            Object.DontDestroyOnLoad(Instance);
            IVictoryBannerView View = Instance.GetComponent<IVictoryBannerView>();
            if (View == null)
            {
                Object.Destroy(Instance);
                return null;
            }

            Views[Prefab] = View;
            return View;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Views.Clear();
        }
    }
}
