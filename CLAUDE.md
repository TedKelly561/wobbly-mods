# wobbly-mods

## How to run the real thing
Used by the second look (hub rule #29): a fresh reviewer runs this, passing tests alone is not enough.
- Tests (cloud or PC): `DOTNET_ROLL_FORWARD=Major dotnet test Core.Tests` (expect all green; was 395 on Dec 26). Cloud needs `apt-get update && apt-get install dotnet-sdk-8.0`.
- The real thing is the game, and the mod only builds on ROADWS3 (nuget.bepinex.dev is blocked in the cloud): build HouseMenu there, start Wobbly Life, open the house menu, place a Fish tank, an Aquarium and an Orange lamp. Proof = a screenshot with sand, stone, wood and metal pictures showing (not flat colour), and no errors in BepInEx LogOutput.log.
- Not yet filled in: who checks a safety rule and which cases it must block (no safety rules in this repo's menu code so far). Fill in on the next PR that adds one.
