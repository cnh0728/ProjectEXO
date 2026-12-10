using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using Unity.Collections;
using Unity.Netcode;

namespace ProjectEXO.Networking.Flow
{
    public struct FLobbySajuEntry
    {
        public ulong ClientId;
        public ulong Chart;
    }

    // Lobby has no player objects yet, so who has confirmed a chart travels as one named message (DEC-192).
    // Client → host: own packed chart (0 = withdrawn). Host → clients: every connected id with its chart.
    // The chart is sent again by NetworkPlayer after spawn; this only gates the start button and shows the partner's day pillar.
    public sealed class LobbySajuRelay
    {
        public const string MessageName = "EXO.LobbySaju";
        public const int MaxEntries = 8;

        private readonly NetworkManager Manager;
        private readonly Dictionary<ulong, ulong> ServerCharts = new Dictionary<ulong, ulong>(MaxEntries);
        private readonly List<FLobbySajuEntry> Entries = new List<FLobbySajuEntry>(MaxEntries);
        private readonly List<ulong> Targets = new List<ulong>(MaxEntries);
        private bool bAttached;

        public event Action Changed;

        public IReadOnlyList<FLobbySajuEntry> Roster => Entries;

        public LobbySajuRelay(NetworkManager InManager)
        {
            Manager = InManager;
        }

        public void Attach()
        {
            if (bAttached || Manager == null || Manager.CustomMessagingManager == null) return;
            Manager.CustomMessagingManager.RegisterNamedMessageHandler(MessageName, HandleMessage);
            bAttached = true;
            Clear();
            if (Manager.IsServer) Broadcast();
        }

        public void Detach()
        {
            if (bAttached && Manager != null && Manager.CustomMessagingManager != null)
            {
                Manager.CustomMessagingManager.UnregisterNamedMessageHandler(MessageName);
            }

            bAttached = false;
            Clear();
        }

        public void SubmitLocal(ulong Chart)
        {
            if (!bAttached || Manager == null) return;
            if (Chart != 0UL && !SajuChartRules.TryUnpack(Chart, out _, out _)) return;
            if (Manager.IsServer)
            {
                ServerCharts[Manager.LocalClientId] = Chart;
                Broadcast();
                return;
            }

            using FastBufferWriter Writer = new FastBufferWriter(sizeof(ulong), Allocator.Temp);
            Writer.WriteValueSafe(Chart);
            Manager.CustomMessagingManager.SendNamedMessage(MessageName, NetworkManager.ServerClientId, Writer);
        }

        // Host only: call when someone joins or leaves so newcomers get the table and leavers drop out.
        public void Broadcast()
        {
            if (!bAttached || Manager == null || !Manager.IsServer) return;

            Entries.Clear();
            IReadOnlyList<ulong> Connected = Manager.ConnectedClientsIds;
            for (int I = 0; I < Connected.Count && Entries.Count < MaxEntries; I++)
            {
                ulong Id = Connected[I];
                Entries.Add(new FLobbySajuEntry { ClientId = Id, Chart = ServerCharts.TryGetValue(Id, out ulong Chart) ? Chart : 0UL });
            }

            PruneLeavers();
            Targets.Clear();
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].ClientId != Manager.LocalClientId) Targets.Add(Entries[I].ClientId);
            }

            if (Targets.Count > 0)
            {
                using FastBufferWriter Writer = new FastBufferWriter(1 + MaxEntries * sizeof(ulong) * 2, Allocator.Temp);
                WriteRoster(Writer, Entries);
                Manager.CustomMessagingManager.SendNamedMessage(MessageName, Targets, Writer);
            }

            Changed?.Invoke();
        }

        public ulong LocalChart => Find(Manager != null ? Manager.LocalClientId : ulong.MaxValue, out ulong Chart) ? Chart : 0UL;

        public bool TryGetPartner(out ulong Chart)
        {
            ulong Local = Manager != null ? Manager.LocalClientId : ulong.MaxValue;
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].ClientId == Local) continue;
                Chart = Entries[I].Chart;
                return true;
            }

            Chart = 0UL;
            return false;
        }

        public static bool AllConfirmed(IReadOnlyList<FLobbySajuEntry> Roster, int Needed)
        {
            if (Roster == null || Roster.Count < Needed) return false;
            for (int I = 0; I < Roster.Count; I++)
            {
                if (Roster[I].Chart == 0UL) return false;
            }

            return true;
        }

        public static void WriteRoster(FastBufferWriter Writer, IReadOnlyList<FLobbySajuEntry> Roster)
        {
            int Count = Math.Min(Roster.Count, MaxEntries);
            Writer.WriteValueSafe((byte)Count);
            for (int I = 0; I < Count; I++)
            {
                Writer.WriteValueSafe(Roster[I].ClientId);
                Writer.WriteValueSafe(Roster[I].Chart);
            }
        }

        public static bool TryReadRoster(FastBufferReader Reader, List<FLobbySajuEntry> Result)
        {
            Result.Clear();
            if (!Reader.TryBeginRead(1)) return false;
            Reader.ReadValue(out byte Count);
            if (Count > MaxEntries || !Reader.TryBeginRead(Count * sizeof(ulong) * 2)) return false;
            for (int I = 0; I < Count; I++)
            {
                Reader.ReadValue(out ulong Id);
                Reader.ReadValue(out ulong Chart);
                Result.Add(new FLobbySajuEntry { ClientId = Id, Chart = Chart });
            }

            return true;
        }

        private void HandleMessage(ulong SenderId, FastBufferReader Reader)
        {
            if (Manager.IsServer)
            {
                if (SenderId == Manager.LocalClientId || !Reader.TryBeginRead(sizeof(ulong))) return;
                Reader.ReadValue(out ulong Chart);
                // Anything that is not a real chart is dropped rather than trusted.
                if (Chart != 0UL && !SajuChartRules.TryUnpack(Chart, out _, out _)) return;
                ServerCharts[SenderId] = Chart;
                Broadcast();
                return;
            }

            if (SenderId != NetworkManager.ServerClientId || !TryReadRoster(Reader, Entries)) return;
            Changed?.Invoke();
        }

        private void PruneLeavers()
        {
            Targets.Clear();
            foreach (ulong Id in ServerCharts.Keys)
            {
                if (!Find(Id, out _)) Targets.Add(Id);
            }

            for (int I = 0; I < Targets.Count; I++) ServerCharts.Remove(Targets[I]);
            Targets.Clear();
        }

        private bool Find(ulong ClientId, out ulong Chart)
        {
            for (int I = 0; I < Entries.Count; I++)
            {
                if (Entries[I].ClientId != ClientId) continue;
                Chart = Entries[I].Chart;
                return true;
            }

            Chart = 0UL;
            return false;
        }

        private void Clear()
        {
            ServerCharts.Clear();
            Entries.Clear();
            Changed?.Invoke();
        }
    }
}
