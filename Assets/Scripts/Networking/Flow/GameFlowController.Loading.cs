using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Flow
{
    public sealed partial class GameFlowController
    {
        private float LoadingShownAt;
        private float LevelReadyAt = -1f;
        private AsyncOperation LevelLoadOp;
        private bool bServerSpawnPending;

        public void ShowLoading()
        {
            LoadingShownAt = Time.unscaledTime;
            LevelReadyAt = -1f;
            LevelLoadOp = null;
            View.SetLoading(true, LoadingTips != null ? LoadingTips.PickRandom() : string.Empty);
        }

        public void HideLoading()
        {
            View.SetLoading(false, null);
            LevelLoadOp = null;
        }

        // CombatHud asks this every frame during a wipe restart; false means no flow screen, keep the black cover.
        public bool SetRestartCover(float Alpha) => View != null && View.SetRestartCover(Alpha);

        private void RequestServerSpawn()
        {
            bServerSpawnPending = true;
            TickServerSpawn();
        }

        // The art scene holding the floor loads after NGO reports the level loaded; spawning earlier drops players through the world.
        private void TickServerSpawn()
        {
            if (!bServerSpawnPending) return;
            if (Manager == null || !Manager.IsServer)
            {
                bServerSpawnPending = false;
                return;
            }

            if (!LevelSceneLoader.bAllReady) return;
            bServerSpawnPending = false;
            ServerSpawnMissingPlayers();
        }

        private void TickLoading()
        {
            TickServerSpawn();
            if (StateValue != EGameFlowState.Loading)
            {
                return;
            }

            float Now = Time.unscaledTime;
            StartFlowUiData D = View.StartFlow;
            bool bLevelReady = bLevelLoadCompleted && (LevelLoader == null || LevelLoader.bIsReady) && LevelSceneLoader.bAllReady;
            bool bSpawned = IsLocalPlayerSpawned();
            if (D != null)
            {
                // AsyncOperation.progress stops at 0.9 until the scene activates, so 0.9 counts as fully loaded.
                float Level = bLevelLoadCompleted ? 1f : (LevelLoadOp != null ? LevelLoadOp.progress / 0.9f : 0f);
                float Art = bLevelLoadCompleted ? LevelSceneLoader.AllProgress : 0f;
                View.SetLoadingProgress(LoadingProgressRules.Combine(Level, Art, bSpawned, D.LevelWeight, D.ArtWeight, D.SpawnWeight));
            }

            if (!bLevelReady)
            {
                return;
            }

            if (LevelReadyAt < 0f)
            {
                // 씬 마무리(1초 이상)가 이 프레임 안에서 끝나 Now가 그만큼 옛 시각이다. 바로 시작하면 인트로 첫 컷이 그만큼 잘린다
                LevelReadyAt = Now;
                return;
            }

            float MinSeconds = D != null ? D.MinLoadingSeconds : MinLoadingSeconds;
            bool bSpawnDone = D == null || PlayerPrefab == null || bSpawned || Now - LevelReadyAt >= D.SpawnWaitSeconds;
            if (Now - LoadingShownAt >= MinSeconds && bSpawnDone)
            {
                HideLoading();
                EnterGameAfterLoading();
            }
        }

        private bool IsLocalPlayerSpawned()
        {
            return Manager != null && Manager.LocalClient != null && Manager.LocalClient.PlayerObject != null;
        }
    }
}
