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
                    Check(cave.objects.Count() == 36 && cave.characters.Count == 8, "population");
                    void Validate(GameLocation room)
                    {
                        const string prefix = "NsTut.FaultLines/Upper/";
                        var layout = Call("LayoutOf", room)!;
                        Vector2[] Points(string key) => (Vector2[])layout.GetType().GetProperty(key)!.GetValue(layout)!;
                        var ladder = (Vector2)layout.GetType().GetProperty("Ladder")!.GetValue(layout)!;
                        var map = room.mapPath.Value;
                        Check(room.Map.GetLayer("Buildings").Tiles[(int)ladder.X, (int)ladder.Y].TileIndex == 115, "ladder " + map);
                        var seen = new HashSet<Vector2>();
                        var queue = new Queue<Vector2>();
                        queue.Enqueue(ladder + Vector2.UnitY);
                        while (queue.TryDequeue(out var t))
                        {
                            if (!room.isTileOnMap(t) || !room.isTilePassable(t) || room.objects.ContainsKey(t) || !seen.Add(t)) continue;
                            foreach (var d in new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY }) queue.Enqueue(t + d);
                        }
                        Check(Points("Exits").All(seen.Contains), "routes " + map);
                        Check(room.objects.Count() == 36 && room.objects.Pairs.All(p => p.Value.IsBreakableStone() && room.isTilePassable(p.Key)), "stones " + map);
                        foreach (var node in room.objects.Pairs)
                            Check(room.Map.GetLayer("Front").Tiles[(int)node.Key.X, (int)node.Key.Y] == null, "obscured " + map + " " + node.Key);
                        Check(room.characters.All(m => seen.Contains(m.Tile)), "guards " + map);
                        foreach (var center in Points("Centers"))
                        {
                            var shell = room.objects.Pairs.Where(p => Vector2.DistanceSquared(p.Key, center + new Vector2(.5f)) < 3 && p.Value.modData[prefix + "Node"] != "core").ToArray();
                            Check(shell.Length == 8 && shell.Any(p => seen.Any(t => Vector2.DistanceSquared(t, p.Key) == 1)), "access " + map);
                            var ids = shell.Select(p => p.Value.ItemId).ToHashSet();
                            string[] required = room.modData[prefix + "Type/" + (int)center.X + "/" + (int)center.Y] switch
                            {
                                "0" => new[] { "290", "764", "765" },
                                "1" => new[] { "12", "4", "2" },
                                "2" => new[] { "VolcanoCoalNode0", "843", "VolcanoGoldNode" },
                                _ => new[] { "765", "75", "76", "77" }
                            };
                            Check(required.All(ids.Contains), "deposit content " + map);
                        }
                    }
                    Validate(cave);
                    Check(Call("Resolve", cave, 0) == null, "premature passage");
                    for (int i = 1; i <= 4; i++)
                    {
                        var layoutType = type.GetField("Layouts", BindingFlags.Static | BindingFlags.NonPublic)!;
                        var def = ((Array)layoutType.GetValue(null)!).GetValue(i)!;
                        var room = new GameLocation("Maps/Mines/" + def.GetType().GetProperty("Map")!.GetValue(def), id + "_Test" + i);
                        Call("Populate", room, i, Enum.ToObject(type.GetNestedType("Mineral", BindingFlags.NonPublic)!, i % 4));
                        Validate(room);
                    }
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
                    Call("Brace", cave, core + Vector2.UnitX, f);
                    Check(Stability() == 125 && f.Items[0].Stack == 1, "shared support");
                    int dropsBefore = cave.debris.Count;
                    Hit(core);
                    Check(cave.objects[core + Vector2.One].MinutesUntilReady == 15, "shared strength");
                    Hit(core + Vector2.UnitX);
                    Hit(core);
                    Hit(core + Vector2.UnitX);
                    Check(Stability() == 107 && cave.objects.Count() == 31 && !cave.objects.ContainsKey(core + Vector2.One), "core removal");
                    int Loot(string id) => cave.debris.Skip(dropsBefore).Count(d => d.itemId.Value == "(O)" + id);
                    Check(Loot("380") == 4 && Loot("384") == 3 && Loot("386") == 2, "metal payout");
                    var left = (GameLocation)Call("Resolve", cave, 0)!;
                    var right = (GameLocation)Call("Resolve", cave, 1)!;
                    Check(left != right && left.Name == id + "_L" && right.Name == id + "_R", "fork");
                    Check(ReferenceEquals(left, Call("Resolve", cave, 0)), "room reuse");
                    Call("WarpRoom", left);
                    return;
                case 3:
                    var first = Game1.currentLocation;
                    Check(first.Name == id + "_L", "branch warp");
                    Check(first.objects.Count() == 36 && (int)Call("Stability", first)! == 100, "fresh chamber");
                    Check(first.modData["NsTut.FaultLines/Upper/Type/6/19"] == "3", "ancient affinity");
                    f.Position = new Vector2(6, 17) * 64;
                    Hit(new Vector2(6, 18));
                    for (int i = 0; i < 4 && first.objects.ContainsKey(new Vector2(6, 18)); i++) Hit(new Vector2(6, 18));
                    f.Position = new Vector2(6, 18) * 64;
                    for (int i = 0; i < 4; i++) Hit(new Vector2(6, 19));
                    var deeper = (GameLocation)Call("Resolve", first, 1)!;
                    Check(deeper.Name == id + "_LR" && ReferenceEquals(first, Call("Resolve", deeper, -1)), "descent");
                    Call("WarpRoom", deeper);
                    return;
                case 4:
                    Check(Game1.currentLocation.Name == id + "_LR", "deep warp");
                    Call("WarpRoom", Call("Resolve", Game1.currentLocation, -1)!);
                    return;
                case 5:
                    Check(Game1.currentLocation.objects.Count() == 31, "backtrack persistence");
                    Call("WarpRoom", Call("Resolve", Game1.currentLocation, -1)!);
                    return;
                case 6:
                    Check(Stability() == 107, "parent stability");
                    Call("Leave");
                    return;
                case 7:
                    Check(Game1.currentLocation is StardewValley.Locations.MineShaft { mineLevel: 120 }, "exit");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    return;
                case 8:
                    Check(Stability() == 107 && cave.objects.Count() == 31, "re-entry");
                    f.Position = new Vector2(32, 8) * 64;
                    var edge2 = new Vector2(32, 9);
                    for (int i = 0; i < 4 && cave.objects.ContainsKey(edge2); i++) Hit(edge2);
                    f.Position = edge2 * 64;
                    f.Items[0] = ItemRegistry.Create("(O)68");
                    var other = new Vector2(32, 10);
                    Call("Brace", cave, other, f);
                    Check(Stability() == 102, "early topaz");
                    f.experiencePoints[3] = 25500;
                    Call("Brace", cave, other, f);
                    Check(Stability() == 142 && f.Items[0] == null && f.Items[1] == null, "topaz");
                    f.Position = new Vector2(23, 18) * 64;
                    f.health = f.maxHealth;
                    int prior = cave.debris.Count;
                    cave.explode(other, 3, f, false);
                    Check(!cave.debris.Skip(prior).Any(d => d.itemId.Value is "(O)60" or "(O)64" or "(O)72"), "shattered gems");
                    Check(Stability() == 28, "blast " + Stability());
                    next = ticks + 125;
                    return;
                case 9:
                    Check(f.health < f.maxHealth, "falling rock damage");
                    cave.explode(core, 3, f, false);
                    next = ticks + 150;
                    return;
                case 10:
                    Check(cave.objects.Count() == 0 && Stability() == 0 && Game1.currentLocation is StardewValley.Locations.MineShaft { mineLevel: 120 }, "collapse");
                    Call("Prepare");
                    Check(cave.objects.Count() == 0, "same day respawn");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    Check(Game1.locationRequest == null, "sealed passage");
                    var chain = Game1.getLocationFromName(id + "_R");
                    for (int i = 0; i < 40; i++)
                    {
                        chain.modData["NsTut.FaultLines/Upper/Passages"] = "1";
                        var child = (GameLocation)Call("Resolve", chain, i % 2)!;
                        Check(ReferenceEquals(chain, Call("Resolve", child, -1)) && (int)Call("Depth", child)! == i + 3, "deep parent");
                        chain = child;
                    }
                    Call("CleanupBranches");
                    Check(Game1.getLocationFromName(id + "_L") == null, "branch cleanup");
                    Call("ClearExpedition", cave);
                    Call("Prepare");
                    Check(cave.objects.Count() == 36 && Stability() == 100, "refresh");
                    File.AppendAllText(path, "PASS");
                    break;
            }
        }
        catch (Exception ex) { File.AppendAllText(path, ex.ToString()); }
        step = -1;
        Game1.game1.Exit();
    }
}
