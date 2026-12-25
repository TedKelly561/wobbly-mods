# Giant / Tiny / Normal size: what is still unknown (hub task 527)

Draft code: `HouseMenu/src/PlayerSize.cs` (game side), `Core/src/PlayerSizes.cs` (presets and clamp, tested).
It is **not built and not tried in game**. It is off by default (config `Fun / EnablePlayerSize = false`).

Known from `game-internals.md` (public mod source, not the game's own code): the character is a `PlayerCharacter`
with `GetRagdollController()`, `GetPlayerBody()`, `GetHipRigidbody()`, and a bone path `Player/Wobbly/Hip/Chest/Head`.
The lstwoMODS mod pack has a `PlayerScaleManager` that touches `RagdollAnimTarget` joint drives
(`drive120` ... `drive16000`, private `CreateDrives`). How it scales was not read.

## Check on ROADWS3 with the decompiler (do not guess)
1. Does the game have its own size/scale call on `PlayerCharacter`, `PlayerBody`, `RagdollController` or
   `CharacterCustomize`? The draft probes `SetPlayerScale`, `SetCharacterScale`, `SetScale`: these names are guesses.
2. If not: what does `PlayerScaleManager` change (root transform, bones, joint drives, mass, joint anchors)?
3. Does scaling the root transform break the ragdoll joints, `RagdollAnimTarget` drives, or the hip Rigidbody mass?
4. Is the size networked? Do other players see it, and does it desync?
5. What replaces the character on respawn: a new `PlayerCharacter` object (the draft assumes so and resets when the
   old one is destroyed), or the same one reused (then the reset is missing)?
6. Does a worn costume (`Outfits.cs`, parented to bones) follow the size?
7. Walk, jump, sit in a car, jetpack at each size; camera distance at Giant and Tiny.

## Unbuilt
HouseMenu only builds on ROADWS3. Only the Core part was built and tested in the cloud.
