# Model packs for the house menu

Put Wavefront `.obj` files (and their `.mtl` colour files, same name or named by `mtllib`) in `models/furniture/`.
The updater (or a build with `-p:DeployToGame=true`) copies the `.obj`, `.mtl`, `.png` and `pack.txt` files to `BepInEx\plugins\WobblyMods\models\`, and every `.obj` becomes a menu item
automatically: the name gives the label ("kitchenFridge" becomes "kitchen fridge") and the room page
(Kitchen, Bathroom, Bedroom, Living room, Kids' room, Garden, or More).

Each subfolder of `models/furniture/` is another pack, with its own ids (`m-<folder>-<name>`) and an optional `pack.txt`:
`scale = 0.375` (size compared with the Kenney pack), `front = +z` (models face +Z instead of -Z), `room = Kitchen` (one room page for
the whole pack), `surface = scales` (a surface picture for every plain-colour part). A material with a `map_Kd` picture keeps the model's own texture coordinates; the picture must sit in the same folder.
The Kenney pieces' plain colours get the surface pictures from `models/textures/`.

Only add models whose licence allows it, and record the pack, author and licence below.

| Pack | Author | Licence | Source | Added |
|---|---|---|---|---|
| Toy Car Kit 1.2 (16 of 157 models: 8 vehicles, 6 items, 2 trees, `furniture/toy-cars/`, one colour-atlas texture) | Kenney (www.kenney.nl) | CC0 1.0 | https://kenney.nl/assets/toy-car-kit | 2026-12-20 |
| Animated LowPoly Dinosaurs (6 models, OBJ only, `furniture/dinosaurs/`; colours converted with `tools/art/srgb_mtl.py`) | Quaternius | CC0 1.0 | https://quaternius.itch.io/animated-lowpoly-dinosaurs | 2026-12-20 |
| KayKit Furniture Bits 1.0 (53 models, `furniture/kaykit/`, one colour-atlas texture) | Kay Lousberg (www.kaylousberg.com) | CC0 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Furniture-Bits-1.0 | 2026-12-20 |
| KayKit Restaurant Bits 1.0 (42 kitchen pieces, `furniture/kaykit-kitchen/`; fridge and oven doors merged in with `tools/art/merge_obj.py`) | Kay Lousberg | CC0 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Restaurant-Bits-1.0 | 2026-12-20 |
| Furniture Kit 2.0 (140 models, OBJ + MTL only; no textures needed) | Kenney (www.kenney.nl) | CC0 1.0 (Creative Commons Zero) | https://kenney.nl/assets/furniture-kit (kenney_furniture-kit.zip, SHA-256 e67652d0932cee41683f74711c03d3e192a2af9979ef8e6b237711f5482d46b0) | 2026-11-20 |
| Holiday cat (1 model, `furniture/holiday-cat/`; Meshy image-to-3D from our own picture `docs/previews/holiday-source/cat-A.jpg`, OBJ + 1024 px texture) | Made with Meshy (Premium plan) | Own work, not for sale | Meshy task 01a2ac4c-7a49-77b6-8e61-d59a677c0e06 + retexture 01a2ac4d-8fdb-7345-bdbe-0a2857f9f06a | 2026-12-25 |
| Holiday tree (1 model, `furniture/holiday-tree/`; KayKit christmas_tree_decorated with presents, OBJ + texture, unchanged) | Kay Lousberg (KayKit) | CC0 1.0 | https://kaylousberg.itch.io/holiday-bits | 2026-12-26 |
| Holiday cat (1 model, `furniture/holiday-cat/`; Meshy image-to-3D from our own picture `docs/previews/holiday-source/cat-A.jpg`, OBJ + 1024 px texture) | Made with Meshy (Premium plan) | Own work, not for sale | Meshy task 01a2ac4c-7a49-77b6-8e61-d59a677c0e06 + retexture 01a2ac4d-8fdb-7345-bdbe-0a2857f9f06a | 2026-12-25 |
