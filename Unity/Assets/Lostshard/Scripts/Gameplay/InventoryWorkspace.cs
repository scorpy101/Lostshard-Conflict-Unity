using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    // Presentation references are saved in the scene. Refreshing data never rebuilds its layout.
    public sealed class InventoryWorkspace : MonoBehaviour
    {
        [SerializeField] private GameObject window;
        [SerializeField] private RectTransform arrangement;
        [SerializeField] private GameObject extension;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Button[] tabs;
        [SerializeField] private InventoryWorkspaceSlot[] slots;
        [SerializeField] private Text purse, summary, clanSummary, skillSummary, pageTitle;
        [SerializeField] private InputField clanName;
        [SerializeField] private Button close, dropOne, dropStack, foundClan;
        [SerializeField] private RectTransform cursor;
        [SerializeField] private Text cursorText, tooltip, feedback;
        [SerializeField] private InventoryItemArt itemArt;
        [SerializeField] private Image cursorIcon;
        [SerializeField] private Text[] skillValues;
        [SerializeField] private Image[] skillBars;
        [SerializeField] private Text servicesSummary;
        [SerializeField] private GameObject ownerServices;
        [SerializeField] private RectTransform serviceContent;
        [SerializeField] private Color activeTab = new(.27f, .37f, .40f, 1);
        [SerializeField] private Color inactiveTab = new(.12f, .17f, .20f, 1);
        private PlaytestInterface owner;
        private int activePage;
        private float feedbackUntil;
        private bool dragging;
        private bool rightDrag;
        private int dragSource = -1;
        private InventorySlot dragPreview;
        private readonly List<int> dragTargets = new();
        public bool IsOpen => window != null && window.activeSelf;
        public int HoveredSlot { get; private set; } = -1;
        public Sprite Icon(InventoryItem item) => itemArt != null ? itemArt.Icon(item) : null;

        public void Bind(PlaytestInterface source)
        {
            owner = source;
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                tabs[i].onClick.AddListener(() => owner.Open(index == activePage ? 0 : index));
            }
            close.onClick.AddListener(owner.Close);
            dropOne.onClick.AddListener(() => owner.DropInventory(false));
            dropStack.onClick.AddListener(() => owner.DropInventory(true));
            foundClan.onClick.AddListener(() => owner.FoundClan(clanName.text));
            foreach (var slot in slots) slot.Bind(this);
            foreach (var action in GetComponentsInChildren<InventoryWorkspaceAction>(true)) action.Bind(owner);
            window.SetActive(false);
        }

        public void Open(int page)
        {
            var resetScroll = activePage != page || !window.activeSelf;
            activePage = Mathf.Clamp(page, 0, 5);
            window.SetActive(true);
            extension.SetActive(activePage > 0);
            arrangement.anchoredPosition = activePage > 0 ? Vector2.zero : new Vector2(210, 0);
            for (var i = 0; i < pages.Length; i++) pages[i].SetActive(i + 1 == activePage);
            for (var i = 0; i < tabs.Length; i++)
                tabs[i].GetComponent<Image>().color = i == activePage ? activeTab : inactiveTab;
            pageTitle.text = new[] { "", "Crafting", "Property", "Clan", "Services", "Skills" }[activePage];
            Refresh();
            Canvas.ForceUpdateCanvases();
            if (resetScroll && activePage > 0)
                foreach (var scroll in pages[activePage - 1].GetComponentsInChildren<ScrollRect>()) scroll.verticalNormalizedPosition = 1;
        }

        public void Close()
        {
            window.SetActive(false);
            HoveredSlot = -1;
            dragging = false; dragTargets.Clear();
            tooltip.gameObject.SetActive(false);
            cursor.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (owner == null) return;
            var inventory = owner.Inventory;
            foreach (var slot in slots)
                slot.Present(inventory?.Slots != null ? inventory.Slots[slot.Index] : default);
            if (HoveredSlot >= 0 && inventory?.Slots != null && !dragging)
                Hover(HoveredSlot, inventory.Slots[HoveredSlot]);
            var s = owner.CurrentState;
            if(ownerServices!=null)ownerServices.SetActive(s!=null&&s.IsOperator);
            if(serviceContent!=null)serviceContent.sizeDelta=new Vector2(serviceContent.sizeDelta.x,1102+(s!=null&&s.IsOperator?450:0));
            purse.text = s == null ? "Connecting…" : $"{s.CarriedGold:N0} gold";
            summary.text = s == null ? "Waiting for your character" : $"{PlaytestInterface.AlignmentName(s.Alignment)} · {s.Murders} murders  /  Health {s.Health}  /  Mana {s.Mana}";
            clanSummary.text = s == null || string.IsNullOrEmpty(s.ClanName) ? "You are not in a clan." : $"{s.ClanName}\n{s.ClanMembers} members";
            skillSummary.text = s == null ? "Waiting for skills…" : $"Magery                 {s.Magery}\n\nBrawling              {s.Brawling}\n\nMining                  {s.Mining}\n\nWoodcutting        {s.Woodcutting}";
            if (servicesSummary != null && s != null) servicesSummary.text = $"Purse {s.CarriedGold:N0} gold  /  Bank {s.BankGold:N0} gold\nShops use bank gold. Visit the right counter.";
            if (skillValues != null && skillValues.Length == 10)
            {
                var points = s == null ? new int[10] : new[] { s.Swordsmanship, s.Magery, s.Brawling, s.Archery, s.Mining, s.Woodcutting, s.Blacksmithy, s.Survivalism, s.Fishing, s.Taming };
                var tiers = new[] { "Novice", "Apprentice", "Adept", "Expert", "Master" };
                for (var i = 0; i < 10; i++)
                {
                    skillValues[i].text = $"{Mathf.Clamp(points[i] * 5, 0, 100)} / 100  ·  {tiers[Mathf.Clamp(points[i] / 5, 0, 4)]}";
                    skillBars[i].fillAmount = Mathf.Clamp01(points[i] / 20f);
                }
            }
        }

        public void Click(int index, PointerEventData.InputButton button)
        {
            if (dragging) return;
            owner.ClickInventory(index, button);
        }

        public void BeginDrag(int source, PointerEventData.InputButton button)
        {
            if (button != PointerEventData.InputButton.Left && button != PointerEventData.InputButton.Right) return;
            if (owner.Inventory?.Slots != null && owner.Inventory.Slots[InventoryClient.Cursor].Count > 0) source = InventoryClient.Cursor;
            if (owner.Inventory?.Slots == null || source < 0 || source >= owner.Inventory.Slots.Length || owner.Inventory.Slots[source].Count == 0) return;
            dragging = true; rightDrag = button == PointerEventData.InputButton.Right; dragTargets.Clear();
            dragSource = source;
            dragPreview = owner.Inventory.Slots[source];
            if (rightDrag) dragPreview.Count = (byte)((dragPreview.Count + 1) / 2);
            tooltip.gameObject.SetActive(false);
        }

        public void EndDrag(int releasedSlot = -2)
        {
            if (!dragging) return;
            dragging = false;
            var destination = releasedSlot == -2 ? HoveredSlot : releasedSlot;
            if (destination >= 0 && destination != dragSource) owner.MoveInventory(dragSource, destination, rightDrag);
            dragTargets.Clear(); dragSource = -1;
        }

        public void Hover(int index, InventorySlot stack)
        {
            HoveredSlot = index;
            if (dragging)
            {
                if (index != dragSource && !dragTargets.Contains(index)) dragTargets.Add(index);
                return;
            }
            tooltip.text = stack.Count > 0 ? PlaytestInterface.ItemName(stack.Item) : "";
            tooltip.gameObject.SetActive(stack.Count > 0);
        }

        public void Leave(int index)
        {
            if (HoveredSlot != index) return;
            HoveredSlot = -1;
            tooltip.gameObject.SetActive(false);
        }

        public void Notify(string text)
        {
            feedback.text = text;
            feedbackUntil = Time.unscaledTime + 5;
        }

        private void LateUpdate()
        {
            if (!IsOpen || owner == null || Mouse.current == null) return;
            if (Time.unscaledTime > feedbackUntil) feedback.text = "";
            var inventory = owner.Inventory;
            var held = dragging ? dragPreview : inventory?.Slots != null ? inventory.Slots[InventoryClient.Cursor] : default;
            cursor.gameObject.SetActive(held.Count > 0);
            cursorText.text = held.Count > 0 ? $"{PlaytestInterface.ItemName(held.Item)}  ×{held.Count}" + (!dragging ? " · drag to restore" : "") : "";
            if (cursorIcon != null) { cursorIcon.sprite = Icon(held.Item); cursorIcon.enabled = cursorIcon.sprite != null; }
            var canvas = cursor.GetComponentInParent<Canvas>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)cursor.parent,
                Mouse.current.position.ReadValue(), canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var point);
            cursor.anchoredPosition = point + new Vector2(20, -18);
            tooltip.rectTransform.anchoredPosition = point + new Vector2(20, 30);
        }
    }
}
