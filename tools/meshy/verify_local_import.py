"""Offline Unity fixture preparation; not part of normal generation.

Run with system Python, then Blender, then system Python --finish:
  python tools/meshy/verify_local_import.py
  blender --background --python _codex_build/meshy-pipeline/make_fixture.py
  python tools/meshy/verify_local_import.py --finish
Creates only a synthetic test asset, never calls Meshy.
"""
from pathlib import Path
import sys

from PIL import Image

import unity_assets

root = Path(__file__).resolve().parents[2]
scratch = root / "_codex_build/meshy-pipeline"
scratch.mkdir(parents=True, exist_ok=True)
folder = scratch / "LocalImportFixture"
folder.mkdir(exist_ok=True)
fbx = folder / "LocalImportFixture.fbx"
if "--finish" not in sys.argv:
    script = f'''import bpy
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.ops.mesh.primitive_cube_add()
obj = bpy.context.object
obj.name = "Local fixture - not Meshy output"
obj.data.materials.append(bpy.data.materials.new("FixturePaint"))
bpy.ops.export_scene.fbx(filepath={str(fbx)!r}, use_selection=True, add_leaf_bones=False)
'''
    (scratch / "make_fixture.py").write_text(script, encoding="utf-8")
    print("Prepared Blender fixture script.")
else:
    import shutil
    Image.new("RGB", (32, 32), (140, 190, 90)).save(folder / "texture_0_base_color.png")
    Image.new("RGB", (32, 32), (128, 128, 255)).save(folder / "texture_0_normal.png")
    Image.new("L", (32, 32), 200).save(folder / "texture_0_roughness.png")
    unity_assets.prepare(folder, "LocalImportFixture", [{"base_color": "texture_0_base_color.png",
                         "normal": "texture_0_normal.png", "roughness": "texture_0_roughness.png"}],
                         "933532a4fcc9baf4fa0491de14d08ed7", {})
    target = root / "Unity/Assets/Art/Generated/LocalImportFixture"
    if target.exists():
        raise SystemExit("Refusing to overwrite existing fixture")
    shutil.copytree(folder, target)
    print("Prepared synthetic fixture for Unity import:", target)
