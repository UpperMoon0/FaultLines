# Fault Lines

Fault Lines is a Stardew Valley SMAPI mod for [Valley Skills](https://github.com/UpperMoon0/ValleySkills). It extends Mining to level 20 in the Skills tab. Farming, Fishing, Foraging and Combat keep their vanilla progression.

Fault Lines removes Transmute (Fe) and Transmute (Au) from crafting and Mining unlocks while installed. Smelting and existing metal bars are unchanged. The mod leaves saved recipe counts intact.

Mining levels 1–10 use vanilla XP and professions. Level 11 costs 5,000 XP. Each following level costs 500 XP more, reaching 9,500 XP for level 20. That brings the total to 87,500 Mining XP. Levels 11–20 have no additional rewards or gameplay effects yet.

## Installation

1. Install SMAPI and Valley Skills.
2. Extract the built ZIP into `Mods`. The `FaultLines` folder must contain `FaultLines.dll`, `manifest.json` and `skills.json`.
3. Launch through SMAPI and open the Skills tab.

Leave out the Valley Skills example pack and any other pack that registers Mining. Only one pack can own the Mining progression curve.

## Building

Run `dotnet build -c Release -p:GamePath="path to Stardew Valley with SMAPI"`. The mod ZIP is in `bin/Release/net6.0`.
