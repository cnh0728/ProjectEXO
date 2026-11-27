using System.Collections.Generic;
using ProjectEXO.Combat.Data;
using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking
{
    public sealed class ItemNoticeToast : MonoBehaviour
    {
        private const float ShowSeconds = 2.4f;
        private const float FadeSeconds = 0.35f;

        private readonly Queue<string> Pending = new Queue<string>(4);
        private TMP_Text Label;
        private CanvasGroup Group;
        private InventoryUiStrings Strings;
        private PartyInventory Subscribed;
        private float ShownAt = float.NegativeInfinity;

        public static ItemNoticeToast Create(RectTransform Parent, TMP_FontAsset Font, InventoryUiStrings InStrings, InventoryUiTheme Theme)
        {
            GameObject Go = new GameObject("ItemNoticeToast", typeof(RectTransform));
            Go.layer = Parent.gameObject.layer;
            RectTransform Rt = (RectTransform)Go.transform;
            Rt.SetParent(Parent, false);
            Rt.anchorMin = Rt.anchorMax = Rt.pivot = new Vector2(0.5f, 0f);
            Rt.anchoredPosition = new Vector2(0f, 220f);
            Rt.sizeDelta = new Vector2(900f, 48f);

            ItemNoticeToast Toast = Go.AddComponent<ItemNoticeToast>();
            Toast.Strings = InStrings;
            Toast.Group = Go.AddComponent<CanvasGroup>();
            Toast.Group.alpha = 0f;
            Toast.Group.blocksRaycasts = false;
            TextMeshProUGUI Text = Go.AddComponent<TextMeshProUGUI>();
            Text.font = Font;
            Text.fontSize = 30f;
            Text.alignment = TextAlignmentOptions.Center;
            Text.color = Theme.Text;
            Text.richText = true;
            Text.raycastTarget = false;
            Toast.Label = Text;
            return Toast;
        }

        private void OnEnable()
        {
            NetworkPlayer.LocalItemPickedUp += OnPickedUp;
        }

        private void OnDisable()
        {
            NetworkPlayer.LocalItemPickedUp -= OnPickedUp;
            Subscribe(null);
        }

        private void Subscribe(PartyInventory Target)
        {
            if (Subscribed == Target)
            {
                return;
            }

            if (Subscribed != null) Subscribed.EquipSlotsIncreased -= OnSlotsIncreased;
            Subscribed = Target;
            if (Subscribed != null) Subscribed.EquipSlotsIncreased += OnSlotsIncreased;
        }

        private void OnPickedUp(int ItemId)
        {
            PartyInventory Inventory = PartyInventory.Instance;
            if (Inventory != null && Inventory.TryGetItem(ItemId, out ItemData Item) && Item.Kind != Combat.Core.EItemKind.Currency)
            {
                Pending.Enqueue(string.Format(Strings.PickupNoticeFormat, Item.DisplayName, Item.ShortDescription));
            }
        }

        private void OnSlotsIncreased(int SlotCount)
        {
            Pending.Enqueue(string.Format(Strings.SlotIncreasedFormat, SlotCount));
        }

        private void Update()
        {
            Subscribe(PartyInventory.Instance);
            float Now = Time.unscaledTime;
            float Age = Now - ShownAt;
            if (Age >= ShowSeconds && Pending.Count > 0)
            {
                Label.text = Pending.Dequeue();
                ShownAt = Now;
                Age = 0f;
            }

            float Alpha = Age < FadeSeconds ? Age / FadeSeconds : Age < ShowSeconds - FadeSeconds ? 1f : Mathf.Clamp01((ShowSeconds - Age) / FadeSeconds);
            Group.alpha = Alpha;
        }
    }
}
