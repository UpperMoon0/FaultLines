using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using System.Reflection;
using StardewValley.Menus;
using Microsoft.Xna.Framework.Input;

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
            string? Clue() => (string?)Call("NextClue",f);
            void Answer(string choice)
            {
                var callback = Game1.currentLocation.afterQuestion ?? throw new Exception("Missing question " + choice);
                Game1.currentLocation.afterQuestion = null;
                Game1.exitActiveMenu();
                Game1.dialogueUp=false;
                f.CanMove=true;
                callback(f,choice);
            }
            int Stability() => (int)Call("Stability", cave)!;
            var core = new Vector2(9, 19);
            const string k = "NsTut.FaultLines/Upper/";
            var socket = new Vector2(10, 18);
            string? Brace() => (string?)Call("Brace", cave, socket, f);
            int Cost(Vector2 o, int i)
            {
                var impact = Call("Predict", cave, o, i, false)!;
                return (int)impact.GetType().GetProperty("Cost")!.GetValue(impact)!;
            }
            var pick = new StardewValley.Tools.Pickaxe { UpgradeLevel = 4 };
            int Nodes(GameLocation room) => room.objects.Pairs.Count(p => p.Value.modData.ContainsKey("NsTut.FaultLines/Upper/Node"));
            void Hit(Vector2 tile) => pick.DoFunction(Game1.currentLocation, (int)tile.X * 64 + 32, (int)tile.Y * 64 + 32, 1, f);
            if (step == 0) File.WriteAllText(path, "Starting\n");
            File.AppendAllText(path, $"{step} {Game1.currentLocation.Name} {f.Tile} {cave.objects.Count()} {cave.characters.Count} {Stability()}\n");
            next = ticks + 45;
            switch (step++)
            {
                case 0:
                    Check(Nodes(cave) == 36 && cave.characters.Count == 0, "population");
                    Check(cave.objects.Pairs.Count(p => p.Value.ItemId.StartsWith("NsTut.FaultLines_Vein_")) == 3, "first chamber minerals");
                    void Validate(GameLocation room)
                    {
                        const string prefix = "NsTut.FaultLines/Upper/";
                        var layout = Call("LayoutOf", room)!;
                        Vector2[] Points(string key) => (Vector2[])layout.GetType().GetProperty(key)!.GetValue(layout)!;
                        var ladder = (Vector2)layout.GetType().GetProperty("Ladder")!.GetValue(layout)!;
                        var map = room.mapPath.Value;
                        for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 0; dy++)
                        {
                            var t = ladder + new Vector2(dx,dy);
                            var tile = room.Map.GetLayer("Buildings").Tiles[(int)t.X,(int)t.Y];
                            Check(tile?.TileIndex == 908 + dx + dy*3 && !room.isTilePassable(t), "ladder frame " + map);
                        }
                        var neighbors = new[]{(-1,0),(1,0),(0,-1),(0,1),(-1,-1),(1,-1),(-1,1),(1,1)};
                        var ground = room.Map.GetLayer("Back");
                        Check(room.Map.DisplayWidth == ground.LayerWidth * Game1.tileSize &&
                            room.Map.DisplayHeight == ground.LayerHeight * Game1.tileSize,
                            "camera bounds " + map);
                        var walls = room.Map.GetLayer("Buildings");
                        for (int y = 1; y < ground.LayerHeight - 1; y++)
                        for (int x = 1; x < ground.LayerWidth - 1; x++)
                        {
                            if (walls.Tiles[x,y] is { } rock)
                            {
                                Check(neighbors.Take(4).Any(d => walls.Tiles[x+d.Item1,y+d.Item2] != null),
                                    $"isolated wall {map} {x},{y}");
                                if (rock.TileIndex is >= 896 and < 900)
                                    Check(neighbors.All(d => walls.Tiles[x+d.Item1,y+d.Item2] != null),
                                        $"void cap beside open floor {map} {x},{y}");
                                continue;
                            }
                            int expected = 0;
                            for (int i = 0; i < neighbors.Length; i++)
                            {
                                var (dx,dy) = neighbors[i];
                                if (walls.Tiles[x+dx,y+dy] != null) expected |= 1 << i;
                            }
                            int tile = ground.Tiles[x,y].TileIndex;
                            int actual = tile < 128 ? tile / 4 % 16 : 16 + (tile - 928) / 8;
                            Check((tile is >= 0 and < 128 or >= 928 and < 2848) && actual == expected,
                                $"floor shadow {map} ({x},{y})");
                        }
                        var seen = new HashSet<Vector2>();
                        var queue = new Queue<Vector2>();
                        queue.Enqueue(ladder + Vector2.UnitY);
                        while (queue.TryDequeue(out var t))
                        {
                            if (!room.isTileOnMap(t) || !room.isTilePassable(t) || room.objects.ContainsKey(t) || !seen.Add(t)) continue;
                            foreach (var d in new[] { Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY }) queue.Enqueue(t + d);
                        }
                        Check(seen.Count > 800 && room.objects.Pairs.Count(p => p.Value.modData.ContainsKey(prefix + "Loose")) >= 60
                            && room.objects.Pairs.Count(p => p.Value is StardewValley.Objects.BreakableContainer) == 4, "scenery " + map);
                        if (File.Exists(Path.Combine(helper.DirectoryPath, "capture-layouts")))
                        {
                            using var output = new StreamWriter(Path.Combine(helper.DirectoryPath, room.Name + ".map"));
                            for (int y = 0; y < ground.LayerHeight; y++)
                                output.WriteLine(string.Join(",", Enumerable.Range(0, ground.LayerWidth)
                                    .Select(x => (walls.Tiles[x,y] ?? ground.Tiles[x,y]).TileIndex)));
                            foreach (var p in room.objects.Pairs.Where(p => p.Value.modData.ContainsKey(prefix + "Loose")))
                                output.WriteLine($"{p.Key.X},{p.Key.Y},{p.Value.ItemId}");
                            foreach (var t in Points("Centers")) output.WriteLine($"{t.X},{t.Y},core");
                            foreach (var t in Points("Exits")) output.WriteLine($"{t.X},{t.Y},exit");
                        }
                        Check(Points("Exits").All(seen.Contains), "routes " + map);
                        Check(Points("Guards").All(seen.Contains), "guard spawns " + map);
                        Check(seen.All(t => t.X > 0 && t.Y > 0 && t.X < room.Map.Layers[0].LayerWidth - 1 &&
                            t.Y < room.Map.Layers[0].LayerHeight - 1), "sealed boundary " + map);
                        if (room == cave) Check(seen.Contains(new Vector2(29,28)), "supply crate access");
                        Check(Nodes(room) == 36 && room.objects.Pairs.Where(p => p.Value.modData.ContainsKey(prefix + "Node")).All(p => p.Value.IsBreakableStone() && room.isTilePassable(p.Key)), "stones " + map);
                        foreach (var node in room.objects.Pairs)
                            Check(room.Map.GetLayer("Front").Tiles[(int)node.Key.X, (int)node.Key.Y] == null, "obscured " + map + " " + node.Key);
                        Check(room.characters.All(m => seen.Contains(m.Tile)), "guards " + map);
                        foreach (var center in Points("Centers"))
                        {
                            var shell = room.objects.Pairs.Where(p => Vector2.DistanceSquared(p.Key, center + new Vector2(.5f)) < 3 && p.Value.modData[prefix + "Node"] != "core").ToArray();
                            Check(shell.Length == 8 && shell.All(p => seen.Any(t => Vector2.DistanceSquared(t, p.Key) == 1)), "access " + map);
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
                    var sample = new bool[10,10];
                    for (int x = 1; x < 9; x++)
                    for (int y = 1; y < 9; y++) sample[x,y] = true;
                    sample[2,2] = sample[3,2] = sample[2,3] = sample[3,3] = false;
                    sample[4,4] = sample[6,6] = sample[6,7] = false;
                    Call("CleanWallIslands", sample);
                    Check(sample[4,4] && sample[6,6] && sample[6,7] && !sample[2,2] && !sample[3,3], "wall islands and columns");
                    Validate(cave);
                    Check(Call("Resolve", cave, 0) == null, "premature passage");
                    for (int i = 1; i <= 5; i++)
                    foreach (var route in Enum.GetValues(type.GetNestedType("Mineral", BindingFlags.NonPublic)!))
                    {
                        string asset = (string)Call("MapAsset", i, route)!;
                        var room = new GameLocation(asset, id + "_Test" + i + route);
                        Call("Populate", room, i, route);
                        Check(room.Map.TileSheets.Single().ImageSource.Contains("cave-" + route, StringComparison.OrdinalIgnoreCase), "terrain " + asset);
                        Check(room.modData.Pairs.Where(p => p.Key.StartsWith("NsTut.FaultLines/Upper/Type/")).All(p => int.Parse(p.Value) == (int)route), "route deposits");
                        var scenery = room.objects.Pairs.Where(p => p.Value.modData.ContainsKey(k + "Loose"))
                            .Select(p => p.Value).ToArray();
                        string[] stones = (int)route switch
                        {
                            0 => new[] { "668","670","34","36" },
                            1 => new[] { "48","50","52","54" },
                            2 => new[] { "845","846","847" },
                            _ => new[] { "32","38","40","42" }
                        };
                        Check(scenery.Count(o => stones.Contains(o.ItemId) && o.IsBreakableStone()) > 30
                            && scenery.Any(o => o.IsTwig()) == ((int)route == 0), "themed rubble " + asset);
                        Validate(room);
                        string[] drops = (int)route switch
                        {
                            0 => new[] { "559","573","562" },
                            1 => new[] { "564","545","561" },
                            2 => new[] { "575","570","565" },
                            _ => new[] { "557","577","578" }
                        };
                        const string veinPrefix = "NsTut.FaultLines_Vein_";
                        var veins = room.objects.Pairs.Where(p => p.Value.ItemId.StartsWith(veinPrefix)).ToArray();
                        Check(veins.Length == 5 && drops.Take(2).All(d => veins.Any(p => p.Value.ItemId == veinPrefix + d)), "signature minerals " + asset);
                        foreach (var p in veins)
                            Check(drops.Contains(p.Value.ItemId.Substring(veinPrefix.Length)) && p.Value.modData.ContainsKey(k + "Loose"), "wrong mineral route");
                        foreach (string drop in drops)
                        {
                            var tileForBlast = veins[0].Key;
                            var mineralRock = new StardewValley.Object(veinPrefix + drop, 1);
                            mineralRock.modData[k + "Loose"] = "1";
                            room.objects[tileForBlast] = mineralRock;
                            var sprite = ItemRegistry.GetDataOrErrorItem(mineralRock.QualifiedItemId);
                            Check(mineralRock.IsBreakableStone() && !mineralRock.isPassable()
                                && sprite.GetTexture().Bounds.Contains(sprite.GetSourceRect()), "invalid mineral node " + drop);
                            int priorBlast = room.debris.Count;
                            room.destroyObject(tileForBlast, f);
                            Check(!room.objects.ContainsKey(tileForBlast) && room.debris.Skip(priorBlast).Any(d => d.itemId.Value == "(O)" + drop), "blast payout " + drop);
                        }
                        if (i == 2 && (int)route == 0)
                        {
                            // This room is deliberately not the host's current location.
                            var planForBlast = Call("LayoutOf", room)!;
                            var seam = ((Vector2[])planForBlast.GetType().GetProperty("Centers")!.GetValue(planForBlast)!)[0];
                            room.modData[k + "MiningTurn"] = "busy";
                            room.destroyObject(seam, f);
                            room.destroyObject(seam + Vector2.One, f);
                            for (int wait = 0; wait < 310; wait++) Call("UpdateTurns");
                            Check(room.objects.ContainsKey(seam), "blast respects farmhand turn");
                            room.modData.Remove(k + "MiningTurn");
                            Call("UpdateTurns");
                            Check(!room.objects.ContainsKey(seam) && !room.objects.ContainsKey(seam + Vector2.One)
                                && room.modData.ContainsKey(k + "Passages")
                                && room.modData.Keys.Count(key => key.StartsWith(k+"Change/Hit/")) == 1,
                                "detonation survives travel and player timeout, pays once");
                        }
                        if (i == 1 && (int)route == 0)
                        {
                            var mapPlan = Call("LayoutOf", room)!;
                            var center = ((Vector2[])mapPlan.GetType().GetProperty("Centers")!.GetValue(mapPlan)!)[0];
                            var bearingTile = center - Vector2.UnitY;
                            string leftKey = $"/{(int)bearingTile.X}/{(int)bearingTile.Y}";
                            string rightKey = $"/{(int)bearingTile.X+1}/{(int)bearingTile.Y}";
                            room.modData[k+"Void"+leftKey] = "1";
                            Call("StartLesson", room);
                            Check(!room.modData.Keys.Any(key => key.StartsWith(k+"Void/")), "no invisible tutorial cavities");
                            room.modData[k+"Kit"+rightKey] = "2";
                            foreach (int stability in new[] { 12, 5 })
                            {
                                room.modData[k+"Change/Test"] = (stability-100).ToString();
                                foreach (bool hollow in new[] { false,true })
                                {
                                    if (hollow) room.modData[k+"Void"+leftKey] = "1";
                                    else room.modData.Remove(k+"Void"+leftKey);
                                    Check((int)Call("UnsurveyedCost",room,center,0)! == 5, "fuse warning must not reveal a cavity");
                                }
                            }
                            room.modData.Remove(k+"Void"+leftKey);
                            room.modData.Remove(k+"Change/Test");
                            room.modData[k+"Load"+leftKey] = "1";
                            room.modData[k+"Kit"+rightKey] = "0";
                            room.modData[k+"Life"+rightKey] = "1";
                            Call("ResolveHit", room, center, 0, f, false);
                            f.modData.Remove(k+"Attempts/BearingTip");
                            Check(!room.modData.ContainsKey(k+"Kit"+rightKey) && !room.modData.ContainsKey(k+"Cracked"+rightKey),
                                "last prop charge still blocks fractures");
                        }
                    }
                    Game1.enterMine(120);
                    return;
                case 1:
                    f.Position = new Vector2(13, 6) * 64;
                    Check(Game1.currentLocation.isTilePassable(f.Tile), "wall approach");
                    f.experiencePoints[3] = 19999;
                    var cases = new[] {
                        ("TimberProp", 20000, 2, "388 20 771 5"),
                        ("IronBrace", 20000, 1, "335 1 766 5 388 5"),
                        ("CopperLink", 31500, 2, "334 1 771 2"),
                        ("TopazFuse", 52500, 2, "68 1 338 1"),
                        ("GoldResonator", 69000, 1, "336 1 80 1 768 2"),
                        ("IridiumPillar", 78000, 1, "337 1 335 2 390 10")
                    };
                    foreach (var (key, xp, batchSize, ingredients) in cases)
                    {
                        string recipeId = "NsTut.FaultLines_" + key;
                        f.craftingRecipes.Remove(recipeId);
                        f.experiencePoints[3] = xp - 1;
                        Call("LearnReinforcements");
                        Check(!f.craftingRecipes.ContainsKey(recipeId), "early recipe " + key);
                        f.experiencePoints[3] = xp;
                        Call("LearnReinforcements");
                        Check(f.craftingRecipes.ContainsKey(recipeId), "recipe unlock " + key);
                        var recipe = new CraftingRecipe(recipeId, false);
                        var item = recipe.createItem();
                        Check(item.QualifiedItemId == "(O)" + recipeId && item.Stack == batchSize && item.maximumStackSize() > 1, "crafted stack " + key);
                        Check(string.Join(" ", recipe.recipeList.Select(p => $"{p.Key} {p.Value}")) == ingredients, "ingredients " + key);
                        var info = ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId);
                        Check(info.GetTexture().Bounds.Contains(info.GetSourceRect()), "sprite " + key);
                    }
                    const string bagId = "NsTut.FaultLines_MinersSatchel";
                    f.craftingRecipes.Remove(bagId);
                    f.experiencePoints[3] = 19999;
                    Call("LearnReinforcements");
                    Check(!f.craftingRecipes.ContainsKey(bagId), "early bag");
                    f.experiencePoints[3] = 20000;
                    Call("LearnReinforcements");
                    Check(f.craftingRecipes.ContainsKey(bagId), "bag unlock");
                    var craftedBag = new CraftingRecipe(bagId, false).createItem();
                    Check(craftedBag.maximumStackSize() == 1 && !craftedBag.canBeGivenAsGift() && !craftedBag.canBeShipped()
                        && !craftedBag.canStackWith(ItemRegistry.Create("(O)" + bagId)), "satchel protection");
                    var bagSprite = ItemRegistry.GetDataOrErrorItem(craftedBag.QualifiedItemId);
                    Check(bagSprite.GetTexture().Bounds.Contains(bagSprite.GetSourceRect()), "satchel art");
                    var crafting = new GameMenu(GameMenu.craftingTab).GetCurrentPage();
                    var shown = (List<string>)typeof(CraftingPage).GetMethod("GetRecipesToDisplay",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!.Invoke(crafting,null)!;
                    Check(cases.All(entry => shown.Contains("NsTut.FaultLines_" + entry.Item1)), "inventory crafting menu");
                    foreach (var entry in cases) f.craftingRecipes.Remove("NsTut.FaultLines_" + entry.Item1);
                    f.experiencePoints[3] = 19999;
                    var wall = new Vector2(13, 5);
                    Hit(wall);
                    Check(!f.modData.ContainsKey("NsTut.FaultLines/Upper/Opened"), "early entry");
                    f.experiencePoints[3] = 20000;
                    Hit(wall);
                    Check(Clue() == "Listen", "pick cannot open seal");
                    f.addQuest("NsTut.FaultLines_Open");
                    Call("OfferLessons");
                    Check(f.hasQuest("NsTut.FaultLines_Listen") && !f.hasQuest("NsTut.FaultLines_Open"), "replace legacy invitation");
                    f.modData[k+"Opened"]="1";
                    Check(Clue()==null,"legacy entry");
                    f.modData.Remove(k+"Opened");
                    Call("Enter");
                    Game1.exitActiveMenu();
                    Game1.dialogueUp=false;
                    f.CanMove=true;
                    f.deepestMineLevel=169;
                    Check(Clue()=="Desert" && f.hasQuest("NsTut.FaultLines_Desert"),"Skull 49");
                    // Existing incomplete quests retain their identity and get
                    // the corrected objective and story before any progression.
                    var desertQuest = f.questLog.Single(q => q.id.Value == "NsTut.FaultLines_Desert");
                    _ = desertQuest.questDescription; // Prime the vanilla lazy cache before simulating a stale save.
                    desertQuest.questDescription = "A low note travels up through the stone. Gil once heard that same rumble a hundred floors below the desert.";
                    desertQuest.currentObjective = "Reach floor 100 of Skull Cavern.";
                    Check(desertQuest.questDescription.Contains("a hundred floors"), "legacy description fixture");
                    Call("SyncInvestigation");
                    Check(f.questLog.Any(q => ReferenceEquals(q, desertQuest)) && !desertQuest.completed.Value
                        && desertQuest.currentObjective == "Reach floor 50 of Skull Cavern."
                        && desertQuest.questDescription.Contains("fifty floors"), "saved Desert quest refresh");
                    var caldera = Game1.locations.OfType<StardewValley.Locations.Caldera>().Single().Name;
                    f.locationsVisited.Add(caldera);
                    Check(Clue()=="Desert","caldera first");
                    f.mailReceived.Add("qiCave");
                    Check(Clue()=="Order","previous Qi cave completion still qualifies");
                    f.mailReceived.Remove("qiCave");
                    Check(Clue()=="Desert","floor 49 is still insufficient");
                    f.deepestMineLevel=170;
                    Check(Clue()=="Order","existing cave visits " + caldera);
                    f.deepestMineLevel=220;
                    Check(Clue()=="Order","legacy floor 100 remains qualified");
                    f.deepestMineLevel=170;
                    f.locationsVisited.Remove(caldera);
                    Call("SyncInvestigation");
                    Check(Clue()=="Summit" && f.hasQuest("NsTut.FaultLines_Summit"), "Skull 50 only");
                    f.locationsVisited.Add(caldera);
                    Call("SyncInvestigation");
                    Check(f.hasQuest("NsTut.FaultLines_Order"), "shop objective");
                    f.Items[0]=ItemRegistry.Create("(O)337",2);
                    f.Items[1]=ItemRegistry.Create("(O)848",4);
                    Check(!(bool)Call("Commission",f,"forge")!, "wrong location");
                    step=50;
                    Game1.warpFarmer("Blacksmith",3,12,0);
                    return;
                case 50:
                    Check(f.currentLocation.Name=="Blacksmith","shop warp");
                    Check(!(bool)Call("Commission",f,"forge")! && f.Items[0].Stack==2, "missing shards");
                    f.Items[1].Stack=6;
                    Check(!(bool)Call("Commission",f,"later")! && f.Items[1].Stack==6, "decline");
                    Call("CheckOrder");
                    Answer("forge");
                    Check(Clue()=="Temper" && f.Items[0].Stack==1 && f.Items[1].Stack==1, "pay once");
                    Check(!(bool)Call("Commission",f,"forge")! && f.hasOrWillReceiveMail("NsTut.FaultLines_Fork"),"no duplicate");
                    step=51;
                    Game1.enterMine(120);
                    return;
                case 51:
                    f.Position = new Vector2(13,6)*64;
                    Call("AnswerEcho",f,0,"low");
                    Check(!f.modData.ContainsKey(k+"Pitch"),"same day gate");
                    f.modData[k+"ForkDay"]=(Game1.Date.TotalDays-1).ToString();
                    Call("SyncInvestigation");
                    Check(Clue()=="Tune" && f.hasQuest("NsTut.FaultLines_Tune"), "ready after night");
                    Call("Enter"); Answer("low");
                    Call("Enter"); Answer("stop");
                    Check(f.modData[k+"Pitch"]=="1","resume");
                    Call("Enter"); Answer("middle");
                    Check(!f.modData.ContainsKey(k+"Pitch") && Clue()=="Tune","retry free");
                    foreach (string note in new[]{"low","high","middle"}) { Call("Enter"); Answer(note); }
                    Check(f.modData.ContainsKey(k+"Opened") && f.hasQuest("NsTut.FaultLines_Open"), "tuned entry");
                    step=2;
                    Call("Enter");
                    return;
                case 2:
                    Check(Game1.currentLocation == cave && f.Tile == new Vector2(12, 9), "warp");
                    const string track = "NsTut.FaultLines_SubterraneanLoop";
                    var cueData = DataLoader.AudioChanges(Game1.content)[track];
                    Check(cueData.Looped && cueData.StreamedVorbis && cueData.Category=="Music"
                        && File.Exists(cueData.FilePaths.Single()), "streamed music asset");
                    Check(cave.GetLocationSpecificMusic()==track && Game1.getMusicTrackName()==track,
                        "fault music entry " + Game1.getMusicTrackName());
                    Check(cave.modData.Keys.Count(n => n.StartsWith(k + "Load/")) == 1, "bearing rocks");
                    Check(cave.modData.Keys.Count(n => n.StartsWith(k + "Pocket/")) == 3, "pockets");
                    Check(cave.modData.ContainsKey(k + "Lesson") && cave.modData[k + "Geology"] == "0", "intro");
                    Check(cave.modData[k + "Kit/32/12"] == "0", "prebuilt prop");
                    Check(f.modData.ContainsKey("NsTut.ValleySkills/Notes/Mining/stability"), "learned stability");
                    Check(f.hasQuest("NsTut.FaultLines_Core"), "native quest");
                    Check(f.hasOrWillReceiveMail("NsTut.FaultLines_Invitation"), "Clint invitation");
                    Check(f.questLog.Any(q => q.questTitle == "A way through"), "quest title");
                    Call("Struggle", "BearingTip", "Unused", 2);
                    Check(!f.hasOrWillReceiveMail("NsTut.FaultLines_BearingTip"), "early advice");
                    Call("Struggle", "BearingTip", "Unused", 2);
                    Call("Struggle", "BearingTip", "Unused", 2);
                    Check(f.mailForTomorrow.Count(v => v == "NsTut.FaultLines_BearingTip") == 1, "advice once");
                    bool Blocked(Vector2 t) => cave.isCollidingPosition(
                        new Rectangle((int)t.X * 64 + 4, (int)t.Y * 64 + 8, 56, 32), Game1.viewport, true, 0, false, f);
                    foreach (var tile in cave.objects.Keys.ToArray())
                        Check(Blocked(tile) == !(cave.objects[tile].modData.TryGetValue(k + "Node", out string role) && role == "core"), "unexpected collision " + tile);
                    var loose = cave.objects.Pairs.First(p => p.Value.modData.ContainsKey(k + "Loose") && p.Value.ItemId is "34" or "36").Key;
                    f.Position = (loose - Vector2.UnitY) * 64;
                    int beforeStone = cave.debris.Count;
                    Hit(loose);
                    Check(cave.debris.Skip(beforeStone).Any(d => d.itemId.Value == "(O)390"), "themed stone payout");
                    Check(!cave.objects.ContainsKey(loose) && Stability() == 100, "ordinary stone should use native mining");
                    var pyrite = cave.objects.Pairs.First(p => p.Value.ItemId == "NsTut.FaultLines_Vein_559").Key;
                    f.Position = (pyrite - Vector2.UnitY) * 64;
                    int beforePyrite = cave.debris.Count;
                    Hit(pyrite);
                    Check(!cave.objects.ContainsKey(pyrite) && Stability() == 100
                        && cave.debris.Skip(beforePyrite).Any(d => d.itemId.Value == "(O)559"), "pyrite pickaxe payout");
                    f.Position = (loose - Vector2.UnitY) * 64;
                    var control = cave.objects[core];
                    control.modData.Remove(k + "Node");
                    try { Check(Blocked(core), "ordinary rock should block movement"); }
                    finally { control.modData[k + "Node"] = "core"; }
                    Check(cave.isTilePassable(new Vector2(29, 28)), "supply crate passage");
                    f.Position = new Vector2(29, 28) * 64;
                    int timber = f.Items.CountId("(O)NsTut.FaultLines_TimberProp");
                    Call("TakeSupplies", cave);
                    Call("TakeSupplies", cave);
                    Check(f.Items.CountId("(O)NsTut.FaultLines_TimberProp") == timber + 1, "single supply crate");
                    cave.modData.Remove(k + "Kit/32/12");
                    cave.modData[k + "Geology"] = "0";
                    cave.modData[k + "Trait/9/19"] = "Delicate";
                    cave.modData.Remove(k + "Load/9/18");
                    cave.modData.Remove(k + "Load/10/18");
                    cave.modData.Remove(k + "Void/9/18");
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
                    Brace();
                    Check(f.Items[0].Stack == 2 && f.Items[1].Stack == 10, "raw iron and slime rejected");
                    var bag = ItemRegistry.Create("(O)NsTut.FaultLines_MinersSatchel");
                    f.Items[0] = bag;
                    var gear = (Array)type.GetField("Gear", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
                    string KitKey(object kit) => (string)kit.GetType().GetProperty("Key")!.GetValue(kit)!;
                    const string pocket = k + "Satchel/";
                    for (int j = 0; j < gear.Length; j++)
                        f.Items[2+j] = ItemRegistry.Create("(O)NsTut.FaultLines_" + KitKey(gear.GetValue(j)!), 2);
                    Call("PackGear", f, bag);
                    Check(!bag.canBeTrashed(), "protect contents");
                    foreach (var part in gear)
                    {
                        string key = KitKey(part);
                        bag.modData[pocket + "Selected"] = key;
                        Check((string?)Call("HeldGear",f) == "(O)NsTut.FaultLines_" + key, "held " + key);
                        int amount = int.Parse(bag.modData[pocket + key]);
                        Check(amount >= 2 && (int)Call("UnpackGear",f,bag,part)! == amount, "withdraw " + key);
                        Check(Call("HeldGear",f) == null && (int)Call("PackGear",f,bag)! == amount, "reload " + key);
                    }
                    f.Items[2] = ItemRegistry.Create("(O)NsTut.FaultLines_IronBrace", 999);
                    Check((int)Call("PackGear",f,bag)! == 997 && f.Items[2].Stack == 2, "pocket overflow");
                    var savedItems = f.Items.ToArray();
                    for (int j = 2; j < f.Items.Count; j++) f.Items[j] = ItemRegistry.Create("(O)390",999);
                    Check((int)Call("UnpackGear",f,bag,gear.GetValue(1)!)! == 0 && bag.modData[pocket + "IronBrace"] == "999", "full inventory");
                    f.Items[2] = ItemRegistry.Create("(O)NsTut.FaultLines_IronBrace",998);
                    Check((int)Call("UnpackGear",f,bag,gear.GetValue(1)!)! == 1 && f.Items[2].Stack == 999, "partial withdrawal");
                    for (int j = 2; j < f.Items.Count; j++) f.Items[j] = savedItems[j];
                    Call("PackGear", f, bag);
                    f.experiencePoints[3] = 87500;
                    foreach (string key in new[] { "TimberProp", "TopazFuse", "GoldResonator", "IridiumPillar" })
                    {
                        bag.modData[pocket + "Selected"] = key;
                        int before = int.Parse(bag.modData[pocket + key]);
                        Check(Brace() == null && int.Parse(bag.modData[pocket + key]) == before - 1, "satchel placement " + key);
                        Call("RemoveSupport", cave, core, socket);
                        cave.modData.Remove(k + "Spent/10/18");
                    }
                    f.experiencePoints[3] = 20000;
                    bag.modData[pocket + "Selected"] = "IronBrace";
                    var inspection = Call("Inspect", cave, socket)!;
                    var lines = (Array)inspection.GetType().GetProperty("Lines")!.GetValue(inspection)!;
                    object? Value(object row, string property) => row.GetType().GetProperty(property)!.GetValue(row);
                    Check(lines.Cast<object>().Any(row => Equals(Value(row, "Before"), -18) && Equals(Value(row, "After"), -12))
                        && f.Items[1].Stack == 10 && Stability() == 95, "read-only placement preview");
                    var unsafeHit = Call("Remaining", 18, 18)!;
                    Check(Equals(Value(unsafeHit, "Danger"), true), "collapse at exactly zero");
                    var safeHit = Call("Remaining", 19, 18)!;
                    Check(Equals(Value(safeHit, "After"), 1) && Equals(Value(safeHit, "Danger"), false), "one point left");
                    Check(Brace() == null, "silent installation");
                    Check(Brace() != null, "blocked interaction feedback");
                    Check(Stability() == 95 && f.Items[0] == bag && bag.modData[pocket + "IronBrace"] == "998" && f.Items[1].Stack == 10, "satchel iron");
                    for (int n = 0; n < 6; n++) Hit(socket);
                    Check(cave.objects.ContainsKey(socket) && Stability() == 95, "protected node");
                    Check(Cost(core, -1) == 12, "iron forecast");
                    f.Items[0] = pick;
                    float stamina = f.Stamina;
                    Brace();
                    Check(stamina == f.Stamina && !cave.modData.ContainsKey(k + "Survey/9/19"), "early survey");
                    f.experiencePoints[3] = 25500;
                    Check(Brace() == null, "silent survey");
                    Check(Brace() != null, "duplicate survey feedback");
                    Check(stamina - f.Stamina == 5 && cave.modData.ContainsKey(k + "Survey/9/19"), "survey once");
                    f.freezePause = 0;
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_TimberProp");
                    var second = new Vector2(8, 19);
                    Call("Brace", cave, second, f);
                    Check(f.Items[0] == null && Cost(core, -1) <= 6, "wood");
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_CopperLink");
                    Brace();
                    Check(f.Items[0] != null, "early wire");
                    f.experiencePoints[3] = 31500;
                    f.Items[0] = ItemRegistry.Create("(O)334");
                    Check(Brace() != null && f.Items[0]?.Stack == 1 && !cave.modData.ContainsKey(k + "Wire/9/19"), "raw copper rejected");
                    f.Items[0] = bag;
                    bag.modData[pocket + "Selected"] = "CopperLink";
                    Brace();
                    Check(f.Items[0] == bag && bag.modData[pocket + "CopperLink"] == "1" && Cost(core, -1) == 1, "satchel copper");
                    f.Items[0] = null;
                    Call("Brace", cave, second, f);
                    Check(!cave.modData.ContainsKey(k + "Wire/9/19") && Cost(core, -1) == 12, "dismantle");
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_TimberProp");
                    Call("Brace", cave, second, f);
                    Check(f.Items[0].Stack == 1, "spent socket");
                    int dropsBefore = cave.debris.Count;
                    Hit(core);
                    Check(cave.objects[core + Vector2.One].MinutesUntilReady == 15, "shared strength");
                    Hit(core + Vector2.UnitX);
                    Hit(core);
                    Hit(core + Vector2.UnitX);
                    Check(Stability() == 83 && Nodes(cave) == 31 && !cave.objects.ContainsKey(core + Vector2.One), "core removal");
                    int Loot(string id) => cave.debris.Skip(dropsBefore).Count(d => d.itemId.Value == "(O)" + id);
                    Check(Loot("380") == 4 && Loot("384") == 4 && Loot("386") == 2, "metal payout");
                    var left = (GameLocation)Call("Resolve", cave, 0)!;
                    var right = (GameLocation)Call("Resolve", cave, 1)!;
                    Check(left != right && left.Name == id + "_L" && right.Name == id + "_R", "fork");
                    Check(ReferenceEquals(left, Call("Resolve", cave, 0)), "room reuse");
                    Check(left.mapPath.Value == (string)Call("MapAsset", int.Parse(left.modData[k+"Map"]), Call("Destination", cave, 0)!)!, "destination terrain");
                    Check(f.modData.ContainsKey(k + "Done/Core") && f.modData.ContainsKey(k + "Done/Link"), "challenge credit");
                    Game1.activeClickableMenu = new GameMenu(GameMenu.skillsTab);
                    step = 40;
                    return;
                case 40:
                    var page = ((GameMenu)Game1.activeClickableMenu).GetCurrentPage();
                    Check(page.GetType().Name == "Journal", "integrated journal");
                    page.receiveKeyPress(Keys.Down);
                    page.receiveKeyPress(Keys.Enter);
                    page.receiveKeyPress(Keys.N);
                    var pages = (Array)page.GetType().GetField("pages", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page)!;
                    var titles = pages.Cast<object>().Select(n => (string)n.GetType().GetProperty("Id")!.GetValue(n)!).ToArray();
                    object Page(string name) => pages.GetValue(Array.IndexOf(titles, name))!;
                    object Field(object n, string prop) => n.GetType().GetProperty(prop)!.GetValue(n)!;
                    Check(titles.Length == 50 && (string)Field(Page("stability"), "Title") == "Stability", "discovered page");
                    foreach (string locked in new[]{"pressure","shard","wheel","autopolish","foundry","earnings"})
                        Check((string)Field(Page(locked),"Title") == "???" && (string)Field(Page(locked),"Text") == ""
                            && ((Array)Field(Page(locked),"Frames")).Length == 0, "masked " + locked);
                    const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                    var framework = page.GetType().GetField("mod", instance)!.GetValue(page)!;
                    var catalog = (System.Collections.IDictionary)framework.GetType().GetField("Notes", instance)!.GetValue(framework)!;
                    var miningNotes = (Array)catalog["Mining"]!;
                    Check(miningNotes.Length == 50, "complete mining journal");
                    var scenePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var icons = new HashSet<(string, int)>();
                    foreach (var note in miningNotes)
                    {
                        var sheet = (string)note.GetType().GetProperty("IconTexture")!.GetValue(note)!;
                        int cell = (int)note.GetType().GetProperty("IconCell")!.GetValue(note)!;
                        Check(icons.Add((sheet, cell)), "unique journal icon");
                        var atlas = Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>(sheet);
                        Check(cell >= 0 && cell < atlas.Width / 16 && atlas.Height == 16, "valid icon cell");
                        var steps = (Array)note.GetType().GetProperty("Frames")!.GetValue(note)!;
                        Check(steps.Length == 3, "three scene sequence");
                        foreach (var shot in steps)
                        {
                            var scenePath = (string)shot.GetType().GetProperty("Scene")!.GetValue(shot)!;
                            Check(!string.IsNullOrEmpty(scenePath) && scenePaths.Add(scenePath), "distinct scene " + scenePath);
                            var photo = Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>(scenePath);
                            Check(photo.Width * 9 == photo.Height * 20, "scene dimensions " + scenePath);
                        }
                    }
                    void SelectPage(string name) => page.GetType().GetMethod("ChangeNote", instance)!.Invoke(page, new object[]{ Array.IndexOf(titles,name) });
                    SelectPage("pressure");
                    page.receiveKeyPress(Keys.Right);
                    page.receiveKeyPress(Keys.Space);
                    Check((int)page.GetType().GetField("frame",instance)!.GetValue(page)! == 0, "locked playback");
                    Game1.hudMessages.Clear();
                    step = 42;
                    return;
                case 42:
                    var lockedPage = ((GameMenu)Game1.activeClickableMenu).GetCurrentPage();
                    var list = (Array)lockedPage.GetType().GetField("pages",instance)!.GetValue(lockedPage)!;
                    int selected = Array.FindIndex(list.Cast<object>().ToArray(), n => (string)n.GetType().GetProperty("Id")!.GetValue(n)! == "stability");
                    lockedPage.GetType().GetMethod("ChangeNote",instance)!.Invoke(lockedPage,new object[]{ selected });
                    step = 41;
                    lockedPage.receiveKeyPress(Keys.Right);
                    lockedPage.receiveKeyPress(Keys.Right);
                    return;
                case 41:
                    var journal = ((GameMenu)Game1.activeClickableMenu).GetCurrentPage();
                    int frame = (int)journal.GetType().GetField("frame", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(journal)!;
                    Check(frame == 2, "step by step");
                    journal.receiveGamePadButton(Buttons.Y);
                    Check(journal.GetType().GetField("pages", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(journal) == null, "return");
                    Game1.exitActiveMenu();
                    step = 3;
                    Call("WarpRoom", Call("Resolve", cave, 0)!);
                    return;
                case 3:
                    var first = Game1.currentLocation;
                    Check(first.Name == id + "_L", "branch warp");
                    Check(first.GetLocationSpecificMusic()==track && Game1.getMusicTrackName()==track,"branch music");
                    Check(Nodes(first) == 36 && (int)Call("Stability", first)! == 100, "fresh chamber");
                    var plan = Call("LayoutOf", first)!;
                    var origin = ((Vector2[])plan.GetType().GetProperty("Centers")!.GetValue(plan)!)[0];
                    string coords = $"/{(int)origin.X}/{(int)origin.Y}";
                    Check(first.modData[k + "Type" + coords] == "3", "ancient affinity");
                    first.modData[k + "Trait" + coords] = "Delicate";
                    foreach (var delta in new[] { Vector2.Zero, Vector2.One, Vector2.UnitX, Vector2.UnitY })
                        first.objects[origin + delta].MinutesUntilReady = 20;
                    f.Position = (origin - 2 * Vector2.UnitY) * 64;
                    Hit((origin - Vector2.UnitY));
                    for (int i = 0; i < 4 && first.objects.ContainsKey((origin - Vector2.UnitY)); i++) Hit((origin - Vector2.UnitY));
                    f.Position = (origin - Vector2.UnitY) * 64;
                    for (int i = 0; i < 4; i++) Hit(origin);
                    Check(first.debris.Any(d => d.itemId.Value == "(O)848"), "depth two cinder bonus");
                    var deeper = (GameLocation)Call("Resolve", first, 1)!;
                    Check(deeper.Name == id + "_LR" && ReferenceEquals(first, Call("Resolve", deeper, -1)), "descent");
                    Call("WarpRoom", deeper);
                    return;
                case 4:
                    Check(Game1.currentLocation.Name == id + "_LR", "deep warp");
                    Call("WarpRoom", Call("Resolve", Game1.currentLocation, -1)!);
                    return;
                case 5:
                    Check(Nodes(Game1.currentLocation) == 31, "backtrack persistence");
                    Call("WarpRoom", Call("Resolve", Game1.currentLocation, -1)!);
                    return;
                case 6:
                    Check(Stability() == 83, "parent stability");
                    Call("Leave");
                    return;
                case 7:
                    Check(Game1.currentLocation is StardewValley.Locations.MineShaft { mineLevel: 120 }, "exit");
                    Check(Game1.getMusicTrackName()!=track,"fault music after exit");
                    f.Position = new Vector2(13, 6) * 64;
                    Call("Enter");
                    return;
                case 8:
                    Check(Stability() == 83 && Nodes(cave) == 31, "re-entry");
                    Check(cave.modData.ContainsKey(k + "Kit/10/18"), "persist support");
                    f.Position = new Vector2(32, 8) * 64;
                    var edge2 = new Vector2(32, 9);
                    var other = new Vector2(32, 10);
                    // The tutorial now has only metal. Install a gem fixture for the blast test.
                    foreach (var tile in cave.objects.Keys.Where(t => Vector2.DistanceSquared(t, other + new Vector2(.5f)) < 3).ToArray())
                        cave.objects.Remove(tile);
                    Call("SpawnDeposit", cave, other, Enum.Parse(type.GetNestedType("Mineral", BindingFlags.NonPublic)!, "Crystalline"), new Random(10));
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_TopazFuse");
                    Call("Brace", cave, edge2, f);
                    Check(f.Items[0] != null, "early topaz");
                    f.experiencePoints[3] = 90000;
                    Call("Brace", cave, edge2, f);
                    Check(f.Items[0] == null && Cost(other, -1) == 1, "fuse forecast");
                    // Compare high-level effects on the untouched third deposit.
                    var thirdDeposit = new Vector2(31, 29);
                    var rim = thirdDeposit - Vector2.UnitY;
                    f.Position = new Vector2(31, 27) * 64;
                    cave.modData[k + "Trait/31/29"] = "Twin";
                    cave.modData.Remove(k + "Load/31/28");
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_GoldResonator");
                    Call("Brace", cave, rim, f);
                    Check(Cost(thirdDeposit, -1) == 22, "gold stress");
                    Call("Brace", cave, rim, f);
                    f.Position = new Vector2(32, 27) * 64;
                    cave.modData.Remove(k + "Load/32/28");
                    f.Items[0] = ItemRegistry.Create("(O)NsTut.FaultLines_IridiumPillar");
                    Call("Brace", cave, rim + Vector2.UnitX, f);
                    Check(Cost(thirdDeposit, -1) == 9, "pillar");
                    f.modData["NsTut.ValleySkills/Mining/15"] = "fault.engineer";
                    Check(Cost(thirdDeposit, -1) == 8, "engineer");
                    f.modData.Remove("NsTut.ValleySkills/Mining/15");
                    Call("Brace", cave, rim + Vector2.UnitX, f);
                    f.modData["NsTut.ValleySkills/Mining/20"] = "fault.warden";
                    Check(Cost(thirdDeposit, -1) == 14, "warden");
                    f.modData.Remove("NsTut.ValleySkills/Mining/20");
                    cave.modData[k + "Geology"] = "8";
                    cave.modData[k + "Period"] = "3";
                    Check((int)Call("Countdown", cave)! == 1, "aftershock countdown");
                    Call("ResolveHit", cave, other, -1, f, false);
                    Check(Stability() == 82 && !cave.modData.ContainsKey(k + "Kit/32/9"), "fuse");
                    cave.modData.Remove(k + "Change/Hit/32/10");
                    cave.modData[k + "Geology"] = "0";
                    cave.modData[k + "Trait/32/10"] = "Delicate";
                    cave.modData[k + "Change/Test"] = "70";
                    foreach (var name in cave.modData.Keys.Where(n => n.StartsWith(k + "Load/") || n.StartsWith(k + "Void/")).ToArray())
                        cave.modData.Remove(name);
                    f.Position = new Vector2(14, 22) * 64;
                    // A guard on the previous floor may have granted temporary hit immunity.
                    f.temporarilyInvincible = false;
                    f.health = f.maxHealth;
                    int prior = cave.debris.Count;
                    cave.explode(other, 3, f, false);
                    Check(!cave.debris.Skip(prior).Any(d => d.itemId.Value is "(O)60" or "(O)64" or "(O)72"), "shattered gems");
                    Check(Stability() == 27, "blast " + Stability());
                    next = ticks + 125;
                    return;
                case 9:
                    var localHazard = type.GetField("hazard", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
                    var rockfall = localHazard.GetType().GetProperty("Value")!.GetValue(localHazard)!;
                    var remaining = (int)rockfall.GetType().GetField("Remaining", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(rockfall)!;
                    Check(f.health < f.maxHealth, $"falling rock damage, ticks left {remaining}, free {Context.IsPlayerFree}, invincible {f.temporarilyInvincible}");
                    cave.modData[k + "Geology"] = "16";
                    cave.modData[k + "Cracked/32/28"] = "1";
                    var predicted = (IEnumerable<Vector2>)Call("Fractures", cave, new Vector2(31, 29), 0)!;
                    Check(predicted.Contains(new Vector2(33, 29)), "chain fracture preview");
                    var twin = new Vector2(31, 29);
                    f.Position = new Vector2(31, 28) * 64;
                    for (int n = 0; n < 4; n++) Hit(twin);
                    Check(Stability() == 9 && cave.modData.ContainsKey(k + "Twin/31/29"), "twin");
                    int count = cave.debris.Count;
                    Call("TakeTwin", cave, twin, f);
                    Call("TakeTwin", cave, twin, f);
                    Check(cave.debris.Skip(count).Count(d => d.itemId.Value == "(O)386") == 3, "twin once");
                    Check(!(bool)Call("CanDepart", cave)!, "no ladder during collapse");
                    next = ticks + 150;
                    return;
                case 10:
                    Check(cave.objects.Count() == 0 && Stability() == 0 && f.health == 0 && Game1.killScreen && f.stats.TimesUnconscious > 0, "native knockout");
                    next = ticks + 330;
                    return;
                case 11:
                    Check(Game1.currentLocation.Name == "Hospital", "native rescue " + Game1.currentLocation.Name);
                    Call("Prepare");
                    Check(cave.objects.Count() == 0, "same day respawn");
                    Check(cave.modData.ContainsKey(k + "Closed"), "sealed passage");
                    var chain = Game1.getLocationFromName(id + "_R");
                    for (int i = 0; i < 40; i++)
                    {
                        chain.modData["NsTut.FaultLines/Upper/Passages"] = "1";
                        var child = (GameLocation)Call("Resolve", chain, i % 2)!;
                        Check(ReferenceEquals(chain, Call("Resolve", child, -1)) && (int)Call("Depth", child)! == i + 3, "deep parent");
                        Check((int)Call("DangerTier",child)! == (i < 4 ? 2 : 3), "depth tier");
                        if (i == 4)
                        {
                            var serpent = child.characters.OfType<StardewValley.Monsters.Serpent>().First();
                            var normal = new StardewValley.Monsters.Serpent(Vector2.Zero);
                            int hp = normal.Health, attack = normal.DamageToFarmer;
                            Call("ScaleGuard",normal,3);
                            Check(normal.DamageToFarmer == attack + 15 && normal.Health == hp + hp * 3 / 4 && normal.MaxHealth >= normal.Health, "preserve vanilla rolls");
                            var stats = DataLoader.Monsters(Game1.content)["Serpent"].Split('/');
                            Check(serpent.DamageToFarmer >= int.Parse(stats[1]) + 15 && serpent.Health >= int.Parse(stats[0]) * 7 / 4, "depth seven guards");
                        }
                        chain = child;
                    }
                    Call("CleanupBranches");
                    Check(Game1.getLocationFromName(id + "_L") == null, "branch cleanup");
                    Call("ClearExpedition", cave);
                    Call("Prepare");
                    Check(Nodes(cave) == 36 && Stability() == 100 && cave.characters.Count == 8 && !cave.modData.ContainsKey(k + "Lesson"), "refresh");
                    File.AppendAllText(path, "PASS");
                    break;
            }
        }
        catch (Exception ex) { File.AppendAllText(path, ex.ToString()); }
        step = -1;
        Game1.game1.Exit();
    }
}
