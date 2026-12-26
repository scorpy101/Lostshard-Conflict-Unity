# Lostshard Unity playtest

Open **Lostshard > Play Lostshard** in Unity, then press Play. The scene is
`Assets/Lostshard/Scenes/Lostshard Playtest.unity`.

The playtest connects to the local Lostshard server on 127.0.0.1:26490.
If the server is already running, use it. To start a separate persistent
Unity test world when the port is free, run from the project folder:

    dotnet run --project .\server\Lostshard.Server.csproj -- --world-seed 317 --save .\UnityPlaytest-world.json

Enter a character name, choose a species and connect. The local profile
identity is saved in Unity PlayerPrefs. Server saves live at the path passed
to `--save`. Keep that path to retain the world.

## Controls

- WASD move, mouse look, Space jump, Shift sprint, Ctrl crouch.
- F5 changes camera view. Escape releases the cursor. Click to capture it again.
- I opens the 27-slot backpack and 9-slot hotbar inventory, C crafting, L property, N clan, V services.
- Select Gather or an owned axe and left click a nearby tree to chop it. Each hit marks the trunk; after it falls, press E near the stump to collect timber. G also requests a tree chop.
- 1–9 select a hotbar slot. Left click uses or attacks with its item. With Planks or Stone blocks selected,
  left click places a block and right click removes one.
- T opens the existing chat interface.
- Claim a plot from Property before placing blocks. The server checks reach,
  ownership, materials and protected areas.
- Services includes banking, Light, Moon Jump, town supplies and travel.
  The server checks location and requirements for each action.

## Content

The scene streams the standalone client's authored district geometry and
textures in world coordinates. Town paving is sampled from the shared world
rules. Imported environment prefabs supply the garden trees and ground cover.
Characters use the standalone meshes with a procedural Unity joint rig.

To regenerate district geometry and the server-matched forest layout after changing standalone art or town bounds, build the
preview and run from the repository root:

    dotnet build .\preview\Lostshard.Preview.csproj -c Release
    dotnet .\preview\bin\Release\net10.0-windows\Lostshard.Preview.dll --export-unity-districts .\Unity\Assets\Lostshard\Resources\StandaloneDistricts

The standalone export omits its simplified garden tree meshes so Unity can
use the imported trees. TownPreview 18 and Gameplay Prototype 1 remain
available separately.

## Current scope

This is a playable integration slice. The full standalone interface, NPC
behavior, creature simulation presentation, complete spell and item selection,
and every building material still need Unity presentation work. The server
remains authoritative for the actions exposed by the playtest.
## Latest development status

See [Unity development plan](UNITY-DEVELOPMENT-PLAN.md) for milestones and verification. K opens the skills ledger. Q requests a practice strike. E collects nearby fallen wildlife or timber. Restart Play Mode after the script reload to initialize the new Chaos fortress and wildlife presentation.

The hotbar is the bottom nine inventory slots; select one with keys 1 through 9. In the backpack, left click a slot to pick up or place its stack. Right click a stack to pick up half, then right click other slots to place one item at a time. Left click matching stacks to combine them, or different stacks to swap. The cursor is saved with the inventory. Use **Drop one** or **Drop stack** to drop the cursor stack, or the selected hotbar stack when the cursor is empty. Outside the backpack, Q drops one from the selected hotbar slot and Ctrl+Q drops the stack. Dropped supplies appear as a pouch; press E beside it to recover them. These changes are saved by the server. Gold remains a separate purse balance. Restart the server after updating it so Unity can use the new inventory protocol.
