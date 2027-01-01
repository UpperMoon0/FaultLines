# Fault Lines development

## Building

Run `dotnet build -c Release -p:GamePath="path to Stardew Valley with SMAPI"`. The mod ZIP is in `bin/Release/net6.0`.

## Station data and checks

Each design in `jewelry.json` has a stable key, sprite index, unlock level, processing time in minutes, price and qualified input IDs with quantities. A compatible gemstone is the primary input when present. Otherwise, the first entry is primary. Remaining entries are additional costs. WorkshopArt selects the workshop atlas. Keep keys stable for saved benches and inventory items. The same data feeds the bench, Valley Skills unlocks and automatic machine rules.

The `checks` project is for a disposable SMAPI sandbox only. Build it with the same GamePath, then place its DLL and manifest in a separate check folder alongside Fault Lines, Valley Skills and Simple Logistics in an isolated mods directory. Add a file named `run-in-sandbox` to the check folder to opt in. Launch SMAPI with that mods directory. The checks start an unsaved farm, test XP, gem grades, recipe availability, ring exclusivity, shipping eligibility, individual crafts, pipe transfers, the grinder and furnaces, write `result.txt` and exit. Filtered split-grade routes are also checked with current Simple Logistics; add `run-filtered-grade` to explicitly exercise that contract with an older dependency.

For a two-player split-screen test, add the `run-coop` marker in the disposable checks folder alongside `run-in-sandbox`. Read `coop.txt` for the result. Remove the marker before running other suites.

For workshop illustration capture, add `capture-journal` in the disposable checks directory. This renders the lesson cards and menu details there. Inspect them before copying the pages into `assets/notes` and the icon strip into `assets`.

For a separate Upper Faults run, add a second marker named 'run-upper-faults' next to 'run-in-sandbox' in the disposable checks folder. This replaces the production checks for that run. Add a marker called `capture-notes` to save the in-game field notes screen. The suite tests the guided chamber, quests, one-time supplies, notes discovery, cost previews, entrance thresholds, walkable routes and scattered obstacles across four themes and five seeds each, mineral composition, shared core damage and payment, loot, descent, backtracking, blasting, rockfall damage, collapse, lockout, deep branch generation and daily cleanup.
