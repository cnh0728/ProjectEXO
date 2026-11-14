// execute_code action:"execute" (2인 세션). 태세를 먼저 68.75 이하로 만든 뒤(1차 패스 후) 실행하거나, 아래 첫 단계가 100→68.75→... 이 되도록 읽는다. 로그 키 exo_t9. 24초 뒤 읽기.
// 기대(1차 패스 뒤 태세 31.25에서 시작): 게스트 표식 → 호스트 3타 완성 → post 0 → Groggy(brain=Groggy); 그로기 중 게스트 보고 IgnoredGroggy(cdG 계속 감소); 종료 후 post=100 Normal;
//       게스트 표식 → 호스트 완성(68.75) → 호스트 표식(cdH≈7.4) → 게스트가 cdG 남은 채 완성(CoopCompleted, −31.25)
var Sb = new System.Text.StringBuilder();
var Nm = Unity.Netcode.NetworkManager.Singleton;
ProjectEXO.Networking.NetworkPlayer Host = null, Guest = null;
foreach (var Kv in Nm.ConnectedClients) { var Np = Kv.Value.PlayerObject.GetComponent<ProjectEXO.Networking.NetworkPlayer>(); if (Kv.Key == 0) Host = Np; else Guest = Np; }
if (Guest == null) return "guest not connected";
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Host.CombatController;
var Brain = Enemy.GetComponent<ProjectEXO.Gameplay.EnemyBrain>();
Host.EquippedSlot.Value = 0;
Host.RequestRespawn(); Guest.Health.Value = 100f;
Brain.Stagger(UnityEngine.Time.time, 120f);
var Motor = Host.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Host.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Host.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Host.transform.position, Host.transform.rotation, Host.transform.localScale);
Host.enabled = false;
ulong EnemyId = Enemy.NetworkObjectId; uint GuestInstance = 6000;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t9", Log.ToString()); };
System.Action<string> Snap = (Tag) => L(Tag + "{post=" + Enemy.Posture.Value.ToString("F2") + " st=" + Enemy.State + " mark=" + Enemy.MarkOwner.Value + " last=" + Enemy.LastMarkOutcome + " cdH=" + ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns.GetRemaining(0, UnityEngine.Time.time).ToString("F1") + " cdG=" + ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns.GetRemaining(1, UnityEngine.Time.time).ToString("F1") + " brain=" + Brain.State + "}");
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{H " + H.Skill + " c" + H.ComboIndex + " m=" + H.bMarkCondition + "}");
Combat.AttackHit += OnHit;
System.Action GuestCounter = () => {
    var Msg = new ProjectEXO.Networking.FMeleeHitReportMessage();
    Msg.TargetNetworkObjectId = EnemyId; Msg.AttackInstanceId = GuestInstance++; Msg.Skill = (byte)ProjectEXO.Combat.Core.EPlayerSkill.Counter; Msg.ComboIndex = 0; Msg.bMarkCondition = true; Msg.ChargePercent = 0;
    Enemy.ServerApplyMeleeHit(Guest, ref Msg);
    L("G-> " + Enemy.LastMarkOutcome + " post=" + Enemy.Posture.Value.ToString("F2") + " st=" + Enemy.State);
};
bool bPress = false; bool bRelease = false;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
P(0.0f, "heal"); P(0.0f, "guest"); P(0.3f, "snapA");
P(1.0f, "click"); P(1.9f, "heal"); P(2.0f, "click"); P(2.9f, "heal"); P(3.0f, "click"); P(3.8f, "snapB");
P(5.0f, "heal"); P(5.0f, "guest"); P(5.3f, "snapC");
P(13.0f, "snapD"); P(13.2f, "heal"); P(13.2f, "guest"); P(13.5f, "snapE");
P(14.0f, "click"); P(14.9f, "heal"); P(15.0f, "click"); P(15.9f, "heal"); P(16.0f, "click"); P(16.8f, "snapF");
P(17.4f, "click"); P(18.3f, "heal"); P(18.4f, "click"); P(19.3f, "heal"); P(19.4f, "click"); P(20.2f, "snapG");
P(20.6f, "heal"); P(20.6f, "guest"); P(20.9f, "snapH");
float T0 = UnityEngine.Time.time + 0.6f; int Next = 0; float Deadline = T0 + 21.5f;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) { UnityEditor.EditorApplication.update -= Cb; Combat.AttackHit -= OnHit; Host.enabled = true; L("done"); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "click") { bPress = true; bRelease = true; }
        else if (K == "heal") { Enemy.Health.Value = 300f; }
        else if (K == "guest") { GuestCounter(); }
        else if (K.StartsWith("snap")) { Snap(K); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Host.transform.eulerAngles.y; In.AimDirection = Host.transform.forward;
    In.bAttack = bPress; In.bAttackReleased = bRelease;
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bRelease = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed5; post=" + Enemy.Posture.Value + " state=" + Enemy.State + " strat=" + Combat.ActiveWeapon.GetType().Name + " hostState=" + Combat.CurrentState);
return Sb.ToString();
