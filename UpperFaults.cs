using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Locations;
using StardewValley.Monsters;
using Rock = StardewValley.Object;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string Id = "NsTut.FaultLines_UpperFaults";
    private const string Key = "NsTut.FaultLines/Upper/";
    private const string Node = Key + "Node";
    private const string Opened = Key + "Opened"; // Personal legacy tuning proof.
    private const string FarmOpened = Key + "FarmOpened"; // Host-owned permanent world unlock.
    private const string Closed = Key + "Closed";
    private static readonly Vector2 Fissure = new(13, 5);
    private readonly IModHelper helper;
    private static IValleySkills skills = null!;
    private static readonly PerScreen<Hazard> hazard = new(() => new());

    internal UpperFaults(IModHelper helper, IValleySkills api)
    {
        this.helper = helper;
        skills = api;
    }

    internal void Register(Harmony harmony)
    {
        helper.Events.Content.AssetRequested += LoadChamberMap;
        helper.Events.Content.AssetRequested += LoadVeins;
        RegisterReinforcements();
        RegisterSatchel(harmony);
        helper.Events.Input.ButtonPressed += OpenSatchel;
        RegisterLessons();
        RegisterNotes();
        helper.Events.Content.AssetRequested += (_, e) =>
        {
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Locations"))
                e.Edit(asset => asset.AsDictionary<string, LocationData>().Data[Id] = new LocationData
                {
                    DisplayName = "Upper Faults",
                    CreateOnLoad = new CreateLocationData { MapPath = MapAsset(0, Mineral.Metallic) }
                });
        };
        helper.GameContent.InvalidateCache("Data/Locations");
        helper.Events.GameLoop.DayStarted += (_, _) => { CleanupBranches(); Prepare(); };
        helper.Events.GameLoop.SaveLoaded += (_, _) => { RefreshSharedEntrance(); Prepare(); };
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (Context.IsWorldReady) RefreshSharedEntrance();
        };
        helper.Events.GameLoop.DayEnding += (_, _) =>
        {
            CleanupBranches();
            if (Context.IsMainPlayer && Game1.getLocationFromName(Id) is { } cave)
            {
                ClearExpedition(cave);
                cave.mapPath.Value = MapAsset(0, Mineral.Metallic);
            }
        };
        helper.Events.Player.Warped += (_, e) =>
        {
            if (!e.IsLocalPlayer) return;
            askedThisVisit.Value = false;
            hazard.Value = new Hazard();
            if (InFaults(e.NewLocation))
            {
                if (!SharedEntranceOpen || e.NewLocation.modData.ContainsKey(Closed) || Stability(e.NewLocation) == 0) { Leave(); return; }
                hazard.Value.Last = Stability(e.NewLocation);
                OnVisit(e.NewLocation);
            }
        };
        helper.Events.Input.ButtonPressed += Act;
        helper.Events.Display.RenderedHud += DrawHud;
        helper.Events.GameLoop.UpdateTicked += Tick;
        RegisterTravel();
        helper.Events.Display.RenderingStep += DrawDeposits;
        RegisterTurns();
        RegisterDeposits(harmony);
        harmony.Patch(AccessTools.Method(typeof(Rock), nameof(Rock.canBePlacedHere)),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(AllowPlacement)));
    }

    private static bool Eligible => skills.GetLevel("Mining") >= 11;
    // The physical entrance belongs to the farm. A farmer's prior tuning
    // proof upgrades old saves, including farmers who are not currently online.
    // The local proof also permits immediate entry after tuning, before host sync.
    private static bool SharedEntranceOpen =>
        Game1.MasterPlayer.modData.ContainsKey(FarmOpened) || Game1.player.modData.ContainsKey(Opened)
        || (Context.IsMainPlayer && Game1.getAllFarmers().Any(f => f.modData.ContainsKey(Opened)));

    private static void RefreshSharedEntrance()
    {
        if (Context.IsMainPlayer && !Game1.MasterPlayer.modData.ContainsKey(FarmOpened)
            && Game1.getAllFarmers().Any(f => f.modData.ContainsKey(Opened)))
            Game1.MasterPlayer.modData[FarmOpened] = "1";
    }

    private static bool Entrance(GameLocation location) =>
        location is MineShaft { mineLevel: 120 } && (Eligible || SharedEntranceOpen);
    private static bool Near(Vector2 tile) => Utility.tileWithinRadiusOfPlayer((int)tile.X, (int)tile.Y, 1, Game1.player);

    private static void StrikeWall(GameLocation location, int x, int y, Farmer who)
    {
        if (who != Game1.player || new Vector2(x / 64, y / 64) != Fissure || !Entrance(location)
            || !Near(Fissure) || SharedEntranceOpen) return;
        Game1.showGlobalMessage("The stone rings but won't break. Inspect it up close.");
    }

    private static void Leave() => Game1.enterMine(120);

    private static bool EntryAvailable(GameLocation? cave) =>
        cave != null && !cave.modData.ContainsKey(Closed) && Stability(cave) > 0;

    private static void Enter()
    {
        if (!Entrance(Game1.currentLocation) || !Near(Fissure)) return;
        if (!SharedEntranceOpen)
        {
            if (Eligible) InspectSeal();
        }
        else if (!EntryAvailable(Game1.getLocationFromName(Id)))
            Game1.showGlobalMessage("The passage is blocked until tomorrow.");
        else Game1.warpFarmer(Id, (int)EntryLadder.X, (int)EntryLadder.Y + 1, 2);
    }

    private void Act(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || helper.Input.IsSuppressed(e.Button)) return;
        var location = Game1.currentLocation;
        var tile = e.Cursor.GrabTile;
        if (!Near(tile)) return;
        if (Entrance(location) && tile == Fissure)
        {
            helper.Input.Suppress(e.Button);
            Enter();
        }
        else if (InFaults(location))
        {
            if (!CanDepart(location)) return;
            var layout = LayoutOf(location);
            int side = Array.IndexOf(layout.Exits, tile);
            if (tile == layout.Ladder)
            {
                helper.Input.Suppress(e.Button);
                ReturnMenu(location);
            }
            else if (side >= 0)
            {
                helper.Input.Suppress(e.Button);
                Travel(location, side);
            }
            else if (tile == Crate && HasCrate(location))
            {
                helper.Input.Suppress(e.Button);
                TakeSupplies(location);
            }
            else if (Mark(location, "Twin", tile))
            {
                helper.Input.Suppress(e.Button);
                InteractWithDeposit(location, tile, true);
            }
            else if (IsNode(location, tile, out _))
            {
                helper.Input.Suppress(e.Button);
                InteractWithDeposit(location, tile, false);
            }
        }
    }

    private static void ClearExpedition(GameLocation cave)
    {
        foreach (var pair in cave.objects.Pairs.Where(p => p.Value.modData.ContainsKey(Node) || p.Value.modData.ContainsKey(Loose)).ToArray())
            cave.objects.Remove(pair.Key);
        foreach (var monster in cave.characters.OfType<Monster>().Where(m => m.modData.ContainsKey(Node)).ToArray())
            cave.characters.Remove(monster);
        foreach (string light in cave.sharedLights.Keys.Where(k => k.StartsWith(Key, StringComparison.Ordinal)).ToArray())
            cave.removeLightSource(light);
        foreach (string key in cave.modData.Keys.Where(k => k.StartsWith(Key, StringComparison.Ordinal)).ToArray())
            cave.modData.Remove(key);
    }

    private static void Prepare()
    {
        if (!Context.IsMainPlayer || Game1.getLocationFromName(Id) is not { } cave) return;
        string day = Game1.Date.TotalDays.ToString();
        if (cave.modData.TryGetValue(Key + "Day", out string old) && old == day) return;
        int seed = FloorSeed(Id) * (Game1.MasterPlayer.modData.ContainsKey(Visited) ? 1 : -1);
        string root = MapAsset(seed, Mineral.Metallic);
        if (cave.mapPath.Value != root)
        {
            cave.mapPath.Value = root;
            cave.reloadMap();
        }
        ClearExpedition(cave);
        Populate(cave, seed, Mineral.Metallic);
    }

    private static bool IsNode(GameLocation cave, Vector2 tile, out string kind)
    {
        kind = "";
        return InFaults(cave) && cave.objects.TryGetValue(tile, out var rock)
            && rock.modData.TryGetValue(Node, out kind);
    }

    private static string At(string effect, Vector2 tile) => $"{Key}{effect}/{(int)tile.X}/{(int)tile.Y}";

    // Separate synchronized keys prevent simultaneous strikes on different tiles from losing damage.
    private static int Stability(GameLocation cave)
    {
        int value = 100;
        foreach (var pair in cave.modData.Pairs)
            if (pair.Key.StartsWith(Key + "Change/", StringComparison.Ordinal) && int.TryParse(pair.Value, out int change))
                value += change;
        return Math.Max(0, value);
    }
}
