// execute_code action:"execute". Phase B 1인: 표식 새김·쿨타임·만료, 가짜 표식 협동 ×4 → 그로기 → 복구, 발화 틱, 활 회피공격. 로그 키 exo_t7. 45초 뒤 읽기.
// 적은 Normal 상태로 두고 Stagger 로 행동만 막는다 (그로기면 표식이 무시됨).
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
Brain.Stagger(UnityEngine.Time.time, 120f);
var Motor = Player.GetComponent<ProjectEXO.Gameplay.PlayerMotor>();
var Fwd = Enemy.transform.forward; Fwd.y = 0f; Fwd.Normalize();
var Pos = Enemy.transform.position + Fwd * 1.3f; Pos.y = 0.05f; Motor.Teleport(Pos);
Player.transform.rotation = UnityEngine.Quaternion.LookRotation(-Fwd, UnityEngine.Vector3.up);
Player.GetComponent<Unity.Netcode.Components.NetworkTransform>().Teleport(Player.transform.position, Player.transform.rotation, Player.transform.localScale);
Player.enabled = false;
var Cfg = Enemy.Config.Rules;
float ScenarioEnemyHp = 5000f; // [2026-11-04 추가] 시나리오 전용 적 HP (데이터 에셋은 바꾸지 않음)
var Log = new System.Text.StringBuilder();
System.Action<string> L = (S) => { Log.Append(" " + UnityEngine.Time.time.ToString("F2") + ":" + S); UnityEditor.SessionState.SetString("exo_t7", Log.ToString()); };
System.Action<string> Snap = (Tag) => L(Tag + "{eHP=" + Enemy.Health.Value.ToString("F1") + " post=" + Enemy.Posture.Value + " st=" + Enemy.State + " mark=" + Enemy.MarkOwner.Value + " last=" + Enemy.LastMarkOutcome + " cd=" + ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns.GetRemaining(Player.OwnerClientId, UnityEngine.Time.time).ToString("F1") + " ign=" + Enemy.HostEmbers.bIsIgnited + "}");
System.Action<ProjectEXO.Gameplay.FAttackHitEvent> OnHit = (H) => L("{HIT " + H.Skill + " c" + H.ComboIndex + " m=" + H.bMarkCondition + " ch=" + H.ChargePercent + "}");
System.Action<ProjectEXO.Gameplay.EPlayerActionState> OnState = (S) => { if (S == ProjectEXO.Gameplay.EPlayerActionState.DodgeAttack || S == ProjectEXO.Gameplay.EPlayerActionState.Charging) L("[" + S + "]"); };
Combat.AttackHit += OnHit; Combat.StateChanged += OnState;
bool bHeld = false; bool bPress = false; bool bRelease = false; bool bDodge = false; ulong FakeId = 97;
var Plan = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<float, string>>();
System.Action<float, string> P = (T, K) => Plan.Add(new System.Collections.Generic.KeyValuePair<float, string>(T, K));
// [2026-11-04 변경] 적 HP를 넉넉히(ScenarioEnemyHp) 두고 락온으로 적을 바라본 채 진행한다 (6타 = 600 > 기본 300, 연타 중 루트 이동이 빗나가지 않게)
P(0.0f, "heal"); P(0.0f, "lockon"); P(0.0f, "snapA0"); P(0.0f, "click"); P(0.8f, "heal"); P(0.85f, "click"); P(1.6f, "heal"); P(1.7f, "click"); P(2.3f, "snapA1");
P(3.5f, "click"); P(4.3f, "heal"); P(4.35f, "click"); P(5.1f, "heal"); P(5.2f, "click"); P(5.8f, "snapA2");
P(8.6f, "snapA3");
P(9.0f, "fake"); P(9.2f, "pressHold"); P(10.5f, "heal"); P(10.5f, "release"); P(11.3f, "snapB1");
P(12.5f, "fake"); P(12.7f, "pressHold"); P(14.0f, "heal"); P(14.0f, "release"); P(14.8f, "snapB2");
P(16.0f, "fake"); P(16.2f, "pressHold"); P(17.5f, "heal"); P(17.5f, "release"); P(18.3f, "snapB3");
P(19.5f, "fake"); P(19.7f, "pressHold"); P(21.0f, "heal"); P(21.0f, "release"); P(21.8f, "snapB4");
P(23.0f, "heal"); P(23.0f, "click"); P(23.8f, "snapB5");
P(30.0f, "snapB6");
P(31.0f, "bow"); P(31.5f, "pressHold"); P(31.7f, "release"); P(33.0f, "pressHold"); P(33.2f, "release"); P(34.5f, "heal"); P(34.5f, "pressHold"); P(34.7f, "release"); P(35.5f, "snapC1"); P(38.6f, "snapC2");
P(39.5f, "dodge"); P(39.6f, "click"); P(40.8f, "snapD");
float T0 = UnityEngine.Time.time + 0.6f; int Next = 0; float Deadline = T0 + 41.5f;
UnityEditor.EditorApplication.CallbackFunction Cb = null;
Cb = () => {
    if (!UnityEngine.Application.isPlaying || UnityEngine.Time.time > Deadline) {
        UnityEditor.EditorApplication.update -= Cb; Combat.AttackHit -= OnHit; Combat.StateChanged -= OnState; Player.enabled = true; L("done"); return; }
    while (Next < Plan.Count && UnityEngine.Time.time >= T0 + Plan[Next].Key) {
        string K = Plan[Next].Value; Next++;
        if (K == "click") { bPress = true; bRelease = true; }
        else if (K == "pressHold") { bPress = true; bHeld = true; }
        else if (K == "release") { bHeld = false; bRelease = true; }
        else if (K == "dodge") { bDodge = true; }
        else if (K == "heal") { Enemy.Health.Value = ScenarioEnemyHp; }
        else if (K == "lockon") { if (Combat.bCanLockOn) Combat.LockOn.Toggle(Player.transform.position, Player.transform.forward); L("lockon->" + Combat.LockOn.bHasTarget); }
        else if (K == "bow") { L("bow ->" + Equip(1)); }
        else if (K == "fake") {
            var Q = new ProjectEXO.Combat.Core.FQualifiedHit(FakeId, ProjectEXO.Combat.Core.EPlayerSkill.LightAttack, true, false);
            var R = ProjectEXO.Combat.Core.CoopMarkRules.ProcessHit(Enemy.HostRules, ProjectEXO.Networking.NetworkEnemy.SharedMarkCooldowns, ref Q, Cfg, UnityEngine.Time.time);
            L("fake" + FakeId + "->" + R.Outcome + " hasMark=" + Enemy.HostRules.bHasMark); FakeId--; }
        else if (K.StartsWith("snap")) { Snap(K); }
    }
    var In = new ProjectEXO.Gameplay.FCombatInput();
    In.CameraYawDegrees = Player.transform.eulerAngles.y; In.AimDirection = Player.transform.forward;
    In.bAttack = bPress; In.bAttackHeld = bHeld; In.bAttackReleased = bRelease; In.bDodge = bDodge;
    if (bDodge) In.Move = new UnityEngine.Vector2(0f, -1f);
    Combat.Tick(UnityEngine.Time.time, 0.0166f, ref In);
    bPress = false; bRelease = false; bDodge = false;
};
UnityEditor.EditorApplication.update += Cb;
Sb.AppendLine("armed3; hp=" + Player.Health.Value + " dist=" + UnityEngine.Vector3.Distance(Player.transform.position, Enemy.transform.position).ToString("F2") + " brain=" + Brain.State + " stunned=" + Brain.IsStunned(UnityEngine.Time.time + 1f));
return Sb.ToString();
