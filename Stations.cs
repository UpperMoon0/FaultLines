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
    public string Icon => RingId ??  "(O)"+OutputId;
    public MachineData Machine { get; private set; } = null!;

    internal MachineData Build(bool manual = false)
    {
        // The first ingredient is the native drop-in. Stardew checks all additional
        // costs in the same source inventory before it debits any of them.
        var primary=Inputs.First();
        var data=new MachineData
        {
            OutputRules=new()
            {
                new()
                {
                    Id=Key, MinutesUntilReady=Minutes,
                    Triggers=new() { new() {
                        Trigger=MachineOutputTrigger.ItemPlacedInMachine, RequiredItemId=primary.Key,
                        RequiredCount=primary.Value, Condition=manual ? Stations.ManualCondition : null
                    } },
                    OutputItem=new() { new() { ItemId=Icon,MinStack=1,MaxStack=1 } }
                }
            },
            ShowNextIndexWhileWorking=true,
            AdditionalConsumedItems=Inputs.Skip(1).Select(pair=>new MachineItemAdditionalConsumedItems
                { ItemId=pair.Key, RequiredCount=pair.Value }).ToList()
        };
        if (!manual) Machine=data;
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
            if(r.Level<level || r.Level>20 || r.Minutes<1 || r.Inputs.Count!=2 || r.Inputs.Values.Any(v=>v<1))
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
        foreach(var r in Recipes)
        {
            var key=r.Level.ToString();
            var entry=new JsonObject { ["Name"]=r.Name, ["Icon"]=r.Icon,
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
    public static void Load(string directory)
    {
        var recipes=JsonSerializer.Deserialize<StationRecipe[]>(File.ReadAllText(Path.Combine(directory,"jewelry.json")))!;
        Jeweler=new Station("NsTut.FaultLines_JewelersBench","Jeweler's Bench",4,recipes);
        GameStateQuery.Register(ManualCondition,(_,_)=>false);
    }

    public static Station? For(Placed obj) => obj.QualifiedItemId=="(BC)"+Jeweler.Id?Jeweler:null;
    public static StationRecipe? Fixed(Placed obj) =>
        obj.modData.TryGetValue(Selection,out string key)?For(obj)?.Recipes.FirstOrDefault(r=>r.Key==key):null;

    internal static bool CanApplyFairyDust(Placed bench,Item? item) =>
        item?.QualifiedItemId=="(O)872" && bench.heldObject.Value!=null && bench.MinutesUntilReady>0 &&
        !BenchAccess.Reserved(bench) && bench.TryApplyFairyDust(probe:true);

    // Held action repeats bypass SMAPI ButtonPressed. The fixed recipe belongs to
    // automation only. Backpack crafts go through the editor and CraftOnce.
    internal static bool AllowDropIn(Placed __instance,Item __0)
    {
        if(!__instance.bigCraftable.Value || __instance.ItemId!=Jeweler.Id) return true;
        if(BenchAccess.Reserved(__instance) || RingDesigns.Pending(__instance)) return false;
        return Placed.autoLoadFrom!=null || CanApplyFairyDust(__instance,__0);
    }

    // The global machine asset is shared by all benches. Never mutate it on selection.
    public static void MachineDataForInstance(Placed __instance, ref MachineData? __result)
    {
        if(__instance.bigCraftable.Value && __instance.ItemId==Jeweler.Id)
        {
            BenchAccess.WatchHarvest(__instance);
            __result=RingDesigns.Pending(__instance) || BenchAccess.Reserved(__instance)
                ? Jeweler.Manual:Fixed(__instance)?.Machine ?? Jeweler.Manual;
        }
    }

    public static bool Idle(Placed obj) => !RingDesigns.Pending(obj) && obj.heldObject.Value==null && !obj.readyForHarvest.Value && obj.MinutesUntilReady<=0;
    public static bool Unlocked(StationRecipe recipe) =>
        recipe.RingId!=null ? RingDesigns.Known(recipe.Key) : Game1.player.GetUnmodifiedSkillLevel(Farmer.miningSkill)>=recipe.Level;
    public static bool CanUse(Placed obj) => Idle(obj) && For(obj)!=null && RingDesigns.InReach(obj);

    public static bool Pin(Placed obj,StationRecipe? recipe)
    {
        if(!CanUse(obj)) return false;
        if(recipe==null) obj.modData.Remove(Selection);
        else if(Unlocked(recipe) && For(obj)!.Recipes.Contains(recipe)) obj.modData[Selection]=recipe.Key;
        else return false;
        return true;
    }

    public static bool CraftOnce(Placed obj,StationRecipe recipe)
    {
        if(!CanUse(obj) || !Unlocked(recipe) || !For(obj)!.Recipes.Contains(recipe) || Placed.autoLoadFrom!=null) return false;
        var primary=recipe.Inputs.First();
        var item=Game1.player.Items.FirstOrDefault(i=>i?.QualifiedItemId==primary.Key && i.Stack>=primary.Value);
        return item!=null && obj.PlaceInMachine(recipe.Machine,item,false,Game1.player,true,true);
    }
}
