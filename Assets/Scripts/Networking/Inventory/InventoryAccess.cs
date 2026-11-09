using System;
using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using Unity.Netcode;

namespace ProjectEXO.Networking
{
    /// <summary>UI 슬롯 한 칸에 필요한 값. UI는 NetworkList를 모르고 이 구조체만 본다.</summary>
    public struct FInventorySlotInfo
    {
        public ItemData Item;
        /// <summary>공유 보유 수량 (0이면 미보유).</summary>
        public int Count;
        public bool bOwned;
        /// <summary>로컬 플레이어가 지금 장착 중인가 (장비만).</summary>
        public bool bEquippedByLocal;
        /// <summary>[2026-11-08 추가] 동료 플레이어가 지금 장착 중인가 (장비만, 동기화된 EquippedSlot 읽기 전용).</summary>
        public bool bEquippedByPartner;
        /// <summary>[2026-11-08 추가] 내·동료 참가 순서 슬롯 (1·2, 없으면 0). 배지 "P1 장착 중 / P2 사용 중"에 쓴다.</summary>
        public int LocalSlot;
        public int PartnerSlot;
        /// <summary>
        /// [2026-11-08 변경] DEC-054: 보유 수량만큼 동료가 이미 장착 중이라 내가 장착할 수 없는가 (자물쇠 + 버튼 비활성).
        /// </summary>
        public bool bLockedByPartner;
        /// <summary>[2026-11-08 추가] 지금 이 장비를 장착 중인 플레이어 수 (나 + 동료). 상세 "사용 중 N".</summary>
        public int HolderCount;
        public bool bCanUse;
        public bool bCanEquip;
        /// <summary>[2026-11-09 추가] 지금 드롭할 수 있는 개수 (장비는 보유 − 장착 중, 물약은 보유 수량, DropPrefab이 없으면 0). 드래그 시작 가능 여부는 <see cref="bCanDrop"/>.</summary>
        public int DroppableCount;
        public bool bCanDrop;
    }

    /// <summary>[2026-11-08 추가] 헤더 칩·우리 사주 탭이 읽는 파티원 한 명의 값 (동기화된 NetworkVariable 읽기 전용).</summary>
    public struct FPartyMemberInfo
    {
        public bool bPresent;
        public bool bIsLocal;
        /// <summary>참가 순서 슬롯 (1·2, 미배정 0).</summary>
        public int Slot;
        public string Nickname;
        public EFiveElement Element;
        public EPlayerSkill PrimarySkill;
    }

    /// <summary>
    /// [2026-11-04 추가] 접근 계층 (DESIGN-GAMEPLAY-INV-001 §4, 요청 §12): 공유 인벤토리 + 로컬 플레이어 상태를 합쳐 UI에 필요한 값만 준다.
    /// 인터페이스·추상 클래스 없는 평범한 클래스다. UI(InventoryView)는 이 클래스만 읽고 호출한다 —
    /// NetworkList·NetworkVariable을 직접 보거나 쓰지 않는다. 개인/혼합형 인벤토리로 바꿀 때는 이 클래스가 읽는 출처만 바꾸면 UI 프리팹을 그대로 쓴다.
    /// 요청 함수는 호스트 검증 경로(UseItemRpc, 장착 검증)로 간다. 여기서는 수량을 바꾸지 않는다.
    /// [2026-11-08 변경] 탭(EInventoryTab)·엽전 조회 제거 → 섹션(<see cref="EInventorySection"/>)별 목록. 동료 플레이어의 장착·오행·닉네임을 읽어
    /// 장비 배지·우리 사주 탭에 준다. 동료 값은 이벤트가 없어 UI가 열려 있는 동안 <see cref="PollRemoteState"/>로 바뀜을 감지한다 (할당 없음).
    /// </summary>
    public sealed class InventoryAccess : IDisposable
    {
        private PartyInventory Subscribed;
        private bool bSubscribedLocal;
        private int LastRemoteSignature;

        /// <summary>공유 수량이나 로컬·동료 상태가 바뀌었다 (UI 갱신 트리거).</summary>
        public event Action Changed;

        private static PartyInventory Inventory => PartyInventory.Instance;
        private static NetworkPlayer LocalPlayer => NetworkPlayer.Local;

        public bool bIsReady => Inventory != null && Inventory.IsSpawned && LocalPlayer != null && LocalPlayer.IsSpawned;

