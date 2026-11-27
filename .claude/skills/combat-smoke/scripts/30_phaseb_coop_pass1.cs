// execute_code action:"execute" (2인 세션, 호스트 메인 에디터). 게스트 적중은 호스트 수신 경로로 직접 넣는다. 로그 키 exo_t8. 27초 뒤 읽기.
// [2026-11-11 변경] 반격 피해 144 → 200.8 (주스킬 +20% → 게스트 명식 반격 배율 1.673, DEC-059)
// 기대: 게스트 반격 200.8·MarkPlaced(mark=1, cdG≈7.5) → 호스트 3타 완성 post 68.75 (cdH 0) → 호스트 3타 표식(mark=0) → 게스트 쿨타임 중 완성 → 게스트 표식(주스킬) → 호스트 활 3발 발화 완성 −37.5
var Sb = new System.Text.StringBuilder();
var Nm = Unity.Netcode.NetworkManager.Singleton;
ProjectEXO.Networking.NetworkPlayer Host = null, Guest = null;
foreach (var Kv in Nm.ConnectedClients) { var Np = Kv.Value.PlayerObject.GetComponent<ProjectEXO.Networking.NetworkPlayer>(); if (Kv.Key == 0) Host = Np; else Guest = Np; }
if (Guest == null) return "guest not connected";
var Enemy = UnityEngine.GameObject.Find("PF_Enemy").GetComponent<ProjectEXO.Networking.NetworkEnemy>(); // [2026-11-14 변경] 씬에 금군(PF_Enemy_Mob01)이 추가돼 훈련 보스를 이름으로 고른다
var Combat = Host.CombatController;
// [2026-11-13 변경] 공유 인벤토리(DEC-023) 이후 슬롯 값만 바꾸면 호스트 보유 검증(ServerValidateEquip)이 기본 슬롯으로 되돌린다.
// 실제 흐름처럼 (호스트) 활을 파티 인벤토리에 넣고 소유자 검증 경로 TryEquipSlot으로 장착한다. 실패하면 로그에 false가 남는다.
System.Func<int, bool> Equip = (Slot) => { var Item = Combat.EquipmentRef.GetSlotItem(Slot); var Inv = ProjectEXO.Networking.PartyInventory.Instance;
    if (Item != null && Inv != null && !Inv.Has(Host.InventorySlot, Item.Id)) Inv.ServerTryAdd(Host.InventorySlot, Item, 1); return Host.TryEquipSlot(Slot); };
var Brain = Enemy.GetComponent<ProjectEXO.Gameplay.EnemyBrain>();
Enemy.RequestResetRpc();
Host.RequestRespawn();
Host.EquippedSlot.Value = 0;
Guest.Health.Value = 100f;
Brain.Stagger(UnityEngine.Time.time, 120f);
var Motor = Host.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Host.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Host.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Host.transform.position, Host.transform.rotation, Host.transform.localScale);
Host.enabled = false;
ulong EnemyId = Enemy.NetworkObjectId; uint GuestInstance = 5000;
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t8", Log.ToString()); };
System.Action<string> Snap = (Tag) => L(Tag + "{eHP=" + Enemy.Health.Value.ToString("F1") + " post=" + Enemy.Posture.Value.ToString("F2") + " st=" + Enemy.State + " mark=" + Enemy.MarkOwner.Value + " last=" + Enemy.LastMarkOutcome + " cdH=" + ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns.GetRemaining(0, UnityEngine.Time.time).ToString("F1") + " cdG=" + ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns.GetRemaining(1, UnityEngine.Time.time).ToString("F1") + " ign=" + Enemy.HostEmbers.bIsIgnited + " lastDmg=" + Enemy.LastDamageApplied.ToString("F1") + "}");
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{HOST HIT " + H.Skill + " c" + H.ComboIndex + " m=" + H.bMarkCondition + "}");
Combat.AttackHit += OnHit;
System.Action GuestCounter = () => {
    var Msg = new ProjectEXO.Networking.FMeleeHitReportMessage();
    Msg.TargetNetworkObjectId = EnemyId; Msg.AttackInstanceId = GuestInstance++; Msg.Skill = (byte)ProjectEXO.Combat.Core.EPlayerSkill.Counter; Msg.ComboIndex = 0; Msg.bMarkCondition = true; Msg.ChargePercent = 0;
    Enemy.ServerApplyMeleeHit(Guest, ref Msg);
    L("GUEST Counter report -> dmg=" + Enemy.LastDamageApplied.ToString("F1") + " out=" + Enemy.LastMarkOutcome);
};
bool bHeld = false; bool bPress = false; bool bRelease = false;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
P(0.0f, "snap0"); P(0.0f, "heal"); P(0.0f, "guest"); P(0.5f, "snap1");
P(1.0f, "click"); P(1.8f, "heal"); P(1.85f, "click"); P(2.6f, "heal"); P(2.7f, "click"); P(3.3f, "snap2");
// 3타 후딜(0.6s)이 끝난 뒤 시작하도록 3.9부터 (이전 3.6은 후딜에 걸려 무시됨)
P(3.9f, "click"); P(4.7f, "heal"); P(4.75f, "click"); P(5.5f, "heal"); P(5.6f, "click"); P(6.2f, "snap3");
P(6.5f, "heal"); P(6.5f, "guest"); P(6.9f, "snap4");
P(9.0f, "heal"); P(9.0f, "guest"); P(9.4f, "snap5");
P(9.6f, "bow"); P(10.0f, "pressHold"); P(10.2f, "release"); P(11.5f, "pressHold"); P(11.7f, "release"); P(13.0f, "heal"); P(13.0f, "pressHold"); P(13.2f, "release"); P(14.3f, "snap6");
P(23.0f, "snap7");
float T0 = UnityEngine.Time.time + 0.6f; int Next = 0; float Deadline = T0 + 24f;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) { UnityEditor.EditorApplication.update -= Cb; Combat.AttackHit -= OnHit; Host.enabled = true; L("done"); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "click") { bPress = true; bRelease = true; }
        else if (K == "pressHold") { bPress = true; bHeld = true; }
        else if (K == "release") { bHeld = false; bRelease = true; }
        else if (K == "heal") { Enemy.Health.Value = 300f; }
        else if (K == "bow") { L("bow ->" + Equip(1)); }
        else if (K == "guest") { GuestCounter(); }
        else if (K.StartsWith("snap")) { Snap(K); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Host.transform.eulerAngles.y; In.AimDirection = Host.transform.forward;
    In.bAttack = bPress; In.bAttackHeld = bHeld; In.bAttackReleased = bRelease;
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bRelease = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed4; hostHP=" + Host.Health.Value + " guestHP=" + Guest.Health.Value + " guestElem=" + Guest.Element + " dist=" + UnityEngine.Vector3.Distance(Host.transform.position, Enemy.transform.position).ToString("F2"));
return Sb.ToString();
