"""Extract standalone hub structures from a read-only Lostshard Anvil region directory."""
from argparse import ArgumentParser
from io import BytesIO
from pathlib import Path
import struct
import zlib
from collections import deque

import nbtlib


PALETTE = {
    "obsidian": 1, "crying_obsidian": 2, "deepslate_tiles": 3,
    "polished_blackstone_bricks": 4, "gilded_blackstone": 5,
    "glowstone": 6, "ochre_froglight": 7, "pearlescent_froglight": 8,
    "magma_block": 9, "red_nether_brick_stairs": 10, "red_nether_brick_slab": 10,
    "glass": 11, "glass_pane": 11, "light_blue_stained_glass_pane": 11,
    "stone": 12, "stone_bricks": 13, "cracked_stone_bricks": 14, "andesite": 15,
    "smooth_quartz": 16, "smooth_stone_slab": 17, "chiseled_stone_bricks": 18,
    "lapis_block": 20, "iron_block": 21,
    "oak_planks": 22, "oak_fence": 23, "petrified_oak_slab": 22, "mossy_cobblestone": 19,
}
ORDER_PALETTE = PALETTE | {
    "oak_log": 31, "oak_leaves": 32, "white_wool": 33, "blue_wool": 34,
    "light_blue_wool": 35, "red_wool": 36, "brown_wool": 37, "lime_wool": 38,
    "gold_block": 28, "raw_gold_block": 28, "diamond_block": 39, "bricks": 40,
    "oak_stairs": 22, "oak_slab": 22, "stone_brick_stairs": 13,
    "polished_andesite": 15, "polished_andesite_stairs": 15, "dark_prismarine_slab": 41,
    "red_bed": 36, "bookshelf": 29, "chest": 37, "crafting_table": 37,
}
HALL_PALETTE = PALETTE | {
    "oak_stairs": 22, "oak_slab": 22, "diorite": 24, "granite": 25, "cobblestone": 26,
    "dirt": 27, "grass_block": 27, "gold_block": 28,
    "iron_door": 21, "bookshelf": 29, "lava": 9, "water": 11, "sandstone": 30,
}
SAMPLES = {
    "ChaosApproach": ((354, 65, 130), 20, 64, 80, frozenset((4, 5, 9, 10, 11))),
    "OrderPerimeter": ((3781, 77, -2399), 80, 76, 103, frozenset(range(11, 24)) | {6}),
}


def chunk(regions, cx, cz):
    path = regions / f"r.{cx // 32}.{cz // 32}.mca"
    with path.open("rb") as source:
        source.seek(4 * ((cz % 32) * 32 + cx % 32))
        offset = int.from_bytes(source.read(3), "big")
        if not offset:
            return None
        source.seek(offset * 4096)
        length, compression = struct.unpack(">IB", source.read(5))
        if compression != 2:
            raise ValueError(f"Unexpected compression {compression} in {path.name}")
        return nbtlib.File.parse(BytesIO(zlib.decompress(source.read(length - 1))))


def block_name(entry):
    if isinstance(entry, dict):
        entry = entry.get("id", entry.get("Name", entry.get("", "")))
    return str(entry).split(":")[-1]


def order_wall(x, z):
    return (3708 <= x <= 3857 and -2474 <= z <= -2325 and
            (x <= 3721 or x >= 3841 or z <= -2459 or z >= -2339))


