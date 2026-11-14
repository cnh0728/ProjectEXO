// [2026-11-13 추가] DEC-060 가드 스모크 (1인 호스트, 게이트 시작 후). 로그 키 exo_t12. 10초 뒤 읽기.
// 패링(가드 직후) → 강화 1타 / 가드 막기(기력 소모) / 가드 브레이크(초과분 HP·경직) / 후방 공격·잡기 = 피격.
// 소유자 NetworkPlayer.Update 를 끄고 Combat.Tick 에 입력을 직접 준다. 적 공격은 RememberAttack(리플렉션)로 호스트에 인스턴스를 등록한 뒤
// Hurtbox.NotifyStruck(내부)으로 가짜 궤적 적중을 넣는다 → 소유자 판정 → ReportIncomingAttackRpc → 호스트 HP 계산까지 실제 경로를 탄다.
var Player = Unity.Netcode.NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<ProjectEXO.Networking.NetworkPlayer>();
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Player.CombatController;
Enemy.RequestResetRpc();
var Brain = Enemy.GetComponent<ProjectEXO.Gameplay.EnemyBrain>();
Brain.Stagger(UnityEngine.Time.time, 120f);
var Motor = Player.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Player.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Player.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Player.transform.position, Player.transform.rotation, Player.transform.localScale);
Player.enabled = false;
var Hurt = Player.GetComponentInChildren<ProjectEXO.Gameplay.Hurtbox>();
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var Notify = typeof(ProjectEXO.Gameplay.Hurtbox).GetMethod("NotifyStruck", BF);
var Remember = typeof(ProjectEXO.Networking.NetworkEnemy).GetMethod("RememberAttack", BF);
var SetStamina = typeof(ProjectEXO.Gameplay.PlayerCombatController).GetProperty("Stamina").GetSetMethod(true);
var EnemyCfg = Enemy.Config;
var Behind = new UnityEngine.GameObject("SmokeBehindAttacker").transform;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t12", Log.ToString()); };
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{HIT id=" + H.AttackInstanceId + " skill=" + H.Skill + " emp=" + H.bEmpowered + "}");
System.Action<ProjectEXO.Gameplay.FIncomingAttackJudgement> OnJudged = (J) => L("{JUDGE " + J.Result + " gst=" + J.GuardStamina.ToString("F0") + "}");
Combat.AttackHit += OnHit; Combat.IncomingAttackJudged += OnJudged;
System.Action<string> Snap = (Tag) => L("<" + Tag + " state=" + Combat.CurrentState + " st=" + Combat.Stamina.ToString("F1") + " pHP=" + Player.Health.Value.ToString("F1") + " emp=" + Combat.bHasParryEmpower + " eHP=" + Enemy.Health.Value.ToString("F1") + " lastDmg=" + Enemy.LastDamageApplied.ToString("F1") + " mark=" + Enemy.LastMarkOutcome + ">");
uint FakeId = 9500;
System.Action<int, bool> Strike = (AttackIndex, bFromBehind) => {
    var Def = EnemyCfg.GetAttack(AttackIndex);
    uint Id = ++FakeId;
    Remember.Invoke(Enemy, new object[] { Id, AttackIndex });
    UnityEngine.Transform Root = Enemy.transform;
    if (bFromBehind) { Behind.position = Player.transform.position - Player.transform.forward * 1.5f; Root = Behind; }
    var Hit = new ProjectEXO.Gameplay.FTraceHit(Id, ProjectEXO.Combat.Core.ECombatTeam.Enemy, Root, Hurt, Player.transform.position + UnityEngine.Vector3.up, Def.bParryable, 0f, Def.Damage, Def.bGuardable, Def.StaminaDamage); // [2026-11-14 변경] DEC-064: FTraceHit에 가드 가능·기력 피해 추가
    Notify.Invoke(Hurt, new object[] { Hit });
    L("strike#" + Id + " " + Def.Name + " dmg=" + Def.Damage + " parryable=" + Def.bParryable + (bFromBehind ? " BEHIND" : "") + " -> " + Combat.CurrentState);
};
bool bPress = false, bGuardPress = false, bHold = false;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
// A 패링 → 가드 막기 → 해제
P(0.00f, "full"); P(0.05f, "guard"); P(0.12f, "slash"); P(0.20f, "snapParry");
P(0.60f, "slash"); P(0.65f, "snapGuarded"); P(1.00f, "release"); P(1.10f, "snapReleased");
// B 강화 1타
P(1.40f, "click"); P(2.30f, "snapEmpHit");
// C 가드 브레이크: 기력 10, Slash 20 → 5만 막고 15 HP, 경직 max(0.8, 0.75)
P(3.00f, "full"); P(3.05f, "guard"); P(3.40f, "stamina10"); P(3.45f, "slash"); P(3.55f, "snapBreak"); P(4.20f, "snapBreakStill"); P(4.40f, "release"); P(4.50f, "snapBreakEnd");
// D 후방 공격 = 피격
P(5.00f, "full"); P(5.05f, "guard"); P(5.40f, "behind"); P(5.50f, "snapBehind"); P(5.60f, "release");
// E 잡기(패링 불가) = 가드 불가
P(6.50f, "full"); P(6.55f, "guard"); P(6.65f, "grab"); P(6.75f, "snapGrab"); P(6.80f, "release");
P(8.00f, "snapEnd");
float T0 = UnityEngine.Time.time + 0.5f; int Next = 0; float Deadline = T0 + 8.5f; int LastFrame = -1;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (UnityEngine.Time.frameCount == LastFrame) return; LastFrame = UnityEngine.Time.frameCount;
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) {
        UnityEditor.EditorApplication.update -= Cb; Combat.AttackHit -= OnHit; Combat.IncomingAttackJudged -= OnJudged; Player.enabled = true;
        if (Behind != null) UnityEngine.Object.Destroy(Behind.gameObject); L("done"); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "full") { SetStamina.Invoke(Combat, new object[] { 100f }); }
        else if (K == "guard") { bGuardPress = true; bHold = true; L("guard"); }
        else if (K == "release") { bHold = false; L("release"); }
        else if (K == "click") { bPress = true; L("click@" + Combat.CurrentState); }
        else if (K == "stamina10") { SetStamina.Invoke(Combat, new object[] { 10f }); L("stamina=10"); }
        else if (K == "slash") { Strike(0, false); }
        else if (K == "behind") { Strike(0, true); }
        else if (K == "grab") { Strike(1, false); }
        else if (K.StartsWith("snap")) { Snap(K); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Player.transform.eulerAngles.y; In.AimDirection = Player.transform.forward;
    In.bAttack = bPress; In.bAttackReleased = bPress; In.bParry = bGuardPress; In.bGuardHeld = bHold;
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bGuardPress = false;
};
UnityEditor.EditorApplication.update += Cb;
return "armed; hp=" + Player.Health.Value + " st=" + Combat.Stamina + " state=" + Combat.CurrentState + " dist=" + UnityEngine.Vector3.Distance(Player.transform.position, Enemy.transform.position).ToString("F2")
    + " slash=" + EnemyCfg.GetAttack(0).Name + "/" + EnemyCfg.GetAttack(0).Damage + "/" + EnemyCfg.GetAttack(0).bParryable + " grab=" + EnemyCfg.GetAttack(1).Name + "/" + EnemyCfg.GetAttack(1).Damage + "/" + EnemyCfg.GetAttack(1).bParryable
    + " remember=" + (Remember != null) + " notify=" + (Notify != null);
