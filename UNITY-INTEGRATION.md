# Lostshard Unity code and migration map

Look inside **Unity/Assets/Lostshard/Scripts** for the code the Unity editor compiles. The Unity client connects straight to the Lostshard game server. It opens and decodes the original wire messages in Unity C#, without a bridge executable or an old preview client running in the background.

The original **server/** remains the authoritative host for this checkpoint. If you want solo rules and a dedicated host built entirely from Unity-compatible source as well, that is the next simulation port. Keep the authority rules reusable inside Unity and run the same simulation in-process for solo or in a Unity Dedicated Server build for multiplayer. Match recorded behavior before replacing the current server.

See the [full script index](UNITY-SCRIPT-INDEX.md) for every file, its role and the folder totals.

## Code organized by responsibility

| Folder | Implemented today | Next work in this folder |
| --- | --- | --- |
| Character | Controller, jump, sprint, crouch and F5 cameras. | Species selection, rig sockets, Animator state, hand and weapon presentation, pose flags and shared collision. |
| Gameplay | Direct server facade, profile registration, ordered presence polling, relocation and original spell aliases. | Login and reconnection screens, spawn selection, spellbook UI state, stick bindings, hit and spell feedback, skills and alignment. |
| Networking | Direct handshake, presence and player snapshots. | Persistent presence channel for frequent traffic, creature/loot presentation data, LAN invitation security and reconnect behavior. |
| Plots | Direct plot read, claim, placement and removal through the server, plus block, excavation and land ownership snapshot models. | Render saved blocks and claim outlines, implement preview placement and permissions UI, and prove an actual shelter survives restart. |
| Inventory | Direct chest reads and transactions, basic authoritative material counts, and backpack-to-hotbar assignment and slot swaps. | Build the inventory panel prefab, add a drag ghost, present all item and equipment counts, craft, drop, and connect hotbar use to gameplay. |
| Clans | Direct clan state, chat and rally calls, plus founding through the gameplay component. | Panel, invite and acceptance flows, headquarters, hill progress and event feedback. |
| World | Base terrain formulas, finite chunk loading, collisions, seeds for local scenery and town anchors. | Author new hub prefabs, matching collision, roads, seeded sites, water, NPC services and travel. |
| Editor | WorldDev scene setup and direct connection smoke check. | Extend verification when rebuilding the complete play loop. |

Keep runtime logic in these groups. Add new groups such as **Combat**, **Magic**, **Towns**, or **Interface** when they develop their own components. Fifty or more C# files is plausible for the complete game. Aim for a clear responsibility per file and a verified feature per milestone.

## Start here

| What you are doing | Open | When to continue |
| --- | --- | --- |
| Opening the project or learning the controls | [Build manual, Chapters 1–2](UNITY-BUILD-MANUAL.md#1-create-or-open-the-project) | WorldDev opens, solid ground is available and the three F5 views work. |
| Making a model, rig, animation or building | [Build manual, Chapters 3–9](UNITY-BUILD-MANUAL.md#3-make-your-first-building-in-blender) | The imported prefab is correctly scaled, oriented and usable in an offline scene. You can continue this while network code is being wired. |
| Attaching a script or finding its implementation | [Script index](UNITY-SCRIPT-INDEX.md) | You know which object owns the component or which runtime service the code should call. |
| Connecting a scene or adding a real spell, plot, chest, or clan action | This guide, starting with [A](#a-prepare-a-repeatable-local-session) | The current action succeeds or returns the expected denial, and the scene shows the result. Then add the next action. |
| Moving the authoritative C# rules into Unity | [Simulation migration](#move-the-remaining-simulation-into-unity) and [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) | The new authority passes the same success, denial and save/reopen checks as the existing server. |
| Packaging a playtest | [Build manual, Chapter 13](UNITY-BUILD-MANUAL.md#13-test-build-and-hand-over-the-game) and [roadmap](UNITY-ROADMAP.md) | The current game loop works in the build and its remaining gaps are recorded. |

The direct connection was verified in editor batch mode with a fresh local server. It covered seed 317, name registration, Moon Jump's Magery denial, clan founding and readback, plot claiming, and a missing chest response. **WorldDev starts offline.** The steps below connect an authored Unity scene and explain which UI and visual pieces still need to be built.

## A. Prepare a repeatable local session

1. Open the existing **Unity** subfolder in Unity Hub with editor **6000.3.8f1**. Open **Window → General → Console**. Fix compile errors before adding more components.
2. Select **Lostshard → Open World Dev**. Press Play, walk with WASD, test a slope and check F5 in all three views. Escape releases the cursor. Exit Play Mode. This isolates controller issues before networking enters the picture.
3. Save a separate scene using **File → Save As**, under **Assets/Lostshard/Scenes**, for example **NetworkDev**. Use it for integration while keeping **WorldDev** available for a quick offline comparison.
4. Open PowerShell in the repository root, the folder containing **Start-Server.cmd**. Run **.\Start-Server.cmd --save ".\UnityPrototypeWorld.json" --world-seed 317**. Leave that server running while you work in the editor.
5. Use **127.0.0.1** and **26490** for the default local host. If binding fails, determine which existing process owns the port before choosing another. For a different port, set **$env:LOSTSHARD_PORT = "26491"** in the same PowerShell session before starting the server, and use 26491 in Unity. Clear that environment variable later in that shell if you want the default again.
6. A fresh save uses the requested seed. Reopening a saved file retains its own seed. For an independent test, use a new save filename. Keep one stable save for restart checks and another for disposable experiments.
7. **Continue when** your scene walks offline and the server stays running with a known host, port and save. If Unity later reports a refused connection, return here before touching your UI.

## B. Bind the scene and join with a character

1. With **NetworkDev** open in Edit Mode, create an empty object and name it **GameSession**. Use **Add Component → LostshardGameplay** on that object.
2. Drag the player object with **PlayerMotor** into **LostshardGameplay → Player**. Set **Server Host** and **Server Port** to the endpoint you started.
3. Add **GameplaySession** to the same object. Drag the player into its **Player** field, which expects the **PlayerMotor** component. Leave **Snapshot Interval** at the default for initial testing. The **ChunkWorld** on the world root remains the terrain presenter.
4. Choose an initial spawn on a clear, supported piece of terrain. In your custom Order scene, give that point a marker such as **Spawn_Order**. To test without a built town, use the existing WorldDev starter position and a fresh lawful profile. Check it offline before registering.
5. Create a small login Canvas with a name input, a **Connect** button, and a text field for status. Add **Graphic Raycaster** on the Canvas and an **EventSystem** with **Input System UI Input Module**. Use one EventSystem per scene.
6. For the first hook, create a login controller with an Inspector reference to **GameplaySession**. Expose a public button handler. In Edit Mode connect it in **Button → On Click**, then select your login controller and handler from the function menu.
7. In the handler, generate a GUID once per development profile and reuse it. Pass that private GUID and the entered name to **ConnectAsync(profileId, name)**. Keep the GUID out of logs and screenshots. Use a fresh GUID for a second tester. Try a valid short name such as **Mira Ashbranch**.
8. Disable the Connect button while the task is running. Show the returned **Notice**. Only close the login panel when it returns **NameRegistered**. If it returns **NameRejected**, show the name rules or retain the already-registered name for that profile. The current component is meant for one successful registration per scene session.
9. Subscribe to **GameplaySession.ConnectionFailed** to show a clear connection error during play. Keep the first reconnect path simple. Return to a fresh session scene, reuse the same saved profile GUID and reconnect. Keep login UI available when the first connection fails.
10. Do a readback through **LostshardGameplay.ReadPlotsAsync()** and temporarily display its **Seed**, **GeneratorVersion**, and **Revision**. Expect 317 on the new seeded save. A read can omit unchanged collections. Keep previously read collections when **HasChanges** is false.
11. **Continue when** the actual Unity scene registers a name, displays a server state, and handles a stopped or incorrect server with an intelligible error. Clicking Play alone opens the terrain scene. It takes the login hook to start the game session.

## C. Wire world readback and presentation

1. Subscribe a world presentation component to **PlotStateReceived**. Keep current blocks, claims and excavation entries in a keyed cache and use the **Revision** to request updates.
2. Keep **ChunkWorld** as the terrain source for this slice. In the existing starter, seed is an Inspector setting for decorative prop positions and base height follows the fixed formulas. To apply server seed automatically, add a world initialization handoff before chunk creation. Until then, manually match the Inspector seed for the first comparison.
3. Convert block coordinates to Unity metres using **WorldBlock.CellSize**, which is **0.75 m**. Start with a planks material and a stone material. Separate colliders and visible mesh instances and choose a stable model origin for each prefab.
4. Render claim bounds from the server plot center and **LandPlot.Radius**. Display an owner or trusted-builder cue after receiving the actual ownership data. Reserve a separate Unity visual for selected or nearby claims so a debug outline does not become permanent world geometry.
5. Read nearby-player poses from **PresenceState.Players**. Create or update visuals by stable ID. Remove entries that leave range. Use a separate remote character prefab so remote objects never read local keyboard input.
6. Leave creature, tree and loot presentation until it has typed snapshot fields and prefabs to consume. The current presence reader consumes those packet sections to stay aligned, while only presenting the fields implemented in **PresenceState**.
7. **Continue when** a world read returns repeatable seed and revision values and one saved construction change can be displayed from the snapshot without guessing its position.

## D. Build the inventory and hotbar UI

1. In **NetworkDev**, create a Canvas group for the inventory and a separate row for the hotbar. Keep one EventSystem and verify that a plain Button receives clicks before adding drag targets.
2. Add **InventoryHotbar** to a persistent UI root and drag **GameSession's LostshardGameplay** into its **Gameplay** field. Leave this state component enabled while the inventory window closes and opens. It updates when a new server presence snapshot arrives.
3. Create a backpack slot from a uGUI **Image** with raycast targeting enabled. Add a **CanvasGroup** and **InventorySlotView**. Create a child using **UI → Text (Legacy)** if your menus default to TextMeshPro. The current **Label** field expects **UnityEngine.UI.Text**.
4. Wire the slot's **Inventory** field to your InventoryHotbar, assign the child text as **Label**, and set **Hotbar Index** to **-1**. For the first **Backpack Item**, choose **Planks** or another supported stack.
5. Duplicate the prefab for other supported stacks. The present count adapter supports timber, planks, sticks, stone, copper, iron, coal, rune dust, raw and cooked meat, stone blocks, and glass blocks. For a new item, first expose its authoritative field in the presence snapshot, then map it to a slot. Verify its nonzero count before testing drag and drop.
6. Make nine hotbar views. Set **Hotbar Index** to 0 through 8, assign each label, and point them to the same InventoryHotbar. Their item assignments start empty. The **Backpack Item** setting has no effect on a hotbar view.
7. Enter play with a named session and obtain a supported item through the existing game loop or a disposable server fixture for the UI test. If the pack is empty, the slot's label should be empty. Avoid adding a default starter kit just to demonstrate dragging.
8. Drag from a filled backpack slot to an empty hotbar slot. Then drag between two occupied hotbar slots. Check the target item and both quantities after the swap. These are hotbar assignments, so the server's inventory counts should stay the same.
9. Close and reopen the inventory. Read the next snapshot after spending or dropping an assigned item. The current component clears a slot when its authoritative count reaches zero. For a later feature, persist assignments in a player-specific Unity profile and restore them against a fresh server snapshot.
10. Treat free placement inside the backpack, splitting stacks, drop, crafting, held-item selection and a cursor ghost as separate tasks. The current component displays known item totals and supports hotbar assignments. For physical inventory mutations, send the existing server action and wait for its result before reconciling quantities.
11. **Continue when** the UI opens and closes reliably, you can assign and swap hotbar items, and the pack counts stay correct. If dragging does nothing, check the source count, Canvas raycasts, EventSystem module, the target index and shared InventoryHotbar before editing gameplay code.

## E. Hook up one spell end to end

1. Read the [handoff's skills and magic section](docs/LOSTSHARD-CONFLICT-HANDOFF.md#skills-magic-and-clans) for the behavior and the list of legacy spells still needing parity. Start with **Moon Jump** because it has an observable authority decision and a visual movement result.
2. Add a spell button or command handler that calls **LostshardGameplay.CastAsync("Moon Jump")**. Keep the same component for chat and a future stick-binding selector. The aliases already map to the existing spell intent.
3. Feed the resulting **Notice** back to a UI text element. On a fresh profile expect **MoonJumpNeedsMagery**. Verify mana and items remain unchanged on this denial before testing a profile with the skill and reagents.
4. On a suitable test profile, confirm the server approves the cast and exposes **HasMoonJump**. The motor reads that state for the boosted jump. Give timed visual effects and sound start and stop cues based on authoritative state.
5. For targeting spells, provide current look pitch, yaw, and equipment through **GameplaySession** and **PlayerMotor**. Test a blocked destination and a successful open-air teleport. A returned relocation should move the controller to the authoritative point. Wire destination chunk readiness before attempting far jumps or crossings.
6. For stick casting, store the selected canonical spell name in the hotbar assignment. When the player right-clicks a stick, send the same **CastAsync** action as chat. Keep cooldowns, mana, reagents and target checks in the authoritative simulation.
7. **Continue when** the expected denial and one successful cast work through real Unity UI with correct resource feedback. Then add the remaining implemented spells and use the handoff to schedule the missing ones.

## F. Wire claims, placement, storage and clans

1. **Read the site.** Use **ReadPlotsAsync** and present existing ownership. Find clear ground outside towns, ruins and other reservations. Do the first claim with a fresh profile and sufficient clearance.
2. **Claim.** Add a button for **ClaimPlotAsync**. Use the returned notice to show whether the claim was accepted. On success, refresh ownership and draw the plot boundary. Test a second claim on the same profile and an overlap with a different profile.
3. **Place.** Raycast against terrain or blocks. Snap the target to the shared block grid. For an adjacent block, choose the cell on the intended side of the hit surface. Show a preview before submitting the material ID and coordinates to **PlaceBlockAsync**.
4. Render accepted edits from the returned plot snapshot. Keep the cursor or preview visual separate from placed objects. Handle an unchanged snapshot by retaining world data you already drew. If a placement is rejected, keep the prior block and inventory state and display the received notice.
5. Use **RemoveBlockAsync** for the first server-approved removal. Break progress can drive the existing visual idea of cracks later. Confirm the placed item and removal result survive reconnect and server restart.
6. Test one player's own claim, trusted builder access, and an unrelated profile. For trust and release, wire the corresponding **BuildAction** through a Unity-facing method when adding those controls. Treat plot upgrades and claim expansion as a separate behavior decision in the handoff. The current smoke check proves a claim, and does not establish a Unity plot upgrade system.
7. Use **ChestAsync(block)** to inspect a placed chest. Add controls for **ChestAction.Store**, **Take** and **ToggleLock** as appropriate. Show server counts and denials. Test too far away, locked storage, and one legitimate transfer.
8. Add a clan creation input and call **FoundClanAsync** with a valid short clan name. Display the returned presence clan name and role. Then call **ReadClanAsync** for clan details. The roster reply lists other eligible online members, so a solo clan founder can have an empty list there.
9. For a second profile, add invitations and acceptance using the typed gameplay intents and their required arguments from the current server. Verify acceptance and visibility from both profiles. Use **ExchangeClanAsync** for clan chat or rally and use the response to show cooldowns and denials.
10. Only after the simple clan flow works, wire headquarters and hill events against the [handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md). Check interrupted claims and changing claimants using separate tester profiles.
11. **Continue when** one supported shelter survives a restart, one chest transfer is correct, and two profiles can interact with the same clan. Add more vendors and plot features after those checks so progress is measured on actual game behavior.

## G. Bring art and gameplay together

1. Use an Order graybox with a spawn, one gate, one vendor marker and a road to the starter hunt first. Bring in the Blender modules a district at a time after the relevant paths and stairs stand up to a playtest.
2. Put colliders and service approach markers on the authored prefabs. Check paths in first person and both third-person views. A Unity collider affects the local client. Keep final collision and service positions synchronized with the authoritative map.
3. Wire the safe lawful route through the Briarback hunt. The meaningful gate is **accept contract → fight → loot → return → buy supplies → claim → build → reopen**. Use one placeholder enemy and one NPC visual until the state transitions work.
4. Add Chaos's two exits and underworld services. Verify both routes are walkable and travel arrivals have a solid surface with safe headroom. Test guard and alignment behavior where it applies before decorating both routes.
5. Use the manual's rig and Animator chapters while connecting movement, grounded state, equipment use, hit, cast and death to visual states. For melee, inspect the entire arm swing in both F5 views. Let server state drive damage and knockback and keep animations in sync with it.
6. Compare an actual screenshot with the visual refs. After the first region works, add another seed, remote villages, travel and performance checks. Follow the [release chapter](UNITY-BUILD-MANUAL.md#13-test-build-and-hand-over-the-game) for a Windows playtest.

## Stop here when a check fails

| Symptom | First check | Resume after |
| --- | --- | --- |
| Game view works offline, Connect fails | Server process, host, port, firewall only if testing beyond loopback, and the first Unity Console error. | A named profile returns presence state. |
| Game state reads correctly but no UI updates | GameSession and PlayerMotor references, scene subscription, and the status label assigned to your login controller. | The expected snapshot or feedback appears in the scene. |
| Spell denied or materials missing | Exact name and **Notice**, then skill, mana, item count, and range. | The denial matches the authored rule, or the underlying state has been fixed. |
| Placement shows a ghost block then disappears | Authoritative notice, coordinate shift across negative axes, claim ownership, item and target range. | Server snapshot contains the correct block. |
| State works until restart | Named save path and private profile GUID. Check that the same seed/revision can be read after restarting. | The expected plot, items and progression return. |

## Move the remaining simulation into Unity

1. Extract save models, inventory transactions, combat, skill and spell effects, plot permissions, clans and NPC services into pure C# assemblies under **Scripts/Simulation**. Give each domain a subfolder. Preserve numeric IDs, time units, cooldowns, and notice codes.
2. Isolate .NET-only concerns at assembly edges. Replace host-specific socket, path, clock, and persistence APIs with Unity-compatible host implementations. Keep gameplay state independent of scenes, GameObjects, and the Unity main thread.
3. Add a Unity solo host that instantiates the simulation directly. Add a headless Unity dedicated server target for multiplayer, against the same simulation and save schemas. Keep server authority for inventory, damage, spells and claims in online play.
4. Replay parity scenarios from the [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) before cutting over. Prioritize named join, harvest, craft, hunt, loot, plot, shelter, spell costs, alignment and clan persistence. Compare denial paths and saved reopen state as well as successful actions.

For the old Windows client inventory and presentation source, see [preview](preview). The [build manual](UNITY-BUILD-MANUAL.md) covers Blender, rigs, prefabs, towns and the full scene workflow.

## Copyable integration prompt

> I’m building Lostshard - Conflict using the Unity script index, build manual, and integration guide. I reached integration section [letter], step [number]. The last verified checkpoint was [result]. My scene is [scene], the component is [component], and the server response or Console error is [message]. Show me exactly which object, Inspector field, or code entry point to inspect. Give me one step at a time and tell me the expected result before I continue. This part is unclear to me: [what I am stuck on].
## Optional first login button script

Use this small controller if your new scene has no login code yet. Save it as **Unity/Assets/Lostshard/Scripts/Gameplay/LocalLoginView.cs** in your own working copy. This example is in the guide only, so it is outside the audited 23-file count. It uses uGUI **Input Field (Legacy)** and **Text (Legacy)** components.

```csharp
using System;
using Lostshard.UnityGame;
using UnityEngine;
using UnityEngine.UI;

public sealed class LocalLoginView : MonoBehaviour
{
    [SerializeField] private GameplaySession session;
    [SerializeField] private InputField characterName;
    [SerializeField] private Button connectButton;
    [SerializeField] private Text status;
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private PlayerCameraRig cameraRig;
    [SerializeField] private PlayerMotor playerMotor;
    [SerializeField] private string localProfileSlot = "NetworkDev";

    private bool connecting;

    public async void Connect()
    {
        if (connecting)
            return;

        var nameToRegister = characterName.text.Trim();
        if (nameToRegister.Length == 0)
        {
            status.text = "Enter a character name.";
            return;
        }

        connecting = true;
        connectButton.interactable = false;
        status.text = "Connecting…";
        try
        {
            var key = "lostshard.dev.identity." + localProfileSlot;
            if (!Guid.TryParse(PlayerPrefs.GetString(key), out var identity) || identity == Guid.Empty)
            {
                identity = Guid.NewGuid();
                PlayerPrefs.SetString(key, identity.ToString());
                PlayerPrefs.Save();
            }

            var state = await session.ConnectAsync(identity, nameToRegister);
            if (this == null)
                return;
            status.text = state.Notice.ToString();
            if (!session.Connected)
                return;

            playerMotor.enabled = true;
            cameraRig.enabled = true;
            loginPanel.SetActive(false);
        }
        catch (Exception error)
        {
            if (this != null)
                status.text = error.Message;
        }
        finally
        {
            if (this != null)
            {
                connecting = false;
                connectButton.interactable = !session.Connected;
            }
        }
    }
}
```

1. Add the component to an object **outside** the login panel so closing the panel keeps the controller available. Drag the session, legacy input field, button and status text, panel root, player motor, and camera rig into their named fields.
2. Start with the camera rig and player motor unchecked in the Inspector while the login panel is shown. Leave the GameSession enabled. The successful login enables these components.
3. In the button's **On Click** list, add the controller object and select **LocalLoginView → Connect**. Save the scene and enter Play Mode. After logging in, click the Game view to grab the mouse if it is released.
4. Use another **Local Profile Slot** value to make a separate local test profile. Keep using the same slot when you expect a character to reopen. Replace this local development profile storage with the final character profile design before shipping.
