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
    private const string Opened = Key + "Opened";
    private const string Closed = Key + "Closed";
    private static readonly Vector2 Fissure = new(13, 5);
    private readonly IModHelper helper;
    private static IValleySkills skills = null!;
    private readonly PerScreen<Hazard> hazard = new(() => new());

    internal UpperFaults(IModHelper helper, IValleySkills api)
    {
        this.helper = helper;
        skills = api;
    }

    internal void Register(Harmony harmony)
    {
        helper.Events.Content.AssetRequested += (_, e) =>
        {
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Locations"))
                e.Edit(asset => asset.AsDictionary<string, LocationData>().Data[Id] = new LocationData
                {
                    DisplayName = "Upper Faults",
                    CreateOnLoad = new CreateLocationData { MapPath = "Maps/Mines/15" }
                });
        };
        helper.GameContent.InvalidateCache("Data/Locations");
        helper.Events.GameLoop.DayStarted += (_, _) => { CleanupBranches(); Prepare(); };
        helper.Events.GameLoop.SaveLoaded += (_, _) => Prepare();
        helper.Events.GameLoop.DayEnding += (_, _) =>
        {
            CleanupBranches();
            if (Context.IsMainPlayer && Game1.getLocationFromName(Id) is { } cave)
                ClearExpedition(cave);
        };
        helper.Events.Player.Warped += (_, e) =>
        {
            if (!e.IsLocalPlayer) return;
            hazard.Value = new Hazard();
            if (InFaults(e.NewLocation))
            {
                if (!Eligible || e.NewLocation.modData.ContainsKey(Closed)) { Leave(); return; }
                hazard.Value.Last = Stability(e.NewLocation);
                Game1.showGlobalMessage($"Faults {Depth(e.NewLocation)} - Break a core to open two passages. Blasts shatter gems!");
            }
        };
        helper.Events.Input.ButtonPressed += Act;
        helper.Events.Display.RenderedWorld += DrawWorld;
        helper.Events.Display.RenderedHud += DrawHud;
        helper.Events.GameLoop.UpdateTicked += Tick;
        helper.Events.Multiplayer.ModMessageReceived += ReceiveTravel;
        helper.Events.Display.RenderingStep += DrawDeposits;
        RegisterDeposits(harmony);
        harmony.Patch(AccessTools.Method(typeof(Rock), nameof(Rock.canBePlacedHere)),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(AllowPlacement)));
    }

    private static bool Eligible => skills.GetLevel("Mining") >= 11;
    private static bool Entrance(GameLocation location) => location is MineShaft { mineLevel: 120 } && Eligible;
    private static bool Near(Vector2 tile) => Utility.tileWithinRadiusOfPlayer((int)tile.X, (int)tile.Y, 1, Game1.player);

    private static void StrikeWall(GameLocation location, int x, int y, Farmer who)
    {
        if (who != Game1.player || new Vector2(x / 64, y / 64) != Fissure || !Entrance(location)
            || !Near(Fissure) || who.modData.ContainsKey(Opened)) return;
        who.modData[Opened] = "1";
        location.playSound("boulderBreak");
        Game1.createRadialDebris(location, 14, 13, 5, 8, false);
        Game1.showGlobalMessage("A passage opens! Interact with the crack to enter.");
    }

    private static void Leave() => Game1.enterMine(120);

    private static void Enter()
    {
        if (!Entrance(Game1.currentLocation) || !Near(Fissure)) return;
        if (!Game1.player.modData.ContainsKey(Opened))
            Game1.showGlobalMessage("The wall is cracked. Try your pickaxe.");
        else if (Game1.getLocationFromName(Id) is not { } cave || cave.modData.ContainsKey(Closed))
            Game1.showGlobalMessage("The passage is blocked until tomorrow.");
        else Game1.warpFarmer(Id, 12, 9, 2);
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
            var layout = LayoutOf(location);
            int side = Array.IndexOf(layout.Exits, tile);
            if (tile == layout.Ladder || (layout.Map == 15 && tile == new Vector2(7, 8))
                || (layout.Map == 5 && tile == new Vector2(10, 5)))
            {
                helper.Input.Suppress(e.Button);
                ReturnMenu(location);
            }
            else if (side >= 0)
            {
                helper.Input.Suppress(e.Button);
                Travel(location, side);
            }
            else if (CoreAt(location, tile, out _))
            {
                helper.Input.Suppress(e.Button);
                Game1.showGlobalMessage(Brace(location, tile, Game1.player));
            }
        }
    }

    private static void ClearExpedition(GameLocation cave)
    {
        foreach (var pair in cave.objects.Pairs.Where(p => p.Value.modData.ContainsKey(Node)).ToArray())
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
        ClearExpedition(cave);
        Populate(cave, 0, Mineral.Metallic);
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

    private static string Brace(GameLocation cave, Vector2 tile, Farmer who)
    {
        if (!Near(tile) || !CoreAt(cave, tile, out var origin) || !Eligible || Stability(cave) == 0)
            return "This core can't be braced.";
        string key = At("Change/Brace", origin);
        if (cave.modData.ContainsKey(key)) return "Already braced.";
        bool crystal = skills.GetLevel("Mining") >= 12;
        string? id = who.ActiveObject?.QualifiedItemId;
        if ((id != "(O)335" && !(crystal && id == "(O)68")) || who.Items.CountId("(O)766") < 5)
            return crystal ? "Hold an Iron Bar (+30) or Topaz (+40). Requires 5 Slime."
                : "Hold an Iron Bar and bring 5 Slime to brace this core (+30).";
        who.Items.ReduceId("(O)766", 5);
        who.reduceActiveItemByOne();
        cave.modData[key] = id == "(O)68" ? "40" : "30";
        cave.playSound("hammer");
        return $"Core braced. Stability: {Stability(cave)}";
    }
}
