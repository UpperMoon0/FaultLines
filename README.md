# Fault Lines

Fault Lines is a Stardew Valley SMAPI mod for [Valley Skills](https://github.com/UpperMoon0/ValleySkills). It extends Mining to level 20 in the Skills tab. Farming, Fishing, Foraging and Combat keep their vanilla progression.

Fault Lines removes Transmute (Fe) and Transmute (Au) from crafting and Mining unlocks while installed. Smelting and existing metal bars are unchanged. The mod leaves saved recipe counts intact.

Mining levels 1–10 use vanilla XP and professions. Level 11 costs 5,000 XP. Each following level costs 500 XP more, reaching 9,500 XP for level 20. That brings the total to 87,500 Mining XP. Mining 11 starts Clint's investigation into the Upper Faults. Later levels unlock surveying, copper links, pressure mining and stronger supports.

## Foundry

At Mining 12, build a Foundry with 80 Stone, 5 Iron Bars, 3 Gold Bars and 10 Coal. Ship finished alloys or save them for advanced jewelry. Each batch takes one of each listed ingredient.

| Mining | Alloy | Materials | Minutes | Sale |
|---|---|---|---:|---:|
| 12 | Bronze | Copper Bar, Iron Bar | 100 | 275g |
| 12 | Electrum | Gold Bar, Refined Quartz | 140 | 425g |
| 14 | Damascus Steel | Iron Bar, Coal, Fire Quartz | 170 | 450g |
| 16 | Embersteel | Gold Bar, Cinder Shard | 200 | 550g |
| 19 | Starfall Alloy | Iridium Bar, Gold Bar, Cinder Shard | 360 | 1700g |
| 20 | Prismatic Alloy | Iridium Bar, Prismatic Shard | 600 | 3800g |

## Lapidary

At Mining 13, build one with 40 Wood, 3 Iron Bars, 5 Refined Quartz and a Diamond. Cut Topaz, Amethyst, Aquamarine, Jade, Emerald, Ruby, Diamond, Quartz, Earth Crystal, Frozen Tear, Fire Quartz, Opal, Obsidian or Tigerseye. Craft once uses your current Mining level. Automatic cuts use the level of the farmer who set the recipe at the time they set it. Check the Auto line for the saved odds. Clear and set the recipe again to refresh them. Hover over the selected cut for base prices.

| Cut at unlock | Chipped | Standard | Fine | Flawless |
|---|---:|---:|---:|---:|
| Standard (Mining 13) | 15% | 55% | 25% | 5% |
| Careful (Mining 16) | 0% | 49% | 43% | 8% |
| Bold (Mining 16) | 32% | 33% | 23% | 12% |

Each level above 13 adds one percentage point to the Fine chance through Mining 20. A Bold cut works faster but risks more chipped stones. Grind one chipped stone into four Abrasive Powder in ten minutes. A Careful cut consumes one powder and takes twice the standard time.

| Grade | Stone sale value | Finished jewelry value |
|---|---:|---:|
| Raw | 100% | 100% |
| Chipped | 80% | 90% |
| Standard | 120% | 125% |
| Fine | 160% | 150% |
| Flawless | 250% | 200% |

Click the gem or press **G** to switch among available grades in the same design. A fixed recipe accepts any matching grade. Supply only the grade you want for automatic loading. For multiple stones, use a matching grade; different quality stars of the same cut can be pooled. On older Simple Logistics versions, filtered merged routes with split gem stacks may need the catalysts allowed through the filter as well. Finished pieces keep their setting in the tooltip, with a small inventory mark for cut stones. Different cuts stack separately. Quality stars show craftsmanship.

## Mining Field Notes

Expand **Mining** in the **Skills** tab and choose **Notes** (keyboard **N**, controller **Y**). Pause or step through the illustrations without using materials. A silhouette and `???` remain until you have both the Mining level and the encounter. Each farmer keeps discoveries independently, including finds made early.

| Subject | How to discover it |
|---|---|
| Bench, Foundry, Lapidary, Ore Grinder and Polishing Wheel | Carry the machine or walk within two tiles of it. A placed station on a shared farm counts. |
| Wearable rings | Learn a supported ring recipe. The journal starts at Mining 1 even if you learned the ring earlier. |
| Fine Jewelry, smelting dust and gem settings | Carry the finished jewelry, metal dust or cut gem respectively. |
| Set recipe and sorting cuts | Find a recipe station, then carry a cut gem to learn about automatic grade selection. |
| Wheel controls, Steady and Rush, polish recipes and automatic polishing | Find a wheel. Carry a polish to learn about earnings. |
| Satchel, rockfalls, blasting and routes | Carry a satchel, approach a core, bring a bomb into the Faults or descend one chamber. |
| Mineral nodes | Visit each of the four chamber types to reveal its three local minerals. |

## Polishing Wheel

At Mining 15, craft the wheel with 50 Wood, 3 Iron Bars, 1 Gold Bar, 5 Refined Quartz and 1 Battery Pack. Right-click it with Fine Jewelry in your backpack. Switch pieces with the arrows beside the name. The gem cut stays with the piece. Wearable rings and fully polished pieces are excluded.

![The Polishing Wheel showing the time and odds for Steady and Rush on a Diamond Diadem](art/demo/polishing-wheel.png)

| Current quality | Polish | Batch ingredients | Uses | Balanced Steady | Rush |
|---|---|---|---:|---:|---:|
| Normal | Polishing Compound | 1 Refined Quartz and 5 Slime | 5 | 4h | 2h |
| Silver | Diamond Abrasive | 1 Diamond and 4 Abrasive Powder | 10 | 12h | 6h |
| Gold | Prismatic Polish | 1 Prismatic Shard and 1 Radioactive Bar | 20 | 36h | 18h |

Click the arrows or a notch on any pad, or scroll over it. Follow the brass tracks to see which two gauges it moves. A green check means a match. Match the three gold marks for the shortest **Steady** run and best **Rush** success rate. The targets vary by day, wheel, design and star tier. Closing the menu costs nothing.

- **Steady** adds one tier. A poor match can take up to twice as long.
- **Rush** at a perfect match gives a Normal or Silver piece a 70% chance of gaining one tier, 15% of gaining two and 15% of staying unchanged. Raising a pad one click past a perfect match increases the two-tier chance to 26%, but raises the miss chance to 31%. A Gold piece can only reach Iridium. Each attempt spends one polish, even on a miss.
- **Automation** through a hopper or Simple Logistics uses one matching polish and guarantees one tier in 6, 18 or 54 in-game hours. Supply polish and jewelry together. Route the finished piece back to the input for another pass.

Click the coin, press Tab or use the left shoulder button to compare earnings. The net estimate subtracts the material value per charge at standard prices. Silver, Gold and Iridium add 25%, 50% and 100% of the original design price to its gem-adjusted value. A Flawless Diamond Diadem sells for 5,600g before polishing and 8,400g at Iridium. A cheap piece may be worth selling early.

Keyboard controls use Up and Down to select a row, Left and Right to adjust, Enter for Steady and Space for Rush. On a controller use the D-pad, X for Steady and Y for Rush.

## Jeweler's Bench

Unlock the bench at Mining level 4 or when you learn your first ring recipe, whichever comes first. Anyone can use a placed bench with their own learned recipes. Craft the bench with 30 Wood, 2 Copper Bars and 1 Iron Bar. Place it and right-click while it is idle. The 27 Fine Jewelry designs take between 1 hour 50 minutes and 18 hours of in-game time. Later designs combine several bars, stones and other cave finds. Select a design to see the ingredients, inventory counts and base price. Select a black silhouette to see the Mining level needed to unlock it. Locked designs show ??? and cannot be crafted or set.

Choose **All**, **Fine Jewelry** or **Rings**. Search by recipe or ingredient name. Search excludes locked designs. Scroll with the wheel or drag the scrollbar when more than twelve recipes are visible. Use the arrow keys or D-pad to move between designs.

![The Jeweler's Bench with the Aurora Torque recipe set and all three ingredients ready](art/demo/jewelers-bench.png)

### Craftable rings

The Glowstone Ring, Sturdy Ring, Warrior Ring, Thorns Ring, Ring of Yoba, Iridium Band and Wedding Ring move from the regular crafting menu to the bench. Each appears when your farmer learns its original recipe.

Rings use their original materials. Start one at a time and right-click to collect it when ready. A full backpack leaves the ring on the bench. Rings count toward crafting progress. The shipping bin follows the base game rules and won’t accept them. The Wedding Ring is for proposals. A pinned Fine Jewelry recipe resumes after pickup.

Processing time scales with ingredient value and resale price in ten-minute steps. These are in-game minutes with standard ingredients.

| Equipment | Minutes |
|---|---:|
| Sturdy Ring, Glowstone Ring, Thorns Ring | 30 |
| Warrior Ring, Ring of Yoba | 50 |
| Wedding Ring | 80 |
| Iridium Band | 100 |

### Fine Jewelry

- **Craft once** uses your backpack for one batch. It preserves any fixed recipe.
- **Set recipe** saves the selected design on this bench for automatic loading. It does not spend materials. Supply the bench with a hopper or Simple Logistics. Hover over the bench to see its fixed design.
- **Clear recipe** returns to manual operation. Each bench is independent. Collect the finished item before changing settings.

For example, set a bench to Topaz Cuff and connect a chest containing copper bars, topaz and amethyst. It uses only copper and topaz. Without topaz both inputs stay in the chest. Set a second bench to Amethyst Pendant to produce both designs. The Ore Grinder still accepts any supported ore directly.

Fine Jewelry is made for sale or gifting. These pieces cannot be equipped. Look for **Fine Jewelry** in your inventory and **Mining** on the nightly shipping report. Prices below use standard margins before profession bonuses.

| Mining | Jewelry | Bar | Material | Minutes | Materials | Sale | Added value |
|---:|---|---|---|---:|---:|---:|---:|
| 4 | Topaz Cuff | Copper | Topaz | 160 | 140g | 225g | 85g |
| 4 | Quartz Studs | Copper | Quartz | 110 | 85g | 140g | 55g |
| 4 | Earth Crystal Signet | Copper | Earth Crystal | 140 | 110g | 180g | 70g |
| 5 | Amethyst Pendant | Copper | Amethyst | 180 | 160g | 260g | 100g |
| 5 | Mirror Hairpin | Iron | Refined Quartz | 190 | 170g | 275g | 105g |
| 6 | Aquamarine Brooch | Iron | Aquamarine | 240 | 300g | 480g | 180g |
| 6 | Frostfall Earring | Iron | Frozen Tear | 210 | 195g | 315g | 120g |
| 7 | Jade Bangle | Iron | Jade | 260 | 320g | 520g | 200g |
| 7 | Carved Bone Comb | Iron | Bone Fragment | 120 | 132g | 210g | 78g |
| 8 | Ruby Pendant | Gold | Ruby | 320 | 500g | 800g | 300g |
| 8 | Ember Torc | Gold | Fire Quartz | 270 | 350g | 560g | 210g |
| 9 | Emerald Brooch | Gold | Emerald | 320 | 500g | 800g | 300g |
| 10 | Diamond Diadem | Iridium | Diamond | 840 | 1,750g | 2,800g | 1,050g |
| 11 | Lace Collar | 3 × Copper Bar | 6 × Quartz, 4 × Bone Fragment | 240 | 378g | 630g | 252g |
| 12 | Root Spiral | 1 × Bronze | 3 × Earth Crystal, 10 × Slime | 270 | 475g | 790g | 315g |
| 12 | Sunwheel Pin | 1 × Bronze | 3 × Topaz, 2 × Solar Essence | 300 | 595g | 950g | 355g |
| 13 | Icicle Drops | 1 × Electrum | 3 × Frozen Tear, 2 × Refined Quartz | 350 | 750g | 1200g | 450g |
| 14 | Nightwing Clasp | 1 × Damascus Steel | 1 × Obsidian, 6 × Bat Wing | 360 | 740g | 1250g | 510g |
| 15 | Violet Cascade | 5 × Copper Bar | 5 × Amethyst, 3 × Refined Quartz | 400 | 950g | 1520g | 570g |
| 15 | Opal Fan | 2 × Electrum | 1 × Opal, 10 × Bone Fragment | 440 | 1120g | 1700g | 580g |
| 16 | Caldera Crown | 2 × Embersteel | 4 × Fire Quartz, 6 × Cinder Shard | 540 | 1800g | 2580g | 780g |
| 17 | Watchful Eye | 2 × Damascus Steel | 1 × Tigerseye, 5 × Void Essence | 480 | 1425g | 2160g | 735g |
| 17 | Jade Scales | 3 × Bronze | 4 × Jade, 20 × Slime | 550 | 1725g | 2600g | 875g |
| 18 | Aurora Torque | 1 × Radioactive Bar | 2 × Emerald, 5 × Refined Quartz | 740 | 3750g | 4950g | 1200g |
| 19 | Comet Chain | 1 × Starfall Alloy | 3 × Ruby, 6 × Solar Essence | 690 | 2690g | 3800g | 1110g |
| 20 | Eclipse Locket | 1 × Radioactive Bar | 3 × Obsidian, 10 × Void Essence | 860 | 4100g | 5600g | 1500g |
| 20 | Prism Butterfly | 1 × Prismatic Alloy | 2 × Diamond, 10 × Cinder Shard | 1080 | 5800g | 7800g | 2000g |

<details>
<summary>Villagers who love or like Fine Jewelry</summary>

| Villager | Loves | Likes |
|---|---|---|
| Abigail | Amethyst Pendant | Nightwing Clasp, Prism Butterfly |
| Caroline |  | Jade Bangle, Jade Scales |
| Clint |  | Topaz Cuff, Ember Torc, Caldera Crown |
| Dwarf |  | Earth Crystal Signet, Root Spiral, Watchful Eye |
| Emily | Aquamarine Brooch | Ruby Pendant, Quartz Studs, Violet Cascade, Aurora Torque |
| Haley |  | Diamond Diadem, Mirror Hairpin, Sunwheel Pin, Opal Fan |
| Penny | Emerald Brooch | Carved Bone Comb, Lace Collar, Comet Chain |
| Sebastian | Frostfall Earring | Icicle Drops, Eclipse Locket |

</details>

**Choosing a design.** Quartz Studs and the Earth Crystal Signet each add 30g per bench-hour. Use the studs for a faster pickup or the signet to earn more per copper bar. With spare iron, a Carved Bone Comb adds 39g per bench-hour, while a Frostfall Earring earns more per bar. Treat the 300g of materials used to build the bench as a one-time cost.

**Starting from ore.** The table assumes you already have the bar. For example, five Gold Ore, one Coal and one Fire Quartz are worth 240g together. Smelting the gold adds 110g and making an Ember Torc adds another 210g. With one regular furnace, the first piece takes 300 + 270 = 570 minutes. Smelt the next bar while the bench runs to finish another torc every 300 minutes with immediate reloading.

Machine timers advance during sleep. A bench loaded at 10 p.m. gets 640 processing minutes by morning. Designs taking more than 640 minutes continue the next day. A Diamond Diadem still needs 200 minutes at 6 a.m. Load a Diadem by 6:40 p.m. for a morning pickup.

## Mining 7 — Ore Grinder

Craft an Ore Grinder with 50 Stone, 3 Iron Bars and 2 Copper Bars. This one-time investment is worth 580g at standard shipping prices.

Load 4 matching Copper, Iron, Gold, Iridium or Radioactive Ore. Each batch consumes 1 Stone as grinding grit from the same inventory. Keep Stone in your backpack for hand loading or in the supply chest for automation. Each batch produces 4 dust of the same metal. Grinding uses no coal.

| Machine | Input | Output |
|---|---|---|
| Furnace | 4 dust and 1 coal | 1 bar |
| Heavy Furnace | 20 dust and 3 coal | 5–6 bars |

Smelting takes the usual time for that metal. For the same output and coal, a regular batch saves 1 ore at the cost of 1 Stone. A Heavy Furnace batch saves 5 ore at the cost of 5 Stone. The table values gathered materials at standard shipping prices, including 2g per Stone. Buying Stone can erase the savings.

| Metal | In-game minutes | Ore value | Saved per furnace batch | Saved per heavy batch |
|---|---:|---:|---:|---:|
| Copper | 10 | 5g | 3g | 15g |
| Iron | 20 | 10g | 8g | 40g |
| Gold | 30 | 25g | 23g | 115g |
| Iridium | 60 | 100g | 98g | 490g |
| Radioactive | 120 | 300g | 298g | 1,490g |

## Mining 11 — Upper Faults

**Subterranean Loop** plays across all four chamber types. Adjust it with the game’s Music slider.

At Mining 11, Clint sends a letter about a sound behind the north wall of the Mines. Follow the quest in your journal.

1. On floor 120, interact with the turquoise crack just right of the ladder.
2. Reach floor 50 of Skull Cavern and visit the Volcano Caldera on Ginger Island. Either order works. Each farmer gets credit for their own previous visits.
3. Enter the Blacksmith with **1 Iridium Bar and 5 Cinder Shards**. Confirm the order to leave them for Clint. If you decline, leave and come back to order later.
4. The next morning, Clint sends a tuning fork. It works automatically at the crack and takes no backpack space.
5. Listen at the crack three times and match each echo to a note. The journal and written clues let you play without sound. A wrong note restarts the sequence for free. Interact with the opened passage to enter.

The host accepts the first qualifying Mining 11 investigation completion and opens the passage permanently for the whole farm, even if two players finish the last note together. Every co-op player can see the opened crack, enter the Upper Faults, use shared routes and mine, even below Mining 11. Previously opened entrances upgrade automatically to the farm-wide unlock. No other farmer has to pay Clint or repeat the investigation. If a farmer has already paid for an unused fork when another opens the cave, Clint returns the materials when inventory space is available. Mining XP, profession bonuses, individual recipe unlocks, support placement ranks, survey ranks and Field Notes remain individual.

### Your first expedition

The first expedition on a farm starts in a quiet chamber. Head southwest to mine a seam, northeast to examine a timber prop and southeast to find a supply crate. Each farmer at Mining 11 or higher can take one free Timber Prop from the crate. Hold it and interact with an amber-marked outer rock. The preview compares how much stability the chamber will lose when the core breaks, with and without the prop. No materials are spent until you interact.

Expand **Mining** in the **Skills** tab and choose **Notes** (keyboard **N**, controller **Y**) to replay three-step examples from the workshops and Upper Faults. Pause and step through the pictures to compare the rocks, supports and drops without spending materials. The journal remembers discoveries for each farmer. Locked pages show a black silhouette and `???` until you discover them. Each page requires **both** its Mining level and a personal encounter. The order does not matter. If you find something early, the journal remembers it. A HUD message announces new pages when they become readable.

| Field note | What to do |
|---|---|
| Upper Faults and Stability | Inspect the crack, then enter the passage. |
| Supports and Copper Link | Carry the gear loose or in a satchel, use it, or examine it on a deposit. Two installed supports also reveal the link. |
| Prospecting and Deep survey | Approach a core, then survey a deposit or examine one someone already surveyed. |
| Geology and core traits | Visit a chamber with that condition or approach the relevant core. |
| Pressure mining and Under strain | Experience 50 or less stability and find a pressure shard, respectively. |

In co-op, each farmer keeps their own notes, Mining level, lesson progress and notifications. The entrance investigation is completed once for the farm, and placed workshop stations can be inspected and harvested by all nearby players; higher-rank recipe choices remain individual. Survey marks, reinforcements, routes, chamber stability and collapse are shared. A farmhand can study a friend's surveyed deposit by approaching it. Passage travel waits for any intervening menu to close, then checks with the host again if departure was delayed. A delayed reply is discarded if the farmer leaves the passage or the day changes. Interrupted bench reservations and mining turns are cleared on save reload; completed machine output remains available.

Optional quests introduce techniques one at a time. You can dismiss a quest or go straight to the next chamber. One-time letters offer help after repeated trouble. The entry chamber returns to normal generation the day after the first visit.

Each chamber contains three deposits. Eight rocks surround a 2×2 mineral seam in the floor. Outer rocks block movement. Mine a gap to walk onto the seam. Swing at any of the four seam tiles to mine the core. They share one durability meter. An unenchanted Iridium Pickaxe takes four hits to extract a fresh core, or six for a Massive core. The outer rocks keep their native drops and XP. A core mined by hand awards 50 Mining XP and one bundle.

| Deposit | Surrounding nodes, plus two ordinary rocks | Core bundle |
|---|---|---|
| Metallic | 3 iron, 2 gold, 1 iridium | 4 Iron Ore, 3 Gold Ore, 2 Iridium Ore |
| Crystalline | Emerald, ruby, diamond, jade, amethyst, topaz | 1 Emerald, 1 Ruby, 1 Diamond |
| Volcanic | 2 coal, 2 cinder shard, 2 gold | 5 Coal, 2 Fire Quartz, 3 Cinder Shards |
| Ancient | 2 iridium, 1 gold, geode, frozen geode, magma geode | 3 Omni Geodes, 3 Iridium Ore |

### Going deeper

Deeper chambers reward careful mining with both Skull Cavern and Volcano resources. Each hand-mined core that leaves the chamber standing adds the amounts below to its normal bundle. Blasting a core gives no depth bonus. Rockfall damage is listed before defense and the game's damage variation.

| Depth | Extra Iridium Ore | Extra Cinder Shards | Guard health | Guard damage | Rockfall damage |
|---|---:|---:|---:|---:|---:|
| 1 | 0 | 0 | Base | Base | 35 |
| 2 | 1 | 1 | +25% | +5 | 45 |
| 3–6 | 2 | 2 | +50% | +10 | 55 |
| 7+ | 3 | 3 | +75% | +15 | 65 |

At depth 7, extracting all three cores gives an extra 9 Iridium Ore and 9 Cinder Shards. One core opens both routes, so you can also move on early to avoid a dangerous break.

### Choosing a route

Each chamber has three deposits and two locked ladders leading down. The **core** is the large glowing rock in the middle of a deposit. Mine the core until it breaks. This unlocks both ladders.

Each ladder leads to a different chamber. Target it at close range. The ladder label tells you what all three deposits on the next floor contain. For example, choose Metallic for ore or Crystalline for gems. You can come back and take the other ladder the same day.

![A miner beside a blue ladder and a glowing seam in a Crystalline chamber](art/demo/upper-faults.png)

You start in a Metallic chamber. The first visit keeps the lesson landmarks in place. After that, each day brings a new layout for each branch. Metallic galleries follow long parallel veins, Crystalline pockets radiate from a central geode, Volcanic tunnels wind around bends, and Ancient halls surround a pillared court.

Metallic galleries have fallen timber and bands of rubble. Frost stones and rings of mineral chips mark Crystalline pockets. Volcanic chambers have basalt and winding seams, while Ancient halls have weathered stone and worn paving. Look for loose ore, crates and barrels in all four. Clearing these obstacles costs no stability. The eight rocks touching each seam belong to the deposit and still cost stability.

Mine colored crystals in loose rock to get minerals directly. The first two minerals in each row appear in every new chamber of that type. The third is a rarer find.

| Route | Regular finds | Rare find |
| --- | --- | --- |
| Metallic | Pyrite, Hematite | Tigerseye |
| Crystalline | Opal, Fluorapatite | Ghost Crystal |
| Volcanic | Obsidian, Basalt | Fire Opal |
| Ancient | Petrified Slime, Fairy Stone | Star Shards |

There are three mineral nodes at depth 1, four at depth 2 and five from depth 3 onward. Beyond the two regular finds, each node has a 20% chance of the rare mineral. Geologist and Mining Mastery can increase the yield.

The first chamber always offers an Ancient route. Serpents join the guards at depths 3 and 6.

Each descent has a gate until you break a core. Look at the crown above the ladder or aim at the open ladder from beside it to read its destination in the HUD. The return ladder climbs the wall and stays open.

| Route | Ladder | Terrain |
|---|---|---|
| Metallic | Riveted copper lintel | Iron-rich earth, copper seams and broad passages |
| Crystalline | Blue crystal points | Violet stone, crystal clusters and faceted chambers |
| Volcanic | Split basalt and embers | Scorched ground, glowing fissures and winding passages |
| Ancient | Gold keystone | Weathered masonry, carved glyphs and right-angle halls |

There is no fixed final depth. Each branch generates on first visit with a layout shaped by its destination. Use the arrival ladder to go back one chamber or return directly to floor 120. Revisit the other branch without resetting what you mined. Each chamber tracks its own stability. The entire route refreshes daily. Permanent checkpoints are not included.

### Reinforcement and risk

Each chamber starts at **100 stability**. The meter drops only when a rock breaks. With a pickaxe, an ordinary outer rock takes 5 stability and a standard core takes 18. Hold Left Shift or click and hold the left stick while targeting a nearby rock to inspect it. At zero, the chamber collapses and closes for the day.

For example, at **50 stability**, breaking a standard core leaves 32. A timber prop saves 6, leaving 38. Placing it on an amber-marked rock saves another 2, so the core takes only 10 and leaves 40. Installing the prop uses one crafted item. The stability loss happens when the core breaks.

Blasts start at 12 stability per outer rock and 30 per core. They shatter gems and reduce the core payout to 4 Stone with no core XP.

Extra stress means extra stability lost on a break. Two amber-marked rocks per deposit bear extra weight. Breaking one costs 10 extra and cracks its neighbors. A cracked rock costs 5 extra. Placing a structural support on a bearing rock saves 2 more per covered break. The trade-off is losing access to that mineral while the support stands.

At **Mining 11**, craft a **Miner's Satchel** with 1 Cloth, 10 Fiber and 1 Copper Bar. Each satchel holds up to 999 of each reinforcement in a single inventory slot.

![The six pockets of the Miner's Satchel with a Timber Prop selected](art/demo/miners-satchel.png)

- Hold it and use **Use Tool** (left-click by default) to open the wheel. **Pack all** (P or controller X) loads loose reinforcements. Excess stays in your backpack.
- Click a pocket to equip it, or browse with the wheel, arrow keys or D-pad and confirm with Enter or controller A. A green check marks the equipped pocket.
- **Interact** (right-click by default) with an outer rock to place the selected reinforcement. For a Copper Link, interact with one of two installed supports. You can still hold loose reinforcements directly.
- Highlight a pocket and choose **Take stack** (T or controller Y) to withdraw as much as fits. Close with right-click or controller B.

Make reinforcements in the inventory crafting menu, even inside the cave. Recipes unlock automatically as your Mining level rises. All six items stack.

| Mining | Recipe | Ingredients | Makes |
|---:|---|---|---:|
| 11 | Timber Prop | 20 Wood + 5 Fiber | 2 |
| 11 | Iron Brace | 1 Iron Bar + 5 Slime + 5 Wood | 1 |
| 13 | Copper Link | 1 Copper Bar + 2 Fiber | 2 |
| 16 | Topaz Fuse | 1 Topaz + 1 Refined Quartz | 2 |
| 18 | Gold Resonator | 1 Gold Bar + 1 Quartz + 2 Solar Essence | 1 |
| 19 | Iridium Pillar | 1 Iridium Bar + 2 Iron Bars + 10 Stone | 1 |

Hold a crafted support and interact with a rim rock. Each successful placement consumes one item. To connect two installed supports, use a Copper Link on either one. The link needs no extra socket. Each deposit takes two supports at once. Interact with an axe or empty hand to dismantle one. You lose the support, the socket and any copper link. All supports cover the core. Distance along the rim counts neighboring rocks in either direction.

| Mining | Action | Effect |
|---|---|---|
| 11 | Timber Prop | Protect one step each way for three covered breaks. Save 4 on rocks and 6 on the core. |
| 11 | Iron Brace | Same savings, two steps each way, no wear. |
| 12 | Interact with pickaxe | Spend 5 energy once per deposit to show hidden pockets and cavities. |
| 13 | Copper Link | Connect two supports. Save 3 along the shorter arc and 6 on the core. Opposite supports cover both arcs. The link stops cracks. |
| 14 | Pressure mining | Gain a chance of extra loot as stability drops. |
| 15 | Engineer or Seam Hunter | Save 1 more per structural support or add 20 percentage points to pressure loot at 50 stability or less. |
| 16 | Topaz Fuse | Absorb one impact of 12 or more anywhere on the deposit, leaving a cost of 1. |
| 17 | Deep survey | Survey for 2 energy and preview pressure drops and chain fractures. |
| 18 | Gold Resonator | Gain one bonus item for 4 extra stress within two steps. |
| 19 | Iridium Pillar | Save 4 across the deposit and 9 on the core. |
| 20 | Warden or Diver | Save 4 on impacts of 12 or more or gain one extra item at 25 stability or less. |

### Reading the cave HUD

For help, open **Skills > Mining > Notes**. Discoveries appear there automatically. The upper panel shows depth, remaining stability and the chamber conditions. Its icons match the Mining Field Notes. The stability bar changes to amber at 50 and red at 25. A tremor countdown counts broken rocks, not swings.

Inspect a rock or aim your pickaxe at a surveyed deposit to preview stability loss. Lethal breaks show a warning automatically. The blue **Core** bar tracks the core’s remaining durability. A pickaxe swing can shorten this bar without changing the chamber’s stability.

Hold a crafted support over an outer rock to compare the stability loss on the next core break. For example, **−18 → −10** means the support would save 8 stability. A red collapse warning means you need to reduce the impact or leave that rock alone.

### Reading a chamber

A chamber has one geological condition, two from depth 3 and three from depth 7. The daily seed fixes hidden rolls for each branch. Re-entering preserves shelters, damage, survey findings and remaining minerals.

- **Rich veins** reward adjacent uncovered minerals for 3 extra stress.
- **Hollow ground** hides one cavity per deposit. Survey for a dark hollow with a pale rim. It adds 8 stress and can also be cracked.
- **Crystal resonance** extends a support on a gemstone by one step.
- **Aftershocks** add 14 stress every 6–9 breaks. Watch the countdown.
- **Brittle stone** spreads cracks on every rim break and carries them through already cracked rocks.
- **Fault pressure** adds 3 stress per broken core in other deposits.
- **Compressed pockets** only pay out at 25 stability or less. Blue glints mark pockets after surveying.

Pristine cores give two bonus items above 75 stability. Delicate cores give one if spared nearby rim blasts. Resonant cores give one per pair of intact gems. Massive and Unstable cores give three and two extra items for 8 and 14 extra stress respectively. Pressurized cores give four at 25 stability or less. Twin cores leave an optional second seam. Interact to spend another 22 stability for three Iridium Ore.

Bonus items depend on the deposit, in order Gold Ore, Amethyst, Coal and Omni Geodes. At Mining 14 the pressure drop chance rises to 15%, 35%, 65% and 100% at 75, 50, 25 and 10 stability respectively. At the lowest tier a surviving strike has a 7% chance of a Prismatic Shard. A collapse can bury loose drops before you collect them.

When you hear a rumble, look for falling grit and darkening shadows. Move clear of the center tile and its four direct neighbors before the rocks land. Heavy impacts and mining at low stability can trigger rockfalls. At zero stability, the chamber seals for the day. Everyone still inside takes a lethal hit. Normal knockout, rescue and possible money and item loss apply. A farmer saved by a protective or revival effect escapes to floor 120. Use the exit ladder before the chamber collapses to leave safely.

## Installation

1. Install SMAPI and [Valley Skills](https://github.com/UpperMoon0/ValleySkills/releases/latest). Update both mods together on every co-op computer.
2. Extract the built ZIP into `Mods`. Keep the `assets` folder alongside `FaultLines.dll`, `manifest.json`, `skills.json` and `jewelry.json`.
3. Launch through SMAPI and open the Skills tab.

Farmers who already reached these levels learn the recipes when their save loads. Leave out the Valley Skills example pack and any other pack that registers Mining. Only one pack can own the Mining progression curve. Install the same mods on all players.

## Building

Run `dotnet build -c Release -p:GamePath="path to Stardew Valley with SMAPI"`. The mod ZIP is in `bin/Release/net6.0`.

## Station data and checks

Each design in `jewelry.json` has a stable key, sprite index, unlock level, processing time in minutes, price and qualified input IDs with quantities. A compatible gemstone is the primary input when present. Otherwise, the first entry is primary. Remaining entries are additional costs. WorkshopArt selects the workshop atlas. Keep keys stable for saved benches and inventory items. The same data feeds the bench, Valley Skills unlocks and automatic machine rules.

The `checks` project is for a disposable SMAPI sandbox only. Build it with the same GamePath, then place its DLL and manifest in a separate check folder alongside Fault Lines, Valley Skills and Simple Logistics in an isolated mods directory. Add a file named `run-in-sandbox` to the check folder to opt in. Launch SMAPI with that mods directory. The checks start an unsaved farm, test XP, gem grades, recipe availability, ring exclusivity, shipping eligibility, individual crafts, pipe transfers, the grinder and furnaces, write `result.txt` and exit. Filtered split-grade routes are also checked with current Simple Logistics; add `run-filtered-grade` to explicitly exercise that contract with an older dependency.

For a two-player split-screen test, add the `run-coop` marker in the disposable checks folder alongside `run-in-sandbox`. Read `coop.txt` for the result. Remove the marker before running other suites.

For workshop illustration capture, add `capture-journal` in the disposable checks directory. This renders the lesson cards and menu details there. Inspect them before copying the pages into `assets/notes` and the icon strip into `assets`.

For a separate Upper Faults run, add a second marker named 'run-upper-faults' next to 'run-in-sandbox' in the disposable checks folder. This replaces the production checks for that run. Add a marker called `capture-notes` to save the in-game field notes screen. The suite tests the guided chamber, quests, one-time supplies, notes discovery, cost previews, entrance thresholds, walkable routes and scattered obstacles across four themes and five seeds each, mineral composition, shared core damage and payment, loot, descent, backtracking, blasting, rockfall damage, collapse, lockout, deep branch generation and daily cleanup.
