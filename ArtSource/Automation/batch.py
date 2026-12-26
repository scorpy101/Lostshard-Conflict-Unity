"""Local TRELLIS -> Blender -> Unity staging. Run with Python 3.11."""
import argparse
import hashlib
import json
import subprocess
import sys
import urllib.request
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
REFERENCES = ROOT / 'ArtSource/References/TRELLIS'
MASTERS = ROOT / 'ArtSource/Generated/TownAssets'
STAGING = ROOT / 'Unity/Assets/Lostshard/Generated/TownAssets'
BLENDER = Path(r'C:\Program Files\Blender Foundation\Blender 4.4\blender.exe')
API = 'http://127.0.0.1:7960'

# Initial dimensions are the longest dimension in meters. Review per asset.
SIZES = {
    'Wall_Straight': 4, 'Wall_CornerOuter': 4, 'Wall_CornerInner': 4,
    'CornerTower': 10, 'Gate': 8, 'Banner': 1.5, 'Lantern': 0.6,
    'Cottage': 7, 'Cottage_Foundation': 6, 'Timber_Wall': 3,
    'Door_Wall': 3, 'Window_Wall': 3, 'Cottage_Roof': 7, 'Door': 2,
    'GuardHouse': 5, 'Bank': 12, 'Bank_Counter': 3, 'Market_Stall': 3,
    'WelcomeHall': 14, 'Spiral_Base': 12, 'Spiral_LightSegment': 4,
    'Spiral_DarkSegment': 4, 'Spiral_Landing': 4, 'Garden_RingSegment': 8,
    'Garden_Column': 5, 'Railing': 3, 'Garden_Bed': 3, 'Garden_Tree': 5,
    'Road_Straight': 4, 'Road_Intersection': 4, 'Bench': 2, 'Crates': 1.5,
    'Skull_Jaw': 8, 'Lava_Channel': 8, 'Basalt_Cliff': 10, 'Landing': 5,
    'Stair_Section': 6, 'Hall_Floor': 6, 'Hall_Wall': 6, 'Ceiling_Arch': 7,
    'Tunnel_Straight': 6, 'Tunnel_Corner': 6, 'Rear_Exit': 7,
    'Forge': 5, 'Anvil': 1.5, 'Vendor_Stall': 3, 'Atonement_Shrine': 4,
    'Cake_Tree': 6, 'Torch': 2, 'Timber_Support': 5, 'Barrels': 1.5,
    'Skull_Entrance': 10,
}

# Presets are generation settings, separate from the Unity mesh budget.
HERO = {'Bank', 'Cottage', 'GuardHouse', 'WelcomeHall', 'Gate', 'CornerTower',
        'Skull_Entrance', 'Skull_Jaw', 'Forge', 'Cake_Tree', 'Garden_Tree',
        'Spiral_Base', 'Atonement_Shrine'}
MODULAR = {'Wall_Straight', 'Wall_CornerOuter', 'Wall_CornerInner', 'Road_Straight',
           'Road_Intersection', 'Hall_Floor', 'Hall_Wall', 'Ceiling_Arch', 'Timber_Wall',
           'Door_Wall', 'Window_Wall', 'Cottage_Foundation', 'Cottage_Roof',
           'Tunnel_Straight', 'Tunnel_Corner', 'Stair_Section', 'Landing',
           'Timber_Support', 'Lava_Channel', 'Spiral_LightSegment', 'Spiral_DarkSegment',
           'Spiral_Landing', 'Garden_RingSegment', 'Basalt_Cliff'}


def quality_settings(name):
    if name in HERO:
        return {'resolution': 1024, 'steps': 28, 'mesh': 200, 'texture': 4096, 'runtime': 100000}
    if name in MODULAR:
        return {'resolution': 1024, 'steps': 18, 'mesh': 80, 'texture': 2048, 'runtime': 60000}
    return {'resolution': 1024, 'steps': 22, 'mesh': 120, 'texture': 2048, 'runtime': 75000}


