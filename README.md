# Fault Lines

Fault Lines is a Stardew Valley SMAPI mod for [Valley Skills](https://github.com/UpperMoon0/ValleySkills). It extends Mining to level 20 in the Skills tab. Farming, Fishing, Foraging and Combat keep their vanilla progression.

Fault Lines removes Transmute (Fe) and Transmute (Au) from crafting and Mining unlocks while installed. Smelting and existing metal bars are unchanged. The mod leaves saved recipe counts intact.

Mining levels 1–10 use vanilla XP and professions. Level 11 costs 5,000 XP. Each following level costs 500 XP more, reaching 9,500 XP for level 20. That brings the total to 87,500 Mining XP. Levels 11–20 have no additional rewards or gameplay effects yet.

## Mining 4 — Jewelry

Combine one metal bar and one gem in the crafting menu. These are trade goods. Sell them through the shipping bin. The prices below use standard profit margins before profession bonuses.

| Jewelry | Bar | Gem | Materials | Sale | Added value |
|---|---|---|---:|---:|---:|
| Topaz Cuff | Copper | Topaz | 140g | 225g | 85g |
| Amethyst Pendant | Copper | Amethyst | 160g | 260g | 100g |
| Aquamarine Brooch | Iron | Aquamarine | 300g | 480g | 180g |
| Jade Bangle | Iron | Jade | 320g | 520g | 200g |
| Ruby Pendant | Gold | Ruby | 500g | 800g | 300g |
| Emerald Brooch | Gold | Emerald | 500g | 800g | 300g |
| Diamond Diadem | Iridium | Diamond | 1,750g | 2,800g | 1,050g |

## Mining 7 — Ore Grinder

Craft an Ore Grinder with 50 Stone, 3 Iron Bars and 2 Copper Bars. Load 4 matching Copper, Iron, Gold, Iridium or Radioactive Ore. After 40 in-game minutes, collect 4 dust of the same metal. Grinding uses no coal.

| Machine | Input | Output |
|---|---|---|
| Furnace | 4 dust and 1 coal | 1 bar |
| Heavy Furnace | 20 dust and 3 coal | 5–6 bars |

Smelting takes the usual time for that metal. Grinding 20 ore first produces enough dust for five regular furnace batches instead of four. Each batch still needs coal.

## Installation

1. Install SMAPI and Valley Skills.
2. Extract the built ZIP into `Mods`. Keep the `assets` folder alongside `FaultLines.dll`, `manifest.json` and `skills.json`.
3. Launch through SMAPI and open the Skills tab.

Farmers who already reached these levels learn the recipes when their save loads. Leave out the Valley Skills example pack and any other pack that registers Mining. Only one pack can own the Mining progression curve.

## Building

Run `dotnet build -c Release -p:GamePath="path to Stardew Valley with SMAPI"`. The mod ZIP is in `bin/Release/net6.0`.
