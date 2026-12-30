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
| sand | tank, aquarium and terrarium sand (added Dec 26) |
| stone | tank rocks, aquarium rocks, pool edges, basking rock (added Dec 26) |

The tanks, aquariums and lamps (`HouseMenu/src/Tanks/TankSurfaces.cs`) also reuse wood (benches, walkway, logs), metal (lamp poles, frames, sign posts),
plastic (the orange and green tank rims and bases), leaves (lily pads, leaves) and rug (the shop rug). Glass, water and glowing balls stay plain.

Rules for the pictures (`tools/art/make_surfaces.py` does 1 to 3):
1. Greyscale, 512 x 512 PNG, tiling seamlessly left/right and top/bottom.
2. Average brightness 0.85 (the mod lifts the colour by 1/0.85 to match).
3. Moderate contrast, so the colour still reads from across the room.
4. Made with the job board's image models or local ComfyUI; prompts and sources are listed below.

## Where each picture came from

Made on 2026-12-20. **Local** = ComfyUI on ROADWS3 (`art.py` texture graph, Z-Image-Turbo, 1024 px, free). **Cloud** = job board
`image-gen` with `tileable` on (Nano Banana 3, 1024 px, two pictures per job). The seam score is what `make_surfaces.py` printed for
the finished picture; about 1.0 means the edges meet. Every pick was also checked by eye, tiled 2 x 2.

| Surface | Route | Seed or job | Seam score |
|---|---|---|---|
| wood | local | seed 3 | 2.23 |
| fabric | local | seed 2 | 0.83 |
| rug | cloud | job 62, picture 1 | 0.95 |
| fur | cloud | job 65, picture 2 | 0.90 |
| leaves | local | seed 1 | 0.87 |
| metal | cloud | job 61, picture 2 | 0.98 |
| plastic | cloud | job 63, picture 1 | 1.08 |
| sisal | local | seed 3 | 0.96 |
| scales | cloud | job 64, picture 2 | 0.95 |
| tire | local | seed 2 | 1.05 |
| sand | cloud (Nano Banana, instant) | Dec 26, option B (swirls and shells), chosen by Ted from an A/B sheet | 1.47 |
| (note) | | Dec 26: A and B made for each; Ted approved the picks (sand B, stone A). ComfyUI skipped, ROADWS3 graphics card busy | |
| stone | cloud (Nano Banana, instant) | Dec 26, picture 1 of 1 | 1.71 |

- wood: the join is not visible. The score is above 1 because the row it is compared with happens to be very smooth.
- metal, plastic: broad light and dark blotches were removed before `make_surfaces.py`, because they showed as a repeat. Method: subtract a
  wrap-around Gaussian blur (30 px for metal, 12 px for plastic, at 1024 px), which keeps the edges meeting.
- rug, fur, scales, metal, plastic: the local pictures (seeds 1 to 3) were not good enough, so the cloud ones are used.
- Cloud cost: 10 pictures, $0.42. Nano Banana takes no seed, so running a job again gives a different picture.

Prompts (the cloud ones were sent with "Seamless tileable texture. " in front):

- **wood**: Seamless hand-painted cartoon game texture of wide painted wooden planks, straight horizontal planks with soft dark gaps between them, gentle chunky wood grain lines and a few small knots, light warm wood, flat overhead view, flat even lighting, soft rounded shapes, fills the whole picture edge to edge, no text
- **fabric**: Seamless hand-painted cartoon game texture of soft woven upholstery cloth, chunky simple over-and-under weave, light cream cloth, close-up, flat overhead view, flat even lighting, soft and cosy, fills the whole picture edge to edge, no text
- **rug**: Top-down close-up of a plush shag carpet, thick short yarn strands pointing in many directions, soft fluffy pile, hand-painted stylized game texture, visible chunky strands with soft shadows between them, medium beige, flat even lighting, completely covered by carpet edge to edge, no objects, no balls, no text
- **fur**: Close-up of teddy bear fur, dense soft strands of hair flowing gently downward in wavy overlapping locks, hand-painted stylized game texture, painterly brush strokes, medium brown with lighter tips and darker roots, flat even lighting, completely covered by fur edge to edge, no outlines, no circles, no text
- **leaves**: Seamless hand-painted cartoon game texture of dense overlapping rounded leaves, chunky simple leaf shapes with one centre vein, light green, flat overhead view, flat even lighting, no gaps, evenly filled edge to edge, no text
- **metal**: Hand-painted stylized game texture of worn brushed steel plate, clearly visible horizontal brush streaks in light and dark grey, scattered painted scuff marks and short scratches, strong visible detail, flat overhead view, flat even lighting, completely filled edge to edge, no bolts, no text
- **plastic**: Hand-painted stylized game texture of matte toy plastic with a fine pebbled grain, small soft bumps and light speckles scattered evenly all over, clearly visible soft detail, medium grey, flat overhead view, flat even lighting, completely filled edge to edge, no text
- **sisal**: Seamless hand-painted cartoon game texture of thick twisted sisal rope wound tightly around a cat scratching post, straight horizontal rope bands stacked one above another, each band with diagonal twisted strands, light tan, flat front view, flat even lighting, evenly filled edge to edge, no text
- **scales**: Close-up of cartoon dragon skin, rounded pebble-like reptile scales of slightly different sizes packed tightly together, each scale softly shaded with a light highlight and darker gaps between, hand-painted stylized game texture, medium green, flat overhead view, flat even lighting, completely covered edge to edge, no text
- **tire**: Seamless hand-painted cartoon game texture of chunky rubber tire tread, big raised rounded rubber blocks in a regular pattern with deep dark grooves between them, grey rubber, flat overhead view, flat even lighting, evenly filled edge to edge, no text
- **sand** (Dec 26): Seamless tileable texture. Seamless hand-painted cartoon game texture of fine soft sand dunes with small smooth swirl-shaped ripples and a few tiny shells, warm light sand colour, flat overhead view, flat even lighting, soft rounded shapes, fills the whole picture edge to edge, no text
- **stone** (Dec 26): Seamless tileable texture. Seamless hand-painted cartoon game texture of chunky rounded cobblestone rocks packed together with soft dark gaps between them, each stone softly shaded, light grey stone, flat overhead view, flat even lighting, fills the whole picture edge to edge, no text
- sand and stone cost about $0.16 (4 pictures, A and B). Seam scores are above 1 because both are busy pictures; tiled 2 x 2 by eye the join is not visible.
