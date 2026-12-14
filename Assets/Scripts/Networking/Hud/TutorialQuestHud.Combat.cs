using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    // TUT03 (DEC-145): judged locally against my own tutorial mob; the host only mirrors the mob behaviour.
    public sealed partial class TutorialQuestHud
    {
        private PlayerFeedbackPlayer BoundFeedback;
        private bool[] PreDone;
        private int FirstCombatStep = -1;
        private int LastLightCombo;
        private bool bPartnerReady;
        private bool bInSwing;
        private bool bSwingDodged;
        private bool bSwingJudged;
        private Transform MobChest;
        private NetworkEnemy ChestOwner;

        private NetworkEnemy MyMob => Cover != null ? Cover.Mob : null;

        private void InitCombat(int StepCount)
        {
            PreDone = new bool[StepCount];
            for (int G = 0; G < Data.Groups.Length && FirstCombatStep < 0; G++)
            {
                if (Data.Groups[G].bCombat && GroupSizes[G] > 0) FirstCombatStep = GroupStarts[G];
            }
        }

        private string PrimaryLabel(FTutorialGroup Group)
        {
            if (!Group.bCombat || BoundPlayer == null) return null;
            int Skill = (int)BoundPlayer.PrimarySkill;
            if (Skill <= 0 || Data.SkillNames == null || Skill >= Data.SkillNames.Length) return null;
            return string.Format(Data.PrimaryLabelFormat, Data.SkillNames[Skill]);
        }

        private string StepBody(FTutorialStep Step)
        {
            if (Step.Skill == EPlayerSkill.None || BoundPlayer == null || BoundPlayer.PrimarySkill != Step.Skill) return Step.Description;
            string Hex = ColorUtility.ToHtmlStringRGB(Data.PrimaryColor);
            return $"{Step.Description}\n<color=#{Hex}>[{Data.PrimaryTag}] {Data.PrimaryNote}</color>";
        }

        private void OnStepShown(FTutorialGroup Group, FTutorialStep Step)
        {
            LastLightCombo = 0;
            bSwingDodged = false;
            ResetVitals();
            StepVisibleSeconds = 0f;
            if (Step.Condition == ETutorialCondition.BellRung) bBellPlaced = StealthRules.bBellCounts(BellRungAt, Time.time, Data.BellEarlySeconds);
            NetworkEnemy Mob = MyMob;
            if (BoundCombat != null) BoundCombat.SetJudgementAssist(Group.bCombat && Mob != null ? Mob.transform : null, Data.Assist);

            if (Step.EquipItemId > 0 && BoundPlayer != null && !BoundPlayer.Owns(Step.EquipItemId))
            {
                // Without the weapon this element cannot be done, so it is passed without effect (기획 6-6).
                ReportFailure(Step.Condition, 1);
                return;
            }

            if (PreDone[Tracker.StepIndex]) Report(Step.Condition);
        }

        private void ReportFailure(ETutorialCondition Condition, int Max)
        {
            if (!bStarted || CompleteUntil >= 0f || !Tracker.ReportFailure(Condition, Max)) return;
            ShowCompleted(Data.CompleteText);
        }

        private void PlaySuccessReplay(EFeedbackCue Cue)
        {
            if (Cue != EFeedbackCue.None && BoundFeedback != null) BoundFeedback.PlayDelayed(Cue, Data.SuccessReplayDelay);
        }

        private void TickCombat()
        {
            FTutorialStep Step = Steps[Tracker.StepIndex];
            NetworkEnemy Mob = MyMob;
            bool bWeakPoint = Step.Condition == ETutorialCondition.WeakPointHit && Mob != null && CompleteUntil < 0f;
            if (Cover != null && Cover.WeakPoint != null)
            {
                Transform Chest = bWeakPoint ? ResolveChest(Mob) : null;
                if (Cover.WeakPoint.activeSelf != (Chest != null)) Cover.WeakPoint.SetActive(Chest != null);
                if (Chest != null) Cover.WeakPoint.transform.position = Chest.position;
            }

            // Outside combat groups EquipItemId is the weapon the player has to switch to, not one to equip for them.
            if (Step.EquipItemId > 0 && CompleteUntil < 0f && BoundPlayer.EquippedItemId != Step.EquipItemId && Data.Groups[CurrentGroup()].bCombat)
            {
                BoundPlayer.TryEquipItem(Step.EquipItemId);
            }

            TickSwing(Mob);
            switch (Tracker.CurrentCondition)
            {
                case ETutorialCondition.LockOn:
                    if (Mob == null || (BoundCombat.LockOn != null && BoundCombat.LockOn.bHasTarget)) Report(ETutorialCondition.LockOn);
                    break;
                case ETutorialCondition.PartnerReady:
                    if (bPartnerReady) Report(ETutorialCondition.PartnerReady);
                    break;
                case ETutorialCondition.TutorialMobKilled:
                    if (Mob == null || Mob.State == EEnemyState.Dead) Report(ETutorialCondition.TutorialMobKilled);
                    break;
            }
        }

        private void TickSwing(NetworkEnemy Mob)
        {
            EEnemyAttackPhase Phase = Mob != null ? Mob.AttackPhase : EEnemyAttackPhase.None;
            if (Phase == EEnemyAttackPhase.Windup || Phase == EEnemyAttackPhase.Active)
            {
                bInSwing = true;
                bSwingDodged |= BoundCombat.CurrentState == EPlayerActionState.Dodge;
                return;
            }

            // A swing cut short (Windup to None) is not the player's miss; only one that ran to its recovery counts.
            if (bInSwing && Phase == EEnemyAttackPhase.Recovery)
            {
                ApplyAttempt(TutorialQuestTracker.EvaluateMissedSwing(Tracker.CurrentCondition, bSwingDodged, bSwingJudged));
            }

            bInSwing = false;
            bSwingDodged = false;
            bSwingJudged = false;
        }

        private void EndCombatPresentation()
        {
            if (Cover != null)
            {
                Cover.SetMarkerVisible(false);
                if (Cover.WeakPoint != null && Cover.WeakPoint.activeSelf) Cover.WeakPoint.SetActive(false);
            }

            BoundCombat?.SetJudgementAssist(null, FJudgementAssist.None);
        }

        private Transform ResolveChest(NetworkEnemy Mob)
        {
            if (ChestOwner == Mob && MobChest != null) return MobChest;
            ChestOwner = Mob;
            Animator Body = Mob.GetComponentInChildren<Animator>();
            MobChest = Body != null && Body.isHuman ? Body.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (MobChest == null && Body != null && Body.isHuman) MobChest = Body.GetBoneTransform(HumanBodyBones.Spine);
            return MobChest;
        }

        private bool IsMine(Transform Part)
        {
            NetworkEnemy Mob = MyMob;
            return Mob != null && Part != null && Part.IsChildOf(Mob.transform);
        }

        private void OnAttackHit(FAttackHitEvent Hit)
        {
            bool bOnMob = Hit.Target != null && IsMine(Hit.Target.transform);
            if (bOnMob && bStarted && FirstCombatStep >= 0 && Tracker.StepIndex < FirstCombatStep)
            {
                // Attacking the tutorial mob early skips TUT01·02 (기획 3-6).
                Tracker.JumpTo(FirstCombatStep);
                CompleteUntil = -1f;
                ShowCurrent(true);
                return;
            }

            NetworkEnemy Mob = MyMob;
            FTutorialHit Facts = new FTutorialHit
            {
                Skill = Hit.Skill,
                ComboIndex = Hit.ComboIndex,
                PreviousComboIndex = LastLightCombo,
                bMarkCondition = Hit.bMarkCondition,
                ChargePercent = Hit.ChargePercent,
                bEmpowered = Hit.bEmpowered,
                bOnTutorialMob = bOnMob,
                bBackAttack = bOnMob && IsBehind(Mob.transform),
                bWeakPoint = bOnMob && IsWeakPointHit(Mob, Hit.Point)
            };

            if (Hit.Skill == EPlayerSkill.LightAttack) LastLightCombo = Hit.bMarkCondition ? 0 : Hit.ComboIndex;
            ApplyAttempt(TutorialQuestTracker.EvaluateHit(Tracker.CurrentCondition, in Facts));
            MarkPreDone(Facts, default, false);
        }

        private void OnIncomingJudged(FIncomingAttackJudgement Judgement)
        {
            bool bDodging = BoundCombat != null && BoundCombat.CurrentState == EPlayerActionState.Dodge;
            ETutorialAttempt Attempt = TutorialQuestTracker.EvaluateIncoming(Tracker.CurrentCondition, Judgement.Result, Judgement.bPreciseDodge, bDodging);
            // Only my tutorial mob's swings count as failed tries; a stray hit from elsewhere does not.
            if (Attempt == ETutorialAttempt.Failure && !IsMine(Judgement.AttackerRoot)) Attempt = ETutorialAttempt.None;
            bSwingJudged |= IsMine(Judgement.AttackerRoot);
            ApplyAttempt(Attempt);
            MarkPreDone(default, Judgement, true);
        }

        private void ApplyAttempt(ETutorialAttempt Attempt)
        {
            if (Attempt == ETutorialAttempt.Success) Report(Tracker.CurrentCondition);
            if (Attempt != ETutorialAttempt.Failure) return;
            ReportFailure(Tracker.CurrentCondition, Data.MaxFailures);
            string FailureText = Steps[Tracker.StepIndex].PartialDescription;
            if (CompleteUntil < 0f && !string.IsNullOrEmpty(FailureText)) Panel.SetBody(FailureText);
        }

        // A later element of the same group done out of order is completed when its turn comes (기획 6-6).
        private void MarkPreDone(in FTutorialHit Facts, FIncomingAttackJudgement Judgement, bool bIncoming)
        {
            if (!bStarted || Tracker.bFinished) return;
            int Group = CurrentGroup();
            int End = GroupStarts[Group] + GroupSizes[Group];
            for (int I = Tracker.StepIndex + 1; I < End; I++)
            {
                ETutorialCondition Condition = Steps[I].Condition;
                ETutorialAttempt Attempt = bIncoming
                    ? TutorialQuestTracker.EvaluateIncoming(Condition, Judgement.Result, Judgement.bPreciseDodge, false)
                    : TutorialQuestTracker.EvaluateHit(Condition, in Facts);
                if (Attempt == ETutorialAttempt.Success) PreDone[I] = true;
            }
        }

        private bool IsBehind(Transform Mob)
        {
            Vector3 Forward = Mob.forward;
            Vector3 ToAttacker = BoundCombat.transform.position - Mob.position;
            return DamageFormula.IsBackAttack(Forward.x, Forward.z, ToAttacker.x, ToAttacker.z, Data.BackAttackArcDegrees);
        }

        private bool IsWeakPointHit(NetworkEnemy Mob, Vector3 Point)
        {
            if (Tracker.CurrentCondition != ETutorialCondition.WeakPointHit) return false;
            Transform Chest = ResolveChest(Mob);
            return Chest != null && (Point - Chest.position).sqrMagnitude <= Data.WeakPointHitRadius * Data.WeakPointHitRadius;
        }

        private void OnPartnerReady() => bPartnerReady = true;
    }
}
