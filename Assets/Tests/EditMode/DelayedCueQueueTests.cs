using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-02 추가] 연출 지연 예약 큐 (PlayerFeedbackPlayer.PlayDelayed의 순수 부분).</summary>
    public sealed class DelayedCueQueueTests
    {
        private static FDelayedCue Make(EFeedbackCue Cue, float Due) => new FDelayedCue { Cue = Cue, DueTime = Due, Position = Vector3.zero, bReplicate = true };

        [Test]
        public void PopDue_ReturnsEarliestDueFirst_AndNothingBeforeTime()
        {
            DelayedCueQueue Queue = new DelayedCueQueue(4);
            Queue.TryAdd(Make(EFeedbackCue.AttackHit, 2f));
            Queue.TryAdd(Make(EFeedbackCue.Jump, 1f));
            Queue.TryAdd(Make(EFeedbackCue.ItemUse, 3f));

            Assert.That(Queue.TryPopDue(0.5f, out _), Is.False);
            Assert.That(Queue.TryPopDue(2.5f, out FDelayedCue First), Is.True);
            Assert.That(First.Cue, Is.EqualTo(EFeedbackCue.Jump));
            Assert.That(Queue.TryPopDue(2.5f, out FDelayedCue Second), Is.True);
            Assert.That(Second.Cue, Is.EqualTo(EFeedbackCue.AttackHit));
            Assert.That(Queue.TryPopDue(2.5f, out _), Is.False, "3초 항목은 아직");
            Assert.That(Queue.PendingCount, Is.EqualTo(1));
        }

        [Test]
        public void TryAdd_RejectsWhenFull_WithoutEvicting()
        {
            DelayedCueQueue Queue = new DelayedCueQueue(2);
            Assert.That(Queue.TryAdd(Make(EFeedbackCue.Jump, 1f)), Is.True);
            Assert.That(Queue.TryAdd(Make(EFeedbackCue.Jump, 1f)), Is.True);
            Assert.That(Queue.TryAdd(Make(EFeedbackCue.ParrySuccess, 0f)), Is.False);
            Assert.That(Queue.PendingCount, Is.EqualTo(2));
        }

        [Test]
        public void Clear_RemovesEverything()
        {
            DelayedCueQueue Queue = new DelayedCueQueue(3);
            Queue.TryAdd(Make(EFeedbackCue.Jump, 0f));
            Queue.Clear();
            Assert.That(Queue.PendingCount, Is.EqualTo(0));
            Assert.That(Queue.TryPopDue(100f, out _), Is.False);
        }

        [Test]
        public void Capacity_MinimumOne()
        {
            Assert.That(new DelayedCueQueue(0).Capacity, Is.EqualTo(1));
        }
    }
}
