# Surface pictures for our own models

Each `<surface>.png` here is wrapped around the parts of our own models that are made of that surface, and tinted
by the part's colour (so Skylar's orange kids' table stays orange but gets wood grain, and Change > Color still
works). The names come from `Core/src/Shapes/Surfaces.cs`. A missing picture means plain colour, as before 0.41.0.

| Surface | Used on |
|---|---|
| wood | Kenney `wood`/`woodDark` parts; Skylar's kids' table and chair |
| fabric | Kenney `carpet*` parts (sofas, cushions, beds, rugs); bean bag, cat bed ring, trampoline rug |
| rug | cat tree platforms and base, fish rug |
| fur | Kenney teddy bear; cat bed cushion, redtail plush, toy mouse |
| leaves | Kenney `plant` parts |
| metal | Kenney `metal*` parts; monster truck chassis and hubs |
| plastic | Kenney `_defaultMat` parts; monster truck body |
| sisal | cat tree post (scratching rope) and its ball |
| scales | dinosaur toy |
| tire | monster truck tyres |

Rules for the pictures (`tools/art/make_surfaces.py` does 1 to 3):
1. Greyscale, 512 x 512 PNG, tiling seamlessly left/right and top/bottom.
2. Average brightness 0.85 (the mod lifts the colour by 1/0.85 to match).
3. Moderate contrast, so the colour still reads from across the room.
4. Made with the job board's image models or local ComfyUI; prompts and sources are listed below.

## Where each picture came from

(filled in when the pictures are made)
