# Checking the Big aquarium's speed on the Steam Deck

Nothing here was measured in the cloud (the mod can't be built there). Do this once with the old setting and once with the new one.

1. In Desktop Mode or the Deck's quick settings, turn on the frame counter (Steam: Quick Access > Performance > "Performance overlay level" 3, which shows FPS and frame time).
2. Place a Big aquarium and stand in the same three spots each time, looking the same way for 20 seconds:
   - A: in the lobby (floor 1), looking at the open ocean window.
   - B: on floor 3 next to the river glass, looking up the river.
   - C: on the top floor (jungle), looking across the lagoon.
3. Write down the FPS and frame time at A, B and C.
4. Run once with the new build (default), then edit `BepInEx\config\*.cfg` under `[Aquarium]`: set `QuietShadows = false` and `FarLights = false`, place a NEW Big aquarium (the settings are read at placement), and measure A, B, C again.
5. Pictures: take one screenshot at each spot in both runs. They should look the same.

The log line `Big aquarium speed-ups: shadows off for N parts, M lights switch off when you are far away.` appears when the aquarium is placed.

Expected gains (not measured): shadows (biggest on a weak card, because every part on floors 1-4 was drawn a second time for the sun), far lights (biggest when you are on a different floor from the ripple lights), and a small CPU saving from fish turning and plants swaying.