def generate(image, destination, preset):
    boundary = '----LocalAsset' + uuid.uuid4().hex
    fields = {'seed': '317', 'guidance_scale': '7.5', 'num_inference_steps': str(preset['steps']),
              'resolution': str(preset['resolution']), 'mesh_simplify': str(preset['mesh']),
              'apply_texture': 'true', 'texture_size': str(preset['texture']), 'output_format': 'glb'}
    parts = []
    for key, value in fields.items():
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'.encode())
    parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="reference.png"\r\nContent-Type: image/png\r\n\r\n'.encode())
    parts.append(image.read_bytes())
    parts.append(f'\r\n--{boundary}--\r\n'.encode())
    request = urllib.request.Request(API + '/generate_no_preview', data=b''.join(parts),
                                     headers={'Content-Type': 'multipart/form-data; boundary=' + boundary})
    with urllib.request.urlopen(request, timeout=7200) as response:
        result = json.load(response)
    if result.get('status') != 'COMPLETE':
        raise RuntimeError('TRELLIS did not complete generation')
    with urllib.request.urlopen(API + '/download/model', timeout=300) as response:
        data = response.read()
    if data[:4] != b'glTF':
        raise RuntimeError('TRELLIS returned an invalid GLB')
    temporary = destination.with_suffix('.partial')
    temporary.write_bytes(data)
    temporary.replace(destination)
    return fields


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    selection = parser.add_mutually_exclusive_group(required=True)
    selection.add_argument('--asset', help='Town/name, e.g. Order/Wall_Straight')
    selection.add_argument('--all', action='store_true', help='Process all reference PNGs')
    parser.add_argument('--high-quality', action='store_true', help='Generate separate high-quality assets')
    args = parser.parse_args()
    masters = MASTERS.with_name('TownAssets_HQ') if args.high_quality else MASTERS
    staging_root = STAGING.with_name('TownAssets_HQ') if args.high_quality else STAGING
    if not BLENDER.exists():
        sys.exit('Blender executable not found. Update BLENDER in batch.py.')
    with urllib.request.urlopen(API + '/status', timeout=15) as response:
        status = json.load(response)
    if status.get('busy'):
        sys.exit('TRELLIS is busy. Wait for the current generation to finish.')
    images = sorted(REFERENCES.glob('*/*.png'))
    if args.asset:
        images = [p for p in images if p.relative_to(REFERENCES).with_suffix('').as_posix() == args.asset]
    if not images:
        sys.exit('No matching reference images found.')
    failed = 0
    for image in images:
        town, name = image.parent.name, image.stem
        # Preserve the manually finished landmark.
        if not args.high_quality and town == 'Chaos' and name == 'Skull_Entrance':
            print('SKIP existing hand-finished skull', flush=True)
            continue
        folder = masters / town / name
        staging = staging_root / town / name
        size = SIZES.get(name, 2 if name == 'Banner' else None)
        if size is None:
            print('SKIP missing size preset', town, name, flush=True)
            continue
        folder.mkdir(parents=True, exist_ok=True)
        staging.mkdir(parents=True, exist_ok=True)
        glb = folder / 'Master.glb'
        preset = quality_settings(name) if args.high_quality else {
            'resolution': 512, 'steps': 14, 'mesh': 250, 'texture': 2048, 'runtime': 50000}
        fingerprint = {'preset': preset, 'seed': 317, 'image_sha256': hashlib.sha256(image.read_bytes()).hexdigest()}
        try:
            metadata = folder / 'generation.json'
            if args.high_quality and glb.exists():
                if not metadata.exists() or json.loads(metadata.read_text()) != fingerprint:
                    raise RuntimeError('Cached HQ GLB differs from the current input/settings. Move its folder aside before regenerating.')
            if (staging / 'assetinfo.json').exists() and (staging / 'Model.fbx').exists():
                if args.high_quality and not glb.exists():
                    raise RuntimeError('HQ staging exists without its source GLB. Move the staging folder aside first.')
                print('SKIP', town, name, flush=True)
                continue
            print('PROCESS', town, name, flush=True)
            if not glb.exists():
                fields = generate(image, glb, preset)
                metadata.write_text(json.dumps(fingerprint if args.high_quality else fields, indent=2))
            subprocess.run([str(BLENDER), '--background', '--factory-startup', '--python-exit-code', '1',
                            '--python', str(HERE / 'prepare.py'), '--', str(glb), str(folder),
                            str(staging), str(size), town, name, str(preset['runtime'])], check=True)
        except Exception as error:
            failed += 1
            print('FAILED', town, name, str(error), flush=True)
    print(f'Staging finished. Failed: {failed}. Open Unity and use Lostshard > Build staged town prefabs.', flush=True)
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())
