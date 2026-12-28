using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using System.Reflection;

namespace FaultLinesChecks;

internal sealed class UpperFaultsChecks
{
    private int step;
    private uint next;

    internal void Tick(IModHelper helper, uint ticks)
    {
        if (step < 0 || !Context.IsWorldReady || ticks < Math.Max(260u, next) || Game1.fadeToBlack || Game1.locationRequest != null) return;
        string path = Path.Combine(helper.DirectoryPath, "result.txt");
        try
        {
            var f = Game1.player;
            const string id = "NsTut.FaultLines_UpperFaults";
            var cave = Game1.getLocationFromName(id) ?? throw new Exception("Missing location");
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("FaultLines.UpperFaults")).First(t => t != null)!;
            object? Call(string method, params object[] args) => type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, args);
            void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
            int Stability() => (int)Call("Stability", cave)!;
            var core = new Vector2(9, 19);
            string Brace() => (string)Call("Brace", cave, core, f)!;
            var pick = new StardewValley.Tools.Pickaxe { UpgradeLevel = 4 };
            void Hit(Vector2 tile) => pick.DoFunction(Game1.currentLocation, (int)tile.X * 64 + 32, (int)tile.Y * 64 + 32, 1, f);
            if (step == 0) File.WriteAllText(path, "Starting\n");
            File.AppendAllText(path, $"{step} {Game1.currentLocation.Name} {f.Tile} {cave.objects.Count()} {cave.characters.Count} {Stability()}\n");
            next = ticks + 45;
            switch (step++)
            {
                case 0:
                    Check(cave.objects.Count() == 27 && cave.characters.Count == 8, "population");
                    var seen = new HashSet<Vector2>();
                    var queue = new Queue<Vector2>();
                    queue.Enqueue(new Vector2(12, 9));
                    while (queue.TryDequeue(out var t))
                    {
                        if (!cave.isTileOnMap(t) || !cave.isTilePassable(t) || cave.objects.ContainsKey(t) || !seen.Add(t)) continue;
                        foreach (var d in new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY }) queue.Enqueue(t + d);
                    }
                    Check(seen.Contains(new Vector2(9, 17)) && seen.Contains(new Vector2(32, 9)) && seen.Contains(new Vector2(31, 27)), "routes");
                    Check(cave.objects.Pairs.All(p => p.Value.IsBreakableStone()), "native stones");
                    Game1.enterMine(120);
                    return;
                case 1:
                    f.Position = new Vector2(13, 6) * 64;
                    Check(Game1.currentLocation.isTilePassable(f.Tile), "wall approach");
                    f.experiencePoints[3] = 19999;
                    var wall = new Vector2(13, 5);
                    Hit(wall);
                    Check(!f.modData.ContainsKey("NsTut.FaultLines/Upper/Opened"), "early entry");
                    f.experiencePoints[3] = 20000;
                    Hit(wall);
                    Check(f.modData.ContainsKey("NsTut.FaultLines/Upper/Opened"), "entry");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    return;
                case 2:
                    Check(Game1.currentLocation == cave && f.Tile == new Vector2(12, 9), "warp");
                    f.Position = new Vector2(9, 17) * 64;
                    var edge = new Vector2(9, 18);
                    for (int i = 0; i < 4 && cave.objects.ContainsKey(edge); i++) Hit(edge);
                    Check(Stability() == 95 && !cave.objects.ContainsKey(edge), "pick");
                    f.Position = edge * 64;
                    f.CurrentToolIndex = 0;
                    f.Items[0] = ItemRegistry.Create("(O)335", 2);
                    f.Items[1] = ItemRegistry.Create("(O)766", 4);
                    Brace();
                    Check(Stability() == 95 && f.Items[0].Stack == 2, "incomplete payment");
                    f.Items[1].Stack = 10;
                    string s = Brace();
                    Brace();
                    Check(Stability() == 125 && f.Items[0].Stack == 1 && f.Items[1].Stack == 5, "iron " + s);
                    Call("Leave");
                    return;
                case 3:
                    Check(Game1.currentLocation is StardewValley.Locations.MineShaft { mineLevel: 120 }, "exit");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    return;
                case 4:
                    Check(Stability() == 125 && cave.objects.Count() == 26, "re-entry");
                    f.Position = new Vector2(32, 9) * 64;
                    var edge2 = new Vector2(32, 10);
                    for (int i = 0; i < 4 && cave.objects.ContainsKey(edge2); i++) Hit(edge2);
                    f.Position = edge2 * 64;
                    f.Items[0] = ItemRegistry.Create("(O)68");
                    var other = new Vector2(32, 11);
                    Call("Brace", cave, other, f);
                    Check(Stability() == 120, "early topaz");
                    f.experiencePoints[3] = 25500;
                    Call("Brace", cave, other, f);
                    Check(Stability() == 160 && f.Items[0] == null && f.Items[1] == null, "topaz");
                    f.Position = new Vector2(23, 18) * 64;
                    f.health = f.maxHealth;
                    cave.explode(other, 3, f, false);
                    Check(Stability() == 46, "blast " + Stability());
                    next = ticks + 125;
                    return;
                case 5:
                    Check(f.health < f.maxHealth, "falling rock damage");
                    cave.explode(core, 3, f, false);
                    next = ticks + 150;
                    return;
                case 6:
                    Check(cave.objects.Count() == 0 && Stability() == 0 && Game1.currentLocation is StardewValley.Locations.MineShaft { mineLevel: 120 }, "collapse");
                    Call("Prepare");
                    Check(cave.objects.Count() == 0, "same day respawn");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    Check(Game1.locationRequest == null, "sealed passage");
                    Call("ClearExpedition", cave);
                    Call("Prepare");
                    Check(cave.objects.Count() == 27 && Stability() == 100, "refresh");
                    File.AppendAllText(path, "PASS");
                    break;
            }
        }
        catch (Exception ex) { File.AppendAllText(path, ex.ToString()); }
        step = -1;
        Game1.game1.Exit();
    }
}
