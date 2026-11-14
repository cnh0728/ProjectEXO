// execute_code action:"execute". 검: 연타·유예·공격 중 입력 무시·강공격 충전·락온·회피공격. 로그 키 exo_t5. 11초 뒤 읽기.
// 소유자 NetworkPlayer.Update 를 끄고 Combat.Tick 에 홀드 입력을 직접 준다. 적은 그로기로 멈춘다(규칙 검증 아님).
var Sb = new System.Text.StringBuilder();
// [2026-11-04 변경] MPPM Player 2가 접속해 있으면 첫 NetworkPlayer가 게스트일 수 있어 호스트 자신의 플레이어를 고른다
var Player = Unity.Netcode.NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<ProjectEXO.Networking.NetworkPlayer>();
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Player.CombatController;
Enemy.RequestResetRpc();
Player.RequestRespawn();
var Brain = Enemy.GetComponent<ProjectEXO.Gameplay.EnemyBrain>();
Brain.SetState(ProjectEXO.Combat.Core.EEnemyState.Groggy);
var Motor = Player.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Player.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Player.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Player.transform.position, Player.transform.rotation, Player.transform.localScale);
Player.enabled = false;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t5", Log.ToString()); };
System.Action<ProjectEXO.Gameplay.EPlayerActionState> OnState = (S) => L("[" + S + "|eHP=" + Enemy.Health.Value + "]");
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{HIT " + H.Skill + " c" + H.ComboIndex + " m=" + H.bMarkCondition + " ch=" + H.ChargePercent + "}");
Combat.StateChanged += OnState; Combat.AttackHit += OnHit;
bool bHeld = false; bool bPress = false; bool bRelease = false; bool bDodge = false;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
P(0.00f, "click"); P(0.15f, "click"); P(0.85f, "click"); P(1.70f, "click"); P(3.20f, "click");
P(4.50f, "pressHold"); P(5.30f, "ratio"); P(5.70f, "release");
P(7.00f, "lockon"); P(7.30f, "dodge"); P(7.40f, "click"); P(9.00f, "lockoff");
float T0 = UnityEngine.Time.time + 0.5f; int Next = 0; float Deadline = T0 + 9.5f;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) {
        UnityEditor.EditorApplication.update -= Cb; Combat.StateChanged -= OnState; Combat.AttackHit -= OnHit; Player.enabled = true;
        L("done enemyHP=" + Enemy.Health.Value + " stamina=" + Combat.Stamina.ToString("F0")); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "click") { bPress = true; bRelease = true; L("click@" + Combat.CurrentState); }
        else if (K == "pressHold") { bPress = true; bHeld = true; L("pressHold"); }
        else if (K == "release") { bHeld = false; bRelease = true; L("release ratio=" + Combat.ChargeRatio.ToString("F2")); }
        else if (K == "ratio") { L("ratio=" + Combat.ChargeRatio.ToString("F2") + " state=" + Combat.CurrentState); }
        else if (K == "lockon") { Combat.LockOn.Toggle(Player.transform.position, Player.transform.forward); L("lockon->" + Combat.LockOn.bHasTarget); }
        else if (K == "lockoff") { if (Combat.LockOn.bHasTarget) Combat.LockOn.Toggle(Player.transform.position, Player.transform.forward); L("lockoff->" + Combat.LockOn.bHasTarget); }
        else if (K == "dodge") { bDodge = true; L("dodge"); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Player.transform.eulerAngles.y; In.AimDirection = Player.transform.forward;
    In.bAttack = bPress; In.bAttackHeld = bHeld; In.bAttackReleased = bRelease; In.bDodge = bDodge;
    if (bDodge) In.Move = new UnityEngine.Vector2(0f, -1f);
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bRelease = false; bDodge = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed; hp=" + Player.Health.Value + " state=" + Combat.CurrentState + " dist=" + UnityEngine.Vector3.Distance(Player.transform.position, Enemy.transform.position).ToString("F2") + " brain=" + Brain.State);
return Sb.ToString();
