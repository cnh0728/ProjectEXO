using NUnit.Framework;
using ProjectEXO.Save;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>[2026-11-01 추가] 체크포인트 스냅샷 JSON 직렬화 (Phase F, DEC-019). Handoff §6 F 완료 조건: 라운드트립 PASS.</summary>
    public sealed class SnapshotSerializerTests
    {
        private static FCheckpointSnapshot MakeTwoPlayers()
        {
            return new FCheckpointSnapshot
            {
                Version = 0, // ToJson이 CurrentVersion으로 덮어써야 한다
                CheckpointIndex = 1,
                SavedAtUtcTicks = 638_000_000_000_000_000L,
                Players = new[]
                {
                    new FPlayerSnapshot { Element = 3, EquippedSlot = 1, UnlockedWeaponMask = 3, Currency = 120, ConsumableHealAmount = 50f },
                    new FPlayerSnapshot { Element = 4, EquippedSlot = 0, UnlockedWeaponMask = 1, Currency = 15, ConsumableHealAmount = 0f }
                }
            };
        }

        [Test]
        public void RoundTrip_TwoPlayers_PreservesEveryField()
        {
            string Json = SnapshotSerializer.ToJson(MakeTwoPlayers());

            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out ESnapshotLoadError Error), Is.True, Error.ToString());
            Assert.That(Loaded.Version, Is.EqualTo(SnapshotSerializer.CurrentVersion));
            Assert.That(Loaded.CheckpointIndex, Is.EqualTo(1));
            Assert.That(Loaded.SavedAtUtcTicks, Is.EqualTo(638_000_000_000_000_000L));
            Assert.That(Loaded.PlayerCount, Is.EqualTo(2));
            Assert.That(Loaded.Players[0].Element, Is.EqualTo(3));
            Assert.That(Loaded.Players[0].EquippedSlot, Is.EqualTo(1));
            Assert.That(Loaded.Players[0].UnlockedWeaponMask, Is.EqualTo(3));
            Assert.That(Loaded.Players[0].Currency, Is.EqualTo(120));
            Assert.That(Loaded.Players[0].ConsumableHealAmount, Is.EqualTo(50f));
            Assert.That(Loaded.Players[1].Element, Is.EqualTo(4));
            Assert.That(Loaded.Players[1].Currency, Is.EqualTo(15));
        }

        [Test]
        public void ToJson_WritesCurrentVersion_AndNullPlayersBecomesEmptyArray()
        {
            string Json = SnapshotSerializer.ToJson(new FCheckpointSnapshot { Version = 99, CheckpointIndex = 0, Players = null });

            Assert.That(Json, Does.Contain("\"Version\": " + SnapshotSerializer.CurrentVersion));
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Players, Is.Not.Null);
            Assert.That(Loaded.PlayerCount, Is.EqualTo(0));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void TryFromJson_Empty_ReturnsFalse(string Json)
        {
            Assert.That(SnapshotSerializer.TryFromJson(Json, out _, out ESnapshotLoadError Error), Is.False);
            Assert.That(Error, Is.EqualTo(ESnapshotLoadError.Empty));
        }

        [Test]
        public void TryFromJson_Malformed_ReturnsFalse_WithoutThrowing()
        {
            Assert.That(SnapshotSerializer.TryFromJson("{\"Version\": 1, \"Players\": [", out _, out ESnapshotLoadError Error), Is.False);
            Assert.That(Error, Is.EqualTo(ESnapshotLoadError.Malformed));
        }

        [Test]
        public void TryFromJson_MissingVersion_IsInvalid()
        {
            Assert.That(SnapshotSerializer.TryFromJson("{\"CheckpointIndex\": 1}", out _, out ESnapshotLoadError Error), Is.False);
            Assert.That(Error, Is.EqualTo(ESnapshotLoadError.InvalidVersion));
        }

        [Test]
        public void TryFromJson_NewerVersion_IsRejected()
        {
            string Json = "{\"Version\": " + (SnapshotSerializer.CurrentVersion + 1) + ", \"CheckpointIndex\": 1, \"Players\": []}";
            Assert.That(SnapshotSerializer.TryFromJson(Json, out _, out ESnapshotLoadError Error), Is.False);
            Assert.That(Error, Is.EqualTo(ESnapshotLoadError.NewerVersion));
        }

        [Test]
        public void TryFromJson_MissingFields_AreFilledWithDefaults()
        {
            // 구버전·수작업 파일: Players 없음, 음수 인덱스
            string Json = "{\"Version\": 1, \"CheckpointIndex\": -3}";

            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out ESnapshotLoadError Error), Is.True, Error.ToString());
            Assert.That(Loaded.Players, Is.Not.Null);
            Assert.That(Loaded.PlayerCount, Is.EqualTo(0));
            Assert.That(Loaded.CheckpointIndex, Is.EqualTo(0));
            Assert.That(Loaded.TryGetPlayer(0, out _), Is.False);
        }

        [Test]
        public void TryFromJson_PlayerMissingFields_DefaultToZero()
        {
            string Json = "{\"Version\": 1, \"CheckpointIndex\": 1, \"Players\": [{\"Currency\": 7}]}";

            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.TryGetPlayer(0, out FPlayerSnapshot Player), Is.True);
            Assert.That(Player.Currency, Is.EqualTo(7));
            Assert.That(Player.Element, Is.EqualTo(0));
            Assert.That(Player.UnlockedWeaponMask, Is.EqualTo(0));
            Assert.That(Loaded.TryGetPlayer(1, out _), Is.False, "게스트 슬롯이 없으면 false");
        }

        [Test]
        public void RoundTrip_OnePlayer_KeepsSingleSlot()
        {
            FCheckpointSnapshot Source = MakeTwoPlayers();
            Source.Players = new[] { Source.Players[0] };

            string Json = SnapshotSerializer.ToJson(Source);
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.PlayerCount, Is.EqualTo(1));
            Assert.That(Loaded.Players[0].UnlockedWeaponMask, Is.EqualTo(3));
        }
    }
}