def sample(regions, spec, contains, materials=PALETTE):
    (ox, oy, oz), radius, min_y, max_y, selected = spec
    for cx in range((ox - radius) // 16, (ox + radius) // 16 + 1):
        for cz in range((oz - radius) // 16, (oz + radius) // 16 + 1):
            data = chunk(regions, cx, cz)
            if data is None:
                continue
            for section in data["sections"]:
                base_y = int(section["Y"]) * 16
                states = section.get("block_states")
                if not states or base_y > max_y or base_y + 15 < min_y:
                    continue
                palette = [materials.get(block_name(entry), 0) for entry in states["palette"]]
                if not selected.intersection(palette):
                    continue
                packed = states.get("data")
                bits = max(4, (len(palette) - 1).bit_length())
                entries = 64 // bits
                mask = (1 << bits) - 1
                for y in range(max(min_y, base_y), min(max_y, base_y + 15) + 1):
                    for z in range(max(oz - radius, cz * 16), min(oz + radius, cz * 16 + 15) + 1):
                        for x in range(max(ox - radius, cx * 16), min(ox + radius, cx * 16 + 15) + 1):
                            n = ((y - base_y) * 16 + z % 16) * 16 + x % 16
                            index = (int(packed[n // entries]) >> (n % entries * bits)) & mask if packed is not None else 0
                            if palette[index] in selected and contains(x, z):
                                yield x - ox, y - oy, z - oz, palette[index]


def order_bank_canopy(regions):
    # The canopy layer above Jones, Schmidt and Mike. Keep the actual glass bays.
    return sorted(sample(regions, ((3721, 78, -2422), 20, 78, 78, frozenset({11, 17})),
                         lambda x, z: 3721 <= x <= 3737 and -2422 <= z <= -2406, ORDER_PALETTE))


def order_surface(regions):
    """Read street surfacing separately from the volume of buildings above it."""
    palette = ORDER_PALETTE | {"grass_block": 42, "dirt": 43, "water": 44, "gravel": 47,
                               "coarse_dirt": 48, "sandstone": 49, "smooth_stone": 50}
    paving = {12, 13, 14, 15, 16, 17, 19, 22, 47, 48, 49, 50}
    top = {}
    cells = sample(regions, ((3781, 74, -2399), 75, 70, 76, frozenset(paving | {42, 43, 44})),
                   lambda x, z: 3708 <= x <= 3857 and -2474 <= z <= -2325, palette)
    for x, y, z, material in cells:
        if y >= top.get((x, z), (-8, 0))[0]:
            top[x, z] = (y, material)
    return [(x, y, z, material) for (x, z), (y, material) in sorted(top.items()) if material in paving]


def order_crown(regions):
    """Extract the masonry, raised garden and fountain at the center of Order."""
    palette = ORDER_PALETTE | {"grass_block": 42, "dirt": 43, "water": 44}
    raw = set(sample(regions, ((3781, 74, -2399), 19, 75, 104, frozenset(palette.values())),
                     lambda x, z: (x - 3781) ** 2 + (z + 2399) ** 2 <= 18.5 ** 2, palette))
    piers = {(x, z) for x, y, z, material in raw if y == 14 and material == 12}
    cells = []
    for x, y, z, material in raw:
        fountain = x * x + z * z <= (4.4 if y <= 2 else 2.25) ** 2
        pillar = any((x + dx, z + dz) in piers for dx, dz in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)))
        if y in (22, 23) and material in (12, 42, 43):
            cells.append((x, y, z, material))
        elif y == 24 and material == 31:
            # Preserve exact tree anchors. The standalone game draws their modeled trunks and crowns.
            cells.append((x, y, z, 45))
        elif y == 24 and material == 17:
            cells.append((x, y, z, 46 if (x, z) != (0, 0) else 17))
        elif 1 <= y <= 21 and pillar and material in (6, 7, 8, 11, 12, 17):
            cells.append((x, y, z, material))
        elif (2 <= y <= 23 and 1 <= material <= 8) or (fountain and material in (17, 44)):
            cells.append((x, y, z, material))
    if len(piers) != 96 or sum(v[3] == 45 for v in cells) != 16:
        raise ValueError("Order expected eight intact piers and sixteen trees. Check the source region.")
    return sorted(set(cells))


def chaos_hall(regions):
    """Keep the connected original hall and the solid surfaces that bound it."""
    anchor = (388, 42, 82)
    bounds = ((371, 405), (40, 55), (69, 99))
    (x0, x1), (y0, y1), (z0, z1) = bounds
    open_blocks = {"air", "cave_air", "void_air", "wall_torch", "torch", "ladder", "dark_oak_wall_sign"}
    cells = {}
    for cx in range(x0 // 16, x1 // 16 + 1):
        for cz in range(z0 // 16, z1 // 16 + 1):
            for section in chunk(regions, cx, cz)["sections"]:
                base = int(section["Y"]) * 16
                if base + 15 < y0 or base > y1:
                    continue
                state = section.get("block_states")
                if not state:
                    continue
                names = [block_name(entry) for entry in state["palette"]]
                bits = max(4, (len(names) - 1).bit_length())
                stride = 64 // bits
                mask = (1 << bits) - 1
                packed = state.get("data")
                for y in range(max(y0, base), min(y1, base + 15) + 1):
                    for z in range(max(z0, cz * 16), min(z1, cz * 16 + 15) + 1):
                        for x in range(max(x0, cx * 16), min(x1, cx * 16 + 15) + 1):
                            index = (y - base) * 256 + z % 16 * 16 + x % 16
                            name = names[(int(packed[index // stride]) >> (index % stride * bits)) & mask] if packed is not None else names[0]
                            cells[x, y, z] = 0 if name in open_blocks else HALL_PALETTE.get(name, 12)

    directions = [(-1, 0, 0), (1, 0, 0), (0, -1, 0), (0, 1, 0), (0, 0, -1), (0, 0, 1)]
    seed = (389, 45, 80)
    if cells.get(seed) != 0:
        raise ValueError("The Chaos hall seed is no longer open.")
    frontier = deque([seed])
    reachable = {seed}
    shell = {}
    while frontier:
        x, y, z = frontier.popleft()
        for dx, dy, dz in directions:
            neighbor = (x + dx, y + dy, z + dz)
            if neighbor in reachable:
                continue
            value = cells.get(neighbor, 12)
            if value:
                shell[neighbor] = value
            else:
                reachable.add(neighbor)
                frontier.append(neighbor)
    result = shell | dict.fromkeys(reachable, 0)
    return sorted((x - anchor[0], y - anchor[1], z - anchor[2], value)
                  for (x, y, z), value in result.items())


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("regions", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    if not args.regions.is_dir():
        parser.error("The input must be an Overworld region directory.")
    if args.output.resolve().is_relative_to(args.regions.resolve()):
        parser.error("Write generated data outside the source region directory.")
    args.output.mkdir(parents=True, exist_ok=True)
    for name, spec in SAMPLES.items():
        contains = order_wall if name == "OrderPerimeter" else lambda _x, _z: True
        records = sorted(set(sample(args.regions, spec, contains)))
        if name == "OrderPerimeter":
            # Leave the southern portcullis raised during regular play.
            records = [v for v in records if not (v[2] == -65 and v[1] <= 6 and v[3] == 23)]
        if not records:
            raise ValueError(f"No source voxels found for {name}.")
        (args.output / f"{name}.bin").write_bytes(b"".join(struct.pack("bbbB", *record) for record in records))
        print(f"{name}: {len(records)} source voxels")
    roof = order_bank_canopy(args.regions)
    (args.output / "OrderBankCanopy.bin").write_bytes(b"".join(struct.pack("bbbB", *v) for v in roof))
    print(f"OrderBankCanopy: {len(roof)} source roof tiles")
    street = order_surface(args.regions)
    (args.output / "OrderSurface.bin").write_bytes(b"".join(struct.pack("bbbB", *v) for v in street))
    print(f"OrderSurface: {len(street)} source paving tiles")
    crown = order_crown(args.regions)
    (args.output / "OrderCrown.bin").write_bytes(b"".join(struct.pack("bbbB", *v) for v in crown))
    print(f"OrderCrown: {len(crown)} source voxels")
    order = set(sample(args.regions, ((3781, 74, -2399), 70, 72, 100,
                                    frozenset(ORDER_PALETTE.values()) - {0, 12, 1, 2, 3, 4, 5, 9, 10}),
                       lambda x, z: 3721 < x < 3841 and -2459 < z < -2339, ORDER_PALETTE))
    # The monument has its own source sample and uses the same local datum.
    order = sorted(v for v in order if not (-8 <= v[0] <= 8 and -8 <= v[2] <= 8 and v[1] >= 3 and v[3] in {6, 7, 8}))
    (args.output / "OrderDistrict.bin").write_bytes(b"".join(struct.pack("bbbB", *v) for v in order))
    print(f"OrderDistrict: {len(order)} source voxels")
    bank = sorted(set(sample(args.regions, ((339, 45, 75), 9, 44, 55,
                                           frozenset({6, 9, 11, 21, 22, 24, 25})),
                             lambda x, z: 335 <= x <= 344 and 67 <= z <= 83, HALL_PALETTE)))
    (args.output / "ChaosBank.bin").write_bytes(b"".join(struct.pack("bbbB", *v) for v in bank))
    print(f"ChaosBank: {len(bank)} source voxels")
    hall = chaos_hall(args.regions)
    (args.output / "ChaosHall.bin").write_bytes(b"".join(struct.pack("bbbB", *record) for record in hall))
    print(f"ChaosHall: {sum(voxel[3] == 0 for voxel in hall)} open voxels, "
          f"{sum(voxel[3] != 0 for voxel in hall)} surrounding surfaces")


if __name__ == "__main__":
    main()
