using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectEXO.Networking.Hud
{
    public sealed partial class TutorialQuestHud : MonoBehaviour
    {
        [SerializeField] private TutorialQuestData Data;
        [Tooltip("제목·머리띠·버튼 글꼴. 비우면 BodyFont를 쓴다.")]
        [SerializeField] private TMP_FontAsset TitleFont;
        [SerializeField] private TMP_FontAsset BodyFont;
        [SerializeField] private AudioSource Audio;
        [Tooltip("HUD 0 위, 퀵슬롯 4·보스바 5·인벤토리 10 아래.")]
        [SerializeField] private int SortingOrder = 3;

        private TutorialQuestTracker Tracker;
        private Canvas HudCanvas;
        private TutorialPanel Panel;
        private FTutorialStep[] Steps;
        private int[] GroupSizes;
        private int[] GroupStarts;
        private InputAction SkipAction;

        private NetworkPlayer BoundPlayer;
        private PlayerCombatController BoundCombat;
        private PlayerMotor BoundMotor;

        private bool bStartDecided;
        private bool bStarted;
        private float CompleteUntil = -1f;
        private float FinishUntil = -1f;
        private float SkipHeldSince = -1f;
        private bool bBellPlaced;
        private Vector3 BellPosition;
        private float BellRungAt = float.NegativeInfinity;
        private TutorialArea Cover;

        private void Awake()
        {
            if (Data == null || Data.Groups == null || Data.Groups.Length == 0 || Data.UiCommon == null || !HudWidgets.bHasTmpResources)
            {
                Debug.LogError("[TutorialQuestHud] 튜토리얼 데이터(DA_TutorialQuests)나 그 UiCommon(DA_UiCommon)이 비었거나 TMP 리소스가 없습니다.", this);
                enabled = false;
                return;
            }

            GroupSizes = new int[Data.Groups.Length];
            GroupStarts = new int[Data.Groups.Length];
            int Total = 0;
            for (int G = 0; G < Data.Groups.Length; G++)
            {
                GroupStarts[G] = Total;
                GroupSizes[G] = Data.Groups[G].Steps.Length;
                Total += GroupSizes[G];
            }

            Steps = new FTutorialStep[Total];
            ETutorialCondition[] Conditions = new ETutorialCondition[Total];
            int[] Targets = new int[Total];
            int Index = 0;
            foreach (FTutorialGroup Group in Data.Groups)
            {
                foreach (FTutorialStep Step in Group.Steps)
                {
                    Steps[Index] = Step;
                    Conditions[Index] = Step.Condition;
                    Targets[Index] = Step.Target;
                    Index++;
                }
            }

            if (TitleFont == null) TitleFont = BodyFont;
            Tracker = new TutorialQuestTracker(Conditions, Targets);
            InitCombat(Total);
            HudCanvas = HudWidgets.CreateOverlayCanvas(transform, "TutorialCanvas", new Vector2(1920f, 1080f), SortingOrder);
            Panel = new TutorialPanel((RectTransform)HudCanvas.transform, Data, TitleFont, BodyFont);
            InitInventory();
            InitModal();
            HudCanvas.enabled = false;
            SkipAction = new InputAction("TutorialSkip", InputActionType.Button, Data.SkipBinding);
        }

        private void OnEnable()
        {
            SkipAction?.Enable();
            NetworkPlayer.LocalItemPickedUp += OnItemPickedUp;
            NetworkPlayer.LocalTutorialPartnerReady += OnPartnerReady;
        }

        private void OnDisable()
        {
            SkipAction?.Disable();
            NetworkPlayer.LocalItemPickedUp -= OnItemPickedUp;
            NetworkPlayer.LocalTutorialPartnerReady -= OnPartnerReady;
            ReleaseModal();
            Bind(null);
        }

        private void OnDestroy()
        {
            SkipAction?.Dispose();
            DisposeModal();
        }

        private void Update()
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Manager == null || !Manager.IsListening)
            {
                HudCanvas.enabled = false;
                ReleaseModal();
                Bind(null);
                return;
            }

            TutorialMobDirector.ServerTick(Data, Steps);

            NetworkPlayer Local = NetworkPlayer.Local;
            Bind(Local != null && Local.IsSpawned ? Local : null);
            float Now = Time.unscaledTime;

            if (!bStartDecided)
            {
                PartyRespawnManager Party = PartyRespawnManager.Instance;
                if (BoundPlayer == null || Party == null || !Party.IsSpawned) return;
                bStartDecided = true;
                if (Party.ActiveCheckpointIndex.Value > Data.MaxStartCheckpointIndex)
                {
                    Tracker.FinishAll();
                    SkipFirstTimeHints();
                }
            }

            HudCanvas.enabled = Panel.bVisible && !GameplayInputLock.bLocked && !LocalUiFocus.bAnyPanelOpen;
            if (BoundCombat == null) return;

            BoundPlayer.ReportTutorialStep(Tracker.bFinished ? NetworkPlayer.TutorialStepFinished : Tracker.StepIndex);
            Vector3 Position = BoundCombat.transform.position;
            int Slot = BoundPlayer.Slot;
            if (Cover == null) Cover = TutorialArea.Find(ETutorialArea.Cover, Slot);
            TickBossModal(Slot, Position);

            if (FinishUntil >= 0f && Now >= FinishUntil)
            {
                FinishUntil = -1f;
                Panel.Hide();
            }

            if (Tracker.bFinished)
            {
                EndCombatPresentation();
                TickCoopHint(Now);
                TickReviveHint(Now);
                return;
            }

            if (InArea(Data.CancelArea, Slot, Position) || TickSkip(Now))
            {
                Tracker.FinishAll();
                CompleteUntil = -1f;
                Panel.Hide();
                return;
            }

            if (!bStarted)
            {
                if (!InArea(Data.StartArea, Slot, Position)) return;
                bStarted = true;
                ShowCurrent(true);
            }

            if (CompleteUntil >= 0f)
            {
                if (Now < CompleteUntil) return;
                CompleteUntil = -1f;
                int PreviousGroup = CurrentGroup();
                Tracker.Advance();
                if (Tracker.bFinished)
                {
                    FTutorialGroup Last = Data.Groups[Data.Groups.Length - 1];
                    int LastDots = CountDots(Data.Groups.Length - 1, GroupSizes[Data.Groups.Length - 1]);
                    Panel.Show(Last.Title, null, LastDots, LastDots, null, Data.FinishText, null);
                    FinishUntil = Now + Data.FinishSeconds;
                    return;
                }

                ShowCurrent(CurrentGroup() != PreviousGroup);
            }

            if (Cover != null) Cover.SetMarkerVisible(Tracker.CurrentCondition == ETutorialCondition.CoverReached);
            TickPolledConditions(Position);
            TickVitals();
            TickInventorySteps();
            TickMenuSteps();
            TickCombat();
            TickStepTimeout();
        }

        private static bool InArea(ETutorialArea Kind, int Slot, Vector3 Position)
        {
            if (Kind == ETutorialArea.None) return false;
            foreach (TutorialArea Area in TutorialArea.All)
            {
                if (Area.AreaKind == Kind && Area.IsFor(Slot) && Area.Contains(Position)) return true;
            }

            return false;
        }

        private bool TickSkip(float Now)
        {
            if (!bStarted || !SkipAction.IsPressed())
            {
                SkipHeldSince = -1f;
                return false;
            }

            if (SkipHeldSince < 0f) SkipHeldSince = Now;
            return Now - SkipHeldSince >= Data.SkipHoldSeconds;
        }

        private void TickPolledConditions(Vector3 Position)
        {
            FTutorialStep Step = Steps[Tracker.StepIndex];
            switch (Tracker.CurrentCondition)
            {
                case ETutorialCondition.BellRung:
                    // 호스트의 금군이 실제로 들은 뒤에만 넘어간다. 못 들었는데 넘어가면 다음 단계에서 영원히 기다린다
                    if (bBellPlaced && (MyMob == null || MyMob.State == EEnemyState.Investigate)) Report(ETutorialCondition.BellRung);
                    break;
                case ETutorialCondition.CoverReached:
                {
                    bool bInside = Cover != null && Cover.Contains(Position);
                    if (bInside && BoundCombat.bIsCrouching) Report(ETutorialCondition.CoverReached);
                    else Panel.SetBody(bInside && !string.IsNullOrEmpty(Step.PartialDescription) ? Step.PartialDescription : Step.Description);
                    break;
                }
                case ETutorialCondition.LureArrived:
                {
                    NetworkEnemy Mob = Cover != null ? Cover.Mob : null;
                    if (Mob == null || (bBellPlaced && PlanarDistance(Mob.transform.position, BellPosition) <= Data.LureArriveDistance))
                    {
                        Report(ETutorialCondition.LureArrived);
                    }
                    break;
                }
                case ETutorialCondition.DoorOpened:
                {
                    TutorialArea DoorArea = TutorialArea.Find(ETutorialArea.Door, BoundPlayer.Slot);
                    if (DoorArea == null || (DoorArea.GateDoor != null ? DoorArea.GateDoor.IsOpen : DoorArea.Contains(Position)))
                    {
                        Report(ETutorialCondition.DoorOpened);
                    }
                    break;
                }
            }
        }

        private int CurrentGroup()
        {
            TutorialQuestTracker.TryLocate(GroupSizes, Tracker.StepIndex, out int Group, out _);
            return Group;
        }

        // Extra steps (partner wait, kill) are not counted as progress dots.
        private int CountDots(int Group, int LocalEnd)
        {
            int Count = 0;
            for (int I = 0; I < LocalEnd && I < GroupSizes[Group]; I++)
            {
                if (!Steps[GroupStarts[Group] + I].bExtra) Count++;
            }

            return Count;
        }

        private void ShowCurrent(bool bNewGroup)
        {
            if (!TutorialQuestTracker.TryLocate(GroupSizes, Tracker.StepIndex, out int Group, out int Local)) return;
            FTutorialStep Step = Steps[Tracker.StepIndex];
            FTutorialGroup GroupData = Data.Groups[Group];
            Panel.Show(GroupData.Title, PrimaryLabel(GroupData), CountDots(Group, GroupSizes[Group]), CountDots(Group, Local), Step.Keys, StepBody(Step), Data.SkipHintText);
            if (bNewGroup) PlayClip(Data.AppearClip, Data.AppearVolume);
            OnStepShown(GroupData, Step);
            // A step whose condition already holds completes at once (기획 3-6).
            if (Step.Condition == ETutorialCondition.Crouch && BoundCombat != null && BoundCombat.bIsCrouching) Report(ETutorialCondition.Crouch);
        }

        private void Report(ETutorialCondition Condition)
        {
            if (!bStarted || CompleteUntil >= 0f || !Tracker.Report(Condition, 1)) return;
            FTutorialStep Step = Steps[Tracker.StepIndex];
            ShowCompleted(string.IsNullOrEmpty(Step.SuccessText) ? Data.CompleteText : Step.SuccessText);
            PlaySuccessReplay(Step.SuccessCue);
        }

        private void ShowCompleted(string Text)
        {
            TutorialQuestTracker.TryLocate(GroupSizes, Tracker.StepIndex, out int Group, out int Local);
            Panel.ShowCheck(Text, CountDots(Group, Local + 1));
            HoldText = Text;
            CompleteUntil = Time.unscaledTime + Data.CompleteHoldSeconds;
            PlayClip(Data.CompleteClip, Data.CompleteVolume);
        }

        private void PlayClip(AudioClip Clip, float Volume)
        {
            if (Clip != null && Audio != null) Audio.PlayOneShot(Clip, Volume);
        }

        private static float PlanarDistance(Vector3 A, Vector3 B)
        {
            A.y = 0f;
            B.y = 0f;
            return Vector3.Distance(A, B);
        }

        private void Bind(NetworkPlayer Player)
        {
            if (Player == BoundPlayer) return;

            if (BoundCombat != null)
            {
                BoundCombat.AttackHit -= OnAttackHit;
                BoundCombat.IncomingAttackJudged -= OnIncomingJudged;
                BoundCombat.CrouchChanged -= OnCrouchChanged;
                BoundCombat.BellRung -= OnBellRung;
                BoundCombat.SetJudgementAssist(null, FJudgementAssist.None);
                BoundMotor.Jumped -= OnJumped;
            }

            BoundPlayer = Player;
            BoundCombat = Player != null ? Player.CombatController : null;
            Cover = null;
            BoundFeedback = BoundCombat != null ? BoundCombat.GetComponent<PlayerFeedbackPlayer>() : null;

            if (BoundCombat != null)
            {
                BoundCombat.AttackHit += OnAttackHit;
                BoundCombat.IncomingAttackJudged += OnIncomingJudged;
                BoundCombat.CrouchChanged += OnCrouchChanged;
                BoundCombat.BellRung += OnBellRung;
                BoundMotor = BoundCombat.GetComponent<PlayerMotor>();
                BoundMotor.Jumped += OnJumped;
            }
        }

        private void OnCrouchChanged(bool bCrouching)
        {
            if (bCrouching) Report(ETutorialCondition.Crouch);
        }

        private void OnJumped() => Report(ETutorialCondition.Jumped);

        private void OnBellRung()
        {
            if (BoundCombat == null) return;
            Vector3 Position = BoundCombat.transform.position;
            NetworkEnemy Mob = Cover != null ? Cover.Mob : null;
            // Out of hearing range the mob does not react, so the step stays (기획 5-6).
            if (Mob != null && Mob.Config != null && PlanarDistance(Mob.transform.position, Position) > Mob.Config.Mob.BellHearRange) return;
            BellPosition = Position;
            BellRungAt = Time.time;
            bBellPlaced = true;
        }

        private void OnItemPickedUp(int ItemId)
        {
            LastPickedItemId = ItemId;
            Report(ETutorialCondition.ItemPickup);
        }
    }
}
