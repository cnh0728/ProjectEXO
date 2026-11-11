using NUnit.Framework;
using ProjectEXO.Combat.Core;
using ProjectEXO.Save;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-01 추가] 체크포인트 스냅샷 JSON 직렬화 (Phase F, DEC-019). Handoff §6 F 완료 조건: 라운드트립 PASS.
    /// [2026-11-04 변경] Version 2(공유 인벤토리 Party)와 V1 → V2 마이그레이션 케이스 추가 (DESIGN-GAMEPLAY-INV-001 §7).
    /// </summary>
    public sealed class SnapshotSerializerTests
    {
        // 실제 V1 저장 파일 예시 (Checkpoint_Snapshot.md §6 Play 저장 기록: 호스트 토·마스크3·재화77·회복량25·슬롯1 / 게스트 금·마스크1·재화15)
        private const string V1TwoPlayerJson =
            "{\n" +
            "    \"Version\": 1,\n" +
            "    \"CheckpointIndex\": 1,\n" +
            "    \"SavedAtUtcTicks\": 638000000000000000,\n" +
            "    \"Players\": [\n" +
            "        { \"Element\": 3, \"EquippedSlot\": 1, \"UnlockedWeaponMask\": 3, \"Currency\": 77, \"ConsumableHealAmount\": 25.0 },\n" +
            "        { \"Element\": 4, \"EquippedSlot\": 0, \"UnlockedWeaponMask\": 1, \"Currency\": 15, \"ConsumableHealAmount\": 0.0 }\n" +
            "    ]\n" +
            "}";

        private static FCheckpointSnapshot MakeTwoPlayers()
        {
            return new FCheckpointSnapshot
            {
                Version = 0, // ToJson이 CurrentVersion으로 덮어써야 한다
                CheckpointIndex = 1,
                SavedAtUtcTicks = 638_000_000_000_000_000L,
                Party = new FPartySnapshot
                {
                    Items = new[]
                    {
                        new FItemStackSnapshot { ItemId = ItemIds.Currency, Count = 120 },
                        new FItemStackSnapshot { ItemId = ItemIds.Sword, Count = 1 },
                        new FItemStackSnapshot { ItemId = ItemIds.Bow, Count = 1 }
                    }
                },
                Players = new[]
                {
                    new FPlayerSnapshot { Element = 3, EquippedSlot = 1 },
                    new FPlayerSnapshot { Element = 4, EquippedSlot = 0 }
                }
            };
        }

        [Test]
        public void RoundTrip_TwoPlayers_PreservesEveryField()
        {
            string Json = SnapshotSerializer.ToJson(MakeTwoPlayers());

            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out ESnapshotLoadError Error), Is.True, Error.ToString());
            Assert.That(Loaded.Version, Is.EqualTo(SnapshotSerializer.CurrentVersion));
            Assert.That(SnapshotSerializer.CurrentVersion, Is.EqualTo(2));
            Assert.That(Loaded.CheckpointIndex, Is.EqualTo(1));
            Assert.That(Loaded.SavedAtUtcTicks, Is.EqualTo(638_000_000_000_000_000L));
            Assert.That(Loaded.PlayerCount, Is.EqualTo(2));
            Assert.That(Loaded.Players[0].Element, Is.EqualTo(3));
            Assert.That(Loaded.Players[0].EquippedSlot, Is.EqualTo(1), "장착 슬롯은 플레이어별로 유지");
            Assert.That(Loaded.Players[1].Element, Is.EqualTo(4));
            Assert.That(Loaded.Players[1].EquippedSlot, Is.EqualTo(0));
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(120));
            Assert.That(Loaded.Party.GetCount(ItemIds.Sword), Is.EqualTo(1));
            Assert.That(Loaded.Party.GetCount(ItemIds.Bow), Is.EqualTo(1));
            Assert.That(Loaded.Party.GetCount(ItemIds.Potion), Is.EqualTo(0), "회복약은 저장하지 않음");
        }

        [Test]
        public void ToJson_WritesCurrentVersion_AndNullPlayersBecomesEmptyArray()
        {
            string Json = SnapshotSerializer.ToJson(new FCheckpointSnapshot { Version = 99, CheckpointIndex = 0, Players = null });

            Assert.That(Json, Does.Contain("\"Version\": " + SnapshotSerializer.CurrentVersion));
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Players, Is.Not.Null);
            Assert.That(Loaded.PlayerCount, Is.EqualTo(0));
            Assert.That(Loaded.Party.Items, Is.Not.Null);
        }

        [Test]
        public void ToJson_ZeroesLegacyPlayerFields_SoV1ValuesNeverLeakIntoV2()
        {
            FCheckpointSnapshot Source = MakeTwoPlayers();
            Source.Players[0].Currency = 500;
            Source.Players[0].UnlockedWeaponMask = 3;
            Source.Players[0].ConsumableHealAmount = 50f;

            string Json = SnapshotSerializer.ToJson(Source);
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Players[0].Currency, Is.EqualTo(0));
            Assert.That(Loaded.Players[0].UnlockedWeaponMask, Is.EqualTo(0));
            Assert.That(Loaded.Players[0].ConsumableHealAmount, Is.EqualTo(0f));
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(120), "Party 값은 그대로");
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
            Assert.That(Loaded.Party.GetCount(ItemIds.Sword), Is.EqualTo(1), "V1 마이그레이션은 플레이어가 없어도 검 기본 보유");
        }

        [Test]
        public void TryFromJson_PlayerMissingFields_DefaultToZero()
        {
            string Json = "{\"Version\": 2, \"CheckpointIndex\": 1, \"Players\": [{\"EquippedSlot\": 1}]}";

            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.TryGetPlayer(0, out FPlayerSnapshot Player), Is.True);
            Assert.That(Player.EquippedSlot, Is.EqualTo(1));
            Assert.That(Player.Element, Is.EqualTo(0));
            Assert.That(Loaded.TryGetPlayer(1, out _), Is.False, "게스트 슬롯이 없으면 false");
            Assert.That(Loaded.Party.Items, Is.Not.Null);
        }

        [Test]
        public void RoundTrip_OnePlayer_KeepsSingleSlot()
        {
            FCheckpointSnapshot Source = MakeTwoPlayers();
            Source.Players = new[] { Source.Players[0] };

            string Json = SnapshotSerializer.ToJson(Source);
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.PlayerCount, Is.EqualTo(1));
            Assert.That(Loaded.Players[0].EquippedSlot, Is.EqualTo(1));
        }

        // ---- V1 → V2 마이그레이션 (DESIGN-GAMEPLAY-INV-001 §7) ----

        [Test]
        public void MigrateV1_RealExampleFile_MergesCurrency_BowIfAnyoneHadIt_KeepsEquippedSlots()
        {
            Assert.That(SnapshotSerializer.TryFromJson(V1TwoPlayerJson, out FCheckpointSnapshot Loaded, out ESnapshotLoadError Error), Is.True, Error.ToString());

            Assert.That(Loaded.Version, Is.EqualTo(2));
            Assert.That(Loaded.CheckpointIndex, Is.EqualTo(1));
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(92), "플레이어별 엽전 77+15를 합산");
            Assert.That(Loaded.Party.GetCount(ItemIds.Sword), Is.EqualTo(1), "검 기본 보유");
            Assert.That(Loaded.Party.GetCount(ItemIds.Bow), Is.EqualTo(1), "호스트가 활을 가졌으면 공유 활 보유");
            Assert.That(Loaded.Party.GetCount(ItemIds.Potion), Is.EqualTo(0), "회복약은 저장/이전하지 않음");
            Assert.That(Loaded.Players[0].EquippedSlot, Is.EqualTo(1), "장착 슬롯은 플레이어별 유지");
            Assert.That(Loaded.Players[0].Element, Is.EqualTo(3));
            Assert.That(Loaded.Players[1].EquippedSlot, Is.EqualTo(0));
            Assert.That(Loaded.Players[0].Currency, Is.EqualTo(0), "레거시 필드는 비워진다");
            Assert.That(Loaded.Players[1].UnlockedWeaponMask, Is.EqualTo(0));
        }

        [Test]
        public void MigrateV1_GuestOnlyHadBow_StillGrantsSharedBow()
        {
            string Json = "{\"Version\": 1, \"CheckpointIndex\": 0, \"Players\": [{\"UnlockedWeaponMask\": 1, \"Currency\": 5}, {\"UnlockedWeaponMask\": 3, \"Currency\": 0}]}";
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Party.GetCount(ItemIds.Bow), Is.EqualTo(1));
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(5));
        }

        [Test]
        public void MigrateV1_NobodyHadBow_NoBowAndNoZeroCurrencyEntry()
        {
            string Json = "{\"Version\": 1, \"CheckpointIndex\": 0, \"Players\": [{\"UnlockedWeaponMask\": 1, \"Currency\": 0}, {\"UnlockedWeaponMask\": 1}]}";
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Party.GetCount(ItemIds.Bow), Is.EqualTo(0));
            Assert.That(Loaded.Party.GetCount(ItemIds.Sword), Is.EqualTo(1));
            Assert.That(Loaded.Party.ItemCount, Is.EqualTo(1), "검만 (엽전 0은 항목을 만들지 않음)");
        }

        [Test]
        public void MigrateV1_CurrencyOverflowAndNegative_AreClamped()
        {
            string Json = "{\"Version\": 1, \"CheckpointIndex\": 0, \"Players\": [{\"Currency\": 2000000000}, {\"Currency\": 2000000000}, {\"Currency\": -50}]}";
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(int.MaxValue), "int 상한으로 고정, 음수는 무시");
        }

        [Test]
        public void MigrateV1_LoadSaveLoad_DoesNotDoubleCountCurrency()
        {
            Assert.That(SnapshotSerializer.TryFromJson(V1TwoPlayerJson, out FCheckpointSnapshot First, out _), Is.True);
            string V2Json = SnapshotSerializer.ToJson(First);

            Assert.That(SnapshotSerializer.TryFromJson(V2Json, out FCheckpointSnapshot Second, out _), Is.True);
            Assert.That(SnapshotSerializer.TryFromJson(SnapshotSerializer.ToJson(Second), out FCheckpointSnapshot Third, out _), Is.True);
            Assert.That(Second.Party.GetCount(ItemIds.Currency), Is.EqualTo(92));
            Assert.That(Third.Party.GetCount(ItemIds.Currency), Is.EqualTo(92), "여러 번 저장·불러와도 재화가 늘지 않는다");
            Assert.That(Third.Version, Is.EqualTo(2));
        }

        // [2026-11-11 추가] 명식 8글자 저장 (DEC-059). 필드 추가뿐이라 Version은 2 그대로다.
        [Test]
        public void RoundTrip_SajuChart_IsPreserved_AndOldFilesReadAsNoChart()
        {
            FSajuChart Chart = SajuChartRules.Build(17, EEarthlyBranch.Sin, 41, EEarthlyBranch.Myo); // 기획안 4-7 예시: 辛巳 / 丙申 / 乙巳 / 己卯
            long Packed = unchecked((long)SajuChartRules.Pack(Chart, true));
            FCheckpointSnapshot Snapshot = MakeTwoPlayers();
            Snapshot.Players[0].SajuChart = Packed;

            Assert.That(SnapshotSerializer.TryFromJson(SnapshotSerializer.ToJson(Snapshot), out FCheckpointSnapshot Loaded, out ESnapshotLoadError Error), Is.True, Error.ToString());
            Assert.That(Loaded.Players[0].SajuChart, Is.EqualTo(Packed));
            Assert.That(SajuChartRules.TryUnpack(unchecked((ulong)Loaded.Players[0].SajuChart), out FSajuChart LoadedChart, out bool bBirth), Is.True);
            Assert.That(LoadedChart.ToString(), Is.EqualTo(Chart.ToString()));
            Assert.That(bBirth, Is.True);
            Assert.That(Loaded.Players[1].SajuChart, Is.EqualTo(0L), "명식을 넣지 않은 플레이어");

            // 명식 필드가 없던 파일(V1·V2)은 0 = 명식 없음으로 읽힌다 → 호스트가 저장값을 건너뛰고 새로 확정한 명식을 쓴다
            Assert.That(SnapshotSerializer.TryFromJson(V1TwoPlayerJson, out FCheckpointSnapshot Old, out _), Is.True);
            Assert.That(Old.Players[0].SajuChart, Is.EqualTo(0L));
            Assert.That(SajuChartRules.TryUnpack(unchecked((ulong)Old.Players[0].SajuChart), out _, out _), Is.False);
        }

        [Test]
        public void LoadV2_WithStrayLegacyPlayerCurrency_IsNotMerged()
        {
            // 손으로 고친 V2 파일에 레거시 필드가 남아 있어도 다시 합산하지 않는다 (마이그레이션은 Version < 2에서만)
            string Json = "{\"Version\": 2, \"CheckpointIndex\": 0, \"Party\": {\"Items\": [{\"ItemId\": 1, \"Count\": 10}]}, \"Players\": [{\"Currency\": 999, \"UnlockedWeaponMask\": 3}]}";
            Assert.That(SnapshotSerializer.TryFromJson(Json, out FCheckpointSnapshot Loaded, out _), Is.True);
            Assert.That(Loaded.Party.GetCount(ItemIds.Currency), Is.EqualTo(10));
            Assert.That(Loaded.Party.GetCount(ItemIds.Bow), Is.EqualTo(0));
        }
    }
}
