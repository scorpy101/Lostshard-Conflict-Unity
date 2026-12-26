using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    public sealed class PlaytestInterface : MonoBehaviour
    {
        [SerializeField] private GameplaySession session;
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private PlayerCameraRig cameraRig;
        [SerializeField] private Camera aim;
        [SerializeField] private LocalLoginView login;
        [SerializeField] private GameObject editableCanvas;
        private static readonly Color Ink = new(0.055f, 0.09f, 0.12f, 0.96f);
        private static readonly Color Slate = new(0.11f, 0.17f, 0.21f, 0.98f);
        private static readonly Color Gold = new(0.88f, 0.70f, 0.39f, 1);
        private static readonly Color Pale = new(0.88f, 0.92f, 0.91f, 1);
        private static readonly Color Muted = new(0.59f, 0.69f, 0.70f, 1);
        private GameObject canvas, hud, panel;
        private Text stats, notice, heading, contents, route;
        private RectTransform body;
        private GameObject backpackSlotTemplate;
        private readonly Image[] slots = new Image[9];
        private readonly Text[] slotLabels = new Text[9];
        private readonly Text[] slotCounts = new Text[9];
        private readonly Image[] hudItemIcons = new Image[9];
        private InventoryState inventory;
        private bool readingInventory;
        private float nextInventoryRead;
        private readonly string[] tabs = { "Backpack", "Crafting", "Property", "Clan", "Services", "Skills" };
        private int tab = -1, selected;
        private bool busy, readingPlots;
        private float nextPlotRead;
        private float noticeUntil;
        private string clanName = "";
        private InputField clanInput;
        private Font font;
        private PresenceState shownState;
        private Guid loadedProfile;
        private InventoryWorkspace workspace;
        private sealed class InventoryCommand
        {
            public InventoryAction Action; public int Slot; public int[] Targets; public bool Single;
        }
        private readonly Queue<InventoryCommand> inventoryCommands = new();
        public InventoryState Inventory => inventory;
        public bool IsOpen=>tab>=0;
        public InventoryItem SelectedInventoryItem=>SelectedItem();
        public void RestoreHeldSelection()=>SyncHeld();
        public PresenceState CurrentState => session != null ? session.State : null;

        public void Configure(GameplaySession s, LostshardGameplay g, PlayerCameraRig rig, Camera cam, LocalLoginView l)
        { session = s; gameplay = g; cameraRig = rig; aim = cam; login = l; }

        private void Start()
        {
            if (editableCanvas != null)
            {
                BindEditableCanvas();
                return;
            }
            BuildCanvas();
        }

        private void BuildCanvas()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvas = new GameObject("Lostshard interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 35;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;

            hud = Box(canvas.transform, "HUD", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            hud.GetComponent<Image>().raycastTarget = false;
            var status = Box(hud.transform, "Status", new(0, 1), new(0, 1), new(26, -26), new(330, 105), Ink, new(0, 1));
            Box(status.transform, "Accent", new(0, 0), new(0, 1), Vector2.zero, new(4, 0), Gold, new(0, 0));
            Label(status.transform, "LOSTSHARD", new(0, 1), new(0, 1), new(20, -10), new(290, 25), 18, Gold, TextAnchor.MiddleLeft, new(0, 1));
            stats = Label(status.transform, "", new(0, 1), new(0, 1), new(20, -40), new(294, 56), 16, Pale, TextAnchor.MiddleLeft, new(0, 1));
            stats.name = "Stats";
            route = Label(hud.transform, "", new(0,1), new(0,1), new(26,-141), new(430,94), 16, Pale,
                TextAnchor.MiddleLeft, new(0,1));
            route.name = "Route";
            var cross = Label(hud.transform, "+", new(.5f,.5f), new(.5f,.5f), Vector2.zero, new(24,24), 22, Pale);
            cross.raycastTarget = false;
            var bar = Box(hud.transform, "Inventory hotbar", new(.5f,0), new(.5f,0), new(0,24), new(885,88), Ink, new(.5f,0));
            for (var i = 0; i < slots.Length; i++)
            {
                var n = i;
                var slot = Box(bar.transform, "Slot " + (i+1), new(0,0), new(0,0), new(8 + i * 97, 8), new(92,72), Slate, new(0,0));
                slots[i] = slot.GetComponent<Image>();
                slotCounts[i] = Label(slot.transform, "", new(1,1), new(1,1), new(-5,-4), new(40,20), 15, Gold, TextAnchor.UpperRight, new(1,1));
                slotCounts[i].name = "Count";
                slotLabels[i] = Label(slot.transform, "", new(0,0), new(1,1), Vector2.zero, new(-8,-8), 14, Pale);
                slotLabels[i].name = "Item label";
                var button = slot.AddComponent<Button>();
                button.targetGraphic = slots[i];
                button.onClick.AddListener(() => Select(n));
            }
            UpdateBar(null);
            notice = Label(hud.transform, "", new(.5f,0), new(.5f,0), new(0,116), new(850,35), 17, Pale);
            notice.name = "Notice";
            Label(hud.transform, "I Backpack  ·  C Craft  ·  L Property  ·  N Clan  ·  V Services  ·  K Skills\nLeft click use/hit  ·  E Collect  ·  Q Drop  ·  Ctrl+Q Stack  ·  F5 Camera",
                new(1,0), new(1,0), new(-24,24), new(670,54), 17, Pale, TextAnchor.LowerRight, new(1,0));
            panel = Box(canvas.transform, "Character ledger", new(.5f,.5f), new(.5f,.5f), Vector2.zero, new(800,540), Ink);
            Box(panel.transform, "Header rule", new(0,1), new(1,1), new(0,-65), new(0,2), Gold, new(.5f,1));
            heading = Label(panel.transform, "", new(0,1), new(1,1), new(24,-12), new(-48,45), 26, Gold, TextAnchor.MiddleLeft, new(.5f,1));
            heading.name = "Heading";
            for (var i = 0; i < tabs.Length; i++)
            {
                var n = i;
                MakeButton(panel.transform, tabs[i], new(0,1), new(17 + 128*i,-78), new(122,36), () => Open(n));
            }
            body = Box(panel.transform, "Ledger page", new(0,0), new(1,1), new(18,18), new(-36,-132), Color.clear, new(0,0)).GetComponent<RectTransform>();
            EnsureBackpackTemplate();
            panel.SetActive(false);
            hud.SetActive(false);
        }

        // Used by the editor migration command to create the original layout once in the scene.
        public void CreateEditableCanvas()
        {
            if (editableCanvas == null)
            {
                BuildCanvas();
                editableCanvas = canvas;
                canvas.name = "Editable Lostshard UI";
            }
            else
            {
                canvas = editableCanvas;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                body = canvas.transform.Find("Character ledger/Ledger page").GetComponent<RectTransform>();
                EnsureBackpackTemplate();
            }
        }

        private void EnsureBackpackTemplate()
        {
            var existing = body.Find("Backpack slot template");
            if (existing != null) { backpackSlotTemplate = existing.gameObject; return; }
            backpackSlotTemplate = Box(body, "Backpack slot template", new(0,1), new(0,1),
                Vector2.zero, new(77,65), Slate, new(0,1));
            var item = Label(backpackSlotTemplate.transform, "Item", new(0,0), new(1,1),
                new(3,0), new(-6,-18), 12, Pale);
            item.name = "Item name";
            var count = Label(backpackSlotTemplate.transform, "0", new(1,1), new(1,1),
                new(-4,-3), new(34,18), 14, Gold, TextAnchor.UpperRight, new(1,1));
            count.name = "Count";
            backpackSlotTemplate.AddComponent<InventorySlotClick>();
            backpackSlotTemplate.SetActive(false);
        }

        private void BindEditableCanvas()
        {
            canvas = editableCanvas;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Transform Find(string path) => canvas.transform.Find(path) ?? throw new InvalidOperationException("Missing UI object: " + path);
            hud = Find("HUD").gameObject;
            panel = Find("Character ledger").gameObject;
            stats = Find("HUD/Status/Stats").GetComponent<Text>();
            route = Find("HUD/Route").GetComponent<Text>();
            notice = Find("HUD/Notice").GetComponent<Text>();
            heading = Find("Character ledger/Heading").GetComponent<Text>();
            body = Find("Character ledger/Ledger page").GetComponent<RectTransform>();
            backpackSlotTemplate = body.Find("Backpack slot template").gameObject;
            for (var i = 0; i < slots.Length; i++)
            {
                var index = i;
                var slot = Find("HUD/Inventory hotbar/Slot " + (i + 1));
                slots[i] = slot.GetComponent<Image>();
                slotLabels[i] = slot.Find("Item label").GetComponent<Text>();
                slotCounts[i] = slot.Find("Count").GetComponent<Text>();
                hudItemIcons[i] = slot.Find("Item icon")?.GetComponent<Image>();
                slot.GetComponent<Button>().onClick.AddListener(() => Select(index));
            }
            for (var i = 0; i < tabs.Length; i++)
            {
                var index = i;
                Find("Character ledger/" + tabs[i]).GetComponent<Button>().onClick.AddListener(() => Open(index));
            }
            UpdateBar(null);
            panel.SetActive(false);
            hud.SetActive(false);
            workspace = canvas.GetComponentInChildren<InventoryWorkspace>(true);
            if (workspace != null) workspace.Bind(this);
        }

        private void Update()
        {
            if (canvas == null || session == null) return;
            var connected = session.Connected;
            hud.SetActive(connected && (workspace == null || tab < 0));
            if (!connected)
            {
                inventoryCommands.Clear();
                if (tab >= 0) Close();
                return;
            }
            if (gameplay != null && gameplay.ProfileIdentity != Guid.Empty && loadedProfile != gameplay.ProfileIdentity)
            {
                loadedProfile = gameplay.ProfileIdentity;
                inventory = null;
                nextInventoryRead = 0;
            }
            if (!readingInventory && inventoryCommands.Count > 0) ProcessInventoryCommands();
            else if (!readingInventory && Time.unscaledTime >= nextInventoryRead) ReadInventory();
            if (!readingPlots && Time.unscaledTime >= nextPlotRead) ReadPlots();
            var s = session.State;
            if (!ReferenceEquals(shownState, s)) { shownState = s; UpdateBar(s); if (workspace != null && workspace.IsOpen) workspace.Refresh(); }
            if (s != null)
                stats.text = $"Health {s.Health}     Mana {s.Mana}     Stamina {s.Stamina}\n{AlignmentName(s.Alignment)} · {s.Murders} murders · Gold {s.CarriedGold}";
            if (route != null && aim != null)
            {
                var p = aim.transform.position;
                var chaos = Vector2.Distance(new Vector2(p.x,p.z), new Vector2(25.5f,-38.1f));
                var objective = s == null ? "Connect to begin" : s.ContractStage switch
                {
                    0 => s.Timber == 0 && s.Planks == 0 ? "First supplies · Leave Order and gather timber" :
                        s.Planks < 3 ? "Crafting · Press C to turn timber into planks" :
                        s.Sticks < 2 ? "Crafting · Make sticks, then craft an axe" : "Explore · Gather, hunt and bank your gold",
                    1 => "Hunt · Find a goblin, then collect with E",
                    _ => "Hunt · Return and turn in the contract"
                };
                var bank = Vector2.Distance(new Vector2(p.x,p.z), new Vector2(-26.3456f,38.9675f));
                var service = TownServicePoint.Near(p);
                route.text = objective + "\n" + (service != null ? "E  " + service.DisplayName : OrderArea.Contains(p.x,p.z)
                    ? $"Bank  ·  {bank:0} m   /   C Crafting   /   K Skills" : chaos < 24
                    ? "Chaos skull nearby · Use Services at the passage"
                    : $"Chaos skull  ·  {chaos:0} m south") + (BagInReach(s) ? "\nE Recover dropped items" : "");
            }
            if (Time.unscaledTime > noticeUntil) notice.text = "";
            if(PlayerViewSettings.Instance!=null&&PlayerViewSettings.Instance.BlocksInput)return;
            if(ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.HandledUiInputThisFrame)return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (tab >= 0)
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                    EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
                {
                    if (keys.escapeKey.wasPressedThisFrame) EventSystem.current.SetSelectedGameObject(null);
                    return;
                }
                if (keys.escapeKey.wasPressedThisFrame || keys.iKey.wasPressedThisFrame) Close();
                else if (keys.cKey.wasPressedThisFrame) Open(tab == 1 ? 0 : 1);
                else if (keys.lKey.wasPressedThisFrame) Open(tab == 2 ? 0 : 2);
                else if (keys.nKey.wasPressedThisFrame) Open(tab == 3 ? 0 : 3);
                else if (keys.vKey.wasPressedThisFrame) Open(tab == 4 ? 0 : 4);
                else if (keys.kKey.wasPressedThisFrame) Open(tab == 5 ? 0 : 5);
                else if (workspace != null)
                {
                    var hovered = workspace.HoveredSlot;
                    if (keys.qKey.wasPressedThisFrame)
                        ChangeInventory(keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed ? InventoryAction.DropStack : InventoryAction.DropOne,
                            hovered >= 0 ? hovered : InventoryClient.Cursor);
                    if (hovered >= 0)
                    {
                        var digits = new[] { keys.digit1Key, keys.digit2Key, keys.digit3Key, keys.digit4Key, keys.digit5Key,
                            keys.digit6Key, keys.digit7Key, keys.digit8Key, keys.digit9Key };
                        for (var i = 0; i < digits.Length; i++) if (digits[i].wasPressedThisFrame)
                            ChangeInventory((InventoryAction)((byte)InventoryAction.SwapHotbar1 + i), hovered);
                    }
                }
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (keys.iKey.wasPressedThisFrame) Open(0);
            else if (keys.cKey.wasPressedThisFrame) Open(1);
            else if (keys.lKey.wasPressedThisFrame) Open(2);
            else if (keys.nKey.wasPressedThisFrame) Open(3);
            else if (keys.vKey.wasPressedThisFrame) Open(4);
            else if (keys.kKey.wasPressedThisFrame) Open(5);
            else if (keys.gKey.wasPressedThisFrame) Act(CombatIntent.ChopTree);
            else if (keys.qKey.wasPressedThisFrame) ChangeInventory(
                keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed ? InventoryAction.DropStack : InventoryAction.DropOne,
                InventoryClient.HotbarStart + selected);
            else if (keys.eKey.wasPressedThisFrame)
            {
                if(ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.TryDoor())return;
                if(BuildingPlanController.Instance!=null&&BuildingPlanController.Instance.TryDoor())return;
                var service = aim != null ? TownServicePoint.Near(aim.transform.position) : null;
                if (!BagInReach(s) && (s == null || !s.LootInReach) && service != null)
                { Open(service.InventoryPage); Message(service.DisplayName); }
                else Act(BagInReach(s) ? CombatIntent.RecoverGold : s != null && s.LootInReach ? CombatIntent.LootCreature : CombatIntent.LootTree);
            }
            else
            {
                var codes = new[] { keys.digit1Key, keys.digit2Key, keys.digit3Key, keys.digit4Key,
                    keys.digit5Key, keys.digit6Key, keys.digit7Key, keys.digit8Key, keys.digit9Key };
                for (var i = 0; i < codes.Length; i++) if (codes[i].wasPressedThisFrame) Select(i);
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) UseSelected(false);
                if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) UseSelected(true);
            }
        }

        public void Select(int index)
        {
            if (index < 0 || index >= 9) return;
            if(BuildingPlanController.Instance!=null&&BuildingPlanController.Instance.PlanActive)BuildingPlanController.Instance.Stop();
            selected = index;
            SyncHeld();
            UpdateBar(session.State);
            Message(ItemName(SelectedItem()) + " selected");
        }

        private InventoryItem SelectedItem()
        {
            var index = InventoryClient.HotbarStart + selected;
            return inventory?.Slots != null && index < inventory.Slots.Length ? inventory.Slots[index].Item : InventoryItem.Empty;
        }

        private async void ReadInventory()
        {
            if (readingInventory || gameplay == null || !gameplay.IsRegistered) return;
            readingInventory = true;
            try
            {
                var result = await gameplay.InventoryAsync();
                var changed = inventory?.Slots == null;
                if (!changed)
                    for (var i = 0; i < result.Slots.Length; i++)
                        if (inventory.Slots[i].Item != result.Slots[i].Item || inventory.Slots[i].Count != result.Slots[i].Count)
                        { changed = true; break; }
                inventory = result;
                if (changed)
                {
                    SyncHeld(); UpdateBar(session.State);
                    if (tab >= 0) RefreshPage();
                }
                if (result.Result == InventoryResult.Full) Message("Inventory full; some existing items need space.");
            }
            catch (Exception e) { Message(e.Message); }
            finally
            {
                readingInventory = false; nextInventoryRead = Time.unscaledTime + 1.5f;
                if (this != null && inventoryCommands.Count > 0) ProcessInventoryCommands();
            }
        }

        public void ClickInventory(int index, PointerEventData.InputButton button)
        {
            var keys = Keyboard.current;
            if (button == PointerEventData.InputButton.Left && keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed))
                ChangeInventory(InventoryAction.QuickMove, index);
        }

        public void MoveInventory(int source, int destination, bool half)
        {
            if (source < 0 || source > InventoryClient.Cursor || destination < 0 || destination >= InventoryClient.Cursor || source == destination) return;
            ChangeInventory((InventoryAction)((half ? 132 : 96) + destination), source);
        }

        public void PickupForDrag(int index, bool half) => ChangeInventory(half ? InventoryAction.RightClick : InventoryAction.LeftClick, index);
        public void DistributeInventory(int[] targets, bool single)
        {
            if (gameplay == null || !gameplay.IsRegistered || targets.Length == 0) return;
            inventoryCommands.Enqueue(new InventoryCommand { Targets = targets, Single = single });
            ProcessInventoryCommands();
        }

        public void DropInventory(bool stack)
        {
            var source = inventory?.Slots != null && inventory.Slots[InventoryClient.Cursor].Count > 0
                ? InventoryClient.Cursor : InventoryClient.HotbarStart + selected;
            ChangeInventory(stack ? InventoryAction.DropStack : InventoryAction.DropOne, source);
        }

        private void ChangeInventory(InventoryAction action, int index)
        {
            if (gameplay == null || !gameplay.IsRegistered) return;
            inventoryCommands.Enqueue(new InventoryCommand { Action = action, Slot = index });
            ProcessInventoryCommands();
        }

        private async void ProcessInventoryCommands()
        {
            if (readingInventory) return;
            readingInventory = true;
            try
            {
                while (inventoryCommands.Count > 0 && session.Connected)
                {
                    var command = inventoryCommands.Dequeue();
                    if (command.Targets != null)
                    {
                        var held = inventory.Slots[InventoryClient.Cursor];
                        var eligible = new List<int>();
                        var capacity = held.Item is >= InventoryItem.WoodenAxe and <= InventoryItem.FishingRod or InventoryItem.Armor ? 1 : 64;
                        foreach (var target in command.Targets)
                            if (target >= 0 && target < InventoryClient.Cursor && !eligible.Contains(target) &&
                                (inventory.Slots[target].Count == 0 || inventory.Slots[target].Item == held.Item) && inventory.Slots[target].Count < capacity)
                                eligible.Add(target);
                        if (held.Count == 0 || eligible.Count == 0) continue;
                        var amount = command.Single ? 1 : Math.Max(1, held.Count / eligible.Count);
                        foreach (var target in eligible)
                        {
                            if (inventory.Slots[InventoryClient.Cursor].Count == 0) break;
                            inventory = await gameplay.InventoryAsync((InventoryAction)(31 + amount), target);
                            if (this == null) return;
                            if (inventory.Result is InventoryResult.Denied or InventoryResult.SaveFailed)
                            { inventoryCommands.Clear(); Message(Readable(inventory.Result.ToString())); break; }
                        }
                        SyncHeld(); UpdateBar(session.State); RefreshPage();
                        continue;
                    }
                    inventory = await gameplay.InventoryAsync(command.Action, command.Slot);
                    if (this == null) return;
                    if (inventory.Result is InventoryResult.Denied or InventoryResult.Full or InventoryResult.SaveFailed)
                    {
                        inventoryCommands.Clear();
                        Message(Readable(inventory.Result.ToString()));
                    }
                    SyncHeld(); UpdateBar(session.State); RefreshPage();
                }
            }
            catch (Exception e) { inventoryCommands.Clear(); if (this != null) Message(e.Message); }
            finally { readingInventory = false; nextInventoryRead = Time.unscaledTime + 1.5f; }
        }

        private void SyncHeld()
        {
            if (session == null) return;
            var look = SelectedItem() switch
            {
                InventoryItem.WoodenAxe => EquipmentLook.WoodenAxe,
                InventoryItem.StoneAxe => EquipmentLook.StoneAxe,
                InventoryItem.WoodenPick => EquipmentLook.WoodenPick,
                InventoryItem.StonePick => EquipmentLook.StonePick,
                InventoryItem.CopperPick => EquipmentLook.CopperPick,
                InventoryItem.WoodenSword => EquipmentLook.WoodenSword,
                InventoryItem.StoneSword => EquipmentLook.StoneSword,
                InventoryItem.Bow => EquipmentLook.Bow,
                InventoryItem.FishingRod => EquipmentLook.FishingRod,
                InventoryItem.BuildingPlan => EquipmentLook.BuildingPlan,
                InventoryItem.Planks => EquipmentLook.Planks,
                InventoryItem.StoneBlocks => EquipmentLook.StoneBlock,
                InventoryItem.Terracotta => EquipmentLook.Terracotta,
                InventoryItem.GlassBlocks => EquipmentLook.GlassBlock,
                InventoryItem.Sticks => EquipmentLook.Stick,
                InventoryItem.Berries => EquipmentLook.Berries,
                InventoryItem.Doors => EquipmentLook.Door,
                InventoryItem.Chests => EquipmentLook.Chest,
                InventoryItem.Campfires => EquipmentLook.Campfire,
                _ => EquipmentLook.Empty
            };
            session.SetHeldItem(look);
        }

        private void UpdateBar(PresenceState state)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].color = i == selected ? new Color(.30f,.25f,.15f,1) : Slate;
                var stack = inventory?.Slots != null ? inventory.Slots[InventoryClient.HotbarStart + i] : default;
                slotLabels[i].text = hudItemIcons[i] != null ? (i + 1).ToString() : (i+1) + "\n" + (stack.Count > 0 ? ItemName(stack.Item) : "");
                if (hudItemIcons[i] != null)
                {
                    hudItemIcons[i].sprite = workspace != null ? workspace.Icon(stack.Item) : null;
                    hudItemIcons[i].enabled = stack.Count > 0 && hudItemIcons[i].sprite != null;
                }
                slotCounts[i].text = stack.Count > 0 ? stack.Count.ToString() : "";
            }
        }

        public static string ItemName(InventoryItem item) => Readable(item.ToString());
        public static string AlignmentName(Alignment alignment) => alignment == Alignment.Outlaw ? "Murderer" : alignment.ToString();

        public void UseSelected(bool secondary)
        {
            if(ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.SuppressActions)return;
            var item = SelectedItem();
            if(!secondary&&ModularBuildingController.Instance!=null&&ModularBuildingController.Instance.TryStrike(item))return;
            var plan=BuildingPlanController.Instance;
            if(plan!=null&&plan.PlanActive){plan.Use(secondary);return;}
            if(plan!=null&&item is InventoryItem.Planks or InventoryItem.StoneBlocks or InventoryItem.Terracotta or InventoryItem.GlassBlocks or InventoryItem.Doors){plan.BeginFor(item);return;}
            var placeable = item is InventoryItem.Planks or InventoryItem.StoneBlocks or InventoryItem.Terracotta or InventoryItem.GlassBlocks
                or InventoryItem.Doors or InventoryItem.Chests or InventoryItem.Campfires;
            if (secondary) { if (placeable) Build(false); return; }
            switch (SelectedItem())
            {
                case InventoryItem.Empty: Act(AimingAtTree() ? CombatIntent.ChopTree : AimingAtResource() ? CombatIntent.Harvest : CombatIntent.Punch); break;
                case InventoryItem.WoodenAxe: case InventoryItem.StoneAxe: Act(AimingAtTree() ? CombatIntent.ChopTree : CombatIntent.ToolStrike); break;
                case InventoryItem.WoodenPick: case InventoryItem.StonePick: case InventoryItem.CopperPick: Act(AimingAtCreature() ? CombatIntent.ToolStrike : CombatIntent.Harvest); break;
                case InventoryItem.WoodenSword: case InventoryItem.StoneSword: Act(CombatIntent.Sword); break;
                case InventoryItem.Bow: Act(CombatIntent.ShootBow); break;
                case InventoryItem.FishingRod: Act(CombatIntent.Fish); break;
                case InventoryItem.Berries: Act(CombatIntent.EatBerries); break;
                case InventoryItem.CookedMeat: Act(CombatIntent.EatCookedMeat); break;
                case InventoryItem.CookedFish: Act(CombatIntent.EatFish); break;
                case InventoryItem.Stew: Act(CombatIntent.EatStew); break;
                case InventoryItem.Planks: case InventoryItem.StoneBlocks: case InventoryItem.Terracotta: case InventoryItem.GlassBlocks:
                case InventoryItem.Doors: case InventoryItem.Chests: case InventoryItem.Campfires: Build(true); break;
                case InventoryItem.LightScroll: Act(CombatIntent.LearnLight); break;
                case InventoryItem.MendScroll: Act(CombatIntent.LearnMend); break;
                case InventoryItem.ScreechScroll: Act(CombatIntent.LearnScreech); break;
                case InventoryItem.GateScroll: Act(CombatIntent.LearnGate); break;
                case InventoryItem.Armor: Act(CombatIntent.ToggleArmor); break;
                default: Message(ItemName(SelectedItem()) + " held"); break;
            }
        }

        private bool AimingAtTree() => AimTargeting.TryHit(aim,session.Player!=null?session.Player.transform:null,3.15f,out var hit) &&
            hit.collider.GetComponentInParent<HarvestableTree>() != null;
        private bool AimingAtCreature() => AimTargeting.TryHit(aim,session.Player!=null?session.Player.transform:null,6f,out var hit,QueryTriggerInteraction.Collide) &&
            hit.collider.GetComponentInParent<WildlifeTarget>() != null;
        private bool AimingAtResource() => AimTargeting.TryHit(aim,session.Player!=null?session.Player.transform:null,5f,out var hit) &&
            hit.collider.GetComponentInParent<ResourceNodeView>() != null;

        private bool BagInReach(PresenceState state)
        {
            if (aim == null || state?.LootPiles == null) return false;
            var point = aim.transform.position;
            foreach (var pile in state.LootPiles)
                if (Vector2.Distance(new Vector2(point.x, point.z),
                    new Vector2(pile.Position.x, pile.Position.z)) <= 2.2f &&
                    Mathf.Abs(point.y - pile.Position.y) < 3f)
                    return true;
            return false;
        }

        private async void Build(bool remove)
        {
            if (busy || aim == null) return;
            if (!Physics.Raycast(aim.transform.position, aim.transform.forward, out var hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            { Message("Aim at nearby ground or a block."); return; }
            var cell = Vector3Int.FloorToInt((hit.point + hit.normal * (remove ? -.01f : .01f)) / WorldBlock.CellSize);
            var block = new WorldBlock { X = cell.x, Y = cell.y, Z = cell.z,
                Material = SelectedItem() switch
                {
                    InventoryItem.StoneBlocks => 1, InventoryItem.Terracotta => 2,
                    InventoryItem.Doors => Mathf.Abs(Mathf.Sin(aim.transform.eulerAngles.y * Mathf.Deg2Rad)) > Mathf.Abs(Mathf.Cos(aim.transform.eulerAngles.y * Mathf.Deg2Rad)) ? 4 : 3,
                    InventoryItem.Chests => 11, InventoryItem.Campfires => 12, InventoryItem.GlassBlocks => 13, _ => 0
                } };
            busy = true;
            try { var result = remove ? await gameplay.RemoveBlockAsync(block) : await gameplay.PlaceBlockAsync(block); Message(Readable(result.Notice.ToString())); }
            catch (Exception e) { Message(e.Message); }
            finally { busy = false; }
        }

        public async void Act(CombatIntent intent)
        {
            if (busy) return;
            var actionStarted=Time.time;
            RaycastHit gatheringHit=default;
            AimTargeting.TryHit(aim,session.Player!=null?session.Player.transform:null,4.5f,out gatheringHit);
            var gatheringTarget=gatheringHit.collider!=null&&(gatheringHit.collider.GetComponentInParent<ResourceNodeView>()!=null||gatheringHit.collider.GetComponentInParent<HarvestableTree>()!=null);
            if(gatheringTarget && gatheringHit.collider.GetComponentInParent<ResourceNodeView>() is ResourceNodeView resource)
                gatheringTarget=resource.DisplayName is "Stone" or "LooseStone" or "Iron" or "Copper" or "Coal" or "Clay";
            if (intent is CombatIntent.Punch or CombatIntent.Sword or CombatIntent.ToolStrike or CombatIntent.ChopTree or CombatIntent.Harvest)
            {
                session.Player.GetComponentInChildren<SkeletonCharacterVisual>()?.Swing();
            }
            busy = true;
            try
            {
                var tool = intent is CombatIntent.Sword or CombatIntent.ToolStrike or CombatIntent.ChopTree or CombatIntent.Harvest ? SelectedItem().ToString() : "";
                var s = await gameplay.ActAsync(intent, tool); Message(NoticeText(s.Notice)); nextInventoryRead = 0; if (tab >= 0) RefreshPage();
                if(gatheringTarget && s.Notice is CombatNotice.MiningChipped or CombatNotice.Gathered or CombatNotice.TreeChopped or CombatNotice.TreeTopFell or CombatNotice.TreeFelled)
                    GatheringImpactFeedback.Show(gatheringHit,gatheringHit.collider!=null&&gatheringHit.collider.GetComponentInParent<HarvestableTree>()!=null,Mathf.Max(0,.52f-(Time.time-actionStarted)));
            }
            catch (Exception e) { Message(e.Message); }
            finally { busy = false; }
        }

        public async void OwnerCommand(string command)
        {
            if(busy || session.State==null || !session.State.IsOperator)return;
            busy=true;
            try { var result=await gameplay.ActAsync(CombatIntent.Operator,command);Message(result.OperatorReply);RefreshPage(); }
            catch(Exception e){Message(e.Message);}
            finally{busy=false;}
        }

        private async void ReadPlots()
        {
            readingPlots = true;
            try { await gameplay.ReadPlotsAsync(); }
            catch (Exception e) { Message(e.Message); }
            finally { readingPlots = false; nextPlotRead = Time.unscaledTime + 5; }
        }

        public async void Claim()
        {
            if (busy) return;
            busy = true;
            try { Message(Readable((await gameplay.ClaimPlotAsync()).Notice.ToString())); }
            catch (Exception e) { Message(e.Message); }
            finally { busy = false; }
        }

        private async void Found()
        {
            if (busy || string.IsNullOrWhiteSpace(clanName)) return;
            busy = true;
            try { Message(Readable((await gameplay.FoundClanAsync(clanName)).Notice.ToString())); RefreshPage(); }
            catch (Exception e) { Message(e.Message); }
            finally { busy = false; }
        }

        public void FoundClan(string value)
        {
            clanName = value.Trim();
            Found();
        }

        public void Open(int index)
        {
            tab = index;
            panel.SetActive(workspace == null);
            cameraRig.SetUiMode(true);
            if (workspace != null) workspace.Open(index);
            RefreshPage();
        }

        public void Close()
        {
            tab = -1; panel.SetActive(false); cameraRig.SetUiMode(session == null || !session.Connected);
            if (workspace != null) workspace.Close();
        }

        private void RefreshPage()
        {
            if (tab < 0) return;
            if (workspace != null) { workspace.Refresh(); return; }
            heading.text = "Character ledger  /  " + tabs[tab];
            for (var i = body.childCount - 1; i >= 0; i--)
                if (body.GetChild(i).gameObject != backpackSlotTemplate) Destroy(body.GetChild(i).gameObject);
            var s = session.State;
            if (s == null) return;
            switch (tab)
            {
                case 0:
                    Label(body, "Left click: stack  ·  Right click: half / place one  ·  Bottom row is hotbar",
                        new(0,1), new(1,1), new(6,-1), new(-12,26), 15, Gold, TextAnchor.MiddleLeft, new(0,1));
                    for (var i = 0; i < InventoryClient.Cursor; i++)
                    {
                        var index = i;
                        var stack = inventory?.Slots != null ? inventory.Slots[i] : default;
                        var box = Instantiate(backpackSlotTemplate, body);
                        box.name = "Inventory slot " + i;
                        box.GetComponent<RectTransform>().anchoredPosition = new(5 + i%9*83,-31-i/9*72);
                        box.GetComponent<Image>().color = i >= 27 ? new Color(.23f,.21f,.16f,1) : Slate;
                        box.transform.Find("Item name").GetComponent<Text>().text = stack.Count == 0 ? "" : ItemName(stack.Item);
                        box.transform.Find("Count").GetComponent<Text>().text = stack.Count == 0 ? "" : stack.Count.ToString();
                        box.GetComponent<InventorySlotClick>().Click = button => ClickInventory(index, button);
                        box.SetActive(true);
                    }
                    var held = inventory?.Slots != null ? inventory.Slots[InventoryClient.Cursor] : default;
                    Label(body, "Cursor: " + (held.Count == 0 ? "empty" : ItemName(held.Item) + " × " + held.Count),
                        new(0,1), new(0,1), new(6,-328), new(335,36), 17, Pale, TextAnchor.MiddleLeft, new(0,1));
                    MakeButton(body, "Drop one", new(0,1), new(407,-328), new(145,35), () => DropInventory(false));
                    MakeButton(body, "Drop stack", new(0,1), new(565,-328), new(145,35), () => DropInventory(true));
                    break;
                case 1:
                    CraftRow("Planks · timber", 0, 0, CombatIntent.CraftTimberBlocks);
                    CraftRow("Stone blocks · stone", 0, 1, CombatIntent.CraftStoneBlocks);
                    CraftRow("Sticks · timber", 1, 0, CombatIntent.CraftSticks);
                    CraftRow("Wood axe · 2 sticks, 3 planks", 1, 1, CombatIntent.CraftWoodenAxe);
                    CraftRow("Stone axe · 2 sticks, 3 stone", 2, 0, CombatIntent.CraftStoneAxe);
                    CraftRow("Wood pick · 2 sticks, 3 planks", 2, 1, CombatIntent.CraftWoodenPick);
                    CraftRow("Stone pick · 2 sticks, 3 stone", 3, 0, CombatIntent.CraftStonePick);
                    CraftRow("Copper pick · 1 stick, 2 copper", 3, 1, CombatIntent.CraftCopperPick);
                    CraftRow("Door · 6 planks", 4, 0, CombatIntent.CraftDoor);
                    CraftRow("Chest", 4, 1, CombatIntent.CraftChest);
                    CraftRow("Campfire", 5, 0, CombatIntent.CraftCampfire);
                    CraftRow("Cook meat · campfire", 5, 1, CombatIntent.CookMeat);
                    break;
                case 2:
                    Label(body, "Stand in an unclaimed area to claim a plot. Protected towns cannot be claimed.", new(0,1), new(1,1), new(0,-10), new(-20,60), 19, Pale);
                    Row("Claim current plot", 1, Claim);
                    break;
                case 3:
                    Label(body, $"Clan  ·  {(string.IsNullOrEmpty(s.ClanName) ? "Unaffiliated" : s.ClanName)}     Members  {s.ClanMembers}",
                        new(0,1), new(1,1), new(0,-12), new(-20,50), 20, Pale);
                    clanInput = Input(body, clanName, new(15,-80), text => clanName = text);
                    Row("Found clan", 3, Found);
                    Row("Accept invitation", 4, () => Act(CombatIntent.ClanAccept));
                    break;
                case 4:
                    Row("Deposit gold at bank", 0, () => Act(CombatIntent.DepositGold));
                    Row("Withdraw gold at bank", 1, () => Act(CombatIntent.WithdrawGold));
                    Row("Learn Light", 2, () => Act(CombatIntent.LearnLight));
                    Row("Cast Light", 3, () => Act(CombatIntent.Light));
                    Row("Moon Jump", 4, () => Act(CombatIntent.MoonJump));
                    Row("Buy town supplies", 5, () => Act(CombatIntent.BuyBuilderBundle));
                    Row("Use Chaos passage", 6, () => Act(CombatIntent.UseChaosStair));
                    Row("Use public crossing", 7, () => Act(CombatIntent.UsePublicCrossing));
                    Row("Accept goblin contract", 8, () => Act(CombatIntent.AcceptBriarbackContract));
                    Row("Turn in goblin contract", 9, () => Act(CombatIntent.TurnInBriarbackContract));
                    Row("Buy first shelter supplies", 10, () => Act(CombatIntent.BuyFirstShelter));
                    break;
                case 5:
                    Label(body, $"Magery  ·  {s.Magery}\nBrawling  ·  {s.Brawling}\nMining  ·  {s.Mining}\nWoodcutting  ·  {s.Woodcutting}",
                        new(0,1), new(1,1), new(15,-12), new(-30,160), 20, Pale, TextAnchor.UpperLeft, new(.5f,1));
                    break;
            }
        }

        private void Row(string title, int row, UnityEngine.Events.UnityAction action)
        {
            Label(body, title, new(0,1), new(0,1), new(15,-5-row*36), new(470,32), 18, Pale, TextAnchor.MiddleLeft, new(0,1));
            MakeButton(body, "Use", new(1,1), new(-22,-5-row*36), new(120,30), action, new(1,1));
        }

        private void CraftRow(string title, int row, int column, CombatIntent intent)
        {
            var x = 5 + column * 378;
            Label(body, title, new(0,1), new(0,1), new(x,-7-row*61), new(273,48), 15, Pale,
                TextAnchor.MiddleLeft, new(0,1));
            MakeButton(body, "Craft", new(0,1), new(x+278,-13-row*61), new(87,35), () => Act(intent));
        }

        private void Message(string text)
        {
            if(string.IsNullOrWhiteSpace(text))return;
            if (notice != null) notice.text = text;
            if (workspace != null && workspace.IsOpen) workspace.Notify(text);
            noticeUntil = Time.unscaledTime + 4;
        }
        public void Notify(string text)=>Message(text);
        private static string Readable(string s) => System.Text.RegularExpressions.Regex.Replace(s, "([a-z])([A-Z])", "$1 $2");
        private static string NoticeText(CombatNotice notice) => notice switch
        {
            CombatNotice.CreatureHit => "",
            CombatNotice.CraftMissing => "You don't have the ingredients for that recipe.",
            CombatNotice.CraftNeedWorkbench => "Stand near a workbench to craft this item.",
            CombatNotice.CraftAlreadyOwned => "You already own that tool.",
            CombatNotice.BankRequired => "Stand at a bank counter to transfer gold.",
            CombatNotice.GoldUnavailable => "There is no gold available to transfer.",
            CombatNotice.VendorNeedGold => "Not enough banked gold. Deposit gold at a bank first.",
            CombatNotice.NeedMana => "Not enough mana.",
            CombatNotice.NeedRuneDust => "This spell needs rune dust.",
            CombatNotice.NeedCoal => "This spell needs coal.",
            CombatNotice.CampfireRequired => "Stand near a campfire to cook.",
            CombatNotice.PackFull => "Your backpack is full. Make room before collecting more.",
            CombatNotice.Crafted => "Crafted. Your backpack has been updated.",
            CombatNotice.Deposited => "Gold deposited safely in your bank.",
            CombatNotice.Withdrew => "Gold withdrawn into your purse.",
            _ => Readable(notice.ToString())
        };

        private static GameObject Box(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color color, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.pivot = pivot ?? new(.5f,.5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = color.a > 0;
            return go;
        }

        private Text Label(Transform parent, string text, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, int fontSize,
            Color color, TextAnchor alignment = TextAnchor.MiddleCenter, Vector2? pivot = null)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.pivot = pivot ?? new(.5f,.5f);
            r.anchoredPosition = pos; r.sizeDelta = size;
            var label = go.GetComponent<Text>(); label.font = font; label.fontSize = fontSize; label.color = color;
            label.alignment = alignment; label.text = text; label.raycastTarget = false;
            return label;
        }

        private void MakeButton(Transform parent, string title, Vector2 anchor, Vector2 pos, Vector2 size,
            UnityEngine.Events.UnityAction action, Vector2? pivot = null)
        {
            var go = Box(parent, title, anchor, anchor, pos, size, Slate, pivot ?? new(0,1));
            var button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>(); button.onClick.AddListener(action);
            Label(go.transform, title, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 15, Pale);
        }

        private InputField Input(Transform parent, string value, Vector2 pos, UnityEngine.Events.UnityAction<string> changed)
        {
            var go = Box(parent, "Clan name", new(0,1), new(0,1), pos, new(360,38), Slate, new(0,1));
            var field = go.AddComponent<InputField>(); field.targetGraphic = go.GetComponent<Image>();
            field.textComponent = Label(go.transform, "", Vector2.zero, Vector2.one, new(8,0), new(-16,0), 18, Pale, TextAnchor.MiddleLeft);
            field.characterLimit = 32; field.text = value; field.onValueChanged.AddListener(changed); return field;
        }

        private void OnDestroy() { if (canvas != null && editableCanvas == null) Destroy(canvas); }
    }

}

