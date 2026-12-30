using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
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
    private sealed record TravelRequest(string Id, string Room, int Day, int Side);
    private sealed record TravelReply(TravelRequest Request, string Target);
    private sealed class Journey
    {
        internal TravelRequest? Request;
        internal TravelReply? Reply;
        internal int Age;
        internal bool DeferredForUi;
    }
    private static readonly PerScreen<Journey> PendingTravel = new(() => new());
    private static IModHelper travelHelper = null!;

    private void RegisterTravel()
    {
        travelHelper = helper;
        helper.Events.Multiplayer.ModMessageReceived += ReceiveTravel;
        helper.Events.GameLoop.UpdateTicked += (_, _) => CompleteTravel();
        helper.Events.GameLoop.DayEnding += (_, _) => PendingTravel.Value = new();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => PendingTravel.Value = new();
        helper.Events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) PendingTravel.Value = new(); };
    }
    private sealed record Layout(Vector2 Ladder, Vector2[] Centers, Vector2[] Exits, Vector2[] Guards);
    private static readonly Vector2 EntryLadder = new(12,8);
    private const string Loose = Key + "Loose";
    private const string Theme = Key + "Theme";
    private static int FloorSeed(string name)
    {
        int hash = 17423;
        foreach (char c in name) hash = unchecked(hash * 31 + c);
        return Utility.CreateDaySaveRandom(hash).Next(1, int.MaxValue);
    }

    // The host transmits the seed in both the map name and the synchronized floor state.
    // Negative seeds preserve the first lesson's landmarks while varying its passages.
    private static Layout Plan(int seed, Mineral route)
    {
        Vector2 ladder = EntryLadder;
        if (seed <= 0)
            return new(ladder, new Vector2[]{new(9,19),new(32,10),new(31,29)},
                new Vector2[]{new(35,9),new(34,29)}, new Vector2[]{new(6,15),new(14,22),new(29,13),new(35,11),new(27,27),new(34,31)});
        var rng = new Random(seed);
        Vector2 Jitter(int x, int y) => new(x + rng.Next(-3,4), y + rng.Next(-3,4));
        Vector2[] centers = route switch
        {
            Mineral.Metallic => new[] { Jitter(19,20), Jitter(50,17), Jitter(33,41) },
            Mineral.Crystalline => new[] { Jitter(13,34), Jitter(40,13), Jitter(51,38) },
            Mineral.Volcanic => new[] { Jitter(47,14), Jitter(15,28), Jitter(46,42) },
            _ => new[] { Jitter(34,16), Jitter(15,39), Jitter(51,39) }
        };
        var exits = centers.Skip(1).Select(c => c + new Vector2(c.X < 32 ? -6 : 6, rng.Next(-2,3))).ToArray();
        var guards = centers.SelectMany(c => new[] { c + new Vector2(-3,-3), c + new Vector2(3,3) }).ToArray();
        return new(ladder, centers, exits, guards);
    }

    private sealed record CachedPlan(string? Seed, string? Route, Layout Layout);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameLocation, CachedPlan> Plans = new();
    private static Layout LayoutOf(GameLocation cave)
    {
        cave.modData.TryGetValue(RoomMap, out string seed);
        cave.modData.TryGetValue(Theme, out string route);
        if (Plans.TryGetValue(cave, out var cached) && cached.Seed == seed && cached.Route == route)
            return cached.Layout;
        var layout = Plan(int.TryParse(seed, out int i) ? i : 0, Enum.TryParse(route, out Mineral m) ? m : Mineral.Metallic);
        Plans.AddOrUpdate(cave, new(seed, route, layout));
        return layout;
    }

    private static bool InFaults(GameLocation? location) =>
        location?.Name is string name && (name == Id || name.StartsWith(Branch, StringComparison.Ordinal));
    // Shared breakpoints for combat, rockfall and hand-mined core bonuses.
    private static int DangerTier(GameLocation cave) => Depth(cave) switch { >= 7 => 3, >= 3 => 2, >= 2 => 1, _ => 0 };
    private static int Depth(GameLocation cave) => cave.Name == Id ? 1 : cave.Name.Length - Branch.Length + 1;
    private static string Child(GameLocation cave, int side) =>
        (cave.Name == Id ? Branch : cave.Name) + (side == 0 ? "L" : "R");
    private static Mineral Destination(GameLocation cave, int side) => (Mineral)int.Parse(cave.modData[Key + "Exit" + side]);

    // Keep normal mine debris independent of the deposit puzzle. Requiring a free
    // ring of eight tiles gives every blocked path a walkable detour.
    private static void Scatter(GameLocation cave, Layout layout, Mineral route, Random rng)
    {
        var reserved = layout.Guards.Concat(layout.Exits).Concat(cave.characters.Select(m => m.Tile))
            .Append(layout.Ladder).Append(Crate).ToArray();
        var back = cave.Map.GetLayer("Back");
        var choices = new List<Vector2>();
        for (int y = 2; y < back.LayerHeight - 2; y++)
        for (int x = 2; x < back.LayerWidth - 2; x++)
        {
            var tile = new Vector2(x,y);
            if (!cave.isTilePassable(tile) || reserved.Any(t => Vector2.DistanceSquared(t,tile) <= 9)
                || layout.Centers.Any(t => Vector2.DistanceSquared(t + new Vector2(.5f),tile) < 25)) continue;
            choices.Add(tile);
        }
        string[] ores = route switch
        {
            Mineral.Crystalline => new[] { "2","4","8","10","12","290" },
            Mineral.Volcanic => new[] { "VolcanoCoalNode0","843","VolcanoGoldNode" },
            Mineral.Ancient => new[] { "75","76","77","764" },
            _ => new[] { "751","290","290","764" }
        };
        // Native mine rubble, frost stones, volcanic basalt and Skull Cavern stone.
        string[] rubble = route switch
        {
            Mineral.Crystalline => new[] { "48", "50", "52", "54" },
            Mineral.Volcanic => new[] { "845", "846", "847" },
            Mineral.Ancient => new[] { "32", "38", "40", "42" },
            _ => new[] { "668", "670", "34", "36" }
        };
        int veinCount = 3 + Math.Min(2, DangerTier(cave)), veinsPlaced = 0;
        int placed = 0, target = Math.Clamp(choices.Count / 12, 64, 105);
        foreach (var tile in choices.OrderBy(_ => rng.Next()))
        {
            bool clear = true;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var t = tile + new Vector2(dx,dy);
                if (!cave.isTilePassable(t) || cave.objects.ContainsKey(t)) clear = false;
            }
            if (!clear) continue;
            StardewValley.Object obj;
            if (placed < 4)
            {
                string id = route switch { Mineral.Volcanic => "174", Mineral.Ancient => "124",
                    Mineral.Crystalline => "120", _ => "118" };
                obj = id == "174" ? new StardewValley.Objects.BreakableContainer(tile,id,4,14,"clank","boulderBreak")
                    : new StardewValley.Objects.BreakableContainer(tile,id);
                obj.showNextIndex.Value = placed % 2 == 0;
            }
            // Replace scattered rubble only. Keep ore, crates and puzzle rings intact.
            else if (veinsPlaced < veinCount && placed is 5 or 17 or 31 or 44 or 58)
                obj = MakeVein(route, veinsPlaced++, rng);
            else if (route == Mineral.Metallic && placed % 9 == 0)
                obj = new StardewValley.Object(rng.Next(2) == 0 ? "294" : "295", 1);
            else
            {
                bool ore = placed % 7 == 0 && placed % 9 != 0;
                string id = ore ? ores[rng.Next(ores.Length)] : rubble[rng.Next(rubble.Length)];
                obj = new StardewValley.Object(id,1) { MinutesUntilReady = !ore ? 2 :
                    id is "764" or "VolcanoGoldNode" ? 8 : 5, Flipped = rng.Next(2) == 0 };
            }
            obj.modData[Loose] = "1";
            cave.objects.Add(tile, obj);
            if (++placed == target) break;
        }
    }

    private static void Populate(GameLocation cave, int index, Mineral first)
    {
        cave.modData[Theme] = first.ToString();
        cave.modData[RoomMap] = index.ToString();
        var layout = LayoutOf(cave);
        var rng = new Random(index ^ 0x411c);
        Illuminate(cave, layout.Ladder, false);
        int depth = Depth(cave);
        int left = depth == 1 ? (int)Mineral.Ancient : rng.Next(4);
        cave.modData[Key + "Exit0"] = left.ToString();
        cave.modData[Key + "Exit1"] = ((left + rng.Next(1, 4)) % 4).ToString();
        RollChamber(cave, rng);
        foreach (var center in layout.Centers)
        {
            SpawnDeposit(cave, center, first, rng);
            Illuminate(cave, center, true);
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
        Scatter(cave, layout, first, rng);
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
        int index = FloorSeed(name);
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
        Game1.currentLocation == cave && InFaults(cave) && SharedEntranceOpen && Game1.player.health > 0 && !Game1.killScreen
        && !cave.modData.ContainsKey(Closed) && Stability(cave) > 0;

    private static void Travel(GameLocation from, int side)
    {
        if (!CanDepart(from) || !AtPassage(Game1.player, from, side)) return;
        if (side >= 0 && !from.modData.ContainsKey(Unlocked))
        {
            Game1.showGlobalMessage("Mine the glowing center of any deposit to unlock both ladders.");
            return;
        }
        if (Context.IsMainPlayer) WarpRoom(Resolve(from, side));
        else
        {
            var journey = PendingTravel.Value;
            // A fresh action at a different passage supersedes the old one,
            // even if the next periodic update has not canceled it yet.
            if (journey.Request is { } active && active.Side == side && CurrentJourney(active)) return;
            RequestDeparture(journey, from.Name, Game1.Date.TotalDays, side);
        }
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

    private static void RequestDeparture(Journey journey, string room, int day, int side)
    {
        journey.Request = new(Guid.NewGuid().ToString("N"), room, day, side);
        journey.Reply = null;
        journey.Age = 0;
        journey.DeferredForUi = false;
        SendDeparture(journey.Request);
    }

    private static void SendDeparture(TravelRequest request) =>
        travelHelper.Multiplayer.SendMessage(request, Visit, new[] { ModId }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });

    private static bool AtPassage(Farmer farmer, GameLocation from, int side)
    {
        if (side is < -1 or > 1) return false;
        var layout = LayoutOf(from);
        var tile = side < 0 ? layout.Ladder : layout.Exits[side];
        return Utility.tileWithinRadiusOfPlayer((int)tile.X, (int)tile.Y, 1, farmer);
    }

    private static bool CurrentJourney(TravelRequest request) =>
        Game1.Date.TotalDays == request.Day && Game1.currentLocation?.Name == request.Room
        && CanDepart(Game1.currentLocation) && AtPassage(Game1.player, Game1.currentLocation, request.Side);

    // A farmhand may not yet have a newly generated branch in its location
    // lookup; do not mistake that for collapse or wait indefinitely for it.
    // Only a known current-day target can invalidate an accepted reply.
    private static bool KnownTargetClosed(GameLocation? target, int day) =>
        target != null && target.modData.TryGetValue(Key + "Day", out var savedDay)
        && int.TryParse(savedDay, out int targetDay) && targetDay == day
        && (target.modData.ContainsKey(Closed) || Stability(target) == 0);

    private static void CompleteTravel()
    {
        if (!Context.IsWorldReady) return;
        var journey = PendingTravel.Value;
        if (journey.Request is not { } request) return;
        if (!CurrentJourney(request))
        {
            PendingTravel.Value = new();
            return;
        }
        if (!Context.IsPlayerFree) journey.DeferredForUi = true;
        if (journey.Reply is not { } reply)
        {
            if (++journey.Age > 600)
            {
                PendingTravel.Value = new();
                Game1.showRedMessage("The passage did not respond. Try again.");
            }
            // SMAPI messages can reach the host before the farmer's position
            // updates. Retry the same correlated request while still at the
            // passage; host proximity/room/day checks are never relaxed.
            else if (journey.Age % 30 == 0) SendDeparture(request);
            return;
        }
        // The response timeout ends when the matching reply arrives. Retain
        // it through arbitrarily long menus, then request a fresh host decision
        // if UI delayed departure. The client may not have a branch snapshot
        // and cannot infer whether it collapsed while a menu was open.
        if (!Context.IsPlayerFree) return;
        if (reply.Target == "" || KnownTargetClosed(Game1.getLocationFromName(reply.Target), request.Day))
        {
            PendingTravel.Value = new();
            Game1.showGlobalMessage("The passage is blocked until tomorrow.");
            return;
        }
        if (journey.DeferredForUi)
        {
            RequestDeparture(journey, request.Room, request.Day, request.Side);
            return;
        }
        PendingTravel.Value = new();
        WarpTo(reply.Target, EntryLadder);
    }

    private void ReceiveTravel(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != ModId || !Context.IsWorldReady) return;
        if (Context.IsMainPlayer && e.Type == Visit)
        {
            var request = e.ReadAs<TravelRequest>();
            var farmer = Game1.GetPlayer(e.FromPlayerID, onlyOnline: true);
            if (request == null || farmer?.currentLocation is not { } from || !InFaults(from)
                || request.Room != from.Name || request.Day != Game1.Date.TotalDays
                || !SharedEntranceOpen || farmer.health <= 0
                || !AtPassage(farmer, from, request.Side)) return;
            var target = Resolve(from, request.Side);
            string name = target == null || target.modData.ContainsKey(Closed) || Stability(target) == 0
                ? "" : target.Name;
            helper.Multiplayer.SendMessage(new TravelReply(request, name), Ready, new[] { ModId }, new[] { e.FromPlayerID });
        }
        else if (e.Type == Ready && e.FromPlayerID == Game1.MasterPlayer.UniqueMultiplayerID)
        {
            AcceptTravelReply(e.ReadAs<TravelReply>());
        }
    }

    private static bool AcceptTravelReply(TravelReply? reply)
    {
        var journey = PendingTravel.Value;
        if (reply == null || journey.Request == null || reply.Request != journey.Request || journey.Reply != null) return false;
        journey.Reply = reply;
        if (!Context.IsPlayerFree) journey.DeferredForUi = true;
        return true;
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
