// execute_code action:"execute" (1인 호스트, 게이트 시작 후). 연출 큐 5종(점프·적중·패링 성공·정밀 회피·물약) 검증. 로그 키 exo_t11. 10초 뒤 읽기.
// 소유자 NetworkPlayer.Update 를 끄고 Combat.Tick 에 입력을 직접 준다. 적 공격은 Hurtbox.NotifyStruck(내부)으로 가짜 궤적 적중을 넣는다.
var Sb = new System.Text.StringBuilder();
var Player = UnityEngine.Object.FindFirstObjectByType<ProjectEXO.Networking.NetworkPlayer>();
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Player.CombatController;
var Feedback = Player.GetComponent<ProjectEXO.Gameplay.PlayerFeedbackPlayer>();
if (Feedback == null) return "no PlayerFeedbackPlayer on player";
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
var Notify = typeof(ProjectEXO.Gameplay.Hurtbox).GetMethod("NotifyStruck", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
// [2026-11-04 변경] 공유 인벤토리 도입(DESIGN-GAMEPLAY-INV-001): 물약 사용 RPC는 UseItemRpc(ushort ItemId), 개수는 PartyInventory가 가진다
var UseItem = typeof(ProjectEXO.Networking.NetworkPlayer).GetMethod("UseItemRpc", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var Inv = ProjectEXO.Networking.PartyInventory.Instance;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t11", Log.ToString()); };
System.Action<ProjectEXO.Combat.Core.EFeedbackCue, UnityEngine.Vector3> OnCue = (C, Pz) => L("{CUE " + C + " @" + Pz.ToString("F1") + "}");
Feedback.CueTriggered += OnCue;
System.Action<string> Snap = (Tag) => {
    var Voices = new System.Text.StringBuilder(); int Playing = 0;
    foreach (var A in Player.GetComponentsInChildren<UnityEngine.AudioSource>()) { if (A.isPlaying) { Playing++; Voices.Append(A.clip != null ? A.clip.name : "?").Append(","); } }
    var Root = UnityEngine.GameObject.Find(Player.name + "_FX"); int FxActive = 0; var FxNames = new System.Text.StringBuilder();
    if (Root != null) foreach (UnityEngine.Transform T in Root.transform) if (T.gameObject.activeSelf) { FxActive++; FxNames.Append(T.name).Append(","); }
    foreach (UnityEngine.Transform T in Player.transform) if (T.name.StartsWith("PF_FX_") && T.gameObject.activeSelf) { FxActive++; FxNames.Append(T.name).Append("(attached),"); }
    L("<" + Tag + " voices=" + Playing + "[" + Voices + "] fx=" + FxActive + "[" + FxNames + "] state=" + Combat.CurrentState + " eHP=" + Enemy.Health.Value + " pHP=" + Player.Health.Value + " potions=" + Inv.GetCount(ProjectEXO.Combat.Core.ItemIds.Potion) + ">");
};
bool bJump = false, bPress = false, bRelease = false, bParry = false, bDodge = false; uint FakeId = 9000;
System.Action<bool> Strike = (bParryable) => {
    var Hit = new ProjectEXO.Gameplay.FTraceHit(++FakeId, ProjectEXO.Combat.Core.ECombatTeam.Enemy, Enemy.transform, Hurt, Player.transform.position + UnityEngine.Vector3.up, bParryable, 0f, 20f, bParryable, 0f); // [2026-11-14 변경] DEC-064: 가드 가능·기력 피해 인자 // [2026-11-13 변경] FTraceHit 넉백·피해 인자 (DEC-051·060)
    Notify.Invoke(Hurt, new object[] { Hit });
    L("strike#" + FakeId + " during " + Combat.CurrentState);
};
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
P(0.00f, "jump"); P(0.25f, "snapJump");
P(1.60f, "click"); P(2.10f, "snapHit");
P(3.20f, "parry"); P(3.28f, "strikeP"); P(3.45f, "snapParry");
P(5.00f, "dodge"); P(5.12f, "strikeD"); P(5.30f, "snapDodge");
P(6.80f, "potion"); P(7.05f, "snapItem");
P(8.00f, "snapEnd");
float T0 = UnityEngine.Time.time + 0.5f; int Next = 0; float Deadline = T0 + 8.5f;
int LastFrame = -1;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (UnityEngine.Time.frameCount == LastFrame) return; LastFrame = UnityEngine.Time.frameCount; // EditorApplication.update는 프레임당 여러 번 불린다: 한 프레임에 한 번만 Tick (안 하면 회피 이동이 수십 m로 과장됨)
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) {
        UnityEditor.EditorApplication.update -= Cb; Feedback.CueTriggered -= OnCue; Player.enabled = true; L("done"); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "jump") { bJump = true; L("jump grounded=" + Motor.bIsGrounded); }
        else if (K == "click") { bPress = true; bRelease = true; L("click@" + Combat.CurrentState); }
        else if (K == "parry") { bParry = true; L("parry"); }
        else if (K == "dodge") { bDodge = true; L("dodge"); }
        else if (K == "strikeP") { Strike(true); }
        else if (K == "strikeD") { Strike(true); }
        else if (K == "potion") { Inv.ServerRefillConsumables(new ProjectEXO.Combat.Core.FReviveRuleConfig()); Player.ServerApplyDamage(40f); UseItem.Invoke(Player, new object[] { (ushort)ProjectEXO.Combat.Core.ItemIds.Potion }); L("potion used"); }
        else if (K.StartsWith("snap")) { Snap(K); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Player.transform.eulerAngles.y; In.AimDirection = Player.transform.forward;
    In.bJump = bJump; In.bAttack = bPress; In.bAttackHeld = false; In.bAttackReleased = bRelease; In.bParry = bParry; In.bDodge = bDodge;
    if (bDodge) In.Move = new UnityEngine.Vector2(0f, -1f);
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bJump = false; bPress = false; bRelease = false; bParry = false; bDodge = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed; hp=" + Player.Health.Value + " state=" + Combat.CurrentState + " dist=" + UnityEngine.Vector3.Distance(Player.transform.position, Enemy.transform.position).ToString("F2") + " brain=" + Brain.State + " hurt=" + (Hurt != null) + " notify=" + (Notify != null) + " useItem=" + (UseItem != null) + " data=" + Feedback.bHasData);
return Sb.ToString();
