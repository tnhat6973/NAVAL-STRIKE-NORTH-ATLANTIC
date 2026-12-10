# Asset inventory and legal notes

All included textures, meshes, shaders, C# scripts, and WAV audio are generated for this demo from scratch. The high-resolution maps are **procedural originals**, not Unity Asset Store packages, photogrammetry scans, or downloaded commercial meshes.

## Included geometry
- Assets/Models/Destroyer_106m.obj — original modeled multi-part ship geometry, for replacing with quality imported models later.
- Assets/Models/Frigate_82m.obj — original multi-part frigate.
- Assets/Models/Submarine_66m.obj — original multi-part submarine.
- Assets/Editor/NavalBuilder.cs — scene builder, replacement model slots, Windows build menu.

## Included generated textures
- 10 PBR material sets with albedo + tangent normal + packed metallic/smoothness.
- 4K animated ocean detail normal and 4K foam mask.
- 8K cloud panorama image used by the procedural level's sky material.

## Included audio
Original synthetic SFX: cannon, missile launch, hull collision/impact, explosion, ocean wind, diesel engine, radar ping, win jingle, alarm and footsteps.

## External resources NOT bundled
1. **CGindi U Boat**, Unity Asset Store: https://assetstore.unity.com/packages/3d/vehicles/sea/u-boat-299720 — licensed under Unity Asset Store EULA. Import through your own Unity account; this ZIP does not redistribute it.
2. Poly Haven textures and sky: https://polyhaven.com/ — optional replacement materials, CC0. No Poly Haven asset is included in this project.
3. Any premium ship or ocean asset — if you import one, inspect the license before publishing the project on GitHub.

## Scope honesty
This is a playable prototype *designed* for Unity 6.6, not a tested commercial game. No Unity Editor is installed in the generation environment, so there is **no certified build or FPS benchmark**. A large ZIP reflects source textures and audio; it is not evidence of photorealistic 3D models. Initial imported texture max size is 2048 to reduce GPU memory use; sources retain up to 4096/8192 pixels.
