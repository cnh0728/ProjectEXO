using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    public sealed partial class GameFlowController
    {
        // Names used to persist across runs; the key is cleared so an old name never comes back (DEC-190).
        private const string PrefLegacyNickname = "Settings.Nickname";
        private const string PrefVolume = "Settings.Volume";
        private const string PrefBrightness = "Settings.Brightness";
        private const string PrefFullscreen = "Settings.Fullscreen";
        private const string PrefResolutionWidth = "Settings.ResolutionWidth";
        private const string PrefResolutionHeight = "Settings.ResolutionHeight";
        private const string PrefWaterTessellation = "Settings.WaterTessellation";
        private const string PrefPushToTalk = "Settings.PushToTalk";

        [Tooltip("설정의 밝기 슬라이더를 화면에 적용하는 컴포넌트 (같은 오브젝트, DA_ScreenBrightness).")]
        [SerializeField] private ScreenBrightness Brightness;

        private Resolution[] Resolutions = System.Array.Empty<Resolution>();
        private bool bInGameSettingsOpen;

        public void OpenSettingsInGame()
        {
            if (StateValue != EGameFlowState.InGame || bInGameSettingsOpen) return;
            View.SetSettingsOpen(true);
            bInGameSettingsOpen = true;
            // 팝업으로 잡아야 Esc가 설정만 닫고(UiKeyRouting: 팝업 우선), 여는 동안 전투 입력이 막힌다.
            LocalUiFocus.SetPopupOpen(true);
        }

        private void CloseSettings()
        {
            View.SetSettingsOpen(false);
            if (!bInGameSettingsOpen) return;
            bInGameSettingsOpen = false;
            LocalUiFocus.SetPopupOpen(false);
        }

        private void TickInGameSettings()
        {
            if (bInGameSettingsOpen && (StateValue != EGameFlowState.InGame || !LocalUiFocus.bPopupOpen || !LocalUiFocus.bMenuOpen)) CloseSettings();
        }

        private void LoadSettings()
        {
            PlayerPrefs.DeleteKey(PrefLegacyNickname);
            View.Nickname.SetTextWithoutNotify(string.Empty);
            View.Volume.SetValueWithoutNotify(PlayerPrefs.GetFloat(PrefVolume, 1f));
            View.Brightness.SetValueWithoutNotify(PlayerPrefs.GetFloat(PrefBrightness, Brightness.DefaultValue));
            View.Fullscreen.SetIsOnWithoutNotify(PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1);
            BuildResolutionOptions(PlayerPrefs.GetInt(PrefResolutionWidth, Screen.width), PlayerPrefs.GetInt(PrefResolutionHeight, Screen.height));
            bool bTessSupported = SystemInfo.supportsTessellationShaders;
            View.WaterTessellation.SetIsOnWithoutNotify(bTessSupported && PlayerPrefs.GetInt(PrefWaterTessellation, 1) == 1);
            View.WaterTessellation.interactable = bTessSupported;
            if (View.PushToTalk != null) View.PushToTalk.SetIsOnWithoutNotify(PlayerPrefs.GetInt(PrefPushToTalk, 0) == 1);
            ApplySettings();
        }

        private void BuildResolutionOptions(int SelectedWidth, int SelectedHeight)
        {
            var Unique = new List<Resolution>();
            var Labels = new List<string>();
            int Selected = -1;
            Resolution[] All = Screen.resolutions;
            bool bAnyWide = Array.Exists(All, R => DisplayRules.IsSixteenByNine(R.width, R.height));
            foreach (Resolution R in All)
            {
                if (bAnyWide && !DisplayRules.IsSixteenByNine(R.width, R.height))
                {
                    continue;
                }

                if (Unique.Exists(U => U.width == R.width && U.height == R.height))
                {
                    continue;
                }

                if (R.width == SelectedWidth && R.height == SelectedHeight)
                {
                    Selected = Unique.Count;
                }

                Unique.Add(R);
                Labels.Add($"{R.width} × {R.height}");
            }

            Resolutions = Unique.ToArray();
            View.Resolution.ClearOptions();
            View.Resolution.AddOptions(Labels);
            View.Resolution.SetValueWithoutNotify(Selected >= 0 ? Selected : Resolutions.Length - 1);
            View.Resolution.interactable = Resolutions.Length > 0;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetFloat(PrefVolume, View.Volume.value);
            PlayerPrefs.SetFloat(PrefBrightness, View.Brightness.value);
            PlayerPrefs.SetInt(PrefFullscreen, View.Fullscreen.isOn ? 1 : 0);
            if (View.WaterTessellation.interactable) PlayerPrefs.SetInt(PrefWaterTessellation, View.WaterTessellation.isOn ? 1 : 0);
            if (View.PushToTalk != null) PlayerPrefs.SetInt(PrefPushToTalk, View.PushToTalk.isOn ? 1 : 0);
            if (TryGetSelectedResolution(out Resolution Res))
            {
                PlayerPrefs.SetInt(PrefResolutionWidth, Res.width);
                PlayerPrefs.SetInt(PrefResolutionHeight, Res.height);
            }

            PlayerPrefs.Save();
            ApplySettings();
        }

        private void ClearNickname()
        {
            View.Nickname.SetTextWithoutNotify(string.Empty);
            LocalPlayerProfile.RequestedNickname = string.Empty;
        }

        private void ApplySettings()
        {
            LocalPlayerProfile.RequestedNickname = View.Nickname.text;
            AudioListener.volume = View.Volume.value;
            Brightness.Apply(View.Brightness.value);
            WaterRippleSystem.TessellationEnabled = View.WaterTessellation.isOn;
            VoiceChatController.bPushToTalk = View.PushToTalk != null && View.PushToTalk.isOn;

            bool bFullscreen = View.Fullscreen.isOn;
            if (TryGetSelectedResolution(out Resolution Res))
            {
                if (Screen.width != Res.width || Screen.height != Res.height || Screen.fullScreen != bFullscreen)
                {
                    Screen.SetResolution(Res.width, Res.height, bFullscreen);
                }
            }
            else if (Screen.fullScreen != bFullscreen)
            {
                Screen.fullScreen = bFullscreen;
            }
        }

        private bool TryGetSelectedResolution(out Resolution Res)
        {
            int Index = View.Resolution.value;
            bool bValid = Index >= 0 && Index < Resolutions.Length;
            Res = bValid ? Resolutions[Index] : default;
            return bValid;
        }
    }
}
