using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using ProjectEXO.Networking;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using NavMeshBuilder = UnityEngine.AI.NavMeshBuilder;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class TutorialQuestTests
    {
        private const string DataPath = "Assets/Data/UI/DA_TutorialQuests.asset";
        private const string MobDataPath = "Assets/Data/Combat/DA_Enemy_Mob01.asset";
        private const string CatalogPath = "Assets/Data/Items/DA_ItemCatalog.asset";

        private static TutorialQuestTracker Make()
        {
            return new TutorialQuestTracker(
                new[] { ETutorialCondition.ItemPickup, ETutorialCondition.Crouch, ETutorialCondition.BellRung },
                new[] { 5, 1, 1 });
        }

        [Test]
        public void Report_CountsOnlyCurrentCondition()
        {
            TutorialQuestTracker Tracker = Make();
            Assert.IsFalse(Tracker.Report(ETutorialCondition.Crouch, 1));
            Assert.AreEqual(0, Tracker.Progress);
            Assert.IsFalse(Tracker.Report(ETutorialCondition.ItemPickup, 3));
            Assert.AreEqual(3, Tracker.Progress);
            Assert.IsTrue(Tracker.Report(ETutorialCondition.ItemPickup, 4));
            Assert.AreEqual(5, Tracker.Progress, "목표를 넘지 않는다");
        }

        [Test]
        public void Report_IgnoredUntilAdvance()
        {
            TutorialQuestTracker Tracker = Make();
            Assert.IsTrue(Tracker.Report(ETutorialCondition.ItemPickup, 5));
            Assert.IsTrue(Tracker.bAwaitingAdvance);
            Assert.IsFalse(Tracker.Report(ETutorialCondition.ItemPickup, 1), "완료 연출 중에는 다시 완료되지 않는다");
            Assert.AreEqual(ETutorialCondition.ItemPickup, Tracker.CurrentCondition);

            Tracker.Advance();
            Assert.AreEqual(ETutorialCondition.Crouch, Tracker.CurrentCondition);
            Assert.AreEqual(0, Tracker.Progress);
            Assert.IsTrue(Tracker.Report(ETutorialCondition.Crouch, 1));
        }

        [Test]
        public void Advance_PastLastStepFinishes()
        {
            TutorialQuestTracker Tracker = Make();
            Tracker.Report(ETutorialCondition.ItemPickup, 5); Tracker.Advance();
            Tracker.Report(ETutorialCondition.Crouch, 1); Tracker.Advance();
            Assert.IsTrue(Tracker.Report(ETutorialCondition.BellRung, 1));
            Tracker.Advance();
            Assert.IsTrue(Tracker.bFinished);
            Assert.AreEqual(ETutorialCondition.None, Tracker.CurrentCondition);
            Assert.IsFalse(Tracker.Report(ETutorialCondition.BellRung, 1));
        }

        [Test]
        public void FinishAll_SkipsEverything()
        {
            TutorialQuestTracker Tracker = Make();
            Tracker.FinishAll();
            Assert.IsTrue(Tracker.bFinished);
            Assert.IsFalse(Tracker.Report(ETutorialCondition.ItemPickup, 5));
        }

        private static bool HasItem(ItemCatalogData Catalog, int Id)
        {
            foreach (ItemData Item in Catalog.Items)
            {
                if (Item != null && Item.Id == Id) return true;
            }

            return false;
        }

        private static FTutorialHit HitOf(EPlayerSkill Skill) => new FTutorialHit { Skill = Skill, bOnTutorialMob = true };

        [Test]
        public void EvaluateHit_LightCombo_SuccessOnMarkAndFailureOnDroppedChain()
        {
            FTutorialHit Hit = HitOf(EPlayerSkill.LightAttack);
            Hit.ComboIndex = 3;
            Hit.bMarkCondition = true;
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateHit(ETutorialCondition.LightComboHit, in Hit));

            Hit.bMarkCondition = false;
            Hit.ComboIndex = 1;
            Hit.PreviousComboIndex = 0;
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateHit(ETutorialCondition.LightComboHit, in Hit), "첫 타는 실패가 아니다");
            Hit.PreviousComboIndex = 2;
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateHit(ETutorialCondition.LightComboHit, in Hit), "끊긴 콤보 뒤 새 첫 타 = 실패 1회");
        }

        [Test]
        public void EvaluateHit_BackAttackAndWeakPoint_CountOnlyOnTutorialMob()
        {
            FTutorialHit Heavy = HitOf(EPlayerSkill.HeavyAttack);
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateHit(ETutorialCondition.BackAttackHit, in Heavy));
            Heavy.bBackAttack = true;
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateHit(ETutorialCondition.BackAttackHit, in Heavy));
            Heavy.bOnTutorialMob = false;
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateHit(ETutorialCondition.BackAttackHit, in Heavy), "다른 적은 세지 않는다");

            FTutorialHit Arrow = HitOf(EPlayerSkill.Ranged);
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateHit(ETutorialCondition.WeakPointHit, in Arrow));
            Arrow.bWeakPoint = true;
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateHit(ETutorialCondition.WeakPointHit, in Arrow));
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateHit(ETutorialCondition.BackAttackHit, in Arrow), "다른 스킬은 무시");
        }

        [Test]
        public void EvaluateIncoming_ParryAndPerfectDodge()
        {
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.Parry, EIncomingAttackResult.Parried, false, false));
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.Parry, EIncomingAttackResult.Guarded, false, false));
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.Parry, EIncomingAttackResult.Hit, false, false), "가드를 안 했으면 실패가 아님");
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.Parry, EIncomingAttackResult.Dodged, false, false));
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.PerfectDodge, EIncomingAttackResult.Dodged, true, false));
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.PerfectDodge, EIncomingAttackResult.Dodged, false, false));
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.PerfectDodge, EIncomingAttackResult.Hit, false, true), "회피 중 맞음은 실패");
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.PerfectDodge, EIncomingAttackResult.Hit, false, false), "회피를 안 했으면 실패가 아님");
            Assert.AreEqual(ETutorialAttempt.Success, TutorialQuestTracker.EvaluateIncoming(ETutorialCondition.Guard, EIncomingAttackResult.Guarded, false, false));
        }

        [Test]
        public void EvaluateMissedSwing_CountsOnlyUnjudgedDodgeOnPerfectDodgeStep()
        {
            Assert.AreEqual(ETutorialAttempt.Failure, TutorialQuestTracker.EvaluateMissedSwing(ETutorialCondition.PerfectDodge, true, false));
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateMissedSwing(ETutorialCondition.PerfectDodge, true, true), "판정이 난 공격은 EvaluateIncoming이 센다");
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateMissedSwing(ETutorialCondition.PerfectDodge, false, false), "구르지 않았으면 시도가 아님");
            Assert.AreEqual(ETutorialAttempt.None, TutorialQuestTracker.EvaluateMissedSwing(ETutorialCondition.Parry, true, false));
        }

        [Test]
        public void ReportFailure_CompletesAtLimitAndResetsOnAdvance()
        {
            TutorialQuestTracker Tracker = Make();
            Assert.IsFalse(Tracker.ReportFailure(ETutorialCondition.Crouch, 2), "현재 단계가 아니면 무시");
            Assert.IsFalse(Tracker.ReportFailure(ETutorialCondition.ItemPickup, 2));
            Assert.IsTrue(Tracker.ReportFailure(ETutorialCondition.ItemPickup, 2));
            Assert.IsTrue(Tracker.bAwaitingAdvance);
            Tracker.Advance();
            Assert.AreEqual(0, Tracker.Failures);
        }

        [Test]
        public void JumpTo_ClampsAndResets()
        {
            TutorialQuestTracker Tracker = Make();
            Tracker.Report(ETutorialCondition.ItemPickup, 2);
            Tracker.JumpTo(2);
            Assert.AreEqual(ETutorialCondition.BellRung, Tracker.CurrentCondition);
            Assert.AreEqual(0, Tracker.Progress);
            Tracker.JumpTo(99);
            Assert.IsTrue(Tracker.bFinished);
        }

        [Test]
        public void TryLocate_MapsFlatIndexToGroup()
        {
            int[] Sizes = { 2, 0, 3 };
            Assert.IsTrue(TutorialQuestTracker.TryLocate(Sizes, 1, out int Group, out int Local));
            Assert.AreEqual((0, 1), (Group, Local));
            Assert.IsTrue(TutorialQuestTracker.TryLocate(Sizes, 2, out Group, out Local), "빈 그룹은 건너뛴다");
            Assert.AreEqual((2, 0), (Group, Local));
            Assert.IsTrue(TutorialQuestTracker.TryLocate(Sizes, 4, out Group, out Local));
            Assert.AreEqual((2, 2), (Group, Local));
            Assert.IsFalse(TutorialQuestTracker.TryLocate(Sizes, 5, out _, out _), "끝을 넘으면 실패");
        }

        [Test]
        public void Data_GroupsAreComplete()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            ItemCatalogData Catalog = AssetDatabase.LoadAssetAtPath<ItemCatalogData>(CatalogPath);
            Assert.IsNotNull(Catalog, CatalogPath);
            Assert.Greater(Data.Groups.Length, 0);
            foreach (FTutorialGroup Group in Data.Groups)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(Group.Title), $"{Group.Id} 이름 없음");
                Assert.Greater(Group.Steps.Length, 0, $"{Group.Id} 요소 없음");
                for (int I = 0; I < Group.Steps.Length; I++)
                {
                    FTutorialStep Step = Group.Steps[I];
                    Assert.AreNotEqual(ETutorialCondition.None, Step.Condition, $"{Group.Id}-{I + 1} 조건 없음");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Step.Description), $"{Group.Id}-{I + 1} 안내 문구 없음");
                    Assert.GreaterOrEqual(Step.Target, 1, $"{Group.Id}-{I + 1} 목표");
                }
            }

            Assert.AreNotEqual(Data.StartArea, Data.CancelArea, "시작·취소 영역이 같으면 바로 닫힌다");
            StringAssert.StartsWith("<", Data.SkipBinding, "건너뛰기 키는 Input System 경로");
            Assert.IsNotNull(Data.DotFilled, "진행도 점 (채움)");
            Assert.IsNotNull(Data.DotEmpty, "진행도 점 (빈)");
            Assert.IsNotNull(Data.CheckSprite, "완료 체크");
            Assert.IsNotNull(Data.UiCommon, "키 상자·확인 버튼 모양 (DA_UiCommon), 비면 튜토리얼 HUD가 꺼진다");
            Assert.IsNotNull(Data.PanelSprite, "왼쪽 창·말풍선 바탕 스프라이트");

            FEnemyCombatConfig Mob = AssetDatabase.LoadAssetAtPath<EnemyCombatData>(MobDataPath)?.Config;
            Assert.IsNotNull(Mob, MobDataPath);
            int CoopDone = 0;
            int Killable = 0;
            foreach (FTutorialGroup Group in Data.Groups)
            {
                foreach (FTutorialStep Step in Group.Steps)
                {
                    if (Step.Mob.Action == ETutorialMobAction.Attack)
                    {
                        Assert.Less(Step.Mob.AttackIndex, Mob.Attacks.Length, $"{Group.Id} 금군 공격 번호가 DA_Enemy_Mob01 공격 수를 넘는다");
                    }

                    if (Step.Mob.bCoopDone) CoopDone++;
                    if (Step.Mob.bKillable) Killable++;
                    if (Step.EquipItemId > 0) Assert.IsTrue(HasItem(Catalog, Step.EquipItemId), $"{Group.Id} 장착 아이템 {Step.EquipItemId}가 카탈로그에 없다");
                    if (Step.Condition == ETutorialCondition.WeaponEquipped) Assert.Greater(Step.EquipItemId, 0, $"{Group.Id} 무기 교체 요소에 바꿀 무기가 없다");
                }

                for (int I = 0; I < Group.Steps.Length; I++)
                {
                    // Closing the status only means something right after it was opened from the menu.
                    ETutorialCondition Condition = Group.Steps[I].Condition;
                    ETutorialCondition Previous = I > 0 ? Group.Steps[I - 1].Condition : ETutorialCondition.None;
                    if (Condition == ETutorialCondition.StatusClosed) Assert.AreEqual(ETutorialCondition.StatusOpened, Previous, $"{Group.Id}-{I + 1} 스테이터스 닫기 앞에는 열기");
                    if (Condition == ETutorialCondition.StatusOpened) Assert.AreEqual(ETutorialCondition.MenuOpened, Previous, $"{Group.Id}-{I + 1} 스테이터스 열기 앞에는 메뉴 열기");
                }
            }

            Assert.Less(Data.MobStartDistance, Mob.Mob.BellHearRange, "엄폐물에서 친 방울이 튜토리얼 금군에게 들려야 한다");
            Assert.LessOrEqual(CoopDone, 1, "동료 대기 요소는 하나");
            Assert.AreEqual(Killable > 0, CoopDone > 0, "동료 대기가 있으면 처치 요소도 있어야 한다 (HP 하한이 풀리지 않음)");
        }

        [Test]
        public void Data_MobStepsCannotBlockForever()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            foreach (FTutorialGroup Group in Data.Groups)
            {
                foreach (FTutorialStep Step in Group.Steps)
                {
                    ETutorialMobAction Action = Step.Mob.Action;
                    bool bNeedsMob = Action != ETutorialMobAction.Hold && Action != ETutorialMobAction.Release && !Step.Mob.bCoopDone && !Step.Mob.bKillable;
                    if (bNeedsMob) Assert.IsTrue(Step.bAutoPass, $"{Group.Id} {Step.Condition}: 금군이 멈추면 막히므로 자동 통과가 필요하다");
                    if (Step.Mob.bCoopDone) Assert.IsFalse(Step.bAutoPass, "동료 대기는 시간으로 넘기지 않는다");
                    if (Action == ETutorialMobAction.Attack) Assert.Greater(Data.MobStuckSeconds, Step.Mob.Interval, $"{Group.Id} {Step.Condition}: 정상 간격인데 옮겨진다");
                }
            }

            Assert.Greater(Data.StepTimeoutSeconds, Data.MobStuckSeconds * 2f, "옮긴 뒤 다시 해 볼 시간이 있어야 한다");
        }

        [Test]
        public void Bell_RungWhileCompleteMessageShows_StillCounts()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            Assert.IsTrue(StealthRules.bBellCounts(10f - Data.CompleteHoldSeconds, 10f, Data.BellEarlySeconds), "완료 표시 중에 친 방울이 사라지면 안 된다");
            Assert.IsTrue(StealthRules.bBellCounts(12f, 10f, Data.BellEarlySeconds));
            Assert.IsFalse(StealthRules.bBellCounts(10f - Data.BellEarlySeconds - 0.1f, 10f, Data.BellEarlySeconds), "한참 전에 친 방울로 넘어가지 않는다");
        }

        [Test]
        public void TryFindOpenSpot_AtLedge_PicksWalkableSide()
        {
            Vector3 Center = new Vector3(0f, 3000f, 0f);
            NavMeshBuildSource Floor = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                size = new Vector3(20f, 1f, 20f),
                transform = Matrix4x4.Translate(Center + Vector3.down * 0.5f)
            };
            NavMeshData Mesh = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), new List<NavMeshBuildSource> { Floor }, new Bounds(Center, new Vector3(30f, 10f, 30f)), Vector3.zero, Quaternion.identity);
            NavMeshDataInstance Instance = NavMesh.AddNavMeshData(Mesh);
            try
            {
                Vector3 Edge = Center + Vector3.forward * 9f;
                Assert.IsTrue(NetworkEnemy.TryFindOpenSpot(Edge, Vector3.forward, 4f, out Vector3 Spot));
                Assert.Less(Mathf.Abs(Spot.x), 10f);
                Assert.Less(Spot.z, 10f, "바닥 밖으로 내보내지 않는다");
                Assert.AreEqual(4f, Vector2.Distance(new Vector2(Spot.x, Spot.z), new Vector2(Edge.x, Edge.z)), 0.5f);
                Assert.IsFalse(NetworkEnemy.TryFindOpenSpot(Center + Vector3.up * 50f, Vector3.forward, 4f, out _), "내비메시가 없으면 옮기지 않는다");
            }
            finally
            {
                Instance.Remove();
            }
        }

        [Test]
        public void Data_StartsWithHealthStaminaJump()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            FTutorialGroup First = Data.Groups[0];
            Assert.AreEqual(3, First.Steps.Length);
            Assert.AreEqual(ETutorialCondition.HealthShown, First.Steps[0].Condition);
            Assert.AreEqual(ETutorialCondition.StaminaSpent, First.Steps[1].Condition);
            Assert.AreEqual(ETutorialCondition.Jumped, First.Steps[2].Condition, "경회루 턱을 오르려면 점프를 알아야 한다");
            foreach (FTutorialStep Step in First.Steps) Assert.AreEqual(ETutorialMobAction.Hold, Step.Mob.Action, "금군은 제자리에서 기다린다");
            Assert.Less(Data.HealthDemoDelay + Data.HealthDemoSeconds, Data.HealthReadSeconds, "끈이 다시 늘어난 뒤에 넘어간다");
            Assert.Less(Data.HealthDemoRatio, 1f, "시범에서 끈이 줄어든다");
        }

        [Test]
        public void Data_CombatTeachesLockOnBeforeParry()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            FTutorialGroup Combat = System.Array.Find(Data.Groups, G => G.bCombat);
            int LockOn = System.Array.FindIndex(Combat.Steps, S => S.Condition == ETutorialCondition.LockOn);
            int Parry = System.Array.FindIndex(Combat.Steps, S => S.Condition == ETutorialCondition.Parry);
            Assert.GreaterOrEqual(LockOn, 0, "락온 요소");
            Assert.Less(LockOn, Parry, "패링은 몸이 적을 향해야 하므로 락온을 먼저 가르친다");
            FTutorialStep Dodge = System.Array.Find(Combat.Steps, S => S.Condition == ETutorialCondition.PerfectDodge);
            Assert.IsFalse(string.IsNullOrWhiteSpace(Dodge.PartialDescription), "빗나간 회피를 알려 주는 문구");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.SkipHintText), "건너뛰기 안내");
        }

        [Test]
        public void Data_BossModalAndCoopHintAreFilled()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.AreNotEqual(ETutorialArea.None, Data.CancelArea, "G02를 지나면 남은 안내를 닫는다");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.ModalConfirmLabel), "확인 버튼 문구");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.ModalNextLabel), "다음 버튼 문구");
            Assert.Greater(Data.ModalConfirmBindings.Length, 0, "확인 키 바인딩");
            foreach (string Binding in Data.ModalConfirmBindings)
            {
                Assert.IsFalse(Binding.ToLowerInvariant().Contains("escape"), "Esc로는 모달을 닫지 않는다");
            }

            Assert.Greater(Data.ModalSortingOrder, Data.BubbleSortingOrder, "모달은 튜토리얼 말풍선 위");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.CoopHintTitle), "첫 연계 안내 제목");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.CoopHintMakerText), "표시를 만든 사람 문구");
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.CoopHintPartnerText), "동료 문구");
            Assert.AreNotEqual(Data.CoopHintMakerText, Data.CoopHintPartnerText, "두 사람 문구는 달라야 한다");
        }

        [Test]
        public void Data_ReviveHintAndDoorStep_AreFilled()
        {
            TutorialQuestData Data = AssetDatabase.LoadAssetAtPath<TutorialQuestData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsFalse(string.IsNullOrWhiteSpace(Data.ReviveHintTitle), "동료 깨우기 안내 제목");
            StringAssert.Contains("{0}", Data.ReviveHintFormat, "반경 자리");
            StringAssert.Contains("{1}", Data.ReviveHintFormat, "시간 자리");
            Assert.DoesNotThrow(() => string.Format(Data.ReviveHintFormat, 3f, 4f));

            FTutorialGroup Last = Data.Groups[Data.Groups.Length - 1];
            FTutorialStep LastStep = Last.Steps[Last.Steps.Length - 1];
            Assert.AreEqual(ETutorialCondition.DoorOpened, LastStep.Condition, "마지막 요소는 흥례문으로 가기 (그 뒤 FinishText)");
            Assert.AreEqual(ETutorialMobAction.Release, LastStep.Mob.Action);
        }
    }
}
