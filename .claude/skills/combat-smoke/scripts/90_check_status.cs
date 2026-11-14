// execute_code action:"execute". 세션·플레이어·적 상태 요약.
var Sb = new System.Text.StringBuilder();
var Nm = Unity.Netcode.NetworkManager.Singleton;
var Gate = ProjectEXO.Networking.NetworkSessionGate.Instance;
var Boot = UnityEngine.Object.FindFirstObjectByType<ProjectEXO.Networking.NetworkSpikeBootstrap>();
Sb.AppendLine("host=" + (Nm != null && Nm.IsHost) + " listening=" + (Nm != null && Nm.IsListening) + " clients=" + (Nm != null ? Nm.ConnectedClients.Count : 0) + " gateStarted=" + (Gate != null && Gate.bIsStarted) + " role=" + (Boot != null ? Boot.AutoRoleLabel : "?"));
if (Nm != null) foreach (var Kv in Nm.ConnectedClients) {
  var Po = Kv.Value.PlayerObject; if (Po == null) { Sb.AppendLine(" client " + Kv.Key + " no player object"); continue; }
  var Np = Po.GetComponent<ProjectEXO.Networking.NetworkPlayer>();
  var Strat = Np.CombatController.ActiveWeapon;
  Sb.AppendLine(" client " + Kv.Key + " element=" + Np.Element + " primary=" + Np.PrimarySkill + " slot=" + Np.EquippedSlot.Value + " strat=" + (Strat != null ? Strat.GetType().Name : "null") + " hp=" + Np.Health.Value + " state=" + Np.CombatController.CurrentState);
}
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
if (Enemy != null) Sb.AppendLine("enemy hp=" + Enemy.Health.Value + " posture=" + Enemy.Posture.Value + " state=" + Enemy.State + " mark=" + Enemy.MarkOwner.Value + " rules=" + (Enemy.HostRules != null));
return Sb.ToString();
