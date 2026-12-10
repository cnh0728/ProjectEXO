using System.Collections.Generic;
using NUnit.Framework;
using ProjectEXO.Networking.Flow;
using Unity.Collections;
using Unity.Netcode;

namespace ProjectEXO.Tests.EditMode
{
    public sealed class LobbySajuRelayTests
    {
        [Test]
        public void Roster_WriteThenRead_KeepsEveryEntry()
        {
            List<FLobbySajuEntry> Source = new List<FLobbySajuEntry>
            {
                new FLobbySajuEntry { ClientId = 0UL, Chart = 0x1_2345_6789UL },
                new FLobbySajuEntry { ClientId = 7UL, Chart = 0UL }
            };
            List<FLobbySajuEntry> Read = new List<FLobbySajuEntry>();

            using (FastBufferWriter Writer = new FastBufferWriter(64, Allocator.Temp))
            {
                LobbySajuRelay.WriteRoster(Writer, Source);
                Assert.AreEqual(1 + 2 * 16, Writer.Length, "1 byte count + 16 bytes per player");
                using FastBufferReader Reader = new FastBufferReader(Writer, Allocator.Temp);
                Assert.IsTrue(LobbySajuRelay.TryReadRoster(Reader, Read));
            }

            Assert.AreEqual(Source, Read);
        }

        [Test]
        public void Roster_CountAboveCap_IsRejected()
        {
            List<FLobbySajuEntry> Read = new List<FLobbySajuEntry>();
            using FastBufferWriter Writer = new FastBufferWriter(8, Allocator.Temp);
            Writer.WriteValueSafe((byte)(LobbySajuRelay.MaxEntries + 1));
            using FastBufferReader Reader = new FastBufferReader(Writer, Allocator.Temp);
            Assert.IsFalse(LobbySajuRelay.TryReadRoster(Reader, Read));
            Assert.AreEqual(0, Read.Count);
        }

        [Test]
        public void AllConfirmed_NeedsEnoughPlayersAndEveryChart()
        {
            List<FLobbySajuEntry> Roster = new List<FLobbySajuEntry> { new FLobbySajuEntry { ClientId = 0UL, Chart = 5UL } };
            Assert.IsFalse(LobbySajuRelay.AllConfirmed(Roster, 2), "partner not in yet");
            Assert.IsTrue(LobbySajuRelay.AllConfirmed(Roster, 1), "solo debug");

            Roster.Add(new FLobbySajuEntry { ClientId = 1UL, Chart = 0UL });
            Assert.IsFalse(LobbySajuRelay.AllConfirmed(Roster, 2), "partner still writing");

            Roster[1] = new FLobbySajuEntry { ClientId = 1UL, Chart = 9UL };
            Assert.IsTrue(LobbySajuRelay.AllConfirmed(Roster, 2));
        }
    }
}
