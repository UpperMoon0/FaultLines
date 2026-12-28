# Fault Lines

Fault Lines is a Stardew Valley SMAPI mod for [Valley Skills](https://github.com/UpperMoon0/ValleySkills). It extends Mining to level 20 in the Skills tab. Farming, Fishing, Foraging and Combat keep their vanilla progression.

Fault Lines removes Transmute (Fe) and Transmute (Au) from crafting and Mining unlocks while installed. Smelting and existing metal bars are unchanged. The mod leaves saved recipe counts intact.

Mining levels 1–10 use vanilla XP and professions. Level 11 costs 5,000 XP. Each following level costs 500 XP more, reaching 9,500 XP for level 20. That brings the total to 87,500 Mining XP. Levels 11–20 have no additional rewards or gameplay effects yet.

## Mining 4 - Jeweler's Bench

Craft the bench with 30 Wood, 2 Copper Bars and 1 Iron Bar. Place it and right-click while it is idle. Each design uses one bar and one gem and takes 60 in-game minutes. Select a design to see the ingredients, inventory counts and base price. A question mark hides a locked design.

- **Craft once** uses your backpack for one batch. It preserves any fixed recipe.
- **Set recipe** saves the selected design on this bench for automatic loading. It does not spend materials. Supply the bench with a hopper or Simple Logistics. Hover over the bench to see its fixed design.
- **Clear recipe** returns to manual operation. Each bench is independent. Collect the finished item before changing settings.

For example, set a bench to Topaz Cuff and connect a chest containing copper bars, topaz and amethyst. It uses only copper and topaz. Without topaz both inputs stay in the chest. Set a second bench to Amethyst Pendant to produce both designs. The Ore Grinder still accepts any supported ore directly.

Sell jewelry through the shipping bin. Prices below use standard margins before profession bonuses.

| Mining | Jewelry | Bar | Gem | Materials | Sale | Added value |
|---:|---|---|---|---:|---:|---:|
| 4 | Topaz Cuff | Copper | Topaz | 140g | 225g | 85g |
| 5 | Amethyst Pendant | Copper | Amethyst | 160g | 260g | 100g |
| 6 | Aquamarine Brooch | Iron | Aquamarine | 300g | 480g | 180g |
| 7 | Jade Bangle | Iron | Jade | 320g | 520g | 200g |
| 8 | Ruby Pendant | Gold | Ruby | 500g | 800g | 300g |
| 9 | Emerald Brooch | Gold | Emerald | 500g | 800g | 300g |
| 10 | Diamond Diadem | Iridium | Diamond | 1,750g | 2,800g | 1,050g |

## Mining 7 — Ore Grinder

Craft an Ore Grinder with 50 Stone, 3 Iron Bars and 2 Copper Bars. Load 4 matching Copper, Iron, Gold, Iridium or Radioactive Ore. After 40 in-game minutes, collect 4 dust of the same metal. Grinding uses no coal.

| Machine | Input | Output |
|---|---|---|
| Furnace | 4 dust and 1 coal | 1 bar |
| Heavy Furnace | 20 dust and 3 coal | 5–6 bars |

Smelting takes the usual time for that metal. Grinding 20 ore first produces enough dust for five regular furnace batches instead of four. Each batch still needs coal.

## Installation

1. Install SMAPI and Valley Skills.
2. Extract the built ZIP into `Mods`. Keep the `assets` folder alongside `FaultLines.dll`, `manifest.json` `skills.json` and `jewelry.json`.
3. Launch through SMAPI and open the Skills tab.

Farmers who already reached these levels learn the recipes when their save loads. Leave out the Valley Skills example pack and any other pack that registers Mining. Only one pack can own the Mining progression curve. Install the same mods on all players.

## Building

Run `dotnet build -c Release -p:GamePath="path to Stardew Valley with SMAPI"`. The mod ZIP is in `bin/Release/net6.0`.

## Station data and checks

Each design in `jewelry.json` has a stable key, sprite index, unlock level, processing time in minutes, price and two qualified input IDs. The first entry is the primary input and the second is the additional cost. Keep keys stable for saved benches and inventory items. The same data feeds the bench, Valley Skills unlocks and automatic machine rules.

The `checks` project is for a disposable SMAPI sandbox only. Build it with the same GamePath, then place its DLL and manifest in a separate check folder alongside Fault Lines, Valley Skills and Simple Logistics in an isolated mods directory. Add a file named `run-in-sandbox` to the check folder to opt in. Launch SMAPI with that mods directory. The checks start an unsaved farm, test XP, recipe availability, individual crafts, pipe transfers, the grinder and furnaces, write `result.txt` and exit.
