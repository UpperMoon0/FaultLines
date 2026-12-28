using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewValley.Tools;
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
    private static readonly Vector2 Ladder = new(12, 8);
    private static readonly Vector2[] Centers = { new(9, 19), new(32, 11), new(31, 29) };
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
        helper.Events.GameLoop.DayStarted += (_, _) => Prepare();
        helper.Events.GameLoop.SaveLoaded += (_, _) => Prepare();
        helper.Events.GameLoop.DayEnding += (_, _) =>
        {
            if (Context.IsMainPlayer && Game1.getLocationFromName(Id) is { } cave)
                ClearExpedition(cave);
        };
        helper.Events.Player.Warped += (_, e) =>
        {
            if (!e.IsLocalPlayer) return;
            hazard.Value = new Hazard();
            if (e.NewLocation.Name == Id)
            {
                if (!Eligible || e.NewLocation.modData.ContainsKey(Closed)) { Leave(); return; }
                hazard.Value.Last = Stability(e.NewLocation);
                Game1.showGlobalMessage("Upper Faults  •  Return by ladder. Blasts shatter gems!");
            }
        };
        helper.Events.Input.ButtonPressed += Act;
        helper.Events.Display.RenderedWorld += DrawWorld;
        helper.Events.Display.RenderedHud += DrawHud;
        helper.Events.GameLoop.UpdateTicked += Tick;
        harmony.Patch(AccessTools.Method(typeof(Pickaxe), nameof(Pickaxe.DoFunction)),
            postfix: new HarmonyMethod(typeof(UpperFaults), nameof(StrikeWall)));
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.destroyObject),
            new[] { typeof(Vector2), typeof(Farmer) }),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(Blast)));
        harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.OnStoneDestroyed)),
            prefix: new HarmonyMethod(typeof(UpperFaults), nameof(Mine)));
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
        else if (location.Name == Id && (tile == Ladder || tile == new Vector2(7, 8)))
        {
            helper.Input.Suppress(e.Button);
            Leave();
        }
        else if (location.Name == Id && Centers.Contains(tile) && IsNode(location, tile, out _))
        {
            helper.Input.Suppress(e.Button);
            Game1.showGlobalMessage(Brace(location, tile, Game1.player));
        }
    }

    private static void ClearExpedition(GameLocation cave)
    {
        foreach (var pair in cave.objects.Pairs.Where(p => p.Value.modData.ContainsKey(Node)).ToArray())
            cave.objects.Remove(pair.Key);
        foreach (var monster in cave.characters.OfType<Monster>().Where(m => m.modData.ContainsKey(Node)).ToArray())
            cave.characters.Remove(monster);
        foreach (string key in cave.modData.Keys.Where(k => k.StartsWith(Key, StringComparison.Ordinal)).ToArray())
            cave.modData.Remove(key);
    }

    private static void Prepare()
    {
        if (!Context.IsMainPlayer || Game1.getLocationFromName(Id) is not { } cave) return;
        string day = Game1.Date.TotalDays.ToString();
        if (cave.modData.TryGetValue(Key + "Day", out string old) && old == day) return;
        ClearExpedition(cave);
        var random = Utility.CreateDaySaveRandom(17423);
        foreach (var center in Centers)
        {
            // Native stone IDs preserve tool strength, XP, professions and Mastery.
            string[] shell = { "290", "764", "764", "765", "668", "670",
                random.Next(2) == 0 ? "4" : "12", random.Next(3) == 0 ? "2" : "6" };
            int index = 0;
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var tile = center + new Vector2(x, y);
                if (tile != center)
                {
                    int j = random.Next(index, shell.Length);
                    (shell[j], shell[index]) = (shell[index], shell[j]);
                }
                string id = tile == center ? "765" : shell[index++];
                if (cave.objects.ContainsKey(tile)) continue;
                var rock = new Rock(id, 1)
                {
                    MinutesUntilReady = id switch { "765" => 16, "764" => 8, _ => 5 }
                };
                rock.modData[Node] = tile == center ? "core" : id is "4" or "12" or "2" or "6" ? "gem" : "ore";
                cave.objects.Add(tile, rock);
            }
        }
        foreach (var tile in new Vector2[] { new(6, 15), new(14, 22), new(29, 13), new(34, 10), new(27, 27), new(34, 31) })
        {
            var slime = new GreenSlime(tile * 64, 180);
            slime.modData[Node] = "1";
            cave.characters.Add(slime);
        }
        foreach (var tile in new Vector2[] { new(32, 8), new(32, 31) })
        {
            var bat = new Bat(tile * 64, 999);
            bat.modData[Node] = "1";
            cave.characters.Add(bat);
        }
        cave.modData[Key + "Day"] = day;
    }

    private static bool IsNode(GameLocation cave, Vector2 tile, out string kind)
    {
        kind = "";
        return cave.Name == Id && cave.objects.TryGetValue(tile, out var rock)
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
        if (!Near(tile) || !Centers.Contains(tile) || !IsNode(cave, tile, out _) || !Eligible || Stability(cave) == 0)
            return "This core can't be braced.";
        string key = At("Change/Brace", tile);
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

    // Explosions call destroyObject before OnStoneDestroyed. Keep normal ore drops.
    private static bool Blast(GameLocation __instance, Vector2 tileLocation)
    {
        if (!IsNode(__instance, tileLocation, out string kind)) return true;
        __instance.modData[At("Change/Hit", tileLocation)] = kind == "core" ? "-30" : "-12";
        if (kind != "gem") return true;
        __instance.objects.Remove(tileLocation);
        return false;
    }

    private static void Mine(GameLocation __instance, int x, int y)
    {
        if (__instance.Name != Id) return;
        Vector2 tile = new(x, y);
        if (!IsNode(__instance, tile, out string kind)) return;
        string key = At("Change/Hit", tile);
        if (!__instance.modData.ContainsKey(key))
            __instance.modData[key] = kind == "core" ? "-18" : "-5";
    }
}
