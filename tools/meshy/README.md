# Images → textured low-poly Unity assets

Drop images into **`ArtSource/MeshyInput/`**, run this tool, approve its estimate,
then open **`Assets/Art/Generated/`** in Unity. No gameplay scripts, scenes,
networking, packages or project settings are changed. Python 3.11+ and Pillow
are required. Meshy API access needs a Pro plan or higher.

## Current Order/Chaos pilot

**Review outcome:** all seven pilot tasks completed for 105 reported credits and
imported into Unity. The user rejected the art style, and the temporary scene
placements were removed. Downloaded assets and receipts remain for the user's
decision. The other 43 assets are not authorized; no further batches are running.
The default selection/cap remain the completed seven / 105 credits, so a normal
plan skips them and proposes zero new spending. Do not expand this batch without
new approval. The settings below record the pilot that was tested.

The two configured `collection_folders`, `Order` and `Chaos`, each contain
**separate assets**, one per image. Their names are prefixed to avoid collisions:
`Order/Bank.png` becomes `Order_Bank`, and the two `Banner.png` files remain
distinct. Unlisted folders still mean multiple angles of one asset; a multi-angle
folder may also sit inside a collection. The original images are not moved.

There are 27 Order and 23 Chaos images: **50 assets, estimated 750 credits total**.
Only the following user-approved pilot is selected by default, capped at **105
credits**. The other 43 are excluded until the user reviews these results.

| Asset | Target triangles | Texture size | Estimated credits |
| --- | ---: | --- | ---: |
| Order Bank | 12,000 | 4K | 15 |
| Order Garden Tree | 5,000 | 2K | 15 |
| Order Welcome Hall | 15,000 | 4K | 15 |
| Chaos Skull Entrance | 15,000 | 4K | 15 |
| Chaos Atonement Shrine | 6,000 | 4K | 15 |
| Chaos Forge | 6,000 | 4K | 15 |
| Chaos Tunnel Straight | 4,000 | 2K | 15 |

These are initial art targets, not a guarantee of generated quality or exact
triangle counts. PBR maps are enabled; finer architectural detail is intended to
come from textures rather than dense geometry. Most smaller props use 1,200–3,000
triangles, modular pieces 2,000–6,000, and buildings/landmarks 10,000–15,000.
2K and 4K texturing have the same published credit price for this model.

`plan`, `run` and `resume` honor `selected_assets` in config. `--only NAME NAME`
temporarily overrides that selection. `plan --all` previews the full collection
without spending. `run --all` still obeys the credit cap and requires typed
approval; with the current 105-credit cap, the full batch is blocked. Do not
raise the cap/expand selection until the pilot is reviewed. The same state ledger
will retain pilot spending and skip completed pilot assets in a later full batch.

## First run (PowerShell, from the repository root)

```powershell
python -m venv tools/meshy/.venv
tools/meshy/.venv/Scripts/python.exe -m pip install -r tools/meshy/requirements.txt
```

Put your images here (the directory already exists):

```text
ArtSource/MeshyInput/
  Order/                    → collection (configured explicitly)
    Bank.png                → Order_Bank
    Garden_Tree.png          → Order_Garden_Tree
  Chaos/                    → collection (configured explicitly)
    Forge.png               → Chaos_Forge
  Rock.png                  → one asset named Rock
  Sword.jpg                 → one asset named Sword
  Oak/                      → one asset named Oak, using these angles
    00-front.png
    01-left.png
    02-back.png
    03-right.png
```

Use PNG, JPG/JPEG or WebP. Each image must be ≤20MB, at least 32 pixels on
each side and ≤178,956,970 pixels overall. Angle folders contain 1–4 images
and no nested folders. Alphabetical filename order determines view order;
**put the front view first**. One image inside a folder still uses single-image
generation. Names must be unique, including case and image/folder collisions.
Use letters, digits, spaces, underscores and hyphens. Other loose file types
are ignored. Symlinks are rejected. References should show one isolated object,
not a collage or several unrelated objects.

