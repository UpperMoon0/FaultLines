using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Tools;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private enum Trait { Pristine, Delicate, Resonant, Massive, Unstable, Pressurized, Twin }
    private enum Condition { Rich, Hollow, Resonance, Aftershock, Brittle, Pressure, Compressed }
    private enum Support { Wood, Iron, Anchor, Gold, Pillar }
    private record Kit(Support Kind, string Material, int Count, int Level, string Name, int Range, int Relief);
    private static readonly Kit[] Kits = {
        new(Support.Wood,"(O)388",10,11,"Timber prop",1,4),
        new(Support.Iron,"(O)335",1,11,"Iron brace",2,4),
        new(Support.Anchor,"(O)68",1,16,"Topaz fuse",4,0),
        new(Support.Gold,"(O)336",1,18,"Gold resonator",2,-4),
        new(Support.Pillar,"(O)337",1,19,"Iridium pillar",4,4)
    };
    private const string Weather = Key + "Geology";
    private static readonly string[] Conditions = { "Rich veins", "Hollow ground", "Crystal resonance",
        "Aftershocks", "Brittle stone", "Fault pressure", "Compressed pockets" };
    private static bool Has(GameLocation c, Condition effect) =>
        c.modData.TryGetValue(Weather, out string mask) && (int.Parse(mask) & (1 << (int)effect)) != 0;
    private static Trait Property(GameLocation c, Vector2 o) =>
        c.modData.TryGetValue(At("Trait", o), out string name) ? Enum.Parse<Trait>(name) : Trait.Delicate;
    private static int Strength(GameLocation c, Vector2 o) => Property(c, o) == Trait.Massive ? 30 : CoreStrength;
    private static bool Mark(GameLocation c, string name, Vector2 tile) => c.modData.ContainsKey(At(name, tile));
    private static void RollChamber(GameLocation c, Random rng)
    {
        int depth = Depth(c);
        int count = depth >= 7 ? 3 : depth >= 3 ? 2 : 1;
        int mask = 0;
        foreach (var condition in Enum.GetValues<Condition>().Take(depth == 1 ? 3 : 7).OrderBy(_ => rng.Next()).Take(count))
            mask |= 1 << (int)condition;
        c.modData[Weather] = mask.ToString();
        c.modData[Key + "Period"] = rng.Next(6, 10).ToString();
        var traits = Enum.GetValues<Trait>().Take(depth == 1 ? 3 : 7).OrderBy(_ => rng.Next());
        foreach (var (o, trait) in LayoutOf(c).Centers.Zip(traits))
        {
            c.modData[At("Trait", o)] = trait.ToString();
            var cells = Rim.OrderBy(_ => rng.Next()).ToArray();
            foreach (var r in cells.Take(2)) c.modData[At("Load", o + r)] = "1";
            c.modData[At("Pocket", o + cells[2])] = "1";
            if (Has(c, Condition.Hollow)) c.modData[At("Void", o + cells[3])] = "1";
            foreach (var r in Rim.Append(Vector2.Zero))
                c.modData[At("Roll", o + r)] = rng.Next(100).ToString();
        }
    }

    private static bool Locate(GameLocation c, Vector2 tile, out Vector2 o, out int index)
    {
        index = -1;
        if (CoreAt(c, tile, out o)) return true;
        if (!IsNode(c, tile, out _)) return false;
        foreach (var center in LayoutOf(c).Centers)
        {
            index = Array.IndexOf(Rim, tile - center);
            if (index >= 0) { o = center; return true; }
        }
        return false;
    }

    private static int Distance(int a, int b) => Math.Min(Math.Abs(a - b), 8 - Math.Abs(a - b));
    private static Kit? Installed(GameLocation c, Vector2 tile) =>
        c.modData.TryGetValue(At("Kit", tile), out string value) ? Kits[int.Parse(value)] : null;
    private static IEnumerable<(int Slot, Kit Kit)> Supports(GameLocation c, Vector2 o)
    {
        for (int i = 0; i < 8; i++)
            if (Installed(c, o + Rim[i]) is { } kit) yield return (i, kit);
    }
    private static bool Wired(GameLocation c, Vector2 o, int i)
    {
        if (!Mark(c, "Wire", o)) return false;
        var pair = Supports(c, o).ToArray();
        if (pair.Length != 2) return false;
        int a = pair[0].Slot, b = pair[1].Slot;
        return i < 0 || Distance(a, i) + Distance(i, b) == Distance(a, b);
    }
    private static bool Covers(GameLocation c, Vector2 o, int slot, int i, Kit kit) =>
        i < 0 || Distance(slot, i) <= kit.Range + (Has(c, Condition.Resonance) && IsNode(c, o + Rim[slot], out var role) && role == "gem" ? 1 : 0);
    private static int Countdown(GameLocation c)
    {
        if (!Has(c, Condition.Aftershock)) return 0;
        int period = int.Parse(c.modData[Key + "Period"]);
        return period - c.modData.Keys.Count(k => k.StartsWith(Key + "Change/Hit/", StringComparison.Ordinal)) % period;
    }

    private static bool BlockPick(GameLocation location, int x, int y, Farmer who)
    {
        if (!InFaults(location)) return true;
        if (Stability(location) == 0) return false;
        // Match the native pickaxe's edge correction before it damages a locked node.
        Vector2 t = new(x / 64, y / 64);
        if (!location.objects.ContainsKey(t))
        {
            bool vertical = who.FacingDirection is 0 or 2;
            t = vertical ? new((x - 8) / 64, y / 64) : new(x / 64, (y + 8) / 64);
            if (!location.objects.ContainsKey(t))
                t = vertical ? new((x + 8) / 64, y / 64) : new(x / 64, (y - 8) / 64);
        }
        if (Installed(location, t) == null) return true;
        if (who == Game1.player) Hint("Use an axe or empty hand to dismantle. Materials are lost.");
        return false;
    }

    private static string Brace(GameLocation c, Vector2 tile, Farmer who)
    {
        if (!Near(tile) || !Eligible || Stability(c) == 0 || !Locate(c, tile, out var o, out int i)) return "Out of reach.";
        int level = skills.GetLevel("Mining");
        string? id = who.ActiveObject?.QualifiedItemId;
        if (who.CurrentTool is Pickaxe)
        {
            if (level < 12) return "Prospecting unlocks at Mining 12.";
            if (Mark(c, "Survey", o)) return "Already surveyed.";
            int energy = level >= 17 ? 2 : 5;
            if (who.Stamina < energy) return "Too tired to prospect.";
            Achieve("Survey");
            who.Stamina -= energy;
            who.freezePause = 650;
            c.modData[At("Survey", o)] = "1";
            c.playSound("discoverMineral");
            return "Amber beams bear weight. Red cracks are hollow. Blue glints hide loot.";
        }
        if (i < 0) return "Support a surrounding rock with 10 Wood or an Iron Bar and 5 Slime.";
        if (Installed(c, tile) != null)
        {
            if (id == "(O)334" && level >= 13)
            {
                if (Mark(c, "Wire", o)) return "Already wired.";
                if (Supports(c, o).Count() != 2) return "Place a second support first.";
                who.reduceActiveItemByOne();
                c.modData[At("Wire", o)] = "1";
                c.playSound("hammer");
                Achieve("Link");
                return "Copper link protects the shortest arc and core.";
            }
            if (who.CurrentItem != null && who.CurrentTool is not Axe) return "Empty hand or axe to dismantle. Copper Bar to link at Mining 13.";
            RemoveSupport(c, o, tile);
            c.playSound("woodyHit");
            return "Dismantled. This socket is spent.";
        }
        var kit = Kits.FirstOrDefault(k => k.Material == id);
        if (kit == null) return "Hold 10 Wood or an Iron Bar with 5 Slime. Use a pickaxe to survey at Mining 12.";
        if (level < kit.Level) return $"{kit.Name} requires Mining {kit.Level}.";
        if (Mark(c, "Spent", tile)) return "This socket is spent.";
        if (Supports(c, o).Count() >= 2) return "Two supports per deposit. Dismantle one first.";
        if (who.ActiveObject!.Stack < kit.Count || kit.Kind == Support.Iron && who.Items.CountId("(O)766") < 5)
            return kit.Kind == Support.Iron ? "Bring 5 Slime as binder." : "Hold 10 Wood.";
        if (kit.Kind == Support.Iron) who.Items.ReduceId("(O)766", 5);
        if (kit.Count > 1) who.ActiveObject.Stack -= kit.Count - 1;
        who.reduceActiveItemByOne();
        c.modData[At("Kit", tile)] = ((int)kit.Kind).ToString();
        c.modData[At("Spent", tile)] = "1";
        if (kit.Kind == Support.Wood) c.modData[At("Life", tile)] = "3";
        c.playSound("hammer");
        Achieve("Brace");
        if (kit.Kind == Support.Pillar) Achieve("Pillar");
        if (level >= 13 && Supports(c, o).Count() == 2) Struggle("WireTip", "Link", 2);
        return kit.Name + " installed. Empty hand to dismantle.";
    }
    private static void RemoveSupport(GameLocation c, Vector2 o, Vector2 t)
    {
        c.modData.Remove(At("Kit", t));
        c.modData.Remove(At("Life", t));
        c.modData.Remove(At("Wire", o));
    }
}
