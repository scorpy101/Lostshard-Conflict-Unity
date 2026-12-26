using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    public sealed class InventoryPanel : MonoBehaviour
    {
        private LostshardGameplay gameplay;
        private PlayerCameraRig cameraRig;
        private GameObject canvas;
        private Text counts, notice;
        private bool open, crafting;

        public void Configure(LostshardGameplay session, PlayerCameraRig rig)
        {
            gameplay = session;
            cameraRig = rig;
            gameplay.PresenceReceived += Present;
            canvas = new GameObject("Inventory Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 20;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvas.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);
            var panel = new GameObject("Inventory", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(420, 350);
            panel.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.17f, 0.96f);
            Label(panel.transform, "Inventory", 25, 130, 40);
            counts = Label(panel.transform, "Timber: 0", 18, 55, 100);
            Button(panel.transform, "Craft planks", -20, () => Craft(CombatIntent.CraftTimberBlocks));
            Button(panel.transform, "Craft stone blocks", -65, () => Craft(CombatIntent.CraftStoneBlocks));
            notice = Label(panel.transform, "I / Esc to close", 16, -125, 60);
            canvas.SetActive(false);
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (canvas == null || keys == null || !gameplay.IsRegistered) return;
            if (open && (keys.iKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
                SetOpen(false);
            else if (!open && Cursor.lockState == CursorLockMode.Locked && keys.iKey.wasPressedThisFrame)
                SetOpen(true);
        }

        private void SetOpen(bool value)
        {
            open = value;
            canvas.SetActive(value);
            cameraRig.SetUiMode(value);
        }

        private void Present(PresenceState state)
        {
            if (counts != null)
                counts.text = $"Timber: {state.Timber}     Planks: {state.Planks}\nStone: {state.Stone}     Stone blocks: {state.StoneBlocks}";
        }

        private async void Craft(CombatIntent intent)
        {
            if (crafting) return;
            crafting = true;
            try
            {
                var state = await gameplay.ActAsync(intent);
                if (notice != null) notice.text = state.Notice.ToString();
            }
            catch (Exception error)
            {
                if (notice != null) notice.text = error.Message;
            }
            finally { crafting = false; }
        }

        private static Text Label(Transform parent, string content, int size, float y, float height)
        {
            var item = new GameObject("Label", typeof(RectTransform), typeof(Text));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(390, height);
            rect.anchoredPosition = new Vector2(0, y);
            var label = item.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = content;
            return label;
        }

        private static void Button(Transform parent, string title, float y, UnityEngine.Events.UnityAction action)
        {
            var item = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(310, 38);
            rect.anchoredPosition = new Vector2(0, y);
            item.GetComponent<Image>().color = new Color(0.20f, 0.32f, 0.35f);
            item.GetComponent<Button>().onClick.AddListener(action);
            Label(item.transform, title, 16, 0, 36);
        }

        private void OnDestroy()
        {
            if (gameplay != null) gameplay.PresenceReceived -= Present;
            if (canvas != null) Destroy(canvas);
        }
    }
}
