using System.Text.Json;
using System.Text.Json.Nodes;
using StardewValley;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Machines;
using Placed = StardewValley.Object;

namespace FaultLines;

internal sealed record StationRecipe(string Key, string Name, int Level, int Minutes,
    Dictionary<string,int> Inputs, int Price, int Sprite, string Description)
{
    public string OutputId => "NsTut.FaultLines_"+Key;
    public string[] LovedBy {get;init;} = Array.Empty<string>();
    public string[] LikedBy {get;init;} = Array.Empty<string>();
    public string? RingId {get;init;}
    public string? Result {get;init;}
    public string[] GemInputs {get;set;}=Array.Empty<string>();
    public string Primary=>GemInputs.Length==0?Inputs.First().Key:GemInputs[0];
    public int PriceFor(string id)=>Price*GemSettings.Percent(Array.IndexOf(GemInputs,id))/100;
    public bool WorkshopArt {get;init;}
    public int Yield {get;init;}=1;
    public string Mode {get;init;}="";
    public string? Gem {get;init;}
    public string Icon => Result ?? RingId ??  "(O)"+OutputId;
    public MachineData Machine { get; private set; } = null!;

    internal MachineData Build(bool manual = false)
    {
        // The first ingredient is the native drop-in. Stardew checks all additional
        // costs in the same source inventory before it debits any of them.
        var primary=Primary;
        var data=new MachineData
        {
            OutputRules=new()
            {
                new()
                {
                    Id=Key, MinutesUntilReady=Minutes,
                    Triggers=new() { new() {
                        Trigger=MachineOutputTrigger.ItemPlacedInMachine, RequiredItemId=primary,
                        RequiredCount=Inputs[primary], Condition=manual ? Stations.ManualCondition : null
                    } },
                    OutputItem=new() { new() { ItemId=Icon,Quality=0,MinStack=Yield,MaxStack=Yield } }
                }
            },
            ShowNextIndexWhileWorking=true,
            AdditionalConsumedItems=Inputs.Where(p=>p.Key!=primary).Select(pair=>new MachineItemAdditionalConsumedItems
                { ItemId=pair.Key, RequiredCount=pair.Value }).ToList()
        };
        if(!manual)
        {
            foreach(string input in GemInputs.Skip(1))
                data.OutputRules[0].Triggers.Add(new() {
                    Trigger=MachineOutputTrigger.ItemPlacedInMachine, RequiredItemId=input, RequiredCount=Inputs[primary]
                });
            Machine=data;
        }
        return data;
    }
}

internal sealed class Station
{
    public string Id {get;}
    public string Name {get;}
    public int Level {get;}
    public string Texture => "Mods/NsTut.FaultLines/"+Id;
    public StationRecipe[] Recipes {get;}
    public MachineData Manual {get;}
    public BigCraftableData Data => new()
    {
        Name=Id, DisplayName=Name, Texture=Texture, SpriteIndex=0,
        Description="Choose a design to craft once or set a recipe for automatic loading.",
        CanBePlacedIndoors=true, CanBePlacedOutdoors=true
    };

    public Station(string id,string name,int level,StationRecipe[] recipes)
    {
        Id=id; Name=name; Level=level;
        Recipes=recipes.OrderBy(r=>r.Level).ToArray();
        if(Recipes.Length==0 || Recipes.Select(r=>r.Key).Distinct().Count()!=Recipes.Length)
            throw new InvalidDataException("Empty recipe list or duplicate key for "+id);
        foreach(var r in Recipes)
        {
            if(r.Level<level || r.Level>20 || r.Minutes<1 || r.Inputs.Count is <1 or >3 || r.Inputs.Values.Any(v=>v<1))
                throw new InvalidDataException("Invalid station recipe "+r.Key);
            r.Build();
        }
        // Advertise an input port even before configuration so existing networks
        // can start loading as soon as the player pins a recipe.
        Manual=Recipes[0].Build(manual:true);
    }

    public void AddUnlocks(JsonObject skill)
    {
        var rewards=skill["Rewards"] as JsonObject;
        if(rewards==null) skill["Rewards"]=rewards=new JsonObject();
        foreach(var r in Recipes.Where(r=>r.Mode!="Grind").DistinctBy(r=>r.Mode==""?r.Key:r.Mode))
        {
            var key=r.Level.ToString();
            var entry=new JsonObject { ["Name"]=r.Gem==null?r.Name:r.Mode+" cut", ["Icon"]=r.Icon,
                ["Description"]=Name+" · "+Stations.Duration(r.Minutes)+"\n"+r.Description };
            if(rewards[key] is JsonObject existing)
            {
                if(existing["Extras"]==null) existing["Extras"]=new JsonArray();
                existing["Extras"]!.AsArray().Add(entry);
            }
            else rewards[key]=entry;
        }
    }
}

internal static class Stations
{
    internal static string Duration(int minutes) => minutes switch
    {
        < 60 => $"{minutes} min",
        _ when minutes%60==0 => $"{minutes/60} h",
        _ => $"{minutes/60} h {minutes%60} min"
    };

