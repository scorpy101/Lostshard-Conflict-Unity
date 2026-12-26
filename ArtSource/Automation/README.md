# Local town asset workflow

Run from PowerShell in the Lostshard-Conflict-Unity project root.

```powershell
.\ArtSource\Automation\Start-TownAssets.ps1 -Asset "Order/Wall_Straight"
```

After reviewing a sample, process the reference folders with `-All`.
The launcher uses the local TRELLIS API on port 7960. Close the Gradio generation server before starting a separate API server to avoid competing for GPU memory.

The script reads `ArtSource/References/TRELLIS/Order` and `Chaos`. It saves source GLBs, Blender masters, source textures and generation settings under `ArtSource/Generated/TownAssets`. Prepared FBX files and extracted base-color and normal textures go into `Unity/Assets/Lostshard/Generated/TownAssets`.

Open Unity after staging finishes and select **Lostshard > Build staged town prefabs**. The menu creates prefabs with URP materials and static, non-convex mesh colliders. Existing generated prefabs are skipped. The hand-finished Chaos skull is skipped by the batch.

The size presets in `batch.py` are provisional longest dimensions in meters. Review scale, front direction, openings, texture assignments and collision in Unity. Architectural interiors, exact seams and town layouts still need authored geometry and placement. Additional packed material textures are saved with the Blender master for manual material work.

Completed GLBs are reused if Blender processing needs to be repeated. A staging marker is written after Blender finishes. To deliberately regenerate an asset, move its generated folder aside first. Reference images and existing hand-made assets are never overwritten.

## High-quality regeneration

Run in PowerShell from any directory using these commands. The policy bypass applies only to the new PowerShell process.

```powershell
$automation = 'C:\Users\User\Desktop\Lostshard-Conflict-Unity\ArtSource\Automation'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$automation\Start-TownAssets.ps1" -All -HighQuality
```

For a smaller initial run, replace `-All` with `-Asset 'Order/Bank'`. Completed HQ assets are skipped on subsequent runs.

In a second PowerShell window:

```powershell
$automation = 'C:\Users\User\Desktop\Lostshard-Conflict-Unity\ArtSource\Automation'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$automation\Get-TownProgress.ps1" -HighQuality -Watch
```

HQ uses 1024 generation, 18 steps and 2K textures for modular pieces, 22 steps and 2K textures for other props, and 28 steps and 4K textures for selected landmarks. Runtime triangle targets are 60K, 75K and 100K respectively. These are initial targets and need profiling in Unity. The HQ output is separate under `ArtSource/Generated/TownAssets_HQ` and `Unity/Assets/Lostshard/Generated/TownAssets_HQ`.

After the batch finishes, open Unity and select **Lostshard > Build high-quality town prefabs**. Then use **Lostshard > Town Previews > Both** to create a new preview. The preview prefers available HQ prefabs. Existing scenes and original prefabs remain in place. Inspect openings and textures, especially the bank, before adopting the new models.