Preview the assets and estimated credits, completely offline (no key needed):

```powershell
tools/meshy/.venv/Scripts/python.exe tools/meshy/meshy_batch.py
```

Set the API key for this terminal without entering it in command history:

```powershell
$meshySecret = Read-Host 'Meshy API key' -AsSecureString
$env:MESHY_API_KEY = [System.Net.NetworkCredential]::new('', $meshySecret).Password
Remove-Variable meshySecret
```

Then run:

```powershell
tools/meshy/.venv/Scripts/python.exe tools/meshy/meshy_batch.py run
```

Review the list, then type the exact phrase displayed, such as
`GENERATE 45 CREDITS`. Only this approval submits new paid requests and uploads
your references to Meshy. There is no bypass/`--yes` flag. Closing the prompt,
pressing Enter or typing anything else submits nothing. Every later batch with
new assets asks again. To clear the key from this terminal when finished:
`Remove-Item Env:MESHY_API_KEY`.

## Configuration

Edit `tools/meshy/config.json`. Paths are relative to that config file, independent
of the current terminal directory. Use `--config path/to/config.json` for another
configuration. Unclassified assets default to 2,000 target triangles and stylized
2K PBR textures; the current batch has named overrides, 3 concurrent assets and a
105-credit pilot maximum. Counts are targets, not guaranteed exact limits;
the receipt records the delivered face count when Meshy provides it.

Categories are optional conveniences. No sorting into category folders is needed.
Assign individual assets and override settings by their exact generated name
(including the collection prefix, where applicable):

```json
"assets": {
  "Rock": {"category": "props", "target_polycount": 800},
  "Oak": {
    "category": "vegetation",
    "target_polycount": 2500,
    "views": ["00-front.png", "01-left.png", "02-back.png", "03-right.png"],
    "textures": {"enable_pbr": true, "resolution": "4k"}
  }
}
```

`textures.prompt` controls the shared stylized treatment; per-asset `textures`
overrides it. `meshy-7` is pinned as the texture model to support the style prompt,
PBR and 2K/4K/8K. Single images use **Smart Topology `meshy-t2.5`**, with targets
100–30,000 triangles. Multiple angles use **`meshy-7.5` with `should_remesh: true`**,
with targets 100–300,000 triangles. This uses the textured main model, not Meshy's
separate uncolored low-poly add-on. No separate paid remesh/retexture/convert tasks
are created.

The pricing snapshot from the official docs is **15 credits** per single-image
asset and **30 credits** per multi-angle asset at 2K/4K; 8K adds 5 per asset. PBR
does not add a separate charge in this workflow. Pricing may change: check the
official pricing page before approving. The tool caps **estimated reservations**,
not Meshy's billing system; configure an account/API spending limit as well if
you need a provider-enforced cap.

`max_credits` covers the entire saved batch ledger, including previous submissions,
uncertain submissions and failed-task reservations. Refunds are not assumed. A
resume does not reset this ledger. Raise the cap explicitly to extend the batch,
or use a separate config with a different `state_file` for a new batch. Keep old
state until all its tasks are reconciled. Completed assets are also recognized
by their output receipts across batches. Do not delete state/receipts to retry.

Concurrency is limited to 1–10 and API request pacing to 1–20 requests/second,
within Meshy's published Pro limits (higher plans also work). Defaults leave
headroom. All workers share pacing and honor `Retry-After`; 429 responses back
off, including account-wide task limits from other tools. Avoid running separate
batch configurations concurrently on the same output directory/account.

## Output and Unity

Each asset gets its own folder under `Unity/Assets/Art/Generated/`, containing:

- `<name>.fbx`, downloaded directly from Meshy.
- `texture_<set>_<map>.*`: all available base color, normal, metallic, roughness,
  combined metallic/roughness and emission maps.
