# Building damage, test materials and field of view

Equip an axe and left-click wood modules. Use a pickaxe for stone or metal. Hits show remaining health and briefly flash the piece. Ownership, clan/trust and plot permissions still apply; this does not enable raiding protected buildings.

Breaking a piece drops its paid construction materials in the existing loot bags. Press E to collect. Paid upgrades are included. Breaking a support also removes and refunds the modules attached through its saved support chain. Building Plan removal remains a deliberate no-refund action.

New pieces track their actual paid costs. Pieces built free in creative mode return nothing. Older saved pieces lack payment history, so they refund their current-tier recipe; their previous upgrades or creative origin cannot be recovered.

Authorized operators can enter `/buildmode on` in chat. It grants a Building Plan, stone axe and copper pickaxe, enables unlimited placement/upgrades, and breaks editable modules in one hit with the correct tool. `/buildmode off` restores normal costs and damage. The same controls are in the owner section of V -> Services (scroll down). Existing operator authorization applies; ordinary clients cannot enable it.

Open **View / FOV** from the backpack, or **View settings** on the title screen. Drag the slider from 55 to 100 degrees. The default is 75; Reset restores it. The choice saves locally and survives scene reloads. The settings panel releases the cursor and blocks gameplay clicks without pausing the server.

The updated Windows player and matching server are in `_codex_build/building-damage15/player`. Run `tools/Launch-AuthoredPlaytest.ps1` for the isolated copied review world. Original worlds have not been migrated. Evidence and limits are recorded in phase 16 of IMPLEMENTATION-PHASES.md.
