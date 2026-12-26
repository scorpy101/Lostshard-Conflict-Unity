using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Lostshard.UnityGame.Editor
{
    public static class InventoryWorkspaceBuilder
    {
        private const string Folder = "Assets/Lostshard/UI/Inventory";
        private static readonly Color Panel = new(.085f, .12f, .14f, 1);
        private static readonly Color Surface = new(.12f, .17f, .20f, 1);
        private static readonly Color Slot = new(.055f, .085f, .10f, 1);
        private static readonly Color TextColor = new(.91f, .93f, .91f, 1);
        private static readonly Color Muted = new(.64f, .72f, .73f, 1);
        private static readonly Color Accent = new(.87f, .73f, .47f, 1);
        private static Sprite rounded;
        private static Font font;

        [MenuItem("Lostshard/UI/Install inventory workspace")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var ui = UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
            if (ui == null) throw new InvalidOperationException("Open Lostshard Playtest first.");
            var uiData = new SerializedObject(ui);
            var canvas = uiData.FindProperty("editableCanvas").objectReferenceValue as GameObject;
            if (canvas == null) throw new InvalidOperationException("The editable playtest Canvas is required.");
            if (canvas.GetComponentInChildren<InventoryWorkspace>(true) != null)
                throw new InvalidOperationException("The inventory workspace already exists. Edit its saved prefab/scene objects.");
            Directory.CreateDirectory(Folder);
            rounded = MakeRoundedSprite();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var window = Box(canvas.transform, "Inventory workspace", Vector2.zero, Vector2.zero, new Color(0.025f, .04f, .05f, .78f));
            Stretch(window);
            var owner = window.AddComponent<InventoryWorkspace>();
            var root = Box(window.transform, "Workspace layout", Vector2.zero, new(1220, 600), Color.clear);
            var rr = root.GetComponent<RectTransform>();
            rr.anchorMin = rr.anchorMax = rr.pivot = new(.5f, .5f);
            rr.anchoredPosition = Vector2.zero;

            var pack = Box(root.transform, "Backpack", Vector2.zero, new(700, 600), Panel);
            Label(pack.transform, "Eyebrow", "LOSTSHARD  /  EQUIPMENT", new(28, -20), new(460, 22), 13, Accent);
            Label(pack.transform, "Title", "Backpack", new(28, -48), new(390, 45), 32, TextColor, FontStyle.Bold);
            var purse = Label(pack.transform, "Gold", "0 gold", new(514, -55), new(156, 32), 21, Accent, FontStyle.Bold);
            purse.alignment = TextAnchor.MiddleRight;
            var summary = Label(pack.transform, "Character status", "Waiting for character", new(28, -101), new(644, 28), 15, Muted);
            Label(pack.transform, "Inventory heading", "CARRIED ITEMS", new(28, -145), new(430, 24), 13, Muted);
            var grid = Box(pack.transform, "Backpack slots", new(28, -178), new(644, 232), Color.clear);
            var layout = grid.AddComponent<GridLayoutGroup>();
            layout.cellSize = new(66, 72); layout.spacing = new(6, 8);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; layout.constraintCount = 9;
            var slotViews = new InventoryWorkspaceSlot[36];
            for (var i = 0; i < 27; i++) slotViews[i] = MakeSlot(grid.transform, i);
            Label(pack.transform, "Hotbar heading", "HOTBAR", new(28, -425), new(400, 22), 13, Accent);
            var hotbar = Box(pack.transform, "Hotbar slots", new(28, -456), new(644, 72), Color.clear);
            var hotLayout = hotbar.AddComponent<GridLayoutGroup>();
            hotLayout.cellSize = new(66, 72); hotLayout.spacing = new(6, 0);
            hotLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount; hotLayout.constraintCount = 9;
            for (var i = 27; i < 36; i++) slotViews[i] = MakeSlot(hotbar.transform, i);
            Label(pack.transform, "Controls", "Left click: move stack   /   Right click: split or place one", new(28, -545), new(410, 34), 13, Muted);
            var dropOne = Button(pack.transform, "Drop one", new(450, -547), new(102, 34));
            var dropStack = Button(pack.transform, "Drop stack", new(560, -547), new(112, 34));

            var rail = Box(root.transform, "Side tabs", new(712, -20), new(96, 580), Color.clear);
            string[] tabNames = { "Pack", "C  Craft", "Property", "Clan", "Services", "Skills" };
            var tabs = new Button[6];
            for (var i = 0; i < tabs.Length; i++) tabs[i] = Button(rail.transform, tabNames[i], new(0, -i * 62), new(96, 52));
            var close = Button(rail.transform, "Close", new(0, -518), new(96, 46));
            Label(rail.transform, "Close shortcut", "I / Esc", new(0, -566), new(96, 22), 13, Muted).alignment = TextAnchor.MiddleCenter;
            var extension = Box(root.transform, "Right extension", new(822, 0), new(398, 600), Panel);
            Label(extension.transform, "Eyebrow", "YOUR ADVENTURE", new(24, -20), new(350, 22), 13, Accent);
            var title = Label(extension.transform, "Page title", "Crafting", new(24, -48), new(350, 45), 30, TextColor, FontStyle.Bold);
            var pages = new GameObject[5];
            for (var i = 0; i < pages.Length; i++) pages[i] = Box(extension.transform,
                new[] { "Crafting", "Property", "Clan", "Services", "Skills" }[i], new(24, -108), new(350, 466), Color.clear);

            Label(pages[0].transform, "Description", "Craft with the supplies in your backpack.", Vector2.zero, new(350, 42), 15, Muted);
            var recipes = Scroll(pages[0].transform, "Recipes", new(0, -52), new(350, 414), 12 * 76);
            var intents = new[] { CombatIntent.CraftTimberBlocks, CombatIntent.CraftStoneBlocks, CombatIntent.CraftSticks,
                CombatIntent.CraftWoodenAxe, CombatIntent.CraftStoneAxe, CombatIntent.CraftWoodenPick,
                CombatIntent.CraftStonePick, CombatIntent.CraftCopperPick, CombatIntent.CraftDoor,
                CombatIntent.CraftChest, CombatIntent.CraftCampfire, CombatIntent.CookMeat };
            string[] names = { "Planks", "Stone blocks", "Sticks", "Wooden axe", "Stone axe", "Wooden pickaxe", "Stone pickaxe", "Copper pickaxe", "Door", "Chest", "Campfire", "Cooked meat" };
            string[] requirements = { "1 timber → 4 planks", "1 stone → 2 blocks", "2 planks → 4 sticks", "2 sticks + 3 planks", "2 sticks + 3 stone", "2 sticks + 3 planks", "2 sticks + 3 stone", "1 stick + 2 copper", "6 planks → 3 doors", "8 planks", "2 planks + 3 stone", "Raw meat / near campfire" };
            for (var i = 0; i < intents.Length; i++)
            {
                var row = Box(recipes, names[i], new(0, -i * 76), new(342, 68), Surface);
                Label(row.transform, "Name", names[i], new(12, -7), new(214, 25), 17, TextColor, FontStyle.Bold);
                Label(row.transform, "Requirements", requirements[i], new(12, -33), new(214, 27), 13, Muted);
                Action(Button(row.transform, "Craft", new(248, -17), new(82, 35)), intents[i]);
            }

            Label(pages[1].transform, "Description", "Claim a place in the world.\n\nStand on unclaimed land outside protected towns to claim your current plot.\n\nThe server checks ownership and permissions.", Vector2.zero, new(350, 190), 17, TextColor);
            var claim = Button(pages[1].transform, "Claim current plot", new(0, -218), new(350, 48));
            var claimAction = claim.gameObject.AddComponent<InventoryWorkspaceAction>();
            Set(claimAction, "claimPlot", true);
            var clanSummary = Label(pages[2].transform, "Clan status", "You are not in a clan.", Vector2.zero, new(350, 70), 19, TextColor);
            Label(pages[2].transform, "Name label", "CLAN NAME", new(0, -102), new(350, 24), 13, Muted);
            var inputBox = Box(pages[2].transform, "Clan name", new(0, -138), new(350, 48), Slot);
            var input = inputBox.AddComponent<InputField>();
            var inputText = Label(inputBox.transform, "Value", "", new(12, -3), new(326, 42), 18, TextColor);
            var placeholder = Label(inputBox.transform, "Placeholder", "Enter a clan name", new(12, -3), new(326, 42), 18, Muted);
            input.textComponent = inputText; input.placeholder = placeholder; input.characterLimit = 16;
            input.contentType = InputField.ContentType.Alphanumeric;
            var found = Button(pages[2].transform, "Found clan", new(0, -204), new(350, 46));
            Action(Button(pages[2].transform, "Accept invitation", new(0, -266), new(350, 46)), CombatIntent.ClanAccept);

            Label(pages[3].transform, "Description", "Visit the relevant NPC or location to use services.", Vector2.zero, new(350, 48), 15, Muted);
            var services = Scroll(pages[3].transform, "Service list", new(0, -60), new(350, 406), 11 * 58);
            string[] serviceNames = { "Deposit gold", "Withdraw gold", "Learn Light", "Cast Light", "Moon Jump", "Buy town supplies", "Use Chaos passage", "Use public crossing", "Accept goblin contract", "Turn in goblin contract", "Buy first shelter supplies" };
            var serviceIntents = new[] { CombatIntent.DepositGold, CombatIntent.WithdrawGold, CombatIntent.LearnLight, CombatIntent.Light,
                CombatIntent.MoonJump, CombatIntent.BuyBuilderBundle, CombatIntent.UseChaosStair, CombatIntent.UsePublicCrossing,
                CombatIntent.AcceptBriarbackContract, CombatIntent.TurnInBriarbackContract, CombatIntent.BuyFirstShelter };
            for (var i = 0; i < serviceIntents.Length; i++) Action(Button(services, serviceNames[i], new(0, -i * 58), new(342, 48)), serviceIntents[i]);
            Label(pages[4].transform, "Description", "Improve your skills through use.", Vector2.zero, new(350, 45), 15, Muted);
            var skills = Label(pages[4].transform, "Skill values", "", new(0, -80), new(350, 300), 21, TextColor);
            var cursor = Box(window.transform, "Carried stack", Vector2.zero, new(220, 42), Surface);
            var cr = cursor.GetComponent<RectTransform>(); cr.anchorMin = cr.anchorMax = new(.5f, .5f); cr.pivot = new(0, 1);
            cursor.GetComponent<Image>().raycastTarget = false;
            var cursorLabel = Label(cursor.transform, "Item", "", new(10, -3), new(200, 36), 15, Accent);
            var tooltip = Label(window.transform, "Item tooltip", "", Vector2.zero, new(260, 28), 17, TextColor, FontStyle.Bold);
            tooltip.rectTransform.anchorMin = tooltip.rectTransform.anchorMax = new(.5f, .5f); tooltip.rectTransform.pivot = new(0, 0);
            tooltip.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            tooltip.gameObject.SetActive(false);
            var feedback = Label(root.transform, "Action feedback", "", new(0, -610), new(1220, 32), 18, Accent);
            feedback.alignment = TextAnchor.MiddleCenter;
            feedback.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            Set(owner, "window", window); Set(owner, "arrangement", rr); Set(owner, "extension", extension);
            SetArray(owner, "pages", pages); SetArray(owner, "tabs", tabs); SetArray(owner, "slots", slotViews);
            Set(owner, "purse", purse); Set(owner, "summary", summary); Set(owner, "clanSummary", clanSummary);
            Set(owner, "skillSummary", skills); Set(owner, "pageTitle", title); Set(owner, "clanName", input);
            Set(owner, "close", close); Set(owner, "dropOne", dropOne); Set(owner, "dropStack", dropStack); Set(owner, "foundClan", found);
            Set(owner, "cursor", cr); Set(owner, "cursorText", cursorLabel); Set(owner, "tooltip", tooltip);
            Set(owner, "feedback", feedback);
            for (var i = 0; i < pages.Length; i++) pages[i].SetActive(i == 0);
            cursor.SetActive(false); window.SetActive(false);
            PrefabUtility.SaveAsPrefabAssetAndConnect(window, Folder + "/Inventory Workspace.prefab", InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            EditorSceneManager.SaveScene(ui.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static InventoryWorkspaceSlot MakeSlot(Transform parent, int index)
        {
            var go = Box(parent, "Slot " + index, Vector2.zero, new(66, 72), Slot);
            var item = Label(go.transform, "Item name", "", new(4, -10), new(58, 43), 12, TextColor);
            item.alignment = TextAnchor.MiddleCenter;
            var count = Label(go.transform, "Count", "", new(28, -48), new(32, 20), 14, Accent, FontStyle.Bold);
            count.alignment = TextAnchor.MiddleRight;
            if (index >= 27) Label(go.transform, "Shortcut", (index - 26).ToString(), new(5, -2), new(18, 17), 11, Muted);
            var hover = Box(go.transform, "Hover", Vector2.zero, Vector2.zero, new Color(.85f, .79f, .61f, .20f));
            Stretch(hover); hover.GetComponent<Image>().raycastTarget = false; hover.GetComponent<Image>().enabled = false;
            var view = go.AddComponent<InventoryWorkspaceSlot>();
            Set(view, "index", index); Set(view, "itemLabel", item); Set(view, "countLabel", count); Set(view, "highlight", hover.GetComponent<Image>());
            return view;
        }

        private static Transform Scroll(Transform parent, string name, Vector2 position, Vector2 size, float height)
        {
            var go = Box(parent, name, position, size, Color.clear);
            var viewport = Box(go.transform, "Viewport", Vector2.zero, size, Color.clear);
            viewport.AddComponent<RectMask2D>();
            var content = Box(viewport.transform, "Content", Vector2.zero, new(size.x, height), Color.clear);
            var scroll = go.AddComponent<ScrollRect>(); scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = content.GetComponent<RectTransform>(); scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 32;
            var track = Box(go.transform, "Scroll track", Vector2.zero, new(5, size.y), Slot);
            var tr = track.GetComponent<RectTransform>(); tr.anchorMin = new(1, 0); tr.anchorMax = Vector2.one;
            tr.pivot = new(1, .5f); tr.sizeDelta = new(5, 0); tr.anchoredPosition = Vector2.zero;
            var handle = Box(track.transform, "Handle", Vector2.zero, Vector2.zero, Muted); Stretch(handle);
            var bar = track.AddComponent<Scrollbar>(); bar.handleRect = handle.GetComponent<RectTransform>();
            bar.targetGraphic = handle.GetComponent<Image>(); bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            return content.transform;
        }

        private static void Action(Button button, CombatIntent intent)
        {
            button.GetComponent<Image>().color = new(.20f, .29f, .32f, 1);
            Set(button.gameObject.AddComponent<InventoryWorkspaceAction>(), "intent", (int)intent);
        }
        private static GameObject Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.color = color; image.sprite = rounded; image.type = Image.Type.Sliced;
            image.raycastTarget = color.a > 0;
            return go;
        }
        private static void Stretch(GameObject go)
        {
            var r = go.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero; r.pivot = new(.5f, .5f);
        }
        private static Text Label(Transform parent, string name, string text, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var label = go.GetComponent<Text>(); label.font = font; label.fontSize = fontSize; label.fontStyle = style;
            label.color = color; label.text = text; label.alignment = TextAnchor.UpperLeft; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
        private static Button Button(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var go = Box(parent, name, position, size, Surface);
            var button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>();
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new(1.35f, 1.35f, 1.25f);
            colors.pressedColor = new(.8f, .8f, .75f); colors.selectedColor = new(1.25f, 1.25f, 1.2f); colors.fadeDuration = .12f; button.colors = colors;
            var nav = button.navigation; nav.mode = Navigation.Mode.None; button.navigation = nav;
            var label = Label(go.transform, "Label", name, Vector2.zero, size, 15, TextColor); label.alignment = TextAnchor.MiddleCenter;
            return button;
        }
        private static Sprite MakeRoundedSprite()
        {
            var path = Folder + "/Rounded panel.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (var y = 0; y < 32; y++) for (var x = 0; x < 32; x++)
                {
                    var dx = Mathf.Max(7 - x, 0, x - 24); var dy = Mathf.Max(7 - y, 0, y - 24);
                    var alpha = Mathf.Clamp01(7.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
                texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new(8, 8, 8, 8); importer.mipmapEnabled = false; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
        {
            var data = new SerializedObject(target); data.FindProperty(name).objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Set(UnityEngine.Object target, string name, int value)
        {
            var data = new SerializedObject(target); data.FindProperty(name).intValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void Set(UnityEngine.Object target, string name, bool value)
        {
            var data = new SerializedObject(target); data.FindProperty(name).boolValue = value; data.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetArray<T>(UnityEngine.Object target, string name, T[] values) where T : UnityEngine.Object
        {
            var data = new SerializedObject(target); var array = data.FindProperty(name); array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
