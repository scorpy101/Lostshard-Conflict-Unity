import sys, json, subprocess, hashlib
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import batch
root = Path(__file__).resolve().parents[2]
ref = root / 'ArtSource/References/OrderLandmarks/Order_Upper_Garden_Ring.png'
master = root / 'ArtSource/Generated/OrderLandmarks/GardenRing'
stage = root / 'Unity/Assets/Lostshard/Generated/OrderLandmarks/GardenRing'
master.mkdir(parents=True, exist_ok=True)
stage.mkdir(parents=True, exist_ok=True)
preset = dict(resolution=1024, steps=28, mesh=200, texture=4096, runtime=100000)
glb = master / 'Master.glb'
fingerprint = dict(preset=preset, seed=317, image_sha256=hashlib.sha256(ref.read_bytes()).hexdigest())
meta = master / 'generation.json'
if glb.exists() and (not meta.exists() or json.loads(meta.read_text()) != fingerprint):
    raise RuntimeError('Existing master has different settings')
if not glb.exists():
    print('Generating local TRELLIS garden ring', flush=True)
    batch.generate(ref, glb, preset)
    meta.write_text(json.dumps(fingerprint, indent=2))
print('Preparing Blender export', flush=True)
subprocess.run([str(batch.BLENDER), '--background', '--factory-startup', '--python-exit-code', '1',
                '--python', str(Path(__file__).parent / 'prepare.py'), '--', str(glb), str(master),
                str(stage), '17.4', 'Order', 'GardenRing', '100000'], check=True)
print('DONE', flush=True)
