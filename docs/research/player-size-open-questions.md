# Giant / Tiny / Normal size (hub task 527)

Code: `HouseMenu/src/PlayerSize.cs` (game side), `Core/src/PlayerSizes.cs` (presets, clamp, tested).
Off by default: config `Fun / EnablePlayerSize = false`. Built on ROADWS3, **not tried in game**.

## What the decompiled game showed (Dec 26, decompiler on ROADWS3; the decompiled code is kept outside the repo)
1. The game has no size or scale call on PlayerCharacter, PlayerBody, RagdollController, CharacterCustomize or RagdollAnimTarget.
2. The lstwoMODS PlayerScaleManager sets one root's localScale before the character spawns, then multiplies positionSpring,
   positionDamper and maximumForce of the ragdoll joint drives by the same factor. No mass or joint anchor changes.
   PlayerSize.cs does the same on the live joints and remembers the originals.
3. Respawn destroys the character and spawns a new one, so a runtime size is lost (PlayerSize.Tick resets its record).
4. Size is not networked by default; other players do not see it.
5. A costume is parented with SetParent(bone, true), which keeps world scale: choose the size first, then dress (untested).

## Still to try in game (Ted)
Set `EnablePlayerSize = true`, then at Giant, Tiny and Normal: walk, jump, sit in a car, jetpack, wear a costume, respawn.
Scaling a live ragdoll (not before spawn) is unproven; if it floods or breaks, leave the switch off.
