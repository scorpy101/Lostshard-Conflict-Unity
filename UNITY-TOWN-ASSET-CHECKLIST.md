# Lostshard – Conflict | Order and Chaos asset checklist

Use this list to plan modular assets for Blender, image generation, TRELLIS and Unity. The town hierarchies show how to organize the assembled scenes. Reuse the same prefab wherever a piece repeats.

The layout and names below are a proposed assembly plan. Check routes and service positions against the [gameplay handoff](docs/LOSTSHARD-CONFLICT-HANDOFF.md) and the [build manual](UNITY-BUILD-MANUAL.md). Town dimensions and exact placements remain to be decided in the scene.

## Order

Order is a fortified town with four entrances, pale stone walls, blue roofs and banners, homes, services and a central double spiral with a raised garden ring.

```text
Order_Town
├── Perimeter
│   ├── Wall_North (repeated straight sections)
│   ├── Wall_South
│   ├── Wall_East
│   ├── Wall_West
│   ├── CornerTower_NW
│   ├── CornerTower_NE
│   ├── CornerTower_SW
│   └── CornerTower_SE
├── Gates
│   ├── NorthGate
│   ├── SouthGate
│   ├── EastGate
│   └── WestGate
├── Buildings
│   ├── Bank
│   ├── WelcomeHall
│   ├── GuardHouse (repeat near gates)
│   └── Cottages (repeat with variations)
├── Market
│   ├── MarketStreet
│   ├── VendorStalls
│   └── StallAwnings
├── CentralSpiral
│   ├── PlazaBase
│   ├── LightStair
│   ├── DarkStair
│   ├── StairLandings
│   ├── UpperGardenRing
│   ├── SupportColumns
│   ├── Railings
│   └── GardenBedsAndTrees
├── Roads
│   ├── MainRoutes
│   ├── GateApproaches
│   └── SidePaths
├── Decorations
│   ├── BannersAndSigns
│   ├── Lanterns
│   ├── BenchesAndCrates
│   └── TreesAndPlanters
└── GameplayMarkers
    ├── Spawn_Order
    ├── GateApproaches
    ├── Bank_Approach
    ├── Market_Approaches
    └── Guard_Posts
```

### Order asset checklist

- [ ] Straight wall section with matching end faces
- [ ] Outer corner wall and inner corner wall
- [ ] Corner tower with blue roof
- [ ] Arched gate with walkable opening and ORDER sign
- [ ] Blue banner and wall lantern
- [ ] Cottage foundation, wall sections, door, windows and roof
- [ ] Guard house with approach space
- [ ] Bank exterior, interior floor, counter and teller positions
- [ ] Market stall frame, counter, awning and display props
- [ ] Welcome hall exterior and walkable interior
- [ ] Central plaza floor and spiral base
- [ ] Light spiral stair tread or short stair segment
- [ ] Dark spiral stair tread or short stair segment
- [ ] Landings and stair edge trim
- [ ] Upper garden ring arc segment with level walking surface
- [ ] Ring support columns and railings
- [ ] Garden beds, trees and planters
- [ ] Road and plaza surfaces, intersections and gate approaches
- [ ] Benches, crates and other small street props

Keep the two stair routes distinct. Check headroom where they pass near one another and leave clear openings where they meet the upper ring.

## Chaos

Chaos is a connected underground settlement with a monumental skull entrance, lava from both eyes, a lower market and a separate rear exit. Its routes need to work in both directions.

```text
Chaos_Town
├── Surface
│   ├── SkullEntrance
│   ├── SkullLanding
│   ├── RearExit
│   └── BasaltRockSurround
├── Skull
│   ├── SkullCranium
│   ├── JawAndTeeth
│   ├── EyeLava_Left
│   └── EyeLava_Right
├── SkullStair
│   ├── StairSections
│   └── Landings
├── LowerHall
│   ├── FloorSections
│   ├── RockWalls
│   ├── CeilingArches
│   ├── Bank
│   ├── Forge
│   ├── VendorStalls
│   ├── AtonementShrine
│   └── CakeTree
├── RearPassage
│   ├── TunnelSections
│   ├── StairSections
│   └── SurfaceLanding
├── Decorations
│   ├── TorchesAndLamps
│   ├── RedBanners
│   ├── TimberSupports
│   └── CratesAndBarrels
└── GameplayMarkers
    ├── Skull_Arrival
    ├── Rear_Arrival
    ├── Bank_Approach
    ├── Forge_Approach
    ├── Vendor_Approaches
    └── Shrine_Approach
```

### Chaos asset checklist

- [ ] Skull facade with a through opening at the mouth
- [ ] Jaw and teeth if you want to edit them independently
- [ ] Left and right lava flow surfaces and glow materials
- [ ] Basalt rocks and cliff sections
- [ ] Upper landing and stair sections
- [ ] Lower hall floor, walls, ceiling arches and supports
- [ ] Straight tunnel, corner tunnel and rear exit frame
- [ ] Rear stairs and supported surface landing
- [ ] Bank counter and approach area
- [ ] Forge structure, anvil and work area
- [ ] Vendor booth frame, counter and red awning
- [ ] Atonement shrine
- [ ] Cake tree
- [ ] Torches, lamps, banners, crates and barrels
- [ ] Lava mist and visual effects, with separate hazard areas where needed

## Generate and assemble the pieces

1. Generate one reference image per reusable object. Use a plain background, a clear three-quarter view, and show the whole object. Keep the same palette and style across the batch.
2. Send each object image to TRELLIS individually. Use matching views of the same object if your interface supports multiple views.
3. In Blender, inspect the back and underside, correct openings, set dimensions and apply scale. Place wall origins at a connecting end, and building or tower origins at ground level.
4. Export each mesh or related group to Unity. Add simple colliders and save it as a prefab. Keep doors, animated lava and service markers separately editable.
5. Assemble the town under its root in a Unity scene. Duplicate prefabs for repeated walls, towers and stalls. Move buildings and paths until the routes work.
6. Save the assembled root as a prefab. Record the layout, rotations, service positions, arrival markers and collision footprints for the server integration.

## World placement and checks

The intended world generator can choose suitable town anchors for each seed and place the saved layouts at those anchors. It must reserve the footprints, connect roads, and keep arrivals on safe ground. The authoritative server and Unity must agree on positions, rotations, collision and service locations. Exporting and consuming editable Unity layouts in the server is integration work to implement as part of this workflow.

- [ ] Walk through all four Order gates and reach each service.
- [ ] Walk both spiral stairs and the full upper ring.
- [ ] Walk from the Chaos skull mouth through the hall to the rear exit in both directions.
- [ ] Check collision, headroom and arrival positions.
- [ ] Reopen the saved layout and confirm placements match.
- [ ] Verify the server uses matching service and collision positions before testing multiple seeds.
