namespace ProjectEXO.Combat.Core
{
    public sealed class TutorialQuestTracker
    {
        private readonly ETutorialCondition[] Conditions;
        private readonly int[] Targets;

        public int StepIndex { get; private set; }
        public int Progress { get; private set; }
        public bool bAwaitingAdvance { get; private set; }
        public int Failures { get; private set; }

        public TutorialQuestTracker(ETutorialCondition[] InConditions, int[] InTargets)
        {
            Conditions = InConditions ?? new ETutorialCondition[0];
            Targets = InTargets ?? new int[0];
        }

        public int StepCount => Conditions.Length;
        public bool bFinished => StepIndex >= Conditions.Length;
        public ETutorialCondition CurrentCondition => bFinished ? ETutorialCondition.None : Conditions[StepIndex];
        public int CurrentTarget => bFinished || StepIndex >= Targets.Length ? 1 : (Targets[StepIndex] < 1 ? 1 : Targets[StepIndex]);

        // Returns true only on the report that completes the current step; later reports wait for Advance so the
        // completion animation finishes before the next step can count.
        public bool Report(ETutorialCondition Condition, int Amount)
        {
            if (bFinished || bAwaitingAdvance || Amount <= 0 || Condition == ETutorialCondition.None || Condition != Conditions[StepIndex])
            {
                return false;
            }

            int Target = CurrentTarget;
            Progress = Progress + Amount >= Target ? Target : Progress + Amount;
            if (Progress < Target)
            {
                return false;
            }

            bAwaitingAdvance = true;
            return true;
        }

        public void Advance()
        {
            if (bFinished)
            {
                return;
            }

            StepIndex++;
            Progress = 0;
            Failures = 0;
            bAwaitingAdvance = false;
        }

        // Returns true when this failure reaches the limit: the step then completes without its success effect (기획 3-3).
        public bool ReportFailure(ETutorialCondition Condition, int MaxFailures)
        {
            if (bFinished || bAwaitingAdvance || MaxFailures <= 0 || Condition == ETutorialCondition.None || Condition != Conditions[StepIndex])
            {
                return false;
            }

            Failures++;
            if (Failures < MaxFailures)
            {
                return false;
            }

            Progress = CurrentTarget;
            bAwaitingAdvance = true;
            return true;
        }

        public void JumpTo(int Index)
        {
            StepIndex = Index < 0 ? 0 : Index > Conditions.Length ? Conditions.Length : Index;
            Progress = 0;
            Failures = 0;
            bAwaitingAdvance = false;
        }

        public void FinishAll()
        {
            StepIndex = Conditions.Length;
            Progress = 0;
            Failures = 0;
            bAwaitingAdvance = false;
        }

        public static bool TryLocate(int[] GroupSizes, int FlatIndex, out int Group, out int Local)
        {
            Group = 0;
            Local = FlatIndex;
            if (GroupSizes == null || FlatIndex < 0) return false;
            for (; Group < GroupSizes.Length; Group++)
            {
                if (Local < GroupSizes[Group]) return true;
                Local -= GroupSizes[Group];
            }

            return false;
        }

        public static ETutorialAttempt EvaluateHit(ETutorialCondition Condition, in FTutorialHit Hit)
        {
            switch (Condition)
            {
                case ETutorialCondition.LightComboHit:
                    if (Hit.Skill != EPlayerSkill.LightAttack) return ETutorialAttempt.None;
                    if (Hit.bMarkCondition) return ETutorialAttempt.Success;
                    // A new first hit after an unfinished chain means that chain was dropped.
                    return Hit.ComboIndex == 1 && Hit.PreviousComboIndex > 0 ? ETutorialAttempt.Failure : ETutorialAttempt.None;
                case ETutorialCondition.ChargedHeavyHit:
                    return Hit.Skill == EPlayerSkill.HeavyAttack && Hit.ChargePercent >= 100 ? ETutorialAttempt.Success : ETutorialAttempt.None;
                case ETutorialCondition.BackAttackHit:
                    return Hit.Skill != EPlayerSkill.HeavyAttack || !Hit.bOnTutorialMob ? ETutorialAttempt.None : Hit.bBackAttack ? ETutorialAttempt.Success : ETutorialAttempt.Failure;
                case ETutorialCondition.WeakPointHit:
                    return Hit.Skill != EPlayerSkill.Ranged || !Hit.bOnTutorialMob ? ETutorialAttempt.None : Hit.bWeakPoint ? ETutorialAttempt.Success : ETutorialAttempt.Failure;
                case ETutorialCondition.CounterHit:
                    return Hit.bEmpowered ? ETutorialAttempt.Success : ETutorialAttempt.None;
                case ETutorialCondition.PerfectDodgeAttackHit:
                    return Hit.Skill == EPlayerSkill.DodgeAttack && Hit.bMarkCondition ? ETutorialAttempt.Success : ETutorialAttempt.None;
                default:
                    return ETutorialAttempt.None;
            }
        }

        public static ETutorialAttempt EvaluateIncoming(ETutorialCondition Condition, EIncomingAttackResult Result, bool bPreciseDodge, bool bDodging)
        {
            switch (Condition)
            {
                case ETutorialCondition.Guard:
                    return Result == EIncomingAttackResult.Guarded ? ETutorialAttempt.Success : ETutorialAttempt.None;
                case ETutorialCondition.Parry:
                    if (Result == EIncomingAttackResult.Parried) return ETutorialAttempt.Success;
                    // A plain hit means no guard was tried, so it is not a failed try (the mob swings on its own every few seconds).
                    return Result == EIncomingAttackResult.Guarded ? ETutorialAttempt.Failure : ETutorialAttempt.None;
                case ETutorialCondition.PerfectDodge:
                    if (Result == EIncomingAttackResult.Dodged && bPreciseDodge) return ETutorialAttempt.Success;
                    // Only a mistimed dodge is a failed try; standing still and getting hit is not.
                    return Result == EIncomingAttackResult.Dodged || (Result == EIncomingAttackResult.Hit && bDodging) ? ETutorialAttempt.Failure : ETutorialAttempt.None;
                default:
                    return ETutorialAttempt.None;
            }
        }

        // Dodging clear of the blade never produces a judgement, so without this the step could be repeated forever.
        public static ETutorialAttempt EvaluateMissedSwing(ETutorialCondition Condition, bool bDodged, bool bJudged)
        {
            return Condition == ETutorialCondition.PerfectDodge && bDodged && !bJudged ? ETutorialAttempt.Failure : ETutorialAttempt.None;
        }
    }
}