        /// <summary>인벤토리/플레이어가 스폰될 수 있으므로 UI가 열릴 때마다 호출해 구독 대상을 맞춘다.</summary>
        public void Refresh()
        {
            if (!bSubscribedLocal)
            {
                bSubscribedLocal = true;
                NetworkPlayer.LocalStateChanged += OnSourceChanged; // 로컬 장착 슬롯·사망 상태 변화
            }

            PartyInventory Current = Inventory;
            if (Subscribed == Current)
            {
                return;
            }

            if (Subscribed != null)
            {
                Subscribed.Changed -= OnSourceChanged;
            }

            Subscribed = Current;
            if (Subscribed != null)
            {
                Subscribed.Changed += OnSourceChanged;
            }

            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (bSubscribedLocal)
            {
                bSubscribedLocal = false;
                NetworkPlayer.LocalStateChanged -= OnSourceChanged;
            }

            if (Subscribed != null)
            {
                Subscribed.Changed -= OnSourceChanged;
                Subscribed = null;
            }
        }

        private void OnSourceChanged()
        {
            Changed?.Invoke();
        }

        // ---- 조회 ----

        public int GetCount(int ItemId)
        {
            return Inventory != null ? Inventory.GetCount(ItemId) : 0;
        }

        /// <summary>[2026-11-08 추가] 획득 아이템 격자 칸 수 (PartyInventory 데이터). 인벤토리가 아직 없으면 0 → UI는 자기 기본값을 쓴다.</summary>
        public int LootSlotCapacity => Inventory != null ? Inventory.LootSlotCapacity : 0;

        /// <summary>[2026-11-08 변경] 섹션 안에서 보유 중인 아이템 종류 수 ("획득 아이템 N / 칸 수" 표시용). 공유 인벤토리에서 읽기만 한다.</summary>
        public int CountOwnedKinds(EInventorySection Section)
        {
            PartyInventory Source = Inventory;
            if (Source == null || Source.ItemCatalog == null)
            {
                return 0;
            }

            int Total = 0;
            IReadOnlyList<ItemData> Items = Source.ItemCatalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item != null && InventoryRules.TryGetSection(Item.Kind, out EInventorySection ItemSection) && ItemSection == Section && Source.Has(Item.Id))
                {
                    Total++;
                }
            }

