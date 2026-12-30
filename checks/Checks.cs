using Microsoft.Xna.Framework;


using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using System.Reflection;
namespace FaultLinesChecks;

public sealed class Checks : Mod
{

    private readonly UpperFaultsChecks upper = new();
    private readonly CoopChecks coop = new();
    private bool booted,opened;
    public override void Entry(IModHelper helper)
    {
        if (!File.Exists(Path.Combine(helper.DirectoryPath,"run-in-sandbox"))) return;
        if(File.Exists(Path.Combine(helper.DirectoryPath,"capture-notes")))
        {
            int frames=0;
            helper.Events.Display.Rendered+=(_,e)=>{
                if(Game1.activeClickableMenu is not GameMenu gm || gm.GetCurrentPage()?.GetType().Name!="Journal" || ++frames%15!=0) return;
                if(Game1.game1.uiScreen is not {} screen) return;
                using var file=File.Create(Path.Combine(helper.DirectoryPath,"notes.png"));
                screen.SaveAsPng(file,screen.Width,screen.Height);
            };
        }
        helper.Events.GameLoop.UpdateTicked += (_,e)=>{
            if(booted) Game1.saveOnNewDay=false;
            if(!booted && e.Ticks>130 && Game1.activeClickableMenu is TitleMenu)
            {
                booted=true;
                if (File.Exists(Path.Combine(helper.DirectoryPath,"run-coop"))) Game1.startingCabins=1;
                Game1.game1.loadForNewGame(false);
                Game1.saveOnNewDay=false;
                Game1.player.eventsSeen.Add("60367");
                Game1.player.currentLocation=Utility.getHomeOfFarmer(Game1.player);
                Game1.player.Position=new Vector2(9,9)*64;
                Game1.player.isInBed.Value=true;
                Game1.player.Name="Tester";
                Game1.player.farmName.Value="Skills sandbox";
                Game1.player.mailReceived.Add("button_tut_1");
                Game1.player.mailReceived.Add("button_tut_2");
                Game1.NewDay(0);
                Game1.exitActiveMenu();
                Game1.setGameMode(3);
            }
            if (booted && File.Exists(Path.Combine(helper.DirectoryPath, "run-coop")))
            {
                coop.Tick(helper,e.Ticks);
                return;
            }
            if (booted && File.Exists(Path.Combine(helper.DirectoryPath, "run-upper-faults")))
            {
                upper.Tick(helper, e.Ticks);
                return;
            }
            if(booted && !opened && Context.IsWorldReady && e.Ticks>260 && Game1.activeClickableMenu==null && !Game1.fadeToBlack)
            {
                opened=true;
                var f=Game1.player;
                try {
                    const string prefix="NsTut.FaultLines_";
                    void Check(bool val,string msg){if(!val)throw new Exception(msg);}
                    var all=CraftingRecipe.craftingRecipes;
                    Check(!all.Keys.Any(n=>n.StartsWith("Transmute")),"transmutation");
                    var keys=all.Keys.Where(k=>k.StartsWith(prefix)).ToArray();
                    Check(keys.Length==8,"recipes "+keys.Length);
                    var learn=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("FaultLines.Production")).First(t=>t!=null)!.GetMethod("LearnRecipes",BindingFlags.Static|BindingFlags.NonPublic)!;
                    foreach(int rank in new[]{3,4,6,7}){
                        f.miningLevel.Value=rank;
                        learn.Invoke(null,new object[]{f});
                        Check(keys.Count(k=>f.craftingRecipes.ContainsKey(k))==(rank<4?0:rank<7?1:2),"retroactive "+rank);
                    }
                    var def=learn.DeclaringType!.Assembly.GetType("FaultLines.Stations")!;
                    var station=def.GetProperty("Jeweler")!.GetValue(null)!;
                    var recipes=(Array)station.GetType().GetProperty("Recipes")!.GetValue(station)!;
                    var production=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("NsTut.Automation.Production")).First(t=>t!=null)!;
                    var transfer=production.GetMethod("TryMove")!;
                    bool Move(StardewValley.Object from,StardewValley.Object to)=>(bool)transfer.Invoke(null,new object?[]{from,to,null,null})!;
                    StardewValley.Object Bench(){
                        var obj=(StardewValley.Object)new CraftingRecipe(prefix+"JewelersBench",false).createItem();
                        var tile=f.Tile+new Vector2(1,0);
                        Game1.currentLocation.objects.Remove(tile);
                        Game1.currentLocation.objects.Add(tile,obj);
                        obj.TileLocation=tile;obj.Location=Game1.currentLocation;
                        return obj;
                    }
                    var designs=recipes.Cast<object>().ToDictionary(r=>(string)r.GetType().GetProperty("Key")!.GetValue(r)!);
                    bool Act(string method,StardewValley.Object obj,string? key)=>
                        (bool)def.GetMethod(method)!.Invoke(null,new object?[]{obj,key==null?null:designs[key]})!;
                    var b=Bench();
                    var access=def.Assembly.GetType("FaultLines.BenchAccess")!;
                    void Interact(StardewValley.Object obj)=>access.GetMethod("Interact",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{obj});
                    bool Reserved(StardewValley.Object obj)=>(bool)access.GetMethod("Reserved",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{obj})!;
                    var chest=new StardewValley.Objects.Chest(true);
                    chest.addItem(ItemRegistry.Create("(O)334",3));
                    chest.addItem(ItemRegistry.Create("(O)66",3));
                    f.miningLevel.Value=4;
                    Check(!Act("Pin",b,"AmethystPendant"),"locked");
                    foreach(bool controller in new[]{false,true})
                    {
                        f.miningLevel.Value=10;
                        Check(Act("Pin",b,"DiamondDiadem"),"pin diadem");
                        f.miningLevel.Value=1;
                        f.Items[0]=ItemRegistry.Create("(O)337");
                        f.Items[1]=ItemRegistry.Create("(O)72");
                        Check(!b.performObjectDropInAction(f.Items[0],true,f) &&
                              !b.performObjectDropInAction(f.Items[0],false,f) && b.heldObject.Value==null &&
                              f.Items[0]?.Stack==1 && f.Items[1]?.Stack==1,"held action bypassed locked pin");
                        f.Items[0]=f.Items[1]=null;
                        Interact(b);
                        var editor=Game1.activeClickableMenu!;
                        editor.receiveKeyPress(Microsoft.Xna.Framework.Input.Keys.Enter);
                        Check(Reserved(b) && b.heldObject.Value==null,"locked craft refused");
                        if(controller) editor.receiveGamePadButton(Microsoft.Xna.Framework.Input.Buttons.Y);
                        else editor.receiveKeyPress(Microsoft.Xna.Framework.Input.Keys.Space);
                        Check(!Reserved(b) && def.GetMethod("Fixed")!.Invoke(null,new object[]{b})==null,"clear locked pin");
                        Check(!Act("Pin",b,"DiamondDiadem"),"locked re-pin refused");
                    }
                    f.miningLevel.Value=4;
                    Check(!Move(chest,b),"manual auto loaded");
                    Interact(b);
                    Check(Reserved(b) && Game1.activeClickableMenu?.GetType().Name=="StationMenu","bench menu");
                    Game1.activeClickableMenu!.receiveKeyPress(Microsoft.Xna.Framework.Input.Keys.Space);
                    Check(!Reserved(b) && Game1.activeClickableMenu==null && def.GetMethod("Fixed")!.Invoke(null,new object[]{b})!=null,"menu pin");
                    Check(b.GetMachineData().AdditionalConsumedItems[0].ItemId=="(O)68","fixed input");
                    Check(!Move(chest,b) && chest.Items[0].Stack==3,"substitution");
                    chest.addItem(ItemRegistry.Create("(O)68",2));
                    Interact(b);
                    Check(Reserved(b) && !Move(chest,b),"pipe waits for menu");
                    Game1.activeClickableMenu!.exitThisMenu();
                    Check(!Reserved(b),"close releases bench");
                    Check(Move(chest,b) && b.heldObject.Value?.ItemId==prefix+"TopazCuff" && b.MinutesUntilReady==160,"pipe");
                    Check(chest.Items[0].Stack==2 && chest.Items[1].Stack==3 && chest.Items[2].Stack==1,"pipe debit");
                    Check(!Act("Pin",b,null),"busy pinned");
                    b.MinutesUntilReady=0;b.readyForHarvest.Value=true;
                    var storage=new StardewValley.Objects.Chest(true);
                    // Simulate a granted farmhand pickup before the client has replied.
                    var hidden=BindingFlags.Static|BindingFlags.NonPublic;
                    var screens=access.GetField("Screens",hidden)!.GetValue(null)!;
                    var screen=screens.GetType().GetProperty("Value")!.GetValue(screens)!;
                    var instance=BindingFlags.Instance|BindingFlags.NonPublic;
                    var ticket=access.GetMethod("Describe",hidden)!.Invoke(null,new object[]{b})!;
                    var lease=Activator.CreateInstance(access.GetNestedType("Lease",BindingFlags.NonPublic)!,ticket,f.UniqueMultiplayerID,b)!;
                    bool Reserve()=> (bool)access.GetMethod("Reserve",instance)!.Invoke(screen,new[]{lease})!;
                    Check(Reserve() && !Reserve(),"exclusive decorative pickup");
                    b.minutesElapsed(10);
                    Check(!b.readyForHarvest.Value && !Move(b,storage),"no pipe extraction during decorative pickup");
                    access.GetMethod("Release",instance)!.Invoke(screen,new[]{lease});
                    Check(b.readyForHarvest.Value && b.heldObject.Value!=null,"cancel restores output");
                    var feedTile=b.TileLocation-new Vector2(0,1);
                    var feed=new StardewValley.Objects.Chest(true){TileLocation=feedTile,Location=Game1.currentLocation};
                    feed.specialChestType.Value=StardewValley.Objects.Chest.SpecialChestTypes.AutoLoader;
                    feed.addItem(ItemRegistry.Create("(O)334",2));
                    feed.addItem(ItemRegistry.Create("(O)68",2));
                    Game1.currentLocation.objects[feedTile]=feed;
                    Check(Move(b,storage)&&storage.Items[0].ItemId==prefix+"TopazCuff","harvest");
                    void UpdateBench()
                    {
                        access.GetMethod("Update",instance)!.Invoke(screen,null);
                        feed.GetMutex().Update(Game1.getOnlineFarmers());
                    }
                    UpdateBench();
                    Check(b.MinutesUntilReady==160 && feed.Items[0].Stack==1 && feed.Items[1].Stack==1,"pipe restarts hopper");
                    b.minutesElapsed(160);
                    Check(Move(b,storage) && storage.Items[0].Stack==2,"second pipe harvest");
                    UpdateBench();
                    Check(b.MinutesUntilReady==160 && !feed.Items.Any(item=>item!=null),"second hopper restart");
                    Game1.currentLocation.objects.Remove(feedTile);
                    b.minutesElapsed(160);
                    for(int i=0;i<f.Items.Count;i++) f.Items[i]=ItemRegistry.Create("(O)388");
                    Interact(b);
                    Check(b.readyForHarvest.Value && !Reserved(b),"full bag restores decorative output");
                    for(int i=0;i<f.Items.Count;i++) f.Items[i]=null;
                    Check(b.checkForAction(f,false) && !b.readyForHarvest.Value && b.heldObject.Value==null &&
                        f.Items.Single(item=>item!=null).ItemId==prefix+"TopazCuff" && !Reserve(),"native pickup uses grant once");
                    for(int i=0;i<f.Items.Count;i++) f.Items[i]=null;
                    Check(Act("Pin",b,null)&&!Move(chest,b),"clear");
                    f.miningLevel.Value=10;
                    var independent=Bench();
                    Check(Act("Pin",independent,"AmethystPendant") && Act("Pin",independent,null),"second bench");
                    Check(Act("Pin",independent,"AmethystPendant"),"pin pendant");
                    f.Items[0]=ItemRegistry.Create("(O)334",3);
                    Check(!Act("CraftOnce",independent,"TopazCuff") && f.Items[0].Stack==3,"missing gem");
                    f.Items[0]=null;
                    var report=(ShippingMenu)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(ShippingMenu));
                    int Group(Item item)=>report.getCategoryIndexForObject(item);
                    Check(Group(ItemRegistry.Create("(O)766"))==ShippingMenu.other_category &&
                        Group(ItemRegistry.Create("(O)517"))==ShippingMenu.other_category,"unrelated shipping groups");
                    var cases=new[]{
                        ("TopazCuff",4,"(O)334","(O)68",160,225),
                        ("QuartzStuds",4,"(O)334","(O)80",110,140),
                        ("EarthCrystalSignet",4,"(O)334","(O)86",140,180),
                        ("AmethystPendant",5,"(O)334","(O)66",180,260),
                        ("MirrorHairpin",5,"(O)335","(O)338",190,275),
                        ("AquamarineBrooch",6,"(O)335","(O)62",240,480),
                        ("FrostfallEarring",6,"(O)335","(O)84",210,315),
                        ("JadeBangle",7,"(O)335","(O)70",260,520),
                        ("CarvedBoneComb",7,"(O)335","(O)881",120,210),
                        ("RubyPendant",8,"(O)336","(O)64",320,800),
                        ("EmberTorc",8,"(O)336","(O)82",270,560),
                        ("EmeraldBrooch",9,"(O)336","(O)60",320,800),
                        ("DiamondDiadem",10,"(O)337","(O)72",840,2800),
                    };
                    Check(designs.Count==cases.Length,"complete bench catalog");
                    foreach(var (key,level,bar,material,minutes,price) in cases){
                        var obj=Bench();
                        f.miningLevel.Value=level-1;
                        f.Items[0]=ItemRegistry.Create(bar);
                        f.Items[1]=ItemRegistry.Create(material);
                        Check(!Act("Pin",obj,key) && !Act("CraftOnce",obj,key) &&
                            f.Items[0]?.Stack==1 && f.Items[1]?.Stack==1,"locked "+key);
                        f.miningLevel.Value=level;
                        var automatic=Bench();
                        var supply=new StardewValley.Objects.Chest(true);
                        supply.addItem(ItemRegistry.Create(bar));
                        Check(Act("Pin",automatic,key) && !Move(supply,automatic) && supply.Items[0]?.Stack==1,"pipe waits "+key);
                        supply.addItem(ItemRegistry.Create(material));
                        Check(Move(supply,automatic) && automatic.heldObject.Value?.ItemId==prefix+key &&
                            automatic.MinutesUntilReady==minutes && !supply.Items.Any(it=>it!=null),"pipe batch "+key);
                        obj=Bench();
                        Check(Act("Pin",obj,key) && obj.GetMachineData().AdditionalConsumedItems.Single().ItemId==material,"pin "+key);
                        f.Items[1]=null;
                        Check(!Act("CraftOnce",obj,key) && f.Items[0]?.Stack==1,"missing secondary "+key);
                        f.Items[1]=ItemRegistry.Create(material);
                        var cost=f.Items[0].sellToStorePrice()+f.Items[1].sellToStorePrice();
                        Check(Act("Pin",obj,key=="TopazCuff"?"QuartzStuds":"TopazCuff"),"pin other");
                        var output=prefix+key;
                        Check(Act("CraftOnce",obj,key)&&obj.heldObject.Value.ItemId==output&&obj.MinutesUntilReady==minutes,"craft "+key);
                        var piece=obj.heldObject.Value;
                        Check(piece.canBeGivenAsGift(),"giftable "+key);
                        var (recipient, taste) = key switch
                        {
                            "AmethystPendant" => ("Abigail",0),
                            "AquamarineBrooch" => ("Emily",0),
                            "FrostfallEarring" => ("Sebastian",0),
                            "EmeraldBrooch" => ("Penny",0),
                            "QuartzStuds" or "RubyPendant" => ("Emily",2),
                            "EarthCrystalSignet" => ("Dwarf",2),
                            "MirrorHairpin" or "DiamondDiadem" => ("Haley",2),
                            "JadeBangle" => ("Caroline",2),
                            "CarvedBoneComb" => ("Penny",2),
                            "TopazCuff" or "EmberTorc" => ("Clint",2),
                            _ => throw new Exception("Missing taste check for "+key)
                        };
                        var reaction=Game1.getCharacterFromName(recipient).getGiftTasteForThisItem(piece);
                        Check(reaction==taste,$"gift taste {recipient} {key}, expected {taste}, got {reaction}");
                        Check(piece.Category!=-28 && piece.getCategoryName()=="Fine Jewelry" &&
                            Group(piece)==ShippingMenu.mining_category,"jewelry group "+key);
                        var legacy=ItemRegistry.Create("(O)"+output);
                        legacy.Category=-28;
                        Check(legacy.getCategoryName()=="Fine Jewelry" && Group(legacy)==ShippingMenu.mining_category,"old jewelry "+key);
                        Check(piece.canBeShipped() && piece.sellToStorePrice()==price && price>cost,"profit "+key);
                        Check(f.Items[0]==null && f.Items[1]==null,"paid "+key);
                        Check(obj.GetMachineData().OutputRules[0].OutputItem[0].ItemId!="(O)"+output,"pin changed "+key);
                    }
                    var diadem=Game1.currentLocation.objects[f.Tile+new Vector2(1,0)];
                    Check(Utility.CalculateMinutesUntilMorning(1840)==840,"diadem bedtime cutoff");
                    int night=Utility.CalculateMinutesUntilMorning(2200);
                    Check(night==640,"night duration");
                    diadem.minutesElapsed(night);
                    Check(!diadem.readyForHarvest.Value && diadem.MinutesUntilReady==200,"morning remainder");
                    diadem.minutesElapsed(200);
                    Check(diadem.readyForHarvest.Value,"morning pickup");
                    var accelerated=Bench();
                    var fairy=ItemRegistry.Create("(O)872");
                    bool AcceptsDust()=>(bool)def.GetMethod("CanApplyFairyDust",BindingFlags.NonPublic|BindingFlags.Static)!
                        .Invoke(null,new object[]{accelerated,fairy})!;
                    Check(!AcceptsDust(),"idle fairy dust");
                    f.Items[0]=ItemRegistry.Create("(O)334");
                    f.Items[1]=ItemRegistry.Create("(O)68");
                    Check(Act("CraftOnce",accelerated,"TopazCuff") && AcceptsDust(),"active fairy dust");
                    Check(accelerated.performObjectDropInAction(fairy,true,f) && accelerated.MinutesUntilReady==160,"dust probe");
                    Check(accelerated.performObjectDropInAction(fairy,false,f) && accelerated.MinutesUntilReady==10,"dust application");
                    accelerated.minutesElapsed(10);
                    Check(accelerated.readyForHarvest.Value && !AcceptsDust(),"finished fairy dust");
                    void Run(string machine,string input,int quantity,int extra,string output,int min,int max,bool expect=true,int minutes=0)
                    {
                        var obj=(StardewValley.Object)ItemRegistry.Create("(BC)"+machine);
                        obj.Location=Game1.currentLocation;
                        obj.TileLocation=new Vector2(10,10);
                        var item=ItemRegistry.Create("(O)"+input,quantity);
                        f.Items[0]=item;
                        f.Items[1]=extra>0?ItemRegistry.Create(machine==prefix+"OreGrinder"?"(O)390":"(O)382",extra):null;
                        var data=obj.GetMachineData();
                        Check(data!=null,machine+" data");
                        bool ok=obj.PlaceInMachine(data!,item,false,f,false,false);
                        var result=obj.heldObject.Value;
                        string info=machine+" "+input+" "+ok+" "+result?.QualifiedItemId+" "+result?.Stack+" remaining "+item.Stack;
                        Check(ok==expect,info);
                        if(!expect){Check(result==null && item.Stack==quantity && (f.Items[1]?.Stack??0)==extra,info);return;}
                        Check(result?.QualifiedItemId=="(O)"+output && result.Stack>=min && result.Stack<=max && f.Items[0]==null && (extra==0||f.Items[1]==null),info);
                        if(machine==prefix+"OreGrinder")Check(obj.MinutesUntilReady==minutes,info);
                    }
                    var buildCost=new CraftingRecipe(prefix+"OreGrinder",false).recipeList;
                    Check(buildCost.Count==3 && buildCost["390"]==50 && buildCost["335"]==3 && buildCost["334"]==2,"grinder cost");
                    foreach(var (name,ore,bar,minutes) in new[]{
                        ("Copper","378","334",10),("Iron","380","335",20),("Gold","384","336",30),
                        ("Iridium","386","337",60),("Radioactive","909","910",120)})
                    {
                        string dust=prefix+name+"Dust";
                        Check(Group(ItemRegistry.Create("(O)"+dust))==ShippingMenu.mining_category,"dust group "+name);
                        Run(prefix+"OreGrinder",ore,3,1,dust,4,4,false);
                        Run(prefix+"OreGrinder",ore,4,0,dust,4,4,false);
                        Run(prefix+"OreGrinder",ore,4,1,dust,4,4,minutes:minutes);
                        Check(ItemRegistry.Create("(O)"+ore).sellToStorePrice()>ItemRegistry.Create("(O)390").sellToStorePrice(),"grinding margin "+name);
                        var mill=(StardewValley.Object)ItemRegistry.Create("(BC)"+prefix+"OreGrinder");
                        mill.Location=Game1.currentLocation;
                        mill.TileLocation=f.Tile+new Vector2(1,0);
                        Game1.currentLocation.objects[mill.TileLocation]=mill;
                        var supply=new StardewValley.Objects.Chest(true);
                        supply.addItem(ItemRegistry.Create("(O)"+ore,8));
                        f.Items[1]=ItemRegistry.Create("(O)390",1);
                        Check(!Move(supply,mill) && supply.Items[0].Stack==8 && f.Items[1]?.Stack==1,"pipe missing stone "+name);
                        supply.addItem(ItemRegistry.Create("(O)390",2));
                        Check(Move(supply,mill) && supply.Items[0].Stack==4 && supply.Items[1].Stack==1 &&
                            f.Items[1]?.Stack==1 && mill.heldObject.Value?.ItemId==dust && mill.heldObject.Value.Stack==4,"pipe stone "+name);
                        Check(mill.MinutesUntilReady==minutes,"pipe timer "+name);
                        if(minutes>10) mill.minutesElapsed(minutes-10);
                        Check(!mill.readyForHarvest.Value && mill.MinutesUntilReady==10,"early dust "+name);
                        mill.minutesElapsed(10);
                        Check(mill.readyForHarvest.Value,"finished dust "+name);
                        f.Items[1]=null;
                        Run("13",dust,3,1,bar,1,1,false);
                        Run("13",dust,4,0,bar,1,1,false);
                        Run("13",dust,4,1,bar,1,1);
                        Run("13",ore,5,1,bar,1,1);
                        Run("HeavyFurnace",dust,20,3,bar,5,6);
                        Run("HeavyFurnace",ore,25,3,bar,5,6);
                    }
                    var rings=def.Assembly.GetType("FaultLines.RingDesigns")!;
                    var internalStatic=BindingFlags.Static|BindingFlags.NonPublic;
                    object[] Learned()=>((System.Collections.IEnumerable)rings.GetMethod("Learned",internalStatic)!.Invoke(null,null)!).Cast<object>().ToArray();
                    var ringKeys=new[]{"Glowstone Ring","Sturdy Ring","Warrior Ring","Thorns Ring","Ring of Yoba","Iridium Band","Wedding Ring"};
                    foreach(var key in ringKeys) f.craftingRecipes.Remove(key);
                    Check(Learned().Length==0,"unlearned rings");
                    f.miningLevel.Value=0;
                    f.craftingRecipes.Remove(prefix+"JewelersBench");
                    learn.Invoke(null,new object[]{f});
                    Check(!f.craftingRecipes.ContainsKey(prefix+"JewelersBench"),"no designs");
                    f.craftingRecipes["Sturdy Ring"]=0;
                    learn.Invoke(null,new object[]{f});
                    Check(f.craftingRecipes.ContainsKey(prefix+"JewelersBench") && Learned().Length==1,"combat only");
                    foreach(var key in ringKeys) f.craftingRecipes[key]=2;
                    var crafting=new GameMenu(GameMenu.craftingTab).GetCurrentPage();
                    var shown=(List<string>)typeof(CraftingPage).GetMethod("GetRecipesToDisplay",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!.Invoke(crafting,null)!;
                    Check(!shown.Intersect(ringKeys).Any() && shown.Contains(prefix+"JewelersBench"),"bench exclusivity");
                    Check(Learned().Length==7,"all rings");
                    var saved=all["Sturdy Ring"];
                    try
                    {
                        foreach(var replacement in new[]{"388 1 390 1 334 1 335 1/Home/525/false/default",
                            "-2 1/Home/525/false/default","388 1/Home/521/false/default",
                            "388 1/Home/525 1 521 1/false/default","388 1/Home/525 2/false/default"})
                        {
                            all["Sturdy Ring"]=replacement;
                            var fallback=(List<string>)typeof(CraftingPage).GetMethod("GetRecipesToDisplay",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!.Invoke(crafting,null)!;
                            Check(fallback.Contains("Sturdy Ring") && Learned().Length==6,"vanilla fallback "+replacement);
                        }
                    }
                    finally { all["Sturdy Ring"]=saved; }
                    foreach(var design in Learned()){
                        var key=(string)design.GetType().GetProperty("Key")!.GetValue(design)!;
                        var original=new CraftingRecipe(key,false);
                        var workbench=Bench();
                        f.miningLevel.Value=4;
                        Check(Act("Pin",workbench,"TopazCuff"),"prior setting");
                        f.miningLevel.Value=0;
                        bool Collect()=>(bool)rings.GetMethod("Collect",internalStatic)!.Invoke(null,new object[]{workbench})!;
                        bool Make()=>(bool)rings.GetMethod("Craft",internalStatic)!.Invoke(null,new[]{workbench,design})!;
                        for(int slot=0;slot<f.Items.Count;slot++) f.Items[slot]=null;
                        Check(!Make() && f.craftingRecipes[key]==2,"missing materials "+key);
                        if(key=="Sturdy Ring")
                        {
                            all[key]="388 1/Home/525/false/default";
                            f.Items[0]=ItemRegistry.Create("(O)388");
                            try { Check(!Make() && f.Items[0]?.Stack==1 && workbench.lastInputItem.Value==null,"stale costs"); }
                            finally { all[key]=saved; f.Items[0]=null; }
                        }
                        int next=0;
                        foreach(var pair in original.recipeList) f.Items[next++]=ItemRegistry.Create(pair.Key,pair.Value);
                        Check(Make() && f.craftingRecipes[key]==3,"craft count "+key);
                        int delay=workbench.MinutesUntilReady;
                        int expected=key switch {
                            "Warrior Ring" or "Ring of Yoba"=>50, "Iridium Band"=>100, "Wedding Ring"=>80, _=>30
                        };
                        Check(delay==expected && !Make() && !Collect(),"timed "+key+" "+delay);
                        Check(!f.Items.Any(it=>it!=null),"exact debit "+key);
                        for(int t=10;t<delay;t+=10) Game1.currentLocation.performTenMinuteUpdate(Game1.timeOfDay);
                        Check(workbench.MinutesUntilReady==10 && !Collect(),"early pickup "+key);
                        if(key=="Wedding Ring") typeof(GameLocation).GetMethod("passTimeForObjects",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!
                            .Invoke(Game1.currentLocation,new object[]{Utility.CalculateMinutesUntilMorning(2200)});
                        else Game1.currentLocation.performTenMinuteUpdate(Game1.timeOfDay);
                        Check(workbench.MinutesUntilReady==0 && !Move(chest,workbench),"reserved "+key);
                        for(int i=0;i<f.Items.Count;i++) f.Items[i]=ItemRegistry.Create("(O)388");
                        Check(!Collect(),"full bag "+key);
                        for(int i=0;i<f.Items.Count;i++) f.Items[i]=null;
                        var hopperTile=workbench.TileLocation-new Vector2(0,1);
                        var hopper=new StardewValley.Objects.Chest(true){TileLocation=hopperTile,Location=Game1.currentLocation};
                        hopper.specialChestType.Value=StardewValley.Objects.Chest.SpecialChestTypes.AutoLoader;
                        hopper.addItem(ItemRegistry.Create("(O)334"));
                        hopper.addItem(ItemRegistry.Create("(O)68"));
                        Game1.currentLocation.objects[hopperTile]=hopper;
                        Interact(workbench);
                        Check(!Reserved(workbench) && workbench.lastInputItem.Value==null && !Collect() && workbench.GetMachineData().AdditionalConsumedItems[0].ItemId=="(O)68","pickup "+key);
                        hopper.GetMutex().Update(Game1.getOnlineFarmers());
                        Check(workbench.heldObject.Value?.ItemId==prefix+"TopazCuff" && !hopper.Items.Any(i=>i!=null),"hopper resumes "+key);
                        Game1.currentLocation.objects.Remove(hopperTile);
                        var made=f.Items.Single(it=>it!=null);
                        Check(made.QualifiedItemId==original.createItem().QualifiedItemId && !made.canBeShipped(),"ring cannot ship "+key);
                    }
                    Check(!ItemRegistry.Create("(O)517").canBeShipped(),"unrelated ring");
                    var api=helper.ModRegistry.GetApi<ITest>("NsTut.ValleySkills")!;
                    var ids=api.GetSkillIds();
                    if(ids.Length!=5)throw new Exception("Unexpected skills");
                    foreach(var (name,index) in ids.Select((name,i)=>(name,i))) {
                        f.experiencePoints[index]=100000;
                        if(api.GetLevel(name)!=(name=="Mining"?20:10)) throw new Exception(name);
                    }
                    int[] thresholds={0,100,380,770,1300,2150,3300,4800,6900,10000,15000,20000,25500,31500,38000,45000,52500,60500,69000,78000,87500}; for(int level=1;level<=20;level++){
                        f.experiencePoints[3]=thresholds[level];
                        if(api.GetLevel("Mining")!=level) throw new Exception("Level "+level);
                        f.experiencePoints[3]--;
                        if(api.GetLevel("Mining")!=level-1) throw new Exception("Before "+level);
                    }
                    File.WriteAllText(Path.Combine(helper.DirectoryPath,"result.txt"),"PASS "+string.Join(",",ids));
                }catch(Exception ex){File.WriteAllText(Path.Combine(helper.DirectoryPath,"result.txt"),ex.ToString());}
                Game1.game1.Exit();
            }
        };
    }
}
public interface ITest {string[] GetSkillIds();int GetLevel(string id);}