    public const string ManualCondition="NsTut.FaultLines_MANUAL_ONLY";
    private const string Selection="NsTut.FaultLines/Recipe";
    public static Station Jeweler {get; private set;}=null!;
    public static Station Foundry {get; private set;}=null!;
    public static Station Lapidary {get; private set;}=null!;
    public static Station[] All {get; private set;}=Array.Empty<Station>();
    private static IValleySkills skills=null!;
    internal static int Mining=>skills.GetLevel("Mining");
    public static void Load(string directory,IValleySkills api)
    {
        var recipes=JsonSerializer.Deserialize<StationRecipe[]>(File.ReadAllText(Path.Combine(directory,"jewelry.json")))!;
        skills=api;
        Foundry=Workshops.Foundry();
        Lapidary=Workshops.Lapidary(recipes);
        Jeweler=new Station("NsTut.FaultLines_JewelersBench","Jeweler's Bench",4,recipes);
        All=new[]{Jeweler,Foundry,Lapidary};
        GameStateQuery.Register(ManualCondition,(_,_)=>false);
    }

    public static Station? For(Placed obj)
    {
        if(obj.bigCraftable.Value)
            foreach(var station in All) if(station.Id==obj.ItemId) return station;
        return null;
    }
    public static StationRecipe? Fixed(Placed obj) =>
        obj.modData.TryGetValue(Selection,out string key)?For(obj)?.Recipes.FirstOrDefault(r=>r.Key==key):null;

    internal static bool CanApplyFairyDust(Placed bench,Item? item) =>
        item?.QualifiedItemId=="(O)872" && bench.heldObject.Value!=null && bench.MinutesUntilReady>0 &&
        !BenchAccess.Reserved(bench) && bench.TryApplyFairyDust(probe:true);

    // Held action repeats bypass SMAPI ButtonPressed. The fixed recipe belongs to
    // automation only. Backpack crafts go through the editor and CraftOnce.
    internal static bool AllowDropIn(Placed __instance,Item __0)
    {
        if(PolishingWheel.IsWheel(__instance))
            return Placed.autoLoadFrom!=null && !BenchAccess.Reserved(__instance) || CanApplyFairyDust(__instance,__0);
        if(For(__instance)==null) return true;
        if(BenchAccess.Reserved(__instance) || RingDesigns.Pending(__instance)) return false;
        return Placed.autoLoadFrom!=null || CanApplyFairyDust(__instance,__0);
    }

    // The global machine asset is shared by all benches. Never mutate it on selection.
    public static void MachineDataForInstance(Placed __instance, ref MachineData? __result)
    {
        if(PolishingWheel.IsWheel(__instance)) BenchAccess.WatchHarvest(__instance);
        if(For(__instance) is { } station)
        {
            BenchAccess.WatchHarvest(__instance);
            __result=RingDesigns.Pending(__instance) || BenchAccess.Reserved(__instance)
                ? station.Manual:Fixed(__instance)?.Machine ?? station.Manual;
        }
    }

    public static bool Idle(Placed obj) => !RingDesigns.Pending(obj) && obj.heldObject.Value==null && !obj.readyForHarvest.Value && obj.MinutesUntilReady<=0;
    public static bool Unlocked(StationRecipe recipe) =>
        recipe.RingId!=null ? RingDesigns.Known(recipe.Key) : recipe.Level>10 ? Mining>=recipe.Level : Game1.player.GetUnmodifiedSkillLevel(Farmer.miningSkill)>=recipe.Level;
    public static bool CanUse(Placed obj) => Idle(obj) && For(obj)!=null && RingDesigns.InReach(obj);

    public static bool Pin(Placed obj,StationRecipe? recipe)
    {
        if(!CanUse(obj)) return false;
        if(recipe==null) obj.modData.Remove(Selection);
        else if(Unlocked(recipe) && For(obj)!.Recipes.Contains(recipe)) obj.modData[Selection]=recipe.Key;
        else return false;
        Workshops.Remember(obj,recipe);
        return true;
    }

    public static bool CraftOnce(Placed obj,StationRecipe recipe) => CraftWith(obj,recipe,null);

    internal static bool CraftWith(Placed obj,StationRecipe recipe,string? selectedGem)
    {
        if(!CanUse(obj) || !Unlocked(recipe) || !For(obj)!.Recipes.Contains(recipe) || Placed.autoLoadFrom!=null) return false;
        string primary=recipe.Primary;
        if(recipe.GemInputs.Length>0)
        {
            primary=selectedGem??GemSettings.Available(recipe);
            if(!recipe.GemInputs.Contains(primary)) return false;
        }
        var count=recipe.Inputs[recipe.Primary];
        var stacks=Game1.player.Items.Where(i=>i?.QualifiedItemId==primary && i.Stack>0).ToArray();
        if(stacks.Sum(i=>i.Stack)<count) return false;
        // Vanilla consumes the primary from a single slot. Consolidate only the
        // matching grade needed for this batch, leaving every other gem alone.
        var item=stacks.FirstOrDefault(i=>i.Stack>=count)??stacks[0];
        if(item.Stack<count)
        {
            var donors=stacks.Skip(1).Where(i=>item.canStackWith(i)).ToArray();
            if(item.Stack+donors.Sum(i=>i.Stack)<count ||
               !obj.PlaceInMachine(recipe.Machine,ItemRegistry.Create(primary,count),true,Game1.player,false,false)) return false;
            foreach(var donor in donors)
            {
                int take=Math.Min(donor.Stack,count-item.Stack);
                item.Stack+=take;
                Placed.ConsumeInventoryItem(Game1.player,donor,take);
                if(item.Stack==count) break;
            }
        }
        return obj.PlaceInMachine(recipe.Machine,item,false,Game1.player,true,true);
    }
}
