"""Recover the completed wall from the local API after the interrupted run."""
import json
import urllib.request
from pathlib import Path

root = Path(__file__).resolve().parents[2]
folder = root / 'ArtSource/Generated/TownAssets/Order/Wall_Straight'
folder.mkdir(parents=True, exist_ok=True)
target = folder / 'Master.glb'
if target.exists():
    raise SystemExit('Wall master already exists; leaving it untouched.')
with urllib.request.urlopen('http://127.0.0.1:7960/status', timeout=15) as response:
    status = json.load(response)
if status.get('status') != 'COMPLETE' or status.get('busy'):
    raise SystemExit('Local generation is not complete.')
with urllib.request.urlopen('http://127.0.0.1:7960/download/model', timeout=300) as response:
    data = response.read()
if data[:4] != b'glTF':
    raise SystemExit('Invalid GLB response.')
target.write_bytes(data)
(folder / 'generation.json').write_text(json.dumps({'seed': 317, 'resolution': 512, 'num_inference_steps': 14, 'mesh_simplify': 250, 'texture_size': 2048}, indent=2))
print('Recovered Order/Wall_Straight.')
