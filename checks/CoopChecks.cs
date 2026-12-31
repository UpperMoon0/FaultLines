using Microsoft.Xna.Framework;
using System.Reflection;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace FaultLinesChecks;

internal sealed class CoopChecks
{
    private bool launched, benchChecked, guestEntered, guestPromoted, hostEntered;
    private bool arbitrationRestored, arbitrationRestoring;
    private readonly int[] openingPhase=new int[2];
    private uint openingSubmissionTick;
    private readonly bool[] openingWinner=new bool[2];
    private readonly OpeningFixture?[] openingFixtures=new OpeningFixture?[2];
    private object? delayedJourney;
    private sealed record OpeningFixture(string Location,Vector2 Tile,int Xp,int DeepestMine,string Caldera,
        bool VisitedCaldera,Item[] Inventory,Dictionary<string,string> Markers,HashSet<string> Recipes);
    private bool collapseTravelTarget, targetCollapsed, blockedTravelVerified, lowRankMineStarted, lowRankMineObserved;
    private bool remoteLowBlastRequested,remoteLowBlastSent,remoteHighBlastRequested,remoteHighBlastSent,deferredNoticeVerified;
    private Vector2 lowRankVeinTile;
    private int miningStep, expectedDeferredNotices;
    private bool contested;
    private Vector2 veinTile, blastTile;
    private int beforeVeinXp, beforeVeinStability;
    private bool contestedVein;
    private const string Prefix = "NsTut.FaultLines_";
    private Vector2 benchTile, grinderTile;
    private static void OpenBench(StardewValley.Object obj) =>
        Type.Assembly.GetType("FaultLines.BenchAccess")!.GetMethod("Interact", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null,new object[]{obj});
    private readonly int[] phase = new int[2];
    private readonly uint[] until = new uint[2];
    private bool ready, shared, visited, failed, collapse;
    private readonly bool[] rescued = new bool[2];
    private const string Pending = "NsTut.ValleySkills/PendingNotes/Mining/";
    private const string Id = "NsTut.FaultLines_UpperFaults", Key = "NsTut.FaultLines/Upper/", Notes = "NsTut.ValleySkills/Notes/Mining/";
    private static readonly Type Type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("FaultLines.UpperFaults")).First(t => t != null)!;
    private static object? Call(string name, params object[] args) =>
        Type.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,args);
    private static void Check(bool ok, string label) { if (!ok) throw new Exception(label); }
    // Exercise the actual host blast prefix with a connected farmhand as owner,
    // both directly and after a mining turn delays the explosion.
    private static void CheckRemoteBlastProfessions(Farmer host, Farmer hand)
    {
        const string rank15 = "NsTut.ValleySkills/Mining/15", rank20 = "NsTut.ValleySkills/Mining/20";
        string? Saved(Farmer farmer, string key) =>
            farmer.modData.TryGetValue(key, out var value) ? value : null;
        void Restore(Farmer farmer, string key, string? value)
        {
            if (value == null) farmer.modData.Remove(key);
            else farmer.modData[key] = value;
        }
        var previous = new[] { Saved(host, rank15), Saved(host, rank20), Saved(hand, rank15), Saved(hand, rank20) };
        try
        {
            var mineral = Enum.GetValues(Type.GetNestedType("Mineral", BindingFlags.NonPublic)!).GetValue(0)!;
            for (int variant = 0; variant < 2; variant++)
            {
                bool protectedOwner = variant == 1;
                host.modData[rank15] = protectedOwner ? "fault.gambler" : "fault.engineer";
                host.modData[rank20] = protectedOwner ? "fault.diver" : "fault.warden";
                hand.modData[rank15] = protectedOwner ? "fault.engineer" : "fault.gambler";
                hand.modData[rank20] = protectedOwner ? "fault.warden" : "fault.diver";
                var room = new GameLocation((string)Call("MapAsset", 2, mineral)!, Id + "_TestBlast" + variant);
                Call("Populate", room, 2, mineral);
                var layout = Call("LayoutOf", room)!;
                var center = ((Vector2[])layout.GetType().GetProperty("Centers")!.GetValue(layout)!)[0];
                var rim = (Vector2[])Type.GetField("Rim", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
                var support = center + rim[0];
                string At(string key, Vector2 tile) => Key + key + "/" + (int)tile.X + "/" + (int)tile.Y;
                room.modData[Key + "Geology"] = "0";
                room.modData[At("Trait", center)] = "Pristine";
                room.modData[At("Kit", support)] = "1"; // Iron Brace: 4 relief, +2 on a core.
                room.modData.Remove(At("Load", support));
                Check((int)Call("Stability", room)! == 100, "blast owner fixture starts fresh");
                if (protectedOwner) room.modData[Key + "MiningTurn"] = "busy";
                room.destroyObject(center, hand);
                if (protectedOwner)
                {
                    Check(room.objects.ContainsKey(center) && (int)Call("Stability", room)! == 100,
                        "farmhand blast waits for mining turn");
                    room.modData.Remove(Key + "MiningTurn");
                    Call("UpdateTurns");
                }
                // Base 30 - iron 6 - optional engineer 1 - optional warden 4.
                int expected = protectedOwner ? 81 : 76;
                Check(!room.objects.ContainsKey(center) && (int)Call("Stability", room)! == expected,
                    "remote owner's professions determine stability " + variant);
            }
        }
        finally
        {
            Restore(host, rank15, previous[0]);
            Restore(host, rank20, previous[1]);
            Restore(hand, rank15, previous[2]);
            Restore(hand, rank20, previous[3]);
        }
    }
    // Valley Skills 0.1.1 stores discoveries at any level; PendingNotes
    // defers the notification, while FieldNote.Visible is the actual rank gate.
    private static object PendingJourney()
    {
        var pending=Type.GetField("PendingTravel",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        return pending.GetType().GetProperty("Value")!.GetValue(pending)!;
    }
    private static object? JourneyField(object journey,string name) =>
        journey.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(journey);
    private static bool JourneyPending()=>JourneyField(PendingJourney(),"Request")!=null;
    private static string JourneyState()
    {
        var journey=PendingJourney();
        return $"request={JourneyField(journey,"Request")} reply={JourneyField(journey,"Reply")} age={JourneyField(journey,"Age")}";
    }

    private static bool NoteVisible(IModHelper helper, string id)
    {
        var info=helper.ModRegistry.Get("NsTut.ValleySkills")!;
        var mod=(IMod)info.GetType().GetProperty("Mod")!.GetValue(info)!;
        var notes=(System.Collections.IDictionary)mod.GetType()
            .GetField("Notes",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(mod)!;
        var note=((Array)notes["Mining"]!).Cast<object>().Single(n =>
            (string)n.GetType().GetProperty("Id")!.GetValue(n)! == id);
        var api=mod.GetApi()!;
        int rank=(int)api.GetType().GetMethod("GetLevel")!.Invoke(api,new object[]{"Mining"})!;
        return (bool)note.GetType().GetMethod("Visible",BindingFlags.Instance|BindingFlags.NonPublic)!
            .Invoke(note,new object[]{"Mining",rank})!;
    }

    private static bool OpeningFixtureMarker(string key) => key.StartsWith(Key,StringComparison.Ordinal)
        || key.StartsWith(Notes,StringComparison.Ordinal) || key.StartsWith(Pending,StringComparison.Ordinal);

    private bool OpeningRace(Farmer f,int index,bool host,uint ticks,Action<string> log)
    {
        if (arbitrationRestored) return true;
        switch(openingPhase[index])
        {
            case 0:
                if (!Context.IsPlayerFree) return false;
                var caldera=Game1.locations.OfType<StardewValley.Locations.Caldera>().Single().Name;
                openingFixtures[index]=new(f.currentLocation.NameOrUniqueName,f.Tile,f.experiencePoints[3],f.deepestMineLevel,
                    caldera,f.locationsVisited.Contains(caldera),f.Items.ToArray(),
                    f.modData.Pairs.Where(p=>OpeningFixtureMarker(p.Key)).ToDictionary(p=>p.Key,p=>p.Value),
                    f.craftingRecipes.Keys.ToHashSet());
                f.experiencePoints[3]=20000;
                f.deepestMineLevel=170;
                f.locationsVisited.Add(caldera);
                f.modData[Key+"Done/Listen"]="1";
                f.Items[0]=ItemRegistry.Create("(O)337",2);
                f.Items[1]=ItemRegistry.Create("(O)848",6);
                Game1.warpFarmer("Blacksmith",3,12,0);
                openingPhase[index]=1;
                return false;
            case 1:
                if (f.currentLocation.Name!="Blacksmith") return false;
                Check((bool)Call("Commission",f,"forge")!,"actual owning screen failed to commission tuning fork");
                Check(f.Items.CountId("(O)337")==1 && f.Items.CountId("(O)848")==1,
                    "commission did not debit exactly one order");
                // Advance this isolated paid-order fixture's maturity, without
                // resetting the day or interfering with the other owner's order.
                f.modData[Key+"ForkDay"]=(Game1.Date.TotalDays-1).ToString();
                Game1.exitActiveMenu(); Game1.dialogueUp=false; f.CanMove=true;
                Game1.enterMine(120);
                openingPhase[index]=2;
                return false;
            case 2:
                if (!Context.IsPlayerFree || f.currentLocation is not StardewValley.Locations.MineShaft {mineLevel:120}) return false;
                f.Position=new Vector2(13,6)*64;
                Call("AnswerEcho",f,0,"low");
                Call("AnswerEcho",f,1,"high");
                Check(f.modData[Key+"Pitch"]=="2","actual first two echoes were not accepted");
                f.modData[Key+"OpeningClaim"]=(Game1.Date.TotalDays-1)+"/"+Guid.NewGuid().ToString("N");
                if(host) Call("ProcessOpeningClaims");
                Call("CompleteOpeningClaim");
                Check(!f.modData.ContainsKey(Key+"OpeningClaim") && !Game1.MasterPlayer.modData.ContainsKey(Key+"FarmOpened"),
                    "stale previous-day final claim opened the cave");
                openingPhase[index]=3;
                return false;
            case 3:
                // Submit actual last answers from both owning screens between
                // host processing ticks; neither has observed an active opening.
                if (openingPhase.Any(p=>p<3)) return false;
                if (host && openingSubmissionTick==0)
                {
                    uint shift=(7u-ticks%6u)%6u;
                    openingSubmissionTick=ticks+shift+6;
                }
                if (openingSubmissionTick==0 || ticks<openingSubmissionTick) return false;
                Check(ticks<openingSubmissionTick+5,"owning screens missed simultaneous opening-claim window");
                Check(!Game1.MasterPlayer.modData.ContainsKey(Key+"FarmOpened"),"opening resolved before concurrent submissions");
                Call("AnswerEcho",f,2,"middle");
                Check(f.modData.ContainsKey(Key+"OpeningClaim") && !f.modData.ContainsKey(Key+"Opened"),
                    "actual final answer bypassed host arbitration");
                openingPhase[index]=4;
                log("actual opening claim submitted");
                return false;
            case 4:
                if (!Game1.MasterPlayer.modData.ContainsKey(Key+"FarmOpened")) return false;
                Call("CompleteOpeningClaim");
                Call("SyncInvestigation");
                openingWinner[index]=(bool)Call("ConfirmedOpener",f)!;
                if (openingWinner[index])
                    Check(f.modData.ContainsKey(Key+"Opened") && f.Items.CountId("(O)337")==1 && f.Items.CountId("(O)848")==1,
                        "confirmed opener proof/payment incorrect");
                else
                {
                    if (f.modData.ContainsKey(Key+"RefundForkBar") || f.modData.ContainsKey(Key+"RefundForkShards")) return false;
                    Check(!f.modData.ContainsKey(Key+"Opened") && f.Items.CountId("(O)337")==2 && f.Items.CountId("(O)848")==6,
                        "losing claimant retained proof or lost unused commission");
                    Call("SyncInvestigation");
                    Check(f.Items.CountId("(O)337")==2 && f.Items.CountId("(O)848")==6,
                        "loser's actual commission refunded twice");
                }
                Check(!f.modData.ContainsKey(Key+"OpeningClaim"),"claim remained after decision acknowledgment");
                openingPhase[index]=5;
                log("opening winner="+openingWinner[index]);
                return false;
            case 5:
                if (openingPhase.Any(p=>p<5)) return false;
                if (host && !arbitrationRestoring)
                {
                    Check(openingWinner.Count(w=>w)==1,"simultaneous actual final claims did not choose exactly one winner");
                    // Keep physical access while removing personal test effects,
                    // then exercise legacy migration + fresh guest progression.
                    f.modData[Key+"FarmOpened"]="1";
                    arbitrationRestoring=true;
                }
                if (!arbitrationRestoring || !Game1.MasterPlayer.modData.TryGetValue(Key+"FarmOpened",out var marker) || marker!="1") return false;
                var saved=openingFixtures[index]!;
                foreach(string k in f.modData.Keys.Where(OpeningFixtureMarker).Where(k=>k!=Key+"FarmOpened").ToArray()) f.modData.Remove(k);
                foreach(var (k,v) in saved.Markers) f.modData[k]=v;
                foreach(string k in f.craftingRecipes.Keys.Where(k=>!saved.Recipes.Contains(k)).ToArray()) f.craftingRecipes.Remove(k);
                foreach(string letter in new[]{"Invitation","Echoes","Fork"})
                { f.mailbox.Remove(Prefix+letter); f.mailForTomorrow.Remove(Prefix+letter); }
                foreach(string id in f.questLog.Select(q=>q.id.Value).Where(id=>id.StartsWith(Prefix,StringComparison.Ordinal)).ToArray()) f.removeQuest(id);
                for(int i=0;i<saved.Inventory.Length;i++) f.Items[i]=saved.Inventory[i];
                f.experiencePoints[3]=saved.Xp;
                f.deepestMineLevel=saved.DeepestMine;
                if(!saved.VisitedCaldera) f.locationsVisited.Remove(saved.Caldera);
                Game1.warpFarmer(saved.Location,(int)saved.Tile.X,(int)saved.Tile.Y,2);
                openingPhase[index]=6;
                return false;
            case 6:
                if (!Context.IsPlayerFree || f.currentLocation.NameOrUniqueName!=openingFixtures[index]!.Location) return false;
                openingPhase[index]=7;
                return false;
            case 7:
                if (openingPhase.Any(p=>p<7)) return false;
                arbitrationRestored=true;
                return true;
            default: return false;
        }
    }

    private static void CheckRemoteSupportBlast(Farmer host,Farmer actor,bool qualified)
    {
        // Actual native GameLocation.destroyObject runs on the host with the
        // connected farmhand as bomb owner. Force the deferred world-blast
        // route as well so credit follows the actor even after a queued hit.
        var mineral=Enum.GetValues(Type.GetNestedType("Mineral",BindingFlags.NonPublic)!).GetValue(0)!;
        var room=new GameLocation((string)Call("MapAsset",2,mineral)!,Id+"_L");
        Call("Populate",room,2,mineral);
        var layout=Call("LayoutOf",room)!;
        var center=((Vector2[])layout.GetType().GetProperty("Centers")!.GetValue(layout)!)[0];
        var rim=(Vector2[])Type.GetField("Rim",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        string At(string key,Vector2 tile)=>Key+key+"/"+(int)tile.X+"/"+(int)tile.Y;
        room.modData[Key+"Geology"]="0";
        room.modData[At("Trait",center)]="Pristine";
        room.modData[At("Kit",center+rim[0])]="2";
        room.modData[At("Kit",center+rim[1])]="3";
        var hostMarkers=new[]{"Notes/Mining/kit.Anchor","Notes/Mining/kit.Gold"};
        var oldNotes=hostMarkers.Select(k=>host.modData.ContainsKey("NsTut.ValleySkills/"+k)).ToArray();
        bool oldFuse=host.modData.ContainsKey(Key+"Done/Fuse");
        room.modData[Key+"MiningTurn"]="deferred";
        room.destroyObject(center,actor);
        Check(room.objects.ContainsKey(center) && (int)Call("Stability",room)! == 100,"remote bomb did not defer");
        room.modData.Remove(Key+"MiningTurn");
        Call("UpdateTurns");
        Check(!room.objects.ContainsKey(center) && !room.modData.ContainsKey(At("Kit",center+rim[0]))
            && (int)Call("Stability",room)! == 99,"actual deferred remote fuse did not protect core");
        Check(hostMarkers.Select(k=>host.modData.ContainsKey("NsTut.ValleySkills/"+k)).SequenceEqual(oldNotes)
            && host.modData.ContainsKey(Key+"Done/Fuse")==oldFuse,"remote bomb credited the host");
        string outcome=Key+"RemoteGearEffect/"+actor.UniqueMultiplayerID+"/";
        Check(host.modData[outcome+"Fuse"]==(qualified?"2":"1") && host.modData[outcome+"Gold"]=="1",
            "remote effect outcome incorrectly classified actor rank or bomb resonance");
        // Replaying the same now-empty tile must not mint an additional credit.
        room.destroyObject(center,actor);
        Check(host.modData[outcome+"Fuse"]==(qualified?"2":"1"),"duplicate remote blast changed outcome");
    }

    private static void CompleteQualifiedGold(Farmer f)
    {
        var mineral=Enum.GetValues(Type.GetNestedType("Mineral",BindingFlags.NonPublic)!).GetValue(0)!;
        var room=new GameLocation((string)Call("MapAsset",2,mineral)!,Id+"_L");
        Call("Populate",room,2,mineral);
        var layout=Call("LayoutOf",room)!;
        var center=((Vector2[])layout.GetType().GetProperty("Centers")!.GetValue(layout)!)[0];
        var rim=(Vector2[])Type.GetField("Rim",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        room.modData[Key+"Geology"]="0";
        room.modData[Key+"Trait/"+(int)center.X+"/"+(int)center.Y]="Pristine";
        var support=center+rim[0];
        room.modData[Key+"Kit/"+(int)support.X+"/"+(int)support.Y]="3";
        Call("ResolveHit",room,center,-1,f,false);
        Check(f.modData.ContainsKey(Key+"Done/Gold"),"qualified hand-mined resonance was not credited");
    }

    private static void CheckEarlyAllyGearEffects(IModHelper helper,Farmer f)
    {
        // A remote ally can install high-rank supports. Trigger their actual
        // effect through ResolveHit on a disposable populated chamber, without
        // changing the real root chamber or waiting for periodic observation.
        var mineral=Enum.GetValues(Type.GetNestedType("Mineral",BindingFlags.NonPublic)!).GetValue(0)!;
        var room=new GameLocation((string)Call("MapAsset",2,mineral)!,Id+"_L");
        Call("Populate",room,2,mineral);
        var layout=Call("LayoutOf",room)!;
        var center=((Vector2[])layout.GetType().GetProperty("Centers")!.GetValue(layout)!)[0];
        var rim=(Vector2[])Type.GetField("Rim",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        string At(string key,Vector2 tile)=>Key+key+"/"+(int)tile.X+"/"+(int)tile.Y;
        room.modData[Key+"Geology"]="0";
        room.modData[At("Trait",center)]="Pristine";
        room.modData[At("Kit",center+rim[0])]="2"; // Topaz Fuse
        room.modData[At("Kit",center+rim[1])]="3"; // Gold Resonator
        Check(!f.modData.ContainsKey(Notes+"kit.Anchor") && !f.modData.ContainsKey(Notes+"kit.Gold"),
            "early ally-gear encounter fixture already discovered");
        Call("ResolveHit",room,center,-1,f,false);
        Check(!room.modData.ContainsKey(At("Kit",center+rim[0])) &&
            room.modData.ContainsKey(At("Kit",center+rim[1])) &&
            (int)Call("Stability",room)! == 99,"actual fuse/resonator effects were not exercised");
        foreach(string note in new[]{"kit.Anchor","kit.Gold"})
            Check(f.modData.ContainsKey(Notes+note) && f.modData.ContainsKey(Pending+note) && !NoteVisible(helper,note),
                "actual ally support did not retain a hidden early discovery "+note);
        Check(!f.modData.ContainsKey(Key+"Done/Fuse") && !f.modData.ContainsKey(Key+"Done/Gold"),
            "actual low-rank support use consumed personal quest reward");
    }

    private static void CheckUnusedCommission(Farmer f)
    {
        var original = f.Items.ToArray();
        try
        {
            // The ticket represents a commission accepted locally before the
            // replicated farm opening arrived. Test exact remaining quantities
            // across several retries, including a full and partially empty bag.
            for (int n=0;n<f.MaxItems;n++) f.Items[n]=ItemRegistry.Create("(O)388",999);
            f.Items[0]=ItemRegistry.Create("(O)337",998);
            f.Items[1]=ItemRegistry.Create("(O)848",999);
            f.modData[Key+"ForkDay"]=Game1.Date.TotalDays.ToString();
            f.modData[Key+"Pitch"]="1";
            f.mailbox.Add(Prefix+"Echoes");
            f.mailForTomorrow.Add(Prefix+"Fork");
            Call("SyncInvestigation");
            Check(f.Items.CountId("(O)337")==999 && f.Items.CountId("(O)848")==999,
                "unused commission did not restore fitting portion");
            Check(!f.modData.ContainsKey(Key+"ForkDay") && !f.modData.ContainsKey(Key+"Pitch")
                && f.modData[Key+"RefundForkShards"]=="5"
                && !f.mailbox.Contains(Prefix+"Echoes") && !f.mailForTomorrow.Contains(Prefix+"Fork"),
                "interrupted order progress/mail not retired");
            Call("SyncInvestigation");
            Check(f.Items.CountId("(O)337")==999 && f.modData[Key+"RefundForkShards"]=="5",
                "reconcile repeated already-returned bar");
            f.Items[1].Stack=997;
            Call("SyncInvestigation");
            Check(f.Items.CountId("(O)848")==999 && f.modData[Key+"RefundForkShards"]=="3",
                "partial shard refund did not retain remaining count");
            f.Items[2]=null;
            Call("SyncInvestigation");
            Check(f.Items.CountId("(O)848")==1002 && !f.modData.ContainsKey(Key+"RefundForkShards"),
                "remaining shards not refunded after freeing space");
            Call("SyncInvestigation");
            Check(f.Items.CountId("(O)337")==999 && f.Items.CountId("(O)848")==1002,
                "unused commission refunded more than once");
        }
        finally
        {
            for (int n=0;n<original.Length;n++) f.Items[n]=original[n];
        }
    }

    private static void CheckLessonReward(Farmer f,string id,int reward)
    {
        var q=f.questLog.FirstOrDefault(q=>q.id.Value==Prefix+id);
        Check(q!=null && q.completed.Value && q.moneyReward.Value==reward,
            "personal quest did not retain its reward: "+id);
    }

    public void Tick(IModHelper helper, uint ticks)
    {
        string path = Path.Combine(helper.DirectoryPath,"coop.txt");
        void Log(string message) => File.AppendAllText(path, $"{ticks} {Context.ScreenId} {message}\n");
        try
        {
            if (!launched && Context.IsWorldReady && ticks > 300 && Context.IsMainPlayer)
            {
                File.WriteAllText(path,"");
                launched = true;
                Log("Launching " + Game1.getFarm().buildings.Count);
                GameRunner.instance.AddGameInstance(PlayerIndex.Two);
                return;
            }
            if (!launched) return;
            if (ticks % 90 == 0) Log($"{Game1.gameMode} {Context.IsWorldReady} {Game1.currentLocation?.Name} {Game1.activeClickableMenu?.GetType().Name} {TitleMenu.subMenu?.GetType().Name} {Game1.getOnlineFarmers().Count()}");
            if (!Context.IsMainPlayer && (Game1.activeClickableMenu as FarmhandMenu ?? TitleMenu.subMenu as FarmhandMenu) is {} menu && menu.MenuSlots.Count > 0 && !menu.approvingFarmhand)
            {
                Log("join");
                menu.MenuSlots[0].Activate();
            }
            bool host = Context.IsMainPlayer;
            if (host && (ticks > 4800 || failed || visited)) { Log(visited && !failed ? "PASS" : "FAIL"); Game1.game1.Exit(); return; }
            if (!Context.IsWorldReady || Game1.getOnlineFarmers().Count() < 2 || Game1.fadeToBlack || Game1.locationRequest != null) return;
            var f = Game1.player;
            int index = Context.ScreenId;
            if (Game1.activeClickableMenu is CharacterCustomization)
            {
                f.Name="Coop";
                f.isCustomized.Value=true;
                Game1.exitActiveMenu();
                f.CanMove=true;
            }
            if (!OpeningRace(f,index,host,ticks,Log)) return;
            if (collapse)
            {
                if (f.currentLocation.Name == "Hospital" && f.stats.TimesUnconscious > 0) rescued[index] = true;
                visited = rescued.All(r => r);
                return;
            }
            if (host)
            {
                var actor=Game1.getOnlineFarmers().First(p=>p!=f);
                if (remoteLowBlastRequested && !remoteLowBlastSent && actor.experiencePoints[3]==0)
                {
                    CheckRemoteSupportBlast(f,actor,false);
                    remoteLowBlastSent=true;
                }
                if (remoteHighBlastRequested && !remoteHighBlastSent && actor.experiencePoints[3]>=69000)
                {
                    CheckRemoteSupportBlast(f,actor,true);
                    remoteHighBlastSent=true;
                }
            }
            if (host && collapseTravelTarget && !targetCollapsed && Game1.getLocationFromName(Id+"_L") is { } target)
            {
                target.modData[Key+"Change/DelayedTargetTest"]="-100";
                targetCollapsed=true;
            }
            if (host && lowRankMineStarted && Game1.getLocationFromName(Id+"_R") is { } branch
                && !branch.objects.ContainsKey(lowRankVeinTile)) lowRankMineObserved=true;
            if (ticks < until[index]) return;
            if (!host && phase[index] == 1 && !benchChecked)
            {
                Check(Game1.activeClickableMenu?.GetType().Name == "StationMenu", "farmhand bench reservation " + Game1.activeClickableMenu?.GetType().Name);
                Game1.exitActiveMenu();
                benchChecked=true;
                until[index]=ticks+90;
                return;
            }
            if (!host && phase[index] == 5 && Game1.activeClickableMenu is DialogueBox travelDialog)
            {
                Check(f.currentLocation.Name == Id,"farmhand warped while menu open");
                // Wait for the genuine host response, then exercise more than
                // the reply timeout's worth of update ticks while UI is busy.
                var pending = Type.GetField("PendingTravel",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
                var value = pending.GetType().GetProperty("Value")!;
                var journey = value.GetValue(pending)!;
                var replyField = journey.GetType().GetField("Reply",BindingFlags.Instance|BindingFlags.NonPublic)!;
                if (replyField.GetValue(journey) is not { } reply) return;
                for (int i=0;i<650;i++) Call("CompleteTravel");
                Check(ReferenceEquals(value.GetValue(pending),journey) && ReferenceEquals(replyField.GetValue(journey),reply),
                    "accepted journey expired during a long menu");
                Check(f.currentLocation.Name == Id,"farmhand warped during long menu");
                var hypothetical = new GameLocation(f.currentLocation.mapPath.Value,Id+"_R");
                hypothetical.modData[Key+"Day"]=Game1.Date.TotalDays.ToString();
                Check(!(bool)Call("KnownTargetClosed",hypothetical,Game1.Date.TotalDays)! &&
                    (bool)Call("EntryAvailable",hypothetical)!,"fresh target was rejected");
                hypothetical.modData[Key+"Change/Test"]="-100";
                Check((bool)Call("KnownTargetClosed",hypothetical,Game1.Date.TotalDays)! &&
                    !(bool)Call("KnownTargetClosed",hypothetical,Game1.Date.TotalDays+1)!,
                    "known collapsed target or stale target day mishandled");
                Check(!(bool)Call("EntryAvailable",hypothetical)!,
                    "zero-stability entrance accepted before host seal");
                Check(!(bool)Call("KnownTargetClosed",null!,Game1.Date.TotalDays)!,
                    "a branch not yet synchronized must not block a host-approved warp");
                if (!targetCollapsed)
                {
                    collapseTravelTarget=true;
                    return;
                }
                delayedJourney=journey;
                travelDialog.exitThisMenu();
                Game1.dialogueUp=false;
                f.CanMove=true;
                var initialRequest=journey.GetType().GetField("Request",BindingFlags.Instance|BindingFlags.NonPublic)!;
                var firstRequest=initialRequest.GetValue(journey);
                if (Context.IsPlayerFree)
                {
                    Call("CompleteTravel");
                    var nextJourney=value.GetValue(pending)!;
                    Check(!ReferenceEquals(nextJourney,journey) || !ReferenceEquals(initialRequest.GetValue(nextJourney),firstRequest),
                        "departure retained stale host request after menu");
                }
                until[index] = ticks + 90;
                return;
            }
            if (!Context.IsPlayerFree) return;
            void Next() { Log($"stage {phase[index]}"); phase[index]++; until[index]=ticks+90; }
            switch (phase[index])
            {
                case 0:
                    f.experiencePoints[3] = host ? 87500 : 0;
                    if (host)
                    {
                        f.modData[Key+"Opened"]="1";
                        Call("RefreshSharedEntrance");
                        Check(f.modData.ContainsKey(Key+"FarmOpened"),"legacy personal opener migrated to farm unlock");
                        // Physical access persists even when the original
                        // owner's personal progress/marker is unavailable.
                        f.modData.Remove(Key+"Opened");
                        Check((bool)Type.GetProperty("SharedEntranceOpen",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!,
                            "farm access survives absent legacy marker");
                        f.modData[Key+"Opened"]="1";
                    }
                    else
                    {
                        if (!Game1.MasterPlayer.modData.TryGetValue(Key+"FarmOpened",out var marker) || marker!="1") return;
                        f.modData.Remove(Key+"Opened");
                    }
                    if(host)
                    {
                        var hand=Game1.getOnlineFarmers().First(p=>p!=f);
                        CheckRemoteBlastProfessions(f, hand);
                        benchTile=hand.Tile + Vector2.UnitX;
                        grinderTile=hand.Tile - Vector2.UnitX;
                        void Place(string name,Vector2 tile)
                        {
                            var machine = (StardewValley.Object)ItemRegistry.Create("(BC)"+Prefix+name);
                            var location = hand.currentLocation;
                            location.objects[tile]=machine;
                            machine.TileLocation=tile;
                            machine.Location=location;
                        }
                        Place("JewelersBench",benchTile);
                        Place("OreGrinder",grinderTile);
                        var oldBench = hand.currentLocation.objects[benchTile];
                        oldBench.modData["NsTut.FaultLines/Reservation"] = "interrupted";
                        Type.Assembly.GetType("FaultLines.BenchAccess")!
                            .GetMethod("RecoverReservation",BindingFlags.Static|BindingFlags.NonPublic)!
                            .Invoke(null,new object[]{oldBench});
                        Check(!oldBench.modData.ContainsKey("NsTut.FaultLines/Reservation"),"stale reservation recovered");
                        // Only the custom manual stations have BenchAccess
                        // reservations; the Ore Grinder uses the native machine path.
                        var oldGrinder = oldBench;
                        oldGrinder.MinutesUntilReady = 0;
                        oldGrinder.heldObject.Value = (StardewValley.Object)ItemRegistry.Create("(O)388", 3);
                        oldGrinder.readyForHarvest.Value = false;
                        oldGrinder.modData["NsTut.FaultLines/Reservation"] = "interrupted";
                        Type.Assembly.GetType("FaultLines.BenchAccess")!
                            .GetMethod("RecoverReservation",BindingFlags.Static|BindingFlags.NonPublic)!
                            .Invoke(null,new object[]{oldGrinder});
                        Check(oldGrinder.readyForHarvest.Value && oldGrinder.heldObject.Value?.Stack == 3,
                            "stale harvest reservation restored existing output");
                        oldGrinder.heldObject.Value = null;
                        oldGrinder.readyForHarvest.Value = false;
                        var rootRoom = Game1.getLocationFromName(Id);
                        rootRoom.modData[Key+"MiningTurn"] = "interrupted";
                        Call("RecoverMiningTurn",rootRoom);
                        Check(!rootRoom.modData.ContainsKey(Key+"MiningTurn"),"stale mining grant recovered");
                    }
                    else
                    {
                        if(!f.currentLocation.objects.TryGetValue(benchTile,out var bench)) return;
                        f.Position=(benchTile-Vector2.UnitX)*64;
                        var grinder=f.currentLocation.objects[grinderTile];
                        f.Items[0]=ItemRegistry.Create("(O)378",4);
                        f.Items[1]=ItemRegistry.Create("(O)390");
                        Check(grinder.PlaceInMachine(grinder.GetMachineData(),f.Items[0],false,f,false,false)
                            && f.Items[0]==null && f.Items[1]==null,"farmhand grinder");
                        OpenBench(bench);
                    }
                    Next();
                    break;
                case 1:
                    if(host)
                    {
                        Check(f.currentLocation.Name!=Id && !f.modData.ContainsKey(Notes+"stability"),
                            "host must not enter before the farmhand-first test");
                        var cabin=Game1.getOnlineFarmers().First(p=>p!=f).currentLocation;
                        if(!benchChecked) return;
                        Check(cabin.objects[grinderTile].heldObject.Value?.ItemId == Prefix+"CopperDust","replicated grinder output");
                        // The client removes the reservation on the next update and it replicates back to the host.
                        if (cabin.objects[benchTile].modData.ContainsKey("NsTut.FaultLines/Reservation"))
                        {
                            Check(ticks < until[1]+90,"bench release timeout");
                            return;
                        }
                        ready=true;
                    }
                    else
                    {
                        if(!ready) return;
                        Check(!f.modData.ContainsKey(Notes+"stability"),"discovery leaked from host");
                        Check(Game1.MasterPlayer.modData.ContainsKey(Key+"FarmOpened"),"farmwide opening not replicated");
                        Check(!f.modData.ContainsKey(Key+"Opened") && f.experiencePoints[3]==0,"guest started unqualified");
                        CheckUnusedCommission(f);
                        Game1.enterMine(120);
                    }
                    Next();
                    break;
                case 2:
                    if(host)
                    {
                        if (!hostEntered)
                        {
                            if (!f.modData.ContainsKey(Key+"Taught")) return;
                            Check(f.currentLocation.Name!=Id && !f.modData.ContainsKey(Notes+"stability"),
                                "remote first visit did not remain independent of host presence");
                            var mineral = Enum.GetValues(Type.GetNestedType("Mineral",BindingFlags.NonPublic)!).GetValue(0)!;
                            var nextRoom = new GameLocation((string)Call("MapAsset",2,mineral)!,Id);
                            Call("Populate",nextRoom,2,mineral);
                            Check(!nextRoom.modData.ContainsKey(Key+"Lesson"),"farmhand-first visit regenerated the tutorial");
                            Game1.warpFarmer(Id,12,9,2);
                            hostEntered=true;
                            until[index]=ticks+90;
                            return;
                        }
                        Check(f.currentLocation.Name==Id && f.modData.ContainsKey(Notes+"stability"),"host arrival");
                        if(!contested && miningStep==2 && f.currentLocation.modData.ContainsKey(Key+"MiningTurn"))
                        {
                            Check(f.currentLocation.modData.ContainsKey(Key+"Survey/9/19"),"shared survey");
                            Check(!f.modData.ContainsKey(Notes+"deep"),"remote learning");
                            Check(!f.currentLocation.modData.ContainsKey(Key+"Kit/10/18"),"socket starts empty");
                            // Race the farmhand at the same socket while their grant is active.
                            f.Position=new Vector2(10,17)*64;
                            f.CurrentToolIndex=0;
                            f.Items[0]=ItemRegistry.Create("(O)"+Prefix+"IronBrace");
                            Call("InteractWithDeposit",f.currentLocation,new Vector2(10,18),false);
                            contested=true;
                        }
                        if(!contestedVein && miningStep==5 && f.currentLocation.modData.ContainsKey(Key+"MiningTurn"))
                        {
                            // A host blast must wait for the farmhand's final hit, then find an empty tile.
                            blastTile=f.currentLocation.objects.Pairs.First(p=>p.Value.ItemId==Prefix+"Vein_573").Key;
                            f.currentLocation.destroyObject(veinTile,f);
                            f.currentLocation.destroyObject(blastTile,f);
                            Check(f.currentLocation.objects.ContainsKey(veinTile) && f.currentLocation.objects.ContainsKey(blastTile),
                                "blast bypassed mineral turn");
                            contestedVein=true;
                        }
                        if(!shared) return;
                        Check(contestedVein && !f.currentLocation.objects.ContainsKey(veinTile),"contested mineral removal");
                        Check(!f.currentLocation.objects.ContainsKey(blastTile),"uncontested mineral blast lost");
                        Check(contested && f.Items[0]?.ItemId==Prefix+"IronBrace"
                            && f.currentLocation.modData[Key+"Kit/10/18"]=="0","competing host kept iron brace, farmhand installed timber");
                        Check(f.currentLocation.modData.ContainsKey(Key+"Passages"),"farmhand core shared");
                        Check(f.currentLocation.modData.ContainsKey(Key+"Kit/10/18"), "replicated support");
                        Check(!f.modData.ContainsKey(Notes+"pressure"), "rank alone revealed pressure");
                    }
                    else
                    {
                        if (!guestEntered)
                        {
                            Check(f.currentLocation is StardewValley.Locations.MineShaft {mineLevel:120},
                                "low-skilled farmhand reached entrance");
                            f.Position=new Vector2(13,6)*64;
                            Check((bool)Call("Entrance",f.currentLocation)!,"opened fissure hidden from low-skilled farmhand");
                            Check(Call("NextClue",f)==null,"guest required duplicate investigation");
                            Call("Enter");
                            guestEntered=true;
                            until[index]=ticks+90;
                            return;
                        }
                        if (!guestPromoted)
                        {
                            Check(f.currentLocation.Name==Id && !f.modData.ContainsKey(Key+"Opened") && f.experiencePoints[3]==0,
                                "low-skilled guest could not enter shared cave");
                            Check(f.modData.ContainsKey(Notes+"stability") && f.modData.ContainsKey(Pending+"stability"),
                                "personal encounter not retained for later rank");
                            Check(!NoteVisible(helper,"stability"),"shared access exposed the rank-gated note");
                            int props=f.Items.CountId("(O)"+Prefix+"TimberProp");
                            f.Position=new Vector2(29,27)*64;
                            Call("TakeSupplies",f.currentLocation);
                            Call("Struggle","Collapse","Brace",2);
                            Call("Struggle","Collapse","Brace",2);
                            Check(f.Items.CountId("(O)"+Prefix+"TimberProp")==props
                                && !f.modData.ContainsKey(Key+"Done/Supplies")
                                && !f.modData.ContainsKey(Key+"Done/Collapse")
                                && !f.hasOrWillReceiveMail(Prefix+"Collapse"),
                                "under-ranked guest received personal tutorial supplies");
                            // Personal abilities must still require their own
                            // ranks, even with the shared infrastructure open.
                            f.Items[0]=new StardewValley.Tools.Pickaxe();
                            f.CurrentToolIndex=0;
                            f.Position=new Vector2(9,17)*64;
                            Check((string?)Call("Brace",f.currentLocation,new Vector2(9,18),f)=="Prospecting unlocks at Mining 12.",
                                "farm unlock bypassed personal surveying gate");
                            if (!remoteLowBlastRequested)
                            {
                                CheckEarlyAllyGearEffects(helper,f);
                                // Reset only these test discoveries to prove
                                // the independent host-owned blast path can
                                // discover them on the farmhand's actual screen.
                                foreach(string note in new[]{"kit.Anchor","kit.Gold"})
                                { f.modData.Remove(Notes+note); f.modData.Remove(Pending+note); }
                                remoteLowBlastRequested=true;
                                until[index]=ticks+90;
                                return;
                            }
                            if (!remoteLowBlastSent || !f.modData.ContainsKey(Notes+"kit.Anchor")
                                || !f.modData.ContainsKey(Notes+"kit.Gold")) return;
                            foreach(string note in new[]{"kit.Anchor","kit.Gold"})
                                Check(f.modData.ContainsKey(Pending+note) && !NoteVisible(helper,note),
                                    "remote low-rank blast discovery not retained invisibly "+note);
                            Check(f.modData[Key+"GearEffectAcknowledged/Fuse"]=="1"
                                && f.modData[Key+"GearEffectAcknowledged/Gold"]=="1",
                                "owning farmhand did not acknowledge host blast effects");
                            foreach (string lesson in new[]{"Open","Core","Fuse","Gold"})
                            {
                                Call("Achieve",lesson);
                                Check(!f.modData.ContainsKey(Key+"Done/"+lesson) && !f.hasQuest(Prefix+lesson),
                                    "under-ranked shared encounter consumed personal lesson "+lesson);
                            }
                            f.experiencePoints[3]=30500;
                            // Model an already-qualified guest whose invitation
                            // and rank were recorded before another farmer opens.
                            f.modData[Key+"Done/Invitation"]="1";
                            f.modData[Key+"Done/Rank12"]="1";
                            Call("RefreshLessons");
                            Check(f.hasQuest(Prefix+"Open"),"already-qualified guest did not receive shared entry lesson");
                            Check(NoteVisible(helper,"stability"),"rank qualification did not reveal retained encounter");
                            f.Position=new Vector2(29,27)*64;
                            Call("TakeSupplies",f.currentLocation);
                            Call("Struggle","Collapse","Brace",2);
                            Call("Struggle","Collapse","Brace",2);
                            Check(f.Items.CountId("(O)"+Prefix+"TimberProp")==props+1
                                && f.modData.ContainsKey(Key+"Done/Supplies") && f.hasOrWillReceiveMail(Prefix+"Collapse"),
                                "qualified personal tutorial rewards not available later");
                            Call("TakeSupplies",f.currentLocation);
                            Check(f.Items.CountId("(O)"+Prefix+"TimberProp")==props+1,"starter supply duplicated");
                            Call("Achieve","Open");
                            Check(f.hasQuest(Prefix+"Core"),"core lesson not available after reaching rank");
                            guestPromoted=true;
                            until[index]=ticks+90;
                            return;
                        }
                        Check(f.currentLocation.Name==Id && f.modData.ContainsKey(Notes+"stability"),"farmhand arrival");
                        var room=f.currentLocation;
                        var rim=new Vector2(9,18);
                        // Use the same asynchronous grant path as the action button and tools.
                        switch(miningStep)
                        {
                            case 0:
                                f.Position=new Vector2(9,17)*64;
                                f.Items[0]=new StardewValley.Tools.Pickaxe();
                                f.CurrentToolIndex=0;
                                Call("InteractWithDeposit",room,rim,false);
                                break;
                            case 1:
                                Check(f.modData.ContainsKey(Notes+"deep"),"farmhand survey");
                                f.Items[0]=ItemRegistry.Create("(O)"+Prefix+"MinersSatchel");
                                f.Items[1]=ItemRegistry.Create("(O)"+Prefix+"TimberProp",2);
                                Call("PackGear",f,f.Items[0]);
                                f.Position=new Vector2(10,17)*64;
                                Call("InteractWithDeposit",room,new Vector2(10,18),false);
                                Call("InteractWithDeposit",room,new Vector2(10,18),false);
                                break;
                            case 2:
                                Check(f.Items[0].modData[Key+"Satchel/TimberProp"]=="1","single debit on duplicate farmhand action");
                                f.Position=new Vector2(9,17)*64;
                                f.Items[0]=new StardewValley.Tools.Pickaxe { UpgradeLevel = 4 };
                                for(int i=0;i<4;i++) f.CurrentTool.DoFunction(room,9*64+32,18*64+32,1,f);
                                break;
                            case 3:
                                Check(!room.objects.ContainsKey(rim),"farmhand cleared approach");
                                f.Position=rim*64;
                                for(int i=0;i<4;i++) f.CurrentTool.DoFunction(room,9*64+32,19*64+32,1,f);
                                break;
                            case 4:
                                Check(room.modData.ContainsKey(Key+"Passages"),"farmhand core");
                                CheckLessonReward(f,"Core",150);
                                Check(!room.modData.ContainsKey(Key+"MiningTurn"),"turn released");
                                veinTile=room.objects.Pairs.First(p=>p.Value.ItemId==Prefix+"Vein_559").Key;
                                f.Position=(veinTile-Vector2.UnitY)*64;
                                beforeVeinXp=f.experiencePoints[3];
                                beforeVeinStability=(int)Call("Stability",room)!;
                                for(int i=0;i<2;i++)
                                    f.CurrentTool.DoFunction(room,(int)veinTile.X*64+32,(int)veinTile.Y*64+32,1,f);
                                Check(room.objects.ContainsKey(veinTile),"farmhand bypassed mineral turn");
                                break;
                            default:
                                Check(contestedVein && !room.objects.ContainsKey(veinTile)
                                    && f.experiencePoints[3]==beforeVeinXp+20,"single farmhand mineral payout");
                                Check((int)Call("Stability",room)! ==beforeVeinStability,"loose mineral stress");
                                break;
                        }
                        if(miningStep++ < 5) { until[index]=ticks+90; return; }
                    }
                    Next();
                    break;
                case 3:
                    if(host) return;
                    if (!remoteHighBlastRequested)
                    {
                        Check(f.modData.ContainsKey(Pending+"deep") && !f.modData.ContainsKey(Pending+"stability"), "rank gate");
                        f.experiencePoints[3]=87500;
                        Check(NoteVisible(helper,"kit.Anchor") && NoteVisible(helper,"kit.Gold"),
                            "qualifying ranks did not reveal actual early ally support encounters");
                        foreach (string lesson in new[]{"Fuse","Gold"})
                        {
                            Check(!f.modData.ContainsKey(Key+"Done/"+lesson), "early encounter lost reward "+lesson);
                            f.addQuest(Prefix+lesson);
                        }
                        expectedDeferredNotices=f.modData.Keys.Count(k=>k.StartsWith(Pending,StringComparison.Ordinal));
                        Check(expectedDeferredNotices>0 && f.modData.ContainsKey(Pending+"deep"),
                            "deep survey was not among deferred encounters");
                        Game1.hudMessages.Clear();
                        remoteHighBlastRequested=true;
                        until[index]=ticks+90;
                        return;
                    }
                    if (!deferredNoticeVerified && !f.modData.ContainsKey(Pending+"deep"))
                    {
                        var miningNotices=Game1.hudMessages.Select(m=>m.message)
                            .Where(m=>m!=null && m.Contains("(Mining)",StringComparison.Ordinal)).ToArray();
                        bool announced=miningNotices.Any(m=>m!.Contains("Deep survey",StringComparison.Ordinal))
                            || miningNotices.Any(m=>m!.Contains(" new field notes",StringComparison.Ordinal)
                                && int.TryParse(m.Split(' ')[0],out int announcedCount)
                                && announcedCount>=expectedDeferredNotices);
                        Check(NoteVisible(helper,"deep") && announced,
                            "deferred Mining notice expected "+expectedDeferredNotices+"; HUD="+string.Join(" | ",miningNotices));
                        deferredNoticeVerified=true;
                    }
                    if (!remoteHighBlastSent || !f.modData.TryGetValue(Key+"GearEffectAcknowledged/Fuse",out string fuseAck)
                        || fuseAck!="2" || !deferredNoticeVerified) return;
                    CheckLessonReward(f,"Fuse",200);
                    Check(!f.modData.ContainsKey(Key+"Done/Gold") && f.modData[Key+"GearEffectAcknowledged/Gold"]=="1",
                        "remote bomb incorrectly awarded hand-mined gold lesson");
                    Call("DeliverRemoteGearEffects");
                    Check(f.questLog.Count(q=>q.id.Value==Prefix+"Fuse" && q.completed.Value)==1,
                        "repeated remote effect delivered duplicate lesson");
                    CompleteQualifiedGold(f);
                    CheckLessonReward(f,"Gold",300);
                    shared=true;
                    f.Position=new Vector2(35,10)*64;
                    Next();
                    break;
                case 4:
                    if(!f.currentLocation.modData.ContainsKey(Key+"Passages")) return;
                    Check(deferredNoticeVerified,"deferred notice was not verified");
                    Game1.hudMessages.Clear();
                    Call("Learn","deep");
                    Check(!f.modData.ContainsKey(Pending+"deep"),"duplicate discovery");
                    f.experiencePoints[3]=0;
                    Check(!f.modData.ContainsKey(Key+"Opened"),"farmhand unexpectedly credited with investigation");
                    Call("Travel", f.currentLocation, 0);
                    var requestType = Type.GetNestedType("TravelRequest",BindingFlags.NonPublic)!;
                    var replyType = Type.GetNestedType("TravelReply",BindingFlags.NonPublic)!;
                    var stale = Activator.CreateInstance(requestType, Guid.NewGuid().ToString("N"),
                        f.currentLocation.Name, Game1.Date.TotalDays - 1, 1)!;
                    var wrongRoom = Activator.CreateInstance(requestType, Guid.NewGuid().ToString("N"),
                        Id+"_R", Game1.Date.TotalDays, 0)!;
                    Check(!(bool)Call("CurrentJourney",stale)! && !(bool)Call("CurrentJourney",wrongRoom)!,
                        "stale room or day cannot complete a travel request");
                    var staleReply = Activator.CreateInstance(replyType, stale, Id+"_R")!;
                    Check(!(bool)Call("AcceptTravelReply",staleReply)!, "stale reply cannot replace active journey");
                    // Simulate an intervening UI which makes Context.IsPlayerFree false.
                    Game1.activeClickableMenu = new DialogueBox("Waiting for the chamber...");
                    Next();
                    break;
                case 5:
                    if (!blockedTravelVerified)
                    {
                        Check(f.currentLocation.Name==Id && !f.modData.ContainsKey(Key+"Opened"),
                            "guest entered collapsed destination after delayed response");
                        if (JourneyPending())
                        {
                            Check(ticks < until[index]+600,"host revalidation never completed: "+JourneyState());
                            return;
                        }
                        var finalReply=JourneyField(delayedJourney!,"Reply");
                        string? rejectedTarget=(string?)finalReply?.GetType().GetProperty("Target")?.GetValue(finalReply);
                        Check(rejectedTarget!=null && (rejectedTarget=="" || (bool)Call("KnownTargetClosed",
                            Game1.getLocationFromName(rejectedTarget),Game1.Date.TotalDays)!),
                            "collapsed route was merely abandoned/timed out, not rejected by host or known snapshot");
                        blockedTravelVerified=true;
                        Log("collapsed left passage rejected; "+JourneyState());
                        f.Position=new Vector2(34,30)*64;
                        Check((bool)Call("AtPassage",f,f.currentLocation,1)!,
                            "right passage fixture is not within interaction reach: "+f.Tile);
                        Call("Travel", f.currentLocation, 1);
                        Check(JourneyPending(),"new right passage request was dropped: "+JourneyState());
                        until[index]=ticks+90;
                        return;
                    }
                    if (!lowRankMineStarted)
                    {
                        if (f.currentLocation.Name==Id && JourneyPending())
                        {
                            Check(ticks < until[index]+600,"alternate passage did not synchronize: "+JourneyState());
                            return;
                        }
                        Check(f.experiencePoints[3]==0 && !f.modData.ContainsKey(Key+"Opened"),"shared travel changed personal progression");
                        Check(f.currentLocation.Name==Id+"_R" && f.currentLocation.objects.Pairs.Count(p => p.Value.modData.ContainsKey(Key+"Node"))==36,
                            "branch " + f.currentLocation.Name + " "+JourneyState()
                                +" HUD="+string.Join(" | ",Game1.hudMessages.Select(m=>m.message)));
                        lowRankVeinTile=f.currentLocation.objects.Pairs.First(p=>p.Value.ItemId.StartsWith(Prefix+"Vein_")).Key;
                        f.Position=(lowRankVeinTile-Vector2.UnitY)*64;
                        f.Items[0]=new StardewValley.Tools.Pickaxe { UpgradeLevel=4 };
                        f.CurrentToolIndex=0;
                        for(int i=0;i<4;i++) f.CurrentTool.DoFunction(f.currentLocation,(int)lowRankVeinTile.X*64+32,(int)lowRankVeinTile.Y*64+32,1,f);
                        lowRankMineStarted=true;
                        until[index]=ticks+90;
                        return;
                    }
                    if(!lowRankMineObserved) return;
                    Check(!f.currentLocation.objects.ContainsKey(lowRankVeinTile) && f.experiencePoints[3]==20,
                        "low-ranked farmhand's shared vein payout was missing or duplicated");
                    Game1.warpFarmer(Id,12,9,2);
                    Next();
                    break;
                case 6:
                    Check(f.currentLocation.Name==Id,"farmhand return");
                    f.currentLocation.modData[Key+"Change/Test"]="-100";
                    collapse=true;
                    Next();
                    break;
            }
        }
        catch(Exception ex) { Log(ex.ToString());failed=true; }
    }
}
