using NUnit.Framework;
using ProjectEXO.Gameplay;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-02 추가] 슬롯 배정·닉네임 확정 규칙 (DEC-022).</summary>
    public sealed class PlayerIdentityRulesTests
    {
        [Test]
        public void FindLowestFreeSlot_NoneUsed_ReturnsOne()
        {
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(new int[0]), Is.EqualTo(1));
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(null), Is.EqualTo(1));
        }

        [Test]
        public void FindLowestFreeSlot_HostHoldsOne_ReturnsTwo()
        {
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(new[] { 1 }), Is.EqualTo(2));
        }

        [Test]
        public void FindLowestFreeSlot_GuestLeftAndRejoins_ReusesFreedSlot()
        {
            // 호스트(1)·게스트(2) → 게스트 퇴장으로 2가 빔 → 재접속 시 2를 다시 받는다 (중복 없음)
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(new[] { 1 }), Is.EqualTo(2));
            // 슬롯 1만 비어 있으면(이론상) 1을 준다
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(new[] { 2 }), Is.EqualTo(1));
            Assert.That(PlayerIdentityRules.FindLowestFreeSlot(new[] { 1, 2 }), Is.EqualTo(3));
        }

        [Test]
        public void ResolveNickname_EmptyRequest_ReturnsDefaultWithSlot()
        {
            Assert.That(PlayerIdentityRules.ResolveNickname(string.Empty, 1), Is.EqualTo("Player 1"));
            Assert.That(PlayerIdentityRules.ResolveNickname(null, 2), Is.EqualTo("Player 2"));
            Assert.That(PlayerIdentityRules.ResolveNickname("   ", 2), Is.EqualTo("Player 2"));
        }

        [Test]
        public void ResolveNickname_ValidRequest_IsTrimmedAndKept()
        {
            Assert.That(PlayerIdentityRules.ResolveNickname("  화수목토 ", 1), Is.EqualTo("화수목토"));
            Assert.That(PlayerIdentityRules.ResolveNickname("Hero", 2), Is.EqualTo("Hero"));
        }

        [Test]
        public void ResolveNickname_TooLongOrControlChars_FallsBackToDefault()
        {
            string TooLong = new string('a', PlayerIdentityRules.MaxNicknameLength + 1);
            Assert.That(PlayerIdentityRules.ResolveNickname(TooLong, 1), Is.EqualTo("Player 1"));
            Assert.That(PlayerIdentityRules.ResolveNickname("bad\nname", 1), Is.EqualTo("Player 1"));
            // 16자 이하여도 UTF-8 바이트 상한(61)을 넘으면 거부: 4바이트 문자 16개 = 64바이트
            string Emoji16 = string.Concat(System.Linq.Enumerable.Repeat("\U0001F600", 16));
            Assert.That(PlayerIdentityRules.ResolveNickname(Emoji16, 2), Is.EqualTo("Player 2"));
        }

        [Test]
        public void TryNormalizeNickname_MaxLengthKorean_FitsByteLimit()
        {
            string Korean16 = new string('가', PlayerIdentityRules.MaxNicknameLength); // 3바이트 × 16 = 48
            Assert.That(PlayerIdentityRules.TryNormalizeNickname(Korean16, out string Normalized), Is.True);
            Assert.That(Normalized, Is.EqualTo(Korean16));
        }
    }
}
