using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Tools;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private enum Trait { Pristine, Delicate, Resonant, Massive, Unstable, Pressurized, Twin }
    private enum Condition { Rich, Hollow, Resonance, Aftershock, Brittle, Pressure, Compressed }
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
        foreach (var condition in Enum.GetValues<Condition>().Take(depth == 1 ? 3 : 7)
            .Where(effect => effect != Condition.Resonance || c.modData[Theme] == nameof(Mineral.Crystalline))
            .OrderBy(_ => rng.Next()).Take(count))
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

    private static bool BlockPick(Pickaxe __instance, GameLocation location, int x, int y, int power, Farmer who)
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
        if (!NeedsMiningTurn(location, t)) return true;
        if (Defer(location, () =>
        {
            if (who != Game1.player || !CanDepart(location) || who.CurrentTool != __instance
                || !Near(t) || !NeedsMiningTurn(location, t)) return;
            __instance.DoFunction(location, (int)t.X * 64 + 32, (int)t.Y * 64 + 32, power, who);
        })) return false;
        if (Installed(location, t) == null) return true;
        if (who == Game1.player) Game1.showRedMessage("A support locks this rock.");
        return false;
    }

    private static string? Brace(GameLocation c, Vector2 tile, Farmer who)
    {
        if (who != Game1.player || who.currentLocation != c || !Near(tile) || !SharedEntranceOpen || Stability(c) == 0 || !Locate(c, tile, out var o, out int i)) return "Out of reach.";
        int level = skills.GetLevel("Mining");
        string? id = HeldGear(who);
        if (who.CurrentTool is Pickaxe)
        {
            if (level < 12) return "Prospecting unlocks at Mining 12.";
            if (Mark(c, "Survey", o)) return "Already surveyed.";
            int energy = level >= 17 ? 2 : 5;
            if (who.Stamina < energy) return "Too tired to prospect.";
            Learn("survey");
            Learn("deep");
            Achieve("Survey");
            who.Stamina -= energy;
            who.freezePause = 650;
            c.modData[At("Survey", o)] = "1";
            c.playSound("discoverMineral");
            return null;
        }
        if (who.ActiveObject?.QualifiedItemId == BagItem && id == null) return "No " + Selected(who.ActiveObject).Name + " left. Open the satchel to restock.";
        if (i < 0) return "Supports only fit on outer rocks.";
        if (Installed(c, tile) != null)
        {
            if (id == Link.Item)
            {
                if (level < Link.Level) return $"Copper Link requires Mining {Link.Level}.";
                if (Mark(c, "Wire", o)) return "Already wired.";
                if (Supports(c, o).Count() != 2) return "Place a second support first.";
                SpendGear(who, Link);
                c.modData[At("Wire", o)] = "1";
                c.playSound("hammer");
                Learn("copper");
                Achieve("Link");
                return null;
            }
            if (who.CurrentItem != null && who.CurrentTool is not Axe) return "Removing a support requires an empty hand or an axe.";
            RemoveSupport(c, o, tile);
            c.playSound("woodyHit");
            return null;
        }
        var kit = Kits.FirstOrDefault(k => k.Item == id);
        if (id == Link.Item) return "Use a Copper Link on one of two supports.";
        if (kit == null) return "Hold a crafted support to reinforce this rock.";
        if (level < kit.Level) return $"{kit.Name} requires Mining {kit.Level}.";
        if (Mark(c, "Spent", tile)) return "This socket is spent.";
        if (Supports(c, o).Count() >= 2) return "Two supports per deposit. Dismantle one first.";
        SpendGear(who, kit);
        c.modData[At("Kit", tile)] = ((int)kit.Kind).ToString();
        c.modData[At("Spent", tile)] = "1";
        if (kit.Kind == Support.Wood) c.modData[At("Life", tile)] = "3";
        c.playSound("hammer");
        LearnGear(kit);
        if (Supports(c, o).Count() == 2) Learn("copper");
        Achieve("Brace");
        if (kit.Kind == Support.Pillar) Achieve("Pillar");
        if (level >= 13 && Supports(c, o).Count() == 2) Struggle("WireTip", "Link", 2);
        return null;
    }
    private static void RemoveSupport(GameLocation c, Vector2 o, Vector2 t)
    {
        c.modData.Remove(At("Kit", t));
        c.modData.Remove(At("Life", t));
        c.modData.Remove(At("Wire", o));
    }
}
