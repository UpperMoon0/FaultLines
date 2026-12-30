using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Tools;
using Rock = StardewValley.Object;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    // Order matches the 32px cells in assets/deposit-cores.png.
    private enum Mineral { Metallic, Crystalline, Volcanic, Ancient }
    private sealed record Deposit(string[] Shell, (string Item, int Count)[] Yield);
    private static readonly Deposit[] Deposits =
    {
        new(new[] { "290","290","290","764","764","765","668","670" },
            new[] { ("380", 4), ("384", 3), ("386", 2) }),
        new(new[] { "12","4","2","6","8","10","668","670" },
            new[] { ("60", 1), ("64", 1), ("72", 1) }),
        new(new[] { "VolcanoCoalNode0","VolcanoCoalNode1","843","844","VolcanoGoldNode","764","668","670" },
            new[] { ("382", 5), ("82", 2), ("848", 3) }),
        new(new[] { "765","765","75","76","77","764","668","670" },
            new[] { ("749", 3), ("386", 3) })
    };
    private const int CoreStrength = 20;
    private static readonly Vector2[] Quarters = { Vector2.Zero, Vector2.UnitX, Vector2.UnitY, Vector2.One };
    private static readonly Vector2[] Rim =
    {
        new(0,-1), new(1,-1), new(2,0), new(2,1),
        new(1,2), new(0,2), new(-1,1), new(-1,0)
    };

    private static void RegisterDeposits(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(Rock), nameof(Rock.draw), new[]
            { typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch), typeof(int), typeof(int), typeof(float) }),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(VisibleRock)));
        harmony.Patch(AccessTools.Method(typeof(Farmer), nameof(Farmer.collideWith), new[] { typeof(Rock) }),
            postfix: new HarmonyMethod(typeof(UpperFaults), nameof(WalkOnCore)));
        harmony.Patch(AccessTools.Method(typeof(Pickaxe), nameof(Pickaxe.DoFunction)),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(BlockPick)),
            postfix: new HarmonyMethod(typeof(UpperFaults), nameof(Strike)));
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.destroyObject),
            new[] { typeof(Vector2), typeof(Farmer) }),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(Blast)));
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.OnStoneDestroyed)),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(Mine)));
    }

    // Leave the object solid for tools, projectiles and monsters. Only change farmer movement.
    private static void WalkOnCore(Character __instance, Rock __0, ref bool __result)
    {
        if (__result && __instance is Farmer && InFaults(__instance.currentLocation) && __0 != null && __0.modData.TryGetValue(Node, out string role) && role == "core")
            __result = false;
    }

    private static bool VisibleRock(Rock __instance) =>
        __instance.ItemId != "668" || !__instance.modData.TryGetValue(Node, out string kind) || kind != "core";

    private static void SpawnDeposit(GameLocation cave, Vector2 origin, Mineral mineral, Random random)
    {
        cave.modData[At("Type", origin)] = ((int)mineral).ToString();
        // Resonance needs actual gemstones. Ore-only deposits instead reward careful extraction.
        if (mineral != Mineral.Crystalline && Property(cave, origin) == Trait.Resonant)
            cave.modData[At("Trait", origin)] = Trait.Pristine.ToString();
        // The four native stone targets share one health pool and one payout.
        foreach (var offset in Quarters)
            Place(origin + offset, "668", "core", Strength(cave, origin));
        var shell = (string[])Deposits[(int)mineral].Shell.Clone();
        for (int i = 0; i < Rim.Length; i++)
        {
            int j = random.Next(i, Rim.Length);
            (shell[i], shell[j]) = (shell[j], shell[i]);
            string id = shell[i];
            Place(origin + Rim[i], id, id is "2" or "4" or "6" or "8" or "10" or "12" ? "gem" : "ore",
                id switch { "765" => 16, "764" or "VolcanoGoldNode" => 8, _ => 5 });
        }

        void Place(Vector2 tile, string id, string role, int strength)
        {
            var stone = new Rock(id, 1) { MinutesUntilReady = strength };
            stone.modData[Node] = role;
            cave.objects.Add(tile, stone);
        }
    }

    private static bool CoreAt(GameLocation cave, Vector2 tile, out Vector2 origin)
    {
        origin = default;
        if (!IsNode(cave, tile, out string role) || role != "core") return false;
        foreach (var offset in Quarters)
        {
            origin = tile - offset;
            if (cave.modData.ContainsKey(At("Type", origin))) return true;
        }
        return false;
    }

    private static Mineral TypeAt(GameLocation cave, Vector2 origin) =>
        (Mineral)int.Parse(cave.modData[At("Type", origin)]);

    private static void Strike(GameLocation location, int x, int y, Farmer who, bool __runOriginal)
    {
        if (!__runOriginal) return;
        if (!InFaults(location)) { StrikeWall(location, x, y, who); return; }
        // Pickaxe.DoFunction can correct an off-center swing by 8 pixels.
        foreach (var origin in LayoutOf(location).Centers)
        {
            if (!CoreAt(location, origin, out _)) continue;
            int strength = Strength(location, origin);
            foreach (var offset in Quarters)
                if (location.objects.TryGetValue(origin + offset, out var part))
                    strength = Math.Min(strength, part.MinutesUntilReady);
            if (strength == Strength(location, origin)) continue;
            foreach (var offset in Quarters)
                if (location.objects.TryGetValue(origin + offset, out var part) && part.MinutesUntilReady != strength)
                    part.MinutesUntilReady = strength;
        }
    }

    private static void Extract(GameLocation cave, Vector2 origin, Vector2 hit, Farmer who, bool bomb)
    {
        string key = At("Change/Hit", origin);
        if (cave.modData.ContainsKey(key)) return;
        cave.removeLightSource(At("Light", origin) + "/" + cave.Name);
        ResolveHit(cave, origin, -1, who, bomb);
        foreach (var offset in Quarters)
            cave.objects.Remove(origin + offset);
        int x = (int)hit.X, y = (int)hit.Y;
        Game1.createRadialDebris(cave, 14, x, y, 8, false);
        var mineral = TypeAt(cave, origin);
        if (bomb)
            Game1.createMultipleObjectDebris("(O)390", x, y, 4, who.UniqueMultiplayerID, cave);
        else
        {
            foreach (var (item, count) in Deposits[(int)mineral].Yield)
                Game1.createMultipleObjectDebris("(O)" + item, x, y, count, who.UniqueMultiplayerID, cave);
            int tier = DangerTier(cave);
            if (tier > 0 && Stability(cave) > 0)
            {
                Game1.createMultipleObjectDebris("(O)386", x, y, tier, who.UniqueMultiplayerID, cave);
                Game1.createMultipleObjectDebris("(O)848", x, y, tier, who.UniqueMultiplayerID, cave);
            }
            who.gainExperience(3, 50);
        }
        if (!cave.modData.ContainsKey(Unlocked))
        {
            cave.modData[Unlocked] = "1";
            cave.playSound("discoverMineral");
        }
    }

    private static bool Blast(GameLocation __instance, Vector2 tileLocation, Farmer who)
    {
        if (!NeedsMiningTurn(__instance, tileLocation)) return true;
        if (DeferBlast(__instance, tileLocation, who ?? Game1.player)) return false;
        if (Installed(__instance, tileLocation) != null || Stability(__instance) == 0) return false;
        if (!IsNode(__instance, tileLocation, out string kind)) return true;
        if (CoreAt(__instance, tileLocation, out var origin))
        {
            Extract(__instance, origin, tileLocation, who ?? Game1.player, true);
            return false;
        }
        if (Locate(__instance, tileLocation, out var o, out int i)) ResolveHit(__instance, o, i, who ?? Game1.player, true);
        if (kind != "gem") return true;
        __instance.objects.Remove(tileLocation);
        return false;
    }

    private static bool Mine(GameLocation __instance, ref string stoneId, int x, int y, Farmer who)
    {
        if (!InFaults(__instance)) return true;
        Vector2 tile = new(x, y);
        if (HarvestVein(__instance, tile, stoneId, who)) return false;
        // MineShaft normally supplies these stones' drops. Faults are plain
        // GameLocations, so use the same native stone payout as 668/670.
        if (stoneId is "32" or "34" or "36" or "38" or "40" or "42" or "48" or "50" or "52" or "54"
            && __instance.objects.TryGetValue(tile, out var debris) && debris.modData.ContainsKey(Loose))
            stoneId = "668";
        if (!IsNode(__instance, tile, out _)) return true;
        if (CoreAt(__instance, tile, out var origin))
        {
            Extract(__instance, origin, tile, who ?? Game1.player, false);
            return false;
        }
        if (Locate(__instance, tile, out var o, out int i)) ResolveHit(__instance, o, i, who ?? Game1.player, false);
        return true;
    }
}
