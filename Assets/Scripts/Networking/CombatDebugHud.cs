using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking
{
    public sealed class CombatDebugHud : MonoBehaviour
    {
        [SerializeField] private float RefreshInterval = 1f;
        [SerializeField] private Key ReviveEnemiesKey = Key.F5;

        private NetworkEnemy[] Enemies = System.Array.Empty<NetworkEnemy>();
        private float NextRefreshTime;
        private GUIStyle BarStyle;

        private void Update()
        {
            if (Time.time >= NextRefreshTime)
            {
                NextRefreshTime = Time.time + RefreshInterval;
                Enemies = FindObjectsByType<NetworkEnemy>(FindObjectsSortMode.None);
            }

            Keyboard CurrentKeyboard = Keyboard.current;
            if ((Application.isEditor || Debug.isDebugBuild) && CurrentKeyboard != null && ReviveEnemiesKey != Key.None
                && CurrentKeyboard[ReviveEnemiesKey].wasPressedThisFrame)
            {
                ReviveAllEnemies();
            }
        }

        private void ReviveAllEnemies()
        {
            Enemies = FindObjectsByType<NetworkEnemy>(FindObjectsSortMode.None);
            for (int I = 0; I < Enemies.Length; I++)
            {
                if (Enemies[I] != null && Enemies[I].IsSpawned)
                {
                    Enemies[I].RequestResetRpc();
                }
            }
        }

        private void OnGUI()
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Manager == null || !Manager.IsListening)
            {
                return;
            }

            if (CinematicScreen.bActive)
            {
                return;
            }

            NetworkObject LocalObject = Manager.SpawnManager != null ? Manager.SpawnManager.GetLocalPlayerObject() : null;
            NetworkPlayer Local = LocalObject != null ? LocalObject.GetComponent<NetworkPlayer>() : null;

            float Width = 300f;
            GUILayout.BeginArea(new Rect(Screen.width - Width - 10f, 10f, Width, 320f), GUI.skin.box);
            GUILayout.Label("전투 (임시 HUD)  LMB 짧게 공격·홀드 충전(검: 강공격 / 활: 당기기) / RMB 가드(올린 직후 패링) / Shift 회피 / T 락온 / Space 점프 / 1·2 무기 / E 줍기 / R 사용 / " + ReviveEnemiesKey + " 적 부활");

            if (Local != null && Local.CombatController != null)
            {
                PlayerCombatController Combat = Local.CombatController;
                FPlayerCombatConfig Cfg = Combat.CombatConfig;
                DrawBar("HP", Local.Health.Value, Cfg.MaxHealth, new Color(0.2f, 0.8f, 0.3f));
                DrawBar("기력", Combat.Stamina, Cfg.MaxStamina, new Color(0.9f, 0.8f, 0.2f));
                string Charge = Combat.CurrentState == EPlayerActionState.Charging
                    ? $"  충전 {Combat.ChargeRatio:P0}" : string.Empty;
                string Lock = Combat.LockOn != null && Combat.LockOn.bHasTarget ? "  락온 ON" : string.Empty;
                string WeaponName = Combat.EquipmentRef != null && Combat.EquipmentRef.Current != null ? Combat.EquipmentRef.Current.Name : "-";
                GUILayout.Label($"무기: {WeaponName}  상태: {Combat.CurrentState}{Charge}{Lock}");
                string Cooldown = Manager.IsServer ? $"  표식 쿨타임 {NetworkEnemy.SharedMarkCooldowns.GetRemaining(Local.OwnerClientId, Time.time):0.0}s" : string.Empty;
                GUILayout.Label($"오행: {Local.Element}  주스킬: {Local.PrimarySkill}{Cooldown}");
                if (Local.TryGetSajuChart(out FSajuChart Chart, out bool bBirthDayPillar))
                {
                    GUILayout.Label($"명식: {Chart}{(bBirthDayPillar ? "  (본명 일주)" : string.Empty)}");
                    GUILayout.Label($"배율  일반 {Local.GetSkillDamageMultiplier(EPlayerSkill.LightAttack):0.00}  강 {Local.GetSkillDamageMultiplier(EPlayerSkill.HeavyAttack):0.00}  원거리 {Local.GetSkillDamageMultiplier(EPlayerSkill.Ranged):0.00}  반격 {Local.GetSkillDamageMultiplier(EPlayerSkill.Counter):0.00}  회피 {Local.GetSkillDamageMultiplier(EPlayerSkill.DodgeAttack):0.00}");
                }
                PartyInventory Inventory = PartyInventory.Instance;
                if (Inventory != null && Inventory.IsSpawned)
                {
                    string Bow = Local.Owns(ItemIds.Bow) ? "보유" : "미보유(월드에서 E로 줍기)";
                    Inventory.TryGetItem(ItemIds.Potion, out ProjectEXO.Combat.Data.ItemData Potion);
                    float Heal = Potion != null ? Potion.HealAmount : 0f;
                    GUILayout.Label($"[개인] 엽전: {Local.GetOwnedCount(ItemIds.Currency)}   회복약: {Local.GetOwnedCount(ItemIds.Potion)}개 (R, +{Heal:0} HP)   활: {Bow}   [I] 인벤토리");
                    GUILayout.Label($"구간 {Inventory.CurrentZoneId}  장착 칸 {Local.AccessoryCount}/{Local.AccessorySlotCount}  처치 {Inventory.ZoneKillCount.Value}  {(Local.InCombat.Value ? "전투 중" : "비전투")}");
                }
                if (Local.NearbyPickup != null)
                {
                    GUILayout.Label($"[E] 줍기: {Local.NearbyPickup.DisplayName}");
                }
                PartyRespawnManager Party = PartyRespawnManager.Instance;
                if (Party != null)
                {
                    FReviveRuleConfig Rules = Party.Config;
                    if (Combat.bIsDead)
                    {
                        if (Party.bIsWipeCountdownRunning)
                        {
                            GUILayout.Label($"전멸 — {Party.WipeCountdownRemaining:0.0}초 뒤 체크포인트 {Party.ActiveCheckpointIndex.Value}에서 재시작");
                        }
                        else
                        {
                            DrawBar($"쓰러짐 — 동료가 {Rules.ReviveRadius:0}m 안에 있으면 부활", Local.ReviveProgress.Value, Rules.ReviveDuration, new Color(0.4f, 0.8f, 1f));
                        }
                    }
                    else
                    {
                        foreach (NetworkClient Client in Manager.ConnectedClients.Values)
                        {
                            NetworkObject Po = Client.PlayerObject;
                            if (Po == null || Po == LocalObject || !Po.TryGetComponent(out NetworkPlayer Other) || !Other.bIsDead) continue;
                            DrawBar($"동료 부활 중 (근처에 머무르세요)", Other.ReviveProgress.Value, Rules.ReviveDuration, new Color(0.4f, 0.8f, 1f));
                        }
                    }
                    GUILayout.Label($"체크포인트: {Party.ActiveCheckpointIndex.Value}");
                    CheckpointSaveService Save = CheckpointSaveService.Instance;
                    if (Save != null)
                    {
                        GUILayout.Label(Save.StatusLine);
                        if (Manager.IsServer && GUILayout.Button("지금 저장 (디버그)"))
                        {
                            Save.ServerSaveSnapshot("디버그 버튼");
                        }
                    }
                }

                if (Combat.bIsDead && GUILayout.Button("부활 (디버그: 체크포인트)"))
                {
                    Local.RequestRespawn();
                }
            }
            else
            {
                GUILayout.Label("플레이어 없음");
            }

            for (int I = 0; I < Enemies.Length; I++)
            {
                NetworkEnemy Enemy = Enemies[I];
                if (Enemy == null || !Enemy.IsSpawned || Enemy.Config == null)
                {
                    continue;
                }

                GUILayout.Space(6f);
                DrawBar($"적 HP ({Enemy.State})", Enemy.Health.Value, Enemy.Config.MaxHealth, new Color(0.9f, 0.3f, 0.3f));
                DrawBar("적 태세", Enemy.Posture.Value, Enemy.Config.MaxPosture, new Color(0.9f, 0.6f, 0.2f));
                string Mark = Enemy.MarkOwner.Value == NetworkEnemy.NoMarkOwner ? "없음" : $"P{Enemy.MarkOwner.Value}";
                string HostInfo = Enemy.HostRules != null
                    ? $"  최근: {Enemy.LastMarkOutcome}" + (Enemy.HostEmbers != null && Enemy.HostEmbers.bIsIgnited ? "  발화 중" : string.Empty)
                    : string.Empty;
                GUILayout.Label($"표식: {Mark}{HostInfo}");
                if (GUILayout.Button("적 리셋 (디버그)"))
                {
                    Enemy.RequestResetRpc();
                }
            }

            GUILayout.EndArea();
        }

        private void DrawBar(string Label, float Value, float Max, Color Fill)
        {
            BarStyle ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 11 };
            Rect Area = GUILayoutUtility.GetRect(280f, 18f);
            GUI.Box(Area, GUIContent.none);
            float Ratio = Max > 0f ? Mathf.Clamp01(Value / Max) : 0f;
            Color Previous = GUI.color;
            GUI.color = Fill;
            GUI.Box(new Rect(Area.x, Area.y, Area.width * Ratio, Area.height), GUIContent.none, BarStyle);
            GUI.color = Previous;
            GUI.Label(Area, $" {Label}: {Value:0}/{Max:0}", BarStyle);
        }
    }
}