            return Total;
        }

        /// <summary>섹션에 속한 아이템 목록을 <paramref name="Result"/>에 채운다 (카탈로그 순서, 미보유 항목은 흐리게 표시되도록 포함). 재화는 화면에 없다.</summary>
        public void BuildSection(EInventorySection Section, List<FInventorySlotInfo> Result)
        {
            Result.Clear();
            PartyInventory Source = Inventory;
            if (Source == null || Source.ItemCatalog == null)
            {
                return;
            }

            IReadOnlyList<ItemData> Items = Source.ItemCatalog.Items;
            for (int I = 0; I < Items.Count; I++)
            {
                ItemData Item = Items[I];
                if (Item == null || !InventoryRules.TryGetSection(Item.Kind, out EInventorySection ItemSection) || ItemSection != Section)
                {
                    continue;
                }

                Result.Add(GetSlotInfo(Item));
            }
        }

        public FInventorySlotInfo GetSlotInfo(ItemData Item)
        {
            FInventorySlotInfo Info = new FInventorySlotInfo { Item = Item };
            if (Item == null)
            {
                return Info;
            }

            Info.Count = GetCount(Item.Id);
            Info.bOwned = Info.Count > 0;
            NetworkPlayer Player = LocalPlayer;
            NetworkPlayer Partner = FindPartner(Player);
            Info.LocalSlot = Player != null ? Player.Slot : 0;
            Info.PartnerSlot = Partner != null ? Partner.Slot : 0;
            Info.bEquippedByLocal = Player != null && Item.bEquippable && Player.EquippedItemId == Item.Id;
            Info.bEquippedByPartner = Partner != null && Item.bEquippable && Partner.EquippedItemId == Item.Id;
            // [2026-11-08 변경] DEC-054 수량 기준 점유: 동료가 장착 중인 수가 보유 수량 이상이면 잠금 (소유자 측 TryEquipSlot·호스트 검증과 같은 규칙)
            Info.HolderCount = (Info.bEquippedByLocal ? 1 : 0) + (Info.bEquippedByPartner ? 1 : 0);
            Info.bLockedByPartner = Info.bOwned && Item.bEquippable && InventoryRules.IsEquipLocked(Info.Count, Info.bEquippedByPartner ? 1 : 0, Info.bEquippedByLocal);
            Info.bCanUse = Info.bOwned && Item.bUsable && Item.Kind == EItemKind.Consumable && Player != null && !Player.bIsDead;
            Info.bCanEquip = Info.bOwned && Item.bEquippable && Player != null && !Info.bEquippedByLocal && !Info.bLockedByPartner && Player.HasWeaponSlotFor(Item.Id);
            // [2026-11-09 추가] 드롭: 장착 중인 개수(나 + 동료)는 뺀다. 호스트(PartyInventory.ServerTryDrop)가 같은 규칙으로 최종 판정한다
            Info.DroppableCount = Item.bDroppable ? InventoryRules.ResolveDropAmount(Info.Count, Info.HolderCount, Item.bEquippable, Info.Count) : 0;
            Info.bCanDrop = Info.DroppableCount > 0 && Player != null && !Player.bIsDead;
            return Info;
        }

        /// <summary>[2026-11-08 추가] 내 정보 (헤더 칩·우리 사주 탭). 없으면 bPresent=false.</summary>
        public FPartyMemberInfo GetLocalMember()
        {
            return MakeMember(LocalPlayer, true);
        }

        /// <summary>[2026-11-08 추가] 동료 정보. 접속 전이면 bPresent=false → UI는 "미정"을 보여 준다.</summary>
        public FPartyMemberInfo GetPartnerMember()
        {
            return MakeMember(FindPartner(LocalPlayer), false);
        }

        private static FPartyMemberInfo MakeMember(NetworkPlayer Player, bool bIsLocal)
        {
            FPartyMemberInfo Member = new FPartyMemberInfo { bIsLocal = bIsLocal };
            if (Player == null || !Player.IsSpawned)
            {
                return Member;
            }

            Member.bPresent = true;
            Member.Slot = Player.Slot;
            Member.Nickname = Player.Nickname.Value.ToString();
            Member.Element = Player.Element;
            Member.PrimarySkill = Player.PrimarySkill;
            return Member;
        }

        /// <summary>
        /// [2026-11-08 추가] 동료 플레이어: 스폰돼 있고 내가 소유하지 않은 플레이어 오브젝트 (CombatHud와 같은 기준). 매 호출 검색 — 플레이어는 최대 2명.
        /// </summary>
        private static NetworkPlayer FindPartner(NetworkPlayer Local)
        {
            NetworkManager Manager = NetworkManager.Singleton;
            if (Local == null || Manager == null || Manager.SpawnManager == null)
            {
                return null;
            }

            IReadOnlyList<NetworkObject> Players = Manager.SpawnManager.PlayerObjects;
            for (int I = 0; I < Players.Count; I++)
            {
                NetworkObject Candidate = Players[I];
                if (Candidate != null && Candidate.TryGetComponent(out NetworkPlayer Other) && Other.IsSpawned && !Other.IsOwner && Other != Local)
                {
                    return Other;
                }
            }

            return null;
        }

        /// <summary>
        /// [2026-11-08 추가] 동료 장착·오행·닉네임·슬롯과 내 오행·슬롯은 변경 이벤트가 없으므로 UI가 열려 있는 동안 매 프레임 서명을 비교한다.
        /// 바뀌었으면 Changed를 올리고 true. 정수 몇 개 비교뿐이라 할당·GC가 없다.
        /// </summary>
        public bool PollRemoteState()
        {
            NetworkPlayer Local = LocalPlayer;
            NetworkPlayer Partner = FindPartner(Local);
            int Signature = 17;
            if (Local != null)
            {
                Signature = Signature * 31 + Local.Slot;
                Signature = Signature * 31 + (int)Local.Element;
                Signature = Signature * 31 + Local.Nickname.Value.GetHashCode();
            }

            if (Partner != null)
            {
                Signature = Signature * 31 + Partner.GetInstanceID();
                Signature = Signature * 31 + Partner.Slot;
                Signature = Signature * 31 + Partner.EquippedItemId;
                Signature = Signature * 31 + (int)Partner.Element;
                Signature = Signature * 31 + Partner.Nickname.Value.GetHashCode();
            }

            if (Signature == LastRemoteSignature)
            {
                return false;
            }

            LastRemoteSignature = Signature;
            Changed?.Invoke();
            return true;
        }

        // ---- 요청 (호스트 검증 경로로 전달) ----

        /// <summary>아이템 사용 요청. 아이템 ID만 보낸다 — 수량·회복량은 호스트가 정한다.</summary>
        public bool RequestUse(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.RequestUseItem(ItemId);
        }

        /// <summary>
        /// [2026-11-09 추가] 아이템 드롭 요청 (인벤토리 드래그 드롭). 드롭 로직의 단일 진입점이다 — 지금은 UI가 항상 1개로 부르고,
        /// 절반·전량 드롭은 이 함수에 다른 수량만 넘기면 붙는다. 아이템 ID와 수량만 호스트에 보내며(위치·차감은 호스트), 호스트가 가능 수량으로 줄인다.
        /// 슬롯 번호가 아니라 아이템 ID를 쓰는 이유: 공유 인벤토리는 칸 번호 없이 ID·수량으로 보관한다.
        /// </summary>
        public bool DropItem(int ItemId, int Amount)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.RequestDropItem(ItemId, Amount);
        }

        /// <summary>무기 장착 요청. 1·2 키와 같은 검증(<see cref="NetworkPlayer.TryEquipSlot"/>)을 탄다.</summary>
        public bool RequestEquip(int ItemId)
        {
            NetworkPlayer Player = LocalPlayer;
            return Player != null && Player.TryEquipItem(ItemId);
        }
    }
}
