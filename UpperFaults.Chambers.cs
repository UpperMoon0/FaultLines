using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string Branch = Id + "_";
    private const string Unlocked = Key + "Passages";
    private const string RoomMap = Key + "Map";
    private const string Visit = "VisitChamber";
    private const string Ready = "ChamberReady";
    private const string ModId = "NsTut.FaultLines";
    private sealed record Layout(Vector2 Ladder, Vector2[] Centers, Vector2[] Exits, Vector2[] Guards);
    // All points are in map tiles. Each footprint reserves its four sides for the rim.
    private static readonly Layout[] Layouts =
    {
        new(new(12,8), new Vector2[]{new(9,19),new(32,10),new(31,29)},
            new Vector2[]{new(35,9),new(34,29)}, new Vector2[]{new(6,15),new(14,22),new(29,13),new(35,11),new(27,27),new(34,31)}),
        new(new(12,5), new Vector2[]{new(8,11),new(27,12),new(9,26)},
            new Vector2[]{new(30,11),new(6,28)}, new Vector2[]{new(4,11),new(12,13),new(23,14),new(30,14),new(13,26),new(6,24)}),
        new(new(30,4), new Vector2[]{new(28,10),new(6,16),new(26,29)},
            new Vector2[]{new(5,8),new(31,30)}, new Vector2[]{new(32,10),new(23,13),new(5,11),new(8,22),new(21,29),new(30,31)}),
        new(new(33,19), new Vector2[]{new(25,26),new(10,12),new(18,30)},
            new Vector2[]{new(6,10),new(28,32)}, new Vector2[]{new(31,25),new(22,22),new(6,14),new(15,10),new(14,33),new(22,31)}),
        new(new(4,4), new Vector2[]{new(6,19),new(16,11),new(36,13)},
            new Vector2[]{new(20,9),new(38,8)}, new Vector2[]{new(4,14),new(9,21),new(13,12),new(20,14),new(35,17),new(39,10)})
    };
    private static bool InFaults(GameLocation? location) =>
        location?.Name is string name && (name == Id || name.StartsWith(Branch, StringComparison.Ordinal));
    private static Layout LayoutOf(GameLocation cave) =>
        cave.modData.TryGetValue(RoomMap, out string raw) ? Layouts[int.Parse(raw)] : Layouts[0];
    // Shared breakpoints for combat, rockfall and hand-mined core bonuses.
    private static int DangerTier(GameLocation cave) => Depth(cave) switch { >= 7 => 3, >= 3 => 2, >= 2 => 1, _ => 0 };
    private static int Depth(GameLocation cave) => cave.Name == Id ? 1 : cave.Name.Length - Branch.Length + 1;
    private static string Child(GameLocation cave, int side) =>
        (cave.Name == Id ? Branch : cave.Name) + (side == 0 ? "L" : "R");
    private static Mineral Destination(GameLocation cave, int side) => (Mineral)int.Parse(cave.modData[Key + "Exit" + side]);

    private static void Populate(GameLocation cave, int index, Mineral first)
    {
        var layout = Layouts[index];
        int seed = 17423;
        foreach (char c in cave.Name) seed = unchecked(seed * 31 + c);
        var rng = Utility.CreateDaySaveRandom(seed);
        cave.modData[RoomMap] = index.ToString();
        Illuminate(cave, layout.Ladder, false);
        int depth = Depth(cave);
        int left = depth == 1 ? (int)Mineral.Ancient : rng.Next(4);
        cave.modData[Key + "Exit0"] = left.ToString();
        cave.modData[Key + "Exit1"] = ((left + rng.Next(1, 4)) % 4).ToString();
        RollChamber(cave, rng);
        var other = Enum.GetValues<Mineral>().Where(m => m != first).ToList();
        for (int i = 0; i < layout.Centers.Length; i++)
        {
            var mineral = first;
            if (i > 0)
            {
                int choice = depth == 1 ? 0 : rng.Next(other.Count);
                mineral = other[choice];
                other.RemoveAt(choice);
            }
            SpawnDeposit(cave, layout.Centers[i], mineral, rng);
            Illuminate(cave, layout.Centers[i], true);
        }
        if (depth == 1 && !Game1.MasterPlayer.modData.ContainsKey(Visited))
            StartLesson(cave);
        if (!IntroRoom(cave))
            foreach (var tile in layout.Guards)
                Add(new GreenSlime(tile * 64, 180));
        for (int i = 0; i < 2; i++)
        {
            var exit = layout.Exits[i];
            if (!IntroRoom(cave)) Add(new Bat(Nearby(layout.Guards[i * 2 + 1]) * 64, 999));
            Illuminate(cave, exit, false);
        }
        if (depth >= 3) Add(new Serpent(Nearby(layout.Guards[3]) * 64));
        if (depth >= 6) Add(new Serpent(Nearby(layout.Guards[4]) * 64));
        cave.modData[Key + "Day"] = Game1.Date.TotalDays.ToString();

        Vector2 Nearby(Vector2 guard)
        {
            foreach (var offset in Rim)
            {
                var tile = guard + offset;
                if (cave.isTileOnMap(tile) && cave.isTilePassable(tile) && !cave.objects.ContainsKey(tile)
                    && !layout.Exits.Contains(tile) && !cave.characters.Any(m => m.Tile == tile))
                    return tile;
            }
            return guard;
        }

        void Add(Monster monster)
        {
            ScaleGuard(monster, DangerTier(cave));
            monster.modData[Node] = "1";
            cave.characters.Add(monster);
        }
    }

    private static void ScaleGuard(Monster monster, int tier)
    {
        if (tier == 0) return;
        // Vanilla can roll extra current health without raising MaxHealth.
        int bonus = monster.Health * tier / 4;
        monster.MaxHealth = Math.Max(monster.Health, monster.MaxHealth) + bonus;
        monster.Health += bonus;
        monster.DamageToFarmer += 5 * tier;
    }

    private static void Illuminate(GameLocation room, Vector2 tile, bool core)
    {
        string id = At("Light", tile) + "/" + room.Name;
        Vector2 position = tile * 64 + new Vector2(core ? 64 : 32);
        room.sharedLights[id] = new LightSource(id, 4, position, core ? 1.7f : 1.3f,
            new Color(18, 28, 38), LightSource.LightContext.None, 0L, room.Name);
    }

    private static GameLocation? Resolve(GameLocation from, int side)
    {
        if (!Context.IsMainPlayer || !InFaults(from) || from.modData.ContainsKey(Closed) || Stability(from) == 0)
            return null;
        if (side < 0)
        {
            if (Depth(from) == 1) return null;
            return Game1.getLocationFromName(Depth(from) == 2 ? Id : from.Name[..^1]);
        }
        if (side > 1 || !from.modData.ContainsKey(Unlocked)) return null;
        string name = Child(from, side);
        if (Game1.getLocationFromName(name) is { } existing) return existing;
        // Create only the selected edge. The other subtree costs no maps or monster updates.
        int index = (int.Parse(from.modData[RoomMap]) + 1 + (int)Destination(from, side)) % Layouts.Length;
        var cave = new GameLocation(MapAsset(index, Destination(from, side)), name);
        Populate(cave, index, Destination(from, side));
        Game1.locations.Add(cave);
        return cave;
    }

    private static void CleanupBranches()
    {
        if (!Context.IsMainPlayer) return;
        foreach (var room in Game1.locations.Where(l => l.Name.StartsWith(Branch, StringComparison.Ordinal)).ToArray())
        {
            Game1.removeLocationFromLocationLookup(room);
            Game1.locations.Remove(room);
        }
    }

    private static bool CanDepart(GameLocation cave) =>
        Game1.currentLocation == cave && InFaults(cave) && Game1.player.health > 0 && !Game1.killScreen
        && !cave.modData.ContainsKey(Closed) && Stability(cave) > 0;

    private void Travel(GameLocation from, int side)
    {
        if (side >= 0 && !from.modData.ContainsKey(Unlocked))
        {
            Game1.showGlobalMessage("Mine the glowing center of any deposit to unlock both ladders.");
            return;
        }
        if (Context.IsMainPlayer) WarpRoom(Resolve(from, side));
        else helper.Multiplayer.SendMessage(side, Visit, new[] { ModId }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    private static void WarpRoom(GameLocation? room)
    {
        if (room == null || room.modData.ContainsKey(Closed) || Stability(room) == 0)
        {
            Game1.showGlobalMessage("The passage is blocked until tomorrow.");
            return;
        }
        WarpTo(room.Name, LayoutOf(room).Ladder);
    }

    private static void WarpTo(string name, Vector2 ladder) =>
        Game1.warpFarmer(name, (int)ladder.X, (int)ladder.Y + 1, 2);

    private void ReceiveTravel(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModId || !Context.IsWorldReady) return;
        if (Context.IsMainPlayer && e.Type == Visit)
        {
            var farmer = Game1.GetPlayer(e.FromPlayerID, onlyOnline: true);
            if (farmer?.currentLocation is not { } from || !InFaults(from)) return;
            int side = e.ReadAs<int>();
            if (side is < -1 or > 1) return;
            var layout = LayoutOf(from);
            if (Vector2.DistanceSquared(farmer.Tile, side < 0 ? layout.Ladder : layout.Exits[side]) > 2) return;
            var target = Resolve(from, side);
            string[] answer = target == null || target.modData.ContainsKey(Closed)
                ? new[] { from.Name, "", "" } : new[] { from.Name, target.Name, target.modData[RoomMap] };
            helper.Multiplayer.SendMessage(answer, Ready, new[] { ModId }, new[] { e.FromPlayerID });
        }
        else if (e.Type == Ready && e.FromPlayerID == Game1.MasterPlayer.UniqueMultiplayerID && Context.IsPlayerFree)
        {
            string[] answer = e.ReadAs<string[]>();
            if (Game1.currentLocation.Name != answer[0] || !CanDepart(Game1.currentLocation)) return;
            if (answer[1] == "") Game1.showGlobalMessage("The passage is blocked until tomorrow.");
            else WarpTo(answer[1], Layouts[int.Parse(answer[2])].Ladder);
        }
    }

    private void ReturnMenu(GameLocation cave)
    {
        if (cave.Name == Id) { Leave(); return; }
        cave.createQuestionDialogue("Leave this chamber?", new Response[] {
            new("back", "Previous chamber"), new("out", "Return to floor 120"), new("stay", "Stay")
        }, (_, answer) =>
        {
            if (!CanDepart(cave)) return;
            if (answer == "back") Travel(cave, -1);
            if (answer == "out") Leave();
        });
    }

    // A daily room must never swallow a chest or machine during cleanup.
    private static bool AllowPlacement(StardewValley.Object __instance, GameLocation __0, ref bool __result)
    {
        if (!InFaults(__0) || __instance.QualifiedItemId is "(O)286" or "(O)287" or "(O)288") return true;
        __result = false;
        return false;
    }
}