- Editable `material_<n>.mat` URP/Lit materials and import metadata that remap
  the FBX's actual material names. PBR roughness/metallic maps are packed into
  Unity's metallic/smoothness layout automatically; normal maps use normal import.
- `meshy-receipt.json`: task ID, settings, reference hashes, actual credit count
  and face count when available, and downloaded file hashes. No API key or signed
  URLs are saved.

The configured shader GUID is Lostshard's installed URP/Lit shader. Refresh Unity
or reopen the Project window to see the assets; drag the FBX into a scene yourself.
No placement, colliders, rigging, animations, gameplay bindings or authoritative
collision changes happen automatically. Scale, topology and generated appearance
still need art review. Materials default to opaque matte surfaces; foliage cutouts
and other special shaders can be edited afterward.

Most Meshy assets have one texture set; that set is assigned to all FBX materials.
For a result with several sets, the tool stops before publishing rather than
guessing which material uses which set. Its message lists FBX material names. Add
an asset override such as `"material_texture_sets": {"Bark": 0, "Leaves": 1}`
and run `resume`. This local assignment does not change the paid generation
fingerprint or create new tasks. `unity.enabled: false` is available for use in
other engines: exports FBX/maps without the Unity-specific material files.

## Interruptions and safe reruns

```powershell
tools/meshy/.venv/Scripts/python.exe tools/meshy/meshy_batch.py resume
```

`resume` only reads saved task IDs and downloads their results. It **never creates
tasks**. `run` resumes existing tasks too, then asks approval for any new ones.
Progress and IDs are in the terminal and `.local/batch.json`. One process per state
file is enforced with an OS lock. Ctrl+C stops local work; remote tasks continue.
HTTP requests may take up to their timeout to exit. Polling stops after the configured
timeout; resume later. Finished assets are published only after all required files
are downloaded into staging outside `Assets` and materials are prepared.

On a lost POST response or crash during submission, it is impossible to know
whether Meshy accepted the request. The state remains `submitting`; the tool will
**not** blindly retry and risk duplicate charges. Find the corresponding task in
Meshy (or the official Tasks API), match it to the reference, then attach it:

```powershell
tools/meshy/.venv/Scripts/python.exe tools/meshy/meshy_batch.py attach --asset Rock --task-id YOUR-TASK-ID
tools/meshy/.venv/Scripts/python.exe tools/meshy/meshy_batch.py resume
```

Attach validates the task type, but **you must match the correct reference/task**.
Failed/rejected tasks are never automatically regenerated. If you decide to pay for
a corrected/replacement asset, use a new input name and approve it as a new asset.

Completed assets are skipped. Changed references or generation settings for an
existing name stop the batch; use a new name to preserve original assets. Modified
or missing output files also stop instead of overwriting your work. Move the old
asset folder somewhere safe outside the output directory, then `resume` to restore
from its saved task without paying again. Meshy URLs/results expire; recovery is
only possible while the provider still retains them. Keep your downloaded assets.
Never put keys in config, source control or receipts. `.local/` and the virtual
environment are ignored by Git; treat local state as an important recovery record.

## Verification and API references

Run offline tests (no credentials or spending):

```powershell
tools/meshy/.venv/Scripts/python.exe -m unittest discover -s tools/meshy -p "test_*.py" -v
```

Implementation uses the official [Image to 3D v2](https://docs.meshy.ai/en/api/v2/image-to-3d),
[Multi-Image to 3D v2](https://docs.meshy.ai/en/api/v2/multi-image-to-3d),
[Tasks v2](https://docs.meshy.ai/en/api/v2/tasks),
[rate limits](https://docs.meshy.ai/en/api/v2/rate-limits), and
[pricing](https://docs.meshy.ai/en/api/pricing). Task creation returns `id` and
`status`; polling uses `/openapi/v2/tasks/{id}` and reads results from `output`.
