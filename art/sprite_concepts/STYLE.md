# Block Ops sprite style — Take 5 approved direction

## Source and provenance

- Design source: `docs/GDD.md` and the existing architecture/contributing rules.
- Approved visual direction: `takes/take-5-wild-warm.png`.
- Art route: host image generator; generated reference assets are kept under `art/` and are not placed in the generated `game/art/` folder.
- No external game, toy, brand, or unlicensed asset reference was used.

## Visual rules

- Chunky pixel-art clusters with hard stepped edges and block shading.
- Warm, bright, high-pitched palette: coral, tangerine, hot magenta, golden yellow, electric blue, violet, and charcoal.
- The hero is wild and expressive: visible eyes and mouth, messy hair, bandana/scarf, asymmetrical colorful gear; no visor.
- Standard enemies are wild but role-readable through silhouette and weapon: rifleman, knife-rusher, bazooka trooper, paratrooper.
- Special enemies use yellow helmets/armor and exaggerated silhouettes: shield trooper, grenadier, heavy gunner.
- Use exactly one brick mini-tank vehicle: the player vehicle from the GDD. Do not invent a second enemy tank.
- Animal cages use the simple chunky gray metal cage from Take 1; animals remain bright and readable.
- Keep characters close to the GDD target of about 24x32 pixels at the 384x216 base resolution.
- Preserve a shared palette and nearest-neighbour rendering in Godot.

## Pipeline rules

- `game/art/` is owned by `tools/BlockOps.AssetGen`; do not edit or add generated files there directly.
- Concept and approved source art stays under `art/` until it is translated into the repository's code-owned generator.
- Each character needs one approved master, one fixed registration/root, and consistent scale across poses.
- The current hero master uses a blue chroma key because the approved palette contains purple/magenta; inspect matte spill before runtime use.
- Animation is intentionally not accepted yet. The `video2dsprite` plan exists only as a handoff and is waiting for clips.
