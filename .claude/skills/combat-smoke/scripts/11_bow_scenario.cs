// execute_code action:"execute". 검 락온·완충 강공격 피해 → 활 교체(락온 해제) → 당김·발사·적중 → 검 복귀. 로그 키 exo_t6. 11초 뒤 읽기.
var Sb = new System.Text.StringBuilder();
// [2026-11-04 변경] MPPM Player 2가 접속해 있으면 첫 NetworkPlayer가 게스트일 수 있어 호스트 자신의 플레이어를 고른다
var Player = Unity.Netcode.NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<ProjectEXO.Networking.NetworkPlayer>();
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Player.CombatController;
// [2026-11-13 변경] 공유 인벤토리(DEC-023) 이후 슬롯 값만 바꾸면 호스트 보유 검증(ServerValidateEquip)이 기본 슬롯으로 되돌린다.
// 실제 흐름처럼 (호스트) 활을 파티 인벤토리에 넣고 소유자 검증 경로 TryEquipSlot으로 장착한다. 실패하면 로그에 false가 남는다.
System.Func<int, bool> Equip = (Slot) => { var Item = Combat.EquipmentRef.GetSlotItem(Slot); var Inv = ProjectEXO.Networking.PartyInventory.Instance;
    if (Item != null && Inv != null && !Inv.Has(Player.InventorySlot, Item.Id)) Inv.ServerTryAdd(Player.InventorySlot, Item, 1); return Player.TryEquipSlot(Slot); };
var Brain = Enemy.GetComponent<ProjectEXO.Gameplay.EnemyBrain>();
Enemy.RequestResetRpc();
Player.RequestRespawn();
Player.EquippedSlot.Value = 0;
var Motor = Player.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Player.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Player.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Player.transform.position, Player.transform.rotation, Player.transform.localScale);
Player.enabled = false;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t6", Log.ToString()); };
System.Action<ProjectEXO.Gameplay.EPlayerActionState> OnState = (S) => L("[" + S + "|eHP=" + Enemy.Health.Value + "]");
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{HIT " + H.Skill + " c" + H.ComboIndex + " m=" + H.bMarkCondition + " ch=" + H.ChargePercent + "}");
System.Action<ProjectEXO.Gameplay.FProjectileLaunch> OnFire = (F) => L("{FIRE v=" + F.Velocity.magnitude.ToString("F1") + "}");
Combat.StateChanged += OnState; Combat.AttackHit += OnHit; Combat.ProjectileFired += OnFire;
bool bHeld = false; bool bPress = false; bool bRelease = false; bool bDodge = false;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
P(0.00f, "groggy"); P(0.20f, "lockon"); P(0.50f, "pressHold"); P(1.80f, "release");
P(3.20f, "bow"); P(3.40f, "status"); P(3.60f, "pressHold"); P(3.90f, "ratio"); P(4.10f, "release");
P(5.50f, "dodge"); P(5.60f, "click"); P(6.60f, "status");
P(7.00f, "sword"); P(7.30f, "status"); P(7.40f, "lockon"); P(8.20f, "lockoff");
float T0 = UnityEngine.Time.time + 0.6f; int Next = 0; float Deadline = T0 + 8.8f;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) {
        UnityEditor.EditorApplication.update -= Cb; Combat.StateChanged -= OnState; Combat.AttackHit -= OnHit; Combat.ProjectileFired -= OnFire; Player.enabled = true;
        L("done enemyHP=" + Enemy.Health.Value + " stamina=" + Combat.Stamina.ToString("F0") + " slot=" + Combat.EquipmentRef.CurrentSlot); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "groggy") { Brain.SetState(ProjectEXO.Combat.Core.EEnemyState.Groggy); L("groggy eHP=" + Enemy.Health.Value); }
        else if (K == "click") { bPress = true; bRelease = true; L("click@" + Combat.CurrentState); }
        else if (K == "pressHold") { bPress = true; bHeld = true; L("pressHold@" + Combat.WeaponType); }
        else if (K == "release") { bHeld = false; bRelease = true; L("release ratio=" + Combat.ChargeRatio.ToString("F2")); }
        else if (K == "ratio") { L("ratio=" + Combat.ChargeRatio.ToString("F2") + " state=" + Combat.CurrentState); }
        else if (K == "lockon") { if (Combat.bCanLockOn) Combat.LockOn.Toggle(Player.transform.position, Player.transform.forward); L("lockon canLock=" + Combat.bCanLockOn + " ->" + Combat.LockOn.bHasTarget); }
        else if (K == "lockoff") { if (Combat.LockOn.bHasTarget) Combat.LockOn.Toggle(Player.transform.position, Player.transform.forward); L("lockoff->" + Combat.LockOn.bHasTarget); }
        else if (K == "dodge") { bDodge = true; L("dodge"); }
        else if (K == "bow") { L("equip bow ->" + Equip(1)); }
        else if (K == "sword") { L("equip sword ->" + Equip(0)); }
        else if (K == "status") { L("status strat=" + (Combat.ActiveWeapon != null ? Combat.ActiveWeapon.GetType().Name : "null") + " canLock=" + Combat.bCanLockOn + " lock=" + Combat.LockOn.bHasTarget + " state=" + Combat.CurrentState); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Player.transform.eulerAngles.y; In.AimDirection = Player.transform.forward;
    In.bAttack = bPress; In.bAttackHeld = bHeld; In.bAttackReleased = bRelease; In.bDodge = bDodge;
    if (bDodge) In.Move = new UnityEngine.Vector2(0f, -1f);
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bRelease = false; bDodge = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed2; hp=" + Player.Health.Value + " state=" + Combat.CurrentState + " dist=" + UnityEngine.Vector3.Distance(Player.transform.position, Enemy.transform.position).ToString("F2"));
return Sb.ToString();
