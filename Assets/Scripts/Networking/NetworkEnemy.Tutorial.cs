using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // Host-only tutorial mob mode (DEC-145, 기획 3-4): fixed per-step behaviour, no detection, no damage to players, HP floor.
    public sealed partial class NetworkEnemy
    {
        public const int NoForcedDrop = -1;

        [Tooltip("튜토리얼 전용 금군: 담당 플레이어가 없으면 숨고, 튜토리얼이 끝나면(처치·건너뛰기·G02) 다시 나오지 않는다.")]
        [SerializeField] private bool bTutorialOnly;

        private bool bTutorialActive;
        private bool bTutorialHidden;
        private bool bTutorialSpent;
        private FTutorialMobCue TutorialCue;
        private Transform TutorialPlayer;
        private Vector3 TutorialCoverPosition;
        private TutorialQuestData TutorialData;
        private float TutorialNextAttackTime;
        private bool bTutorialHasHold;
        private Vector3 TutorialHoldPoint;
        private bool bTutorialLured;

        public bool bServerTutorialActive => bTutorialActive;
        public EEnemyAttackPhase AttackPhase => Playback.Phase;
        public int ServerForcedDropCount { get; private set; } = NoForcedDrop;

        private float TutorialDamageScale => bTutorialActive && TutorialData != null ? TutorialData.MobDamageScale : 1f;
        private bool bTutorialGone => bTutorialOnly && (bTutorialSpent || bTutorialHidden);

        public void ServerSetTutorial(FTutorialMobCue Cue, Transform Player, Vector3 CoverPosition, TutorialQuestData Data)
        {
            if (!IsServer || bTutorialSpent || Cue == null || Player == null || Data == null || !Config.bUsesMobRules)
            {
                return;
            }

            if (bTutorialHidden)
            {
                bTutorialHidden = false;
                ServerResetState();
            }

            if (State == EEnemyState.Dead)
            {
                return;
            }

            if (Cue.Action == ETutorialMobAction.Release)
            {
                ServerReleaseTutorial(true);
                return;
            }

            if (!bTutorialActive || Cue.Action != TutorialCue.Action || Cue.AttackIndex != TutorialCue.AttackIndex)
            {
                bTutorialHasHold = false;
                if (Cue.Action == ETutorialMobAction.Hold) bTutorialLured = false;
                TutorialNextAttackTime = Time.time + Cue.Interval * 0.5f;
                TutorialStuckSince = Time.time;
                TutorialCueSince = Time.time;
            }

            bTutorialActive = true;
            TutorialCue = Cue;
            TutorialPlayer = Player;
            TutorialCoverPosition = CoverPosition;
            TutorialData = Data;
        }

        // bForGood: the owner finished or skipped the tutorial, so this mob never goes back to tutorial mode.
        public void ServerReleaseTutorial(bool bForGood)
        {
            if (!IsServer)
            {
                return;
            }

            bTutorialSpent |= bForGood;
            if (bTutorialOnly)
            {
                ServerHideTutorialMob();
                return;
            }

            if (!bTutorialActive)
            {
                return;
            }

            bTutorialActive = false;
            TutorialPlayer = null;
            Brain.Scripted = default;
            if (State != EEnemyState.Dead)
            {
                Brain.SetState(EEnemyState.Normal);
            }
        }

        // Parked as a hidden corpse so hurtbox, lock-on and AI are already off through the death path.
        // shortcut: renderers are hidden by RPC, so a client joining after this sees the mob, fix if late join becomes possible.
        private void ServerHideTutorialMob()
        {
            if (bTutorialHidden)
            {
                return;
            }

            bTutorialHidden = true;
            bTutorialActive = false;
            TutorialPlayer = null;
            Brain.Scripted = default;
            if (State == EEnemyState.Dead)
            {
                return;
            }

            Playback.Cancel();
            StateValue.Value = (byte)EEnemyState.Dead;
            Brain.SetState(EEnemyState.Dead);
            bCorpseHidden = true;
            SetCorpseVisibleRpc(false);
        }

        private Transform ServerTickTutorialMob(float Now)
        {
            if (TutorialPlayer == null)
            {
                ServerReleaseTutorial(false);
                return null;
            }

            Brain.bMobTargetDetected = false;
            MobRules.SettleScripted(Brain.Mob, Now);
            if (TutorialCue.Action == ETutorialMobAction.Attack) ServerRescueStuckTutorialMob(Now);
            if (TutorialCue.Action == ETutorialMobAction.Lure) ServerAnswerTutorialBell(Now);
            Vector3 Me = transform.position;
            Vector3 ToPlayer = TutorialPlayer.position - Me;
            ToPlayer.y = 0f;
            float Distance = ToPlayer.magnitude;

            FScriptedMobOrder Order = new FScriptedMobOrder
            {
                bActive = true,
                MoveSpeed = Config.Mob.PatrolSpeed,
                ArriveDistance = TutorialData.MobArriveDistance,
                TargetDistance = Distance
            };

            switch (TutorialCue.Action)
            {
                case ETutorialMobAction.Lure:
                    if (Brain.Mob.State == EEnemyState.Investigate)
                    {
                        bTutorialLured = true;
                        bTutorialHasHold = false;
                        Order.bUseRules = true;
                        break;
                    }

                    if (bTutorialLured)
                    {
                        HoldHere(ref Order, Me, Vector3.zero);
                        break;
                    }

                    goto case ETutorialMobAction.Hold;
                case ETutorialMobAction.Hold:
                {
                    Vector3 ToStart = Brain.PatrolStart - TutorialCoverPosition;
                    ToStart.y = 0f;
                    Order.bMove = true;
                    Order.MoveGoal = ToStart.sqrMagnitude > 0.0001f ? TutorialCoverPosition + ToStart.normalized * TutorialData.MobStartDistance : Brain.PatrolStart;
                    Order.FaceDirection = Me - TutorialCoverPosition;
                    break;
                }
                case ETutorialMobAction.Face:
                    HoldHere(ref Order, Me, ToPlayer);
                    break;
                case ETutorialMobAction.TurnAway:
                    HoldHere(ref Order, Me, -ToPlayer);
                    break;
                case ETutorialMobAction.Attack:
                    if (Distance > TutorialCue.Distance + TutorialData.MobArriveDistance)
                    {
                        Order.bMove = true;
                        Order.MoveGoal = TutorialPlayer.position;
                        Order.MoveSpeed = Config.MoveSpeed;
                        Order.ArriveDistance = TutorialCue.Distance;
                        break;
                    }

                    // Hold wherever it is now: walking back after a lunge or knockback can be blocked by the player, and it never turns to attack.
                    bTutorialHasHold = false;
                    HoldHere(ref Order, Me, ToPlayer);
                    ServerTryTutorialAttack(Now, ToPlayer);
                    break;
                case ETutorialMobAction.KeepDistance:
                {
                    Vector3 Away = Distance > 0.01f ? -ToPlayer / Distance : -transform.forward;
                    Vector3 HoldToPlayer = TutorialPlayer.position - TutorialHoldPoint;
                    HoldToPlayer.y = 0f;
                    if (!bTutorialHasHold || Mathf.Abs(HoldToPlayer.magnitude - TutorialCue.Distance) > TutorialData.MobArriveDistance * 4f)
                    {
                        TutorialHoldPoint = TutorialPlayer.position + Away * TutorialCue.Distance;
                        bTutorialHasHold = true;
                    }

                    Order.bMove = true;
                    Order.MoveGoal = TutorialHoldPoint;
                    Order.FaceDirection = ToPlayer;
                    break;
                }
            }

            Brain.Scripted = Order;
            return null;
        }

        private void HoldHere(ref FScriptedMobOrder Order, Vector3 Me, Vector3 Face)
        {
            if (!bTutorialHasHold)
            {
                TutorialHoldPoint = Me;
                bTutorialHasHold = true;
            }

            Order.bMove = true;
            Order.MoveGoal = TutorialHoldPoint;
            Order.FaceDirection = Face;
        }

        private void ServerTryTutorialAttack(float Now, Vector3 ToPlayer)
        {
            if (Now < TutorialNextAttackTime || Playback.bIsPlaying || Brain.IsStunned(Now) || ToPlayer.sqrMagnitude < 0.0001f)
            {
                return;
            }

            if (Vector3.Angle(transform.forward, ToPlayer) > TutorialData.MobAttackFacingDegrees || TutorialCue.AttackIndex >= Config.Attacks.Length)
            {
                return;
            }

            TutorialNextAttackTime = Now + TutorialCue.Interval;
            if (Mathf.Abs(TutorialPlayer.position.y - transform.position.y) <= TutorialCue.Distance) TutorialStuckSince = Now;
            OnAttackRequested(TutorialCue.AttackIndex);
        }

        private float ApplyTutorialHealthFloor(float Current, float Damage)
        {
            float Next = Mathf.Max(0f, Current - Damage);
            if (!bTutorialActive || TutorialCue.bKillable || TutorialData == null)
            {
                return Next;
            }

            float Floor = Config.MaxHealth * TutorialData.MobHealthFloor;
            return Next < Floor ? Mathf.Min(Current, Floor) : Next;
        }

        private void ServerOnTutorialMobDied()
        {
            ServerForcedDropCount = bTutorialActive && TutorialData != null ? TutorialData.MobDropCount : NoForcedDrop;
        }

        private void ServerAfterTutorialDeathDrop()
        {
            ServerForcedDropCount = NoForcedDrop;
            bTutorialSpent |= bTutorialActive;
            bTutorialActive = false;
            TutorialPlayer = null;
            Brain.Scripted = default;
        }
    }
}
