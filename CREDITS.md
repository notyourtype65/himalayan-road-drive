# Asset Credits & Licensing

Honest attribution for all external 3D models and decoders bundled inside `public/`.

## CC0 (Public Domain — Commercial Use Allowed)
Downloaded directly from [Poly Haven](https://polyhaven.com/) (1k glTF assets, CC0 1.0):
- `public/models/props/Barrel_01/Barrel_01_1k.gltf` — Metal/Industrial Barrel (`Barrel_01`)
- `public/models/props/Lantern_01/Lantern_01_1k.gltf` — Classic Lantern (`Lantern_01`)
- `public/models/props/old_tyre/old_tyre_1k.gltf` — Worn Rubber Tyre (`old_tyre`)
- `public/models/props/power_box_01/power_box_01_1k.gltf` — Roadside Electrical Utility Box (`power_box_01`)
- `public/models/props/concrete_road_barrier/concrete_road_barrier_1k.gltf` — Concrete Jersey Road Barrier (`concrete_road_barrier`)

## Mixamo / Adobe Assets (NOT CC0 — Check Adobe Mixamo Terms)
Bundled via the official Three.js examples repository:
- `public/models/Soldier.glb` — Rigged humanoid character (`mixamorig:*` skeleton) with `Idle`, `Walk`, `Run`, `TPose` animations (Mixamo / Adobe, permitted for game/project use per Mixamo license terms; do not redistribute raw standalone assets as CC0).
- `public/models/Michelle.glb` — Rigged humanoid character (`mixamorig:*` skeleton) with `SambaDance`, `TPose` animations (Mixamo / Adobe).

## Sketchfab / Three.js Example Assets (NOT CC0 — Verify Before Commercial Release)
- `public/models/ferrari.glb` — Ferrari 458 Italia 3D model by **vicent091036** on Sketchfab (`https://sketchfab.com/models/57bf6cc56931426e87494f554df1dab6`), sourced from the Three.js `webgl_materials_car.html` example (`mrdoob/three.js`). **Note:** Not CC0 — verify Sketchfab license / trademark rules before commercial publication.

## Runtime Decoders
- `public/draco/*` — Google Draco glTF mesh compression decoder (Apache-2.0, copied from `node_modules/three/examples/jsm/libs/draco/gltf/`).

## In-Repo Procedural & Existing Textures
- `public/textures/*.jpg` — Existing project PBR textures (asphalt, rock, ground, retaining wall, bark, tunnel concrete, plaster, corrugated roof).
- Sky shader, volumetric atmosphere, terrain heightfield, NH-5 gorge trestle bridge, petrol station architecture, road signage, HRTC liveries, and 9,000 GPU-instanced pine trees are generated procedurally in Three.js (`src/`).
