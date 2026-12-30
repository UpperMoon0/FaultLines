using Microsoft.Xna.Framework;
using StardewValley;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    // Keep discovery local even when the station or chamber belongs to another farmer.
    private static void ObserveWorkshop(Item item)
    {
        switch (item.QualifiedItemId)
        {
            case BagItem: Learn("satchel"); break;
            case "(BC)NsTut.FaultLines_JewelersBench":
                Learn("bench");
                Learn("pin");
                break;
            case "(BC)NsTut.FaultLines_OreGrinder": Learn("grinder"); break;
            case "(BC)NsTut.FaultLines_Foundry": Learn("foundry"); Learn("pin"); break;
            case "(BC)NsTut.FaultLines_Lapidary": Learn("lapidary"); Learn("cuts"); Learn("pin"); break;
            case "(O)NsTut.FaultLines_PolishingCompound":
            case "(O)NsTut.FaultLines_DiamondAbrasive":
            case "(O)NsTut.FaultLines_PrismaticPolish":
                Learn("earnings");
                break;
            case "(BC)" + PolishingWheel.Id:
                Learn("wheel");
                Learn("rush");
                Learn("autopolish");
                Learn("charges");
                break;
            default:
                if (!item.ItemId.StartsWith("NsTut.FaultLines_", StringComparison.Ordinal)) return;
                if (item.ItemId.EndsWith("Dust", StringComparison.Ordinal)) Learn("dust");
                else if (Stations.Jeweler.Recipes.Any(r => r.OutputId == item.ItemId)) Learn("fine");
                else if (Stations.Jeweler.Recipes.Any(r => r.GemInputs.Contains(item.QualifiedItemId)))
                {
                    Learn("settings");
                    Learn("feed");
                }
                break;
        }
    }

    private static void ObserveStations(Farmer farmer)
    {
        if (RingDesigns.KnowsRingRecipe()) Learn("rings");
        if (farmer.currentLocation is not { } here) return;
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                if (here.objects.TryGetValue(farmer.Tile + new Vector2(x, y), out var obj) && obj.bigCraftable.Value)
                    ObserveWorkshop(obj);
    }

    private sealed record Lesson(string Id, int Level, string Title, string Hint, string Text,
        string First, string Second, string Third);

    private static readonly Lesson[] Lessons =
    {
        new("bench", 1, "Jeweler's Bench", "Find a jewelry bench.",
            "Right-click an idle bench. Search by design or ingredient. A silhouette shows how much Mining you need.",
            "Pick a design you know.", "Check the counts and choose Craft once.", "Collect your cuff when the timer ends."),
        new("rings", 1, "Wearable rings", "Learn a ring recipe.",
            "Your first ring recipe also teaches the bench. Look under Rings there. Each skill still teaches its own rings.",
            "Learn a ring to unlock the bench early.", "Choose the ring and supply its ingredients.", "Wearable rings cannot be shipped."),
        new("pin", 4, "Set recipe", "Find a recipe station.",
            "Set recipe chooses what hoppers and pipes make. Craft once uses your backpack and keeps that choice.",
            "Set a design before feeding the station.", "Keep all the ingredients in one source.", "Collect the piece to let the next batch start."),
        new("fine", 4, "Fine Jewelry", "Carry a piece of Fine Jewelry.",
            "Ship these pieces under Mining or give them away. A villager's favorite gem can suggest a good gift.",
            "Clint likes a Topaz Cuff.", "Emily likes Quartz Studs.", "The Dwarf likes an Earth Crystal Signet."),
        new("grinder", 7, "Ore Grinder", "Find an Ore Grinder.",
            "Grind four matching ores with one Stone for grit. Keep both in your pack or supply chest. Save coal for smelting.",
            "Start with four ore of one metal.", "Add one Stone to the same supply.", "Collect four dust of that metal."),
        new("dust", 7, "Smelting dust", "Pick up metal dust.",
            "Dust saves one ore per bar. Use the same metal throughout a batch. Both kinds of furnace still need coal.",
            "Four dust and one coal make one bar.", "A Heavy Furnace takes 20 dust and 3 coal.", "Collect five bars, sometimes six."),
        new("satchel", 11, "Miner's Satchel", "Carry a reinforcement satchel.",
            "Hold the satchel and use your tool button. Pack all stores loose supports. Take stack puts a stack back in your pack.",
            "Pack all holds up to 999 of each kind.", "Select a pocket to equip its support.", "Right-click a rim rock to place it."),
        new("blast", 11, "Blasting", "Bring a bomb into the Faults.",
            "Blasts shatter gems. A blasted core gives just four Stone and no core XP or depth bonus. Watch your stability.",
            "Each outer rock starts at 12 stability.", "A blasted core starts at 30 stability.", "Use a pickaxe to keep the core's bounty."),
        new("descent", 11, "Branching paths", "Descend into a second chamber.",
            "Each ladder leads to a different deposit type. Climb back to try the other branch. Chambers reset each morning.",
            "Find the glowing seam between the rocks.", "Clear a side and mine the exposed core.", "Both ladders open. Each leads to a new room."),
        new("rockfall", 11, "Rockfalls", "Approach a deposit.",
            "A rumble and falling grit warn of rockfall. Avoid the shadow and its four neighbors. Zero stability seals the cave.",
            "Find the shadow beneath the falling grit.", "Move diagonally clear of the impact.", "Stay clear until the rocks land."),
        new("vein.Metallic", 11, "Metallic nodes", "Visit a Metallic chamber.",
            "Look beyond the deposits for single mineral nodes. Deeper rooms have more nodes and more chances at rare stones.",
            "Look for Pyrite among the loose rocks.", "Hematite has a darker metallic sheen.", "Rare Tigerseye can be cut at a Lapidary."),
        new("vein.Crystalline", 11, "Crystal nodes", "Visit a Crystalline chamber.",
            "Crystalline chambers hold Opal and Fluorapatite. Look closely for pale Ghost Crystal among them.",
            "Opal can go to the Lapidary.", "Break this node for Fluorapatite.", "Ghost Crystal is the rare find here."),
        new("vein.Volcanic", 11, "Volcanic nodes", "Visit a Volcanic chamber.",
            "Volcanic chambers offer a direct source of Obsidian for jewelry. Check loose nodes away from the core.",
            "Mine glassy Obsidian for the Lapidary.", "Look for Basalt among the rocks.", "Watch for rare Fire Opal."),
        new("vein.Ancient", 11, "Ancient nodes", "Visit an Ancient chamber.",
            "One ladder in the first chamber always leads to an Ancient chamber. Search the floor for these three minerals.",
            "Break this node for Petrified Slime.", "This one holds Fairy Stone.", "Star Shards are the rare find here."),
        new("foundry", 12, "Foundry", "Find a Foundry.",
            "Combine bars and minerals into alloys. Sell the ingots or save them for more elaborate jewelry designs.",
            "Copper and Iron Bars make Bronze.", "Gold and Refined Quartz make Electrum.", "Use Bronze in a Root Spiral at the bench."),
        new("lapidary", 13, "Lapidary", "Find a Lapidary.",
            "Cut a raw gem or cave mineral. The cut can raise or lower its value. Higher Mining improves your odds of a Fine cut.",
            "Even ordinary Quartz can take a cut.", "Compare a Chipped stone with a Standard one.", "Fine and Flawless stones fetch more."),
        new("settings", 13, "Gem settings", "Carry a cut gemstone.",
            "Click the gem or press G at the bench to change grade. Use one grade for the whole piece. Its cut stays after polishing.",
            "Raw gems give the listed design price.", "Chipped pays 90%. Standard pays 125%.", "Fine pays 150%. Flawless pays 200%."),
        new("wheel", 15, "Polishing Wheel", "Find a Polishing Wheel.",
            "Choose Fine Jewelry and match the polish to its star. Move each pad to shift two gauges. Aim for three green checks.",
            "Each pad moves the gauges on either side.", "Line up the blue bars with the gold marks.", "Three matches give the fastest Steady run."),
        new("rush", 15, "Steady or Rush", "Find a Polishing Wheel.",
            "Steady adds one star tier. Rush is faster but can miss or skip a tier. Every attempt spends one charge, even a miss.",
            "Steady takes longer with mismatched pads.", "A perfect Rush has the best chance to gain.", "One notch high risks a miss for a bigger leap."),
        new("autopolish", 15, "Auto polishing", "Find a Polishing Wheel.",
            "Supply jewelry and polish together via hopper or Simple Logistics. Each pass adds one tier. Feed it back for another.",
            "Compound takes a plain piece to silver in 6h.", "Diamond Abrasive gives gold in 18h.", "Prismatic Polish gives iridium in 54h."),
        new("cuts", 16, "Advanced cuts", "Find a Lapidary.",
            "Bold is fast with more Flawless cuts but more chips. Careful takes twice as long and uses powder to avoid chips.",
            "Bold risks a Chipped stone.", "Grind one chip into four Abrasive Powder.", "Spend one powder on a Careful cut."),
        new("feed", 13, "Sorting cuts", "Carry a cut gemstone.",
            "Set recipe fixes the design. Automatic loading takes a matching grade from the supply. Isolate one grade to control it.",
            "A cuff accepts raw or cut Topaz.", "Supply only Fine Topaz and Copper Bars.", "The cuff keeps the cut you supplied."),
        new("charges", 15, "Making polish", "Find a Polishing Wheel.",
            "Craft polish in batches. The current star on the piece decides which polish you need. Each pass uses one charge.",
            "Refined Quartz and Slime make five charges.", "Diamond and powder make ten Abrasive.", "A shard and a Radioactive Bar make twenty."),
        new("earnings", 15, "Polish profits", "Carry polish for the wheel.",
            "Click the coin or press Tab to check net gain. Stars add a share of the base design price. A costly finish can lose money.",
            "Silver adds 25% of the base price.", "Gold adds 50% in total.", "Iridium adds 100%. Compare the polish cost.")
    };
}
