using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Objects;
using Placed = StardewValley.Object;

namespace FaultLines;

internal static class Workshops
{
    internal const string Texture="Mods/NsTut.FaultLines/Workshop";
    private const string Prefix="NsTut.FaultLines_";
    private const string Powder="(O)"+Prefix+"Abrasive";
    private const string Training="NsTut.FaultLines/CuttingSkill";
    private static readonly Dictionary<string,ObjectData> Products=new();
    internal static void Register(IDictionary<string,ObjectData> objects)
    {
        foreach(var (id,data) in Products) objects[id]=data;
    }

    private static string Product(string key,string name,int price,int sprite,string description)
    {
        Products.Add(Prefix+key,new ObjectData {
            Name=Prefix+key,DisplayName=name,Price=price,Texture=Texture,SpriteIndex=sprite,
            Type="Basic",Category=-15,Description=description,ExcludeFromRandomSale=true,
            ExcludeFromShippingCollection=true
        });
        return "(O)"+Prefix+key;
    }

    internal static Station Foundry()
    {
        var alloys=new List<StationRecipe>();
        void Alloy(string name,int level,int time,int price,params string[] materials)
        {
            string key=name.Replace(" ","");
            string desc="Ship this alloy or use it at a Jeweler's Bench.";
            Product(key,name,price,alloys.Count,desc);
            alloys.Add(new(key,name,level,time,materials.ToDictionary(id=>"(O)"+id,_=>1),price,alloys.Count,desc));
        }
        Alloy("Bronze",12,100,275,"334","335");
        Alloy("Electrum",12,140,425,"336","338");
        Alloy("Damascus Steel",14,170,450,"335","382","82");
        Alloy("Embersteel",16,200,550,"336","848");
        Alloy("Starfall Alloy",19,360,1700,"337","336","848");
        Alloy("Prismatic Alloy",20,600,3800,"337","74");
        return new(Prefix+"Foundry","Foundry",12,alloys.ToArray());
    }

    internal static Station Lapidary(StationRecipe[] designs)
    {
        var cuts=new List<StationRecipe>();
        Product("Abrasive","Abrasive Powder",5,6,"Use at a Lapidary for a careful cut.");
        string[] grades={"Chipped","Standard","Fine","Flawless"};
        int[] factors={80,120,160,250};

        int index=0;
        foreach(var (gem,id,value,time) in new[]{
            ("Topaz",68,80,30),("Amethyst",66,100,40),("Aquamarine",62,180,60),
            ("Jade",70,200,70),("Emerald",60,250,90),("Ruby",64,250,90),("Diamond",72,750,240),
            ("Quartz",80,25,20),("Earth Crystal",86,50,20),("Frozen Tear",84,75,30),
            ("Fire Quartz",82,100,40),("Opal",564,150,50),("Obsidian",575,200,70),("Tigerseye",562,275,100)})
        {
            string raw="(O)"+id;
            // Rows 0 and 5 contain alloys and cut marks. A bank of seven
            // stones occupies four rows, ordered by grade.
            int sprite=index<7?7+index:42+index-7;
            string slug=gem.Replace(" ","");
            var options=new[]{raw}.Concat(grades.Select(g=>"(O)"+Prefix+g+slug)).ToArray();
            foreach(var design in designs.Where(d=>d.Inputs.ContainsKey(raw)))
            {
                if(design.GemInputs.Length!=0) throw new InvalidDataException("Ambiguous gem socket in "+design.Name);
                design.GemInputs=options;
            }
            for(int i=0;i<4;i++)
            {
                string key=grades[i]+slug;
                string desc=i==0?"Grind for abrasive powder or set in jewelry at reduced value.":"Use at a Jeweler's Bench for higher quality jewelry.";
                string item=Product(key,grades[i]+" "+gem,value*factors[i]/100,sprite+i*7,desc);
                if(i==0)
                    cuts.Add(new("Recycle"+slug,"Crush chipped "+gem,13,10,new(){[item]=1},20,6,desc)
                        {Result=Powder,Mode="Grind",Yield=4});
            }
            foreach(string mode in new[]{"Standard","Careful","Bold"})
            {
                var inputs=new Dictionary<string,int>{{raw,1}};
                if(mode=="Careful") inputs.Add(Powder,1);
                int minutes=mode=="Standard"?time:mode=="Careful"?time*2:10*Math.Max(1,time/15);
                cuts.Add(new(mode+"Cut"+slug,mode+" · "+gem,mode=="Standard"?13:16,minutes,
                    inputs,value*120/100,sprite+7,"Cut gems for sale or jewelry. Grind chipped gems into abrasive powder.")
                    {Result="(O)"+Prefix+"Standard"+slug,Mode=mode,Gem=slug});
            }
            index++;
        }
        return new(Prefix+"Lapidary","Lapidary",13,cuts.OrderBy(r=>r.Mode=="Grind").ToArray());
    }

    internal static (int chip,int fine,int perfect) Odds(string mode,int level)
    {
        int bonus=Math.Clamp(level-13,0,7);
        return mode switch {
            "Careful" => (Math.Max(0,3-bonus),40+bonus,8),
            "Bold" => (35-bonus,20+bonus,12),
            _ => (15-bonus,25+bonus,5)
        };
    }

    internal static string Values(string gem) => string.Join("\n",
        new[]{"Chipped","Standard","Fine","Flawless"}.Select(g=>$"{g}   {Products[Prefix+g+gem].Price:N0}g"));

    internal static void Remember(Placed obj,StationRecipe? recipe)
    {
        if(recipe?.Gem==null) obj.modData.Remove(Training);
        else obj.modData[Training]=Stations.Mining.ToString();
    }

    internal static int PinnedLevel(Placed machine) =>
        machine.modData.TryGetValue(Training,out var saved) && int.TryParse(saved,out int level)
            ? level : Stations.Mining;

    // Only roll once, after the game accepts and pays for a load. Probes, harvest
    // checks and save reloads never recalculate a stone's grade.
    internal static void FinishLoad(Placed __instance,MachineData __0,Item __1,bool __2,bool __result)
    {
        if(!__result || __2) return;
        if(__instance.ItemId==Stations.Jeweler.Id && __instance.heldObject.Value is { } piece)
        {
            var design=Stations.Jeweler.Recipes.FirstOrDefault(r=>r.Icon==piece.QualifiedItemId);
            if(design!=null) GemSettings.Apply(piece,design,__1.QualifiedItemId);
            return;
        }
        if(__instance.ItemId!=Stations.Lapidary.Id) return;
        var cut=Stations.Lapidary.Recipes.FirstOrDefault(r=>ReferenceEquals(r.Machine,__0));
        if(cut?.Gem==null) return;
        int skill=Placed.autoLoadFrom!=null ? PinnedLevel(__instance) : Stations.Mining;
        var (chip,fine,perfect)=Odds(cut.Mode,skill);
        int roll=Game1.random.Next(100);
        string grade=roll<chip?"Chipped":roll<100-fine-perfect?"Standard":roll<100-perfect?"Fine":"Flawless";
        __instance.heldObject.Value=ItemRegistry.Create<Placed>("(O)"+Prefix+grade+cut.Gem);
    }
}
