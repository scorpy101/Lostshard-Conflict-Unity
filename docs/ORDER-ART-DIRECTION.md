# Order working art direction

The user's supplied Order.fbx sets the perimeter outline: a broad enclosed court with softened corners and arched entries. Minecraft screenshots supply landmarks and their relationships, while the standalone treatment uses continuous surfaces and softened silhouettes rather than voxel geometry or pixel textures.

Working material palette: cool limestone #A1A89C, pale carved trim #D4CCAB, blue enamel #0E3866, slate roofs #1A3340, warm timber #472913, muted plaster #CAB88C, gold #C77D21. These are editable starting materials for the current art pass, subject to later user feedback.

Lighting target: warm angled daylight, cool open shadows, restrained haze; retain the existing game's camera and controls. Bank, timber welcome house, planted central spiral/garden and red-roofed magic shop should read clearly from normal gameplay views and overhead.

Materials and architecture live in saved assets. The Blender source/build script is kept in ArtSource/Order; Unity integration must not re-create the whole town at runtime or silently move authoritative services.
