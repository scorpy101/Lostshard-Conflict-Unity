# Lostshard: Conflict custom renderer

This is the separate low-level rendering client. It uses C#/.NET and Silk.NET to open a window and issue OpenGL calls; Silk.NET supplies window/input/graphics bindings, not a premade game engine. The existing WPF playtest and the original `Lostshard-Game` server remain separate.

## Build and run

From the repository root, with .NET 10 installed:

```powershell
dotnet build .\engine\Lostshard.Engine.csproj -c Release
dotnet run --project .\engine\Lostshard.Engine.csproj -c Release
```

WASD moves the preview camera, left/right arrows turn it, and Shift moves faster.

## Character assets

The four source folders under `preview/Characters` hold the OBJ/PNG exports supplied for Ragdoll, Flame Skull, Lizard, and Ghost. `ObjCharacter.cs` imports each OBJ, centers and scales it, uploads its triangles, and loads its matching PNG. The renderer uses the full original OBJ file when present; `play.obj` is the decimated fallback. The full exports range from about 63,000 to 120,000 faces. Textures are uploaded as sRGB so the lighting operates on linear colors.

`Program.cs` contains the OpenGL setup, shaders, camera, light, shadow map, and character presentation transforms. `SceneGeometry.cs` creates the current sample valley from triangles and procedural primitives. Small gait masks are only a temporary animation bridge: these OBJ files do not include a skeleton or authored animation clips. They need a proper shared rig and species-specific clips before this can be called finished character animation.

## Current status

This client is an early rendering branch, not the finished playable game. It currently displays a sample valley and the four character assets. It does not yet connect the movement, inventory, crafting, combat, skills, spells, alignment, plots, towns, or saved-world systems from the existing WPF/server prototype. The reusable gameplay rules live primarily in `protocol/` and `server/`; the old client is still the working playtest and fallback while those rules are brought into this renderer.

Keep both clients buildable while the custom renderer grows. Do not repoint the desktop shortcut to this executable until it has the real game loop and a stable packaged build.
