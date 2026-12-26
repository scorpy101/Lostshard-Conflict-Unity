using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lostshard.UnityGame
{
    // Development UI for the existing server actions. No local inventory mutations.
    public sealed class PrototypeWorkbench : MonoBehaviour
    {
        [SerializeField] private GameplaySession session;
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private PlayerCameraRig cameraRig;
        private bool open, busy;
        private string message = "Ready";
        private string clanName = "";
        private Rect window = new Rect(24, 50, 370, 385);

        public void Configure(GameplaySession connection, LostshardGameplay actions, PlayerCameraRig rig)
        {
            session = connection;
            gameplay = actions;
            cameraRig = rig;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (session == null || !session.Connected || keys == null) return;
            if (!open && Cursor.lockState == CursorLockMode.Locked && keys.lKey.wasPressedThisFrame)
                SetOpen(true);
            else if (open && keys.escapeKey.wasPressedThisFrame)
                SetOpen(false);
        }

        private void SetOpen(bool value)
        {
            open = value;
            if (cameraRig != null) cameraRig.SetUiMode(value);
        }

        private void OnGUI()
        {
            if (session == null || !session.Connected) return;
            if (!open)
            {
                GUI.Label(new Rect(16, 12, 580, 25),
                    "L  Workbench    I  Inventory    F6  Claim    F7 / F8  Place / remove");
                return;
            }
            window = GUILayout.Window(71231, window, DrawWindow, "Lostshard prototype");
        }

        private void DrawWindow(int id)
        {
            GUILayout.Label("Resources and crafting");
            GUI.enabled = !busy;
            if (GUILayout.Button("Craft planks")) Run(async () => (await gameplay.ActAsync(CombatIntent.CraftTimberBlocks)).Notice.ToString());
            if (GUILayout.Button("Craft stone blocks")) Run(async () => (await gameplay.ActAsync(CombatIntent.CraftStoneBlocks)).Notice.ToString());
            GUILayout.Label("Magic");
            if (GUILayout.Button("Cast Light")) Run(async () => (await gameplay.CastAsync("Light")).Notice.ToString());
            if (GUILayout.Button("Cast Moon Jump")) Run(async () => (await gameplay.CastAsync("Moon Jump")).Notice.ToString());
            GUILayout.Label("Property and clans");
            if (GUILayout.Button("Claim current plot")) Run(async () => (await gameplay.ClaimPlotAsync()).Notice.ToString());
            clanName = GUILayout.TextField(clanName, 32);
            if (GUILayout.Button("Found clan") && !string.IsNullOrWhiteSpace(clanName))
                Run(async () => (await gameplay.FoundClanAsync(clanName.Trim())).Notice.ToString());
            GUI.enabled = true;
            GUILayout.Label(message, GUILayout.Height(32));
            if (GUILayout.Button("Close")) SetOpen(false);
            GUI.DragWindow(new Rect(0, 0, 10000, 22));
        }

        private async void Run(Func<Task<string>> action)
        {
            if (busy) return;
            busy = true;
            try { message = await action(); }
            catch (Exception error) { message = error.Message; }
            finally { busy = false; }
        }

        private void OnDestroy()
        {
            if (open && cameraRig != null) cameraRig.SetUiMode(false);
        }
    }
}
