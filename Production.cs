using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Objects;

namespace FaultLines;

internal static class Production
{
    private const string Prefix = "NsTut.FaultLines_";
    private const string Grinder = Prefix + "OreGrinder";
    private const string ItemsTexture = "Mods/NsTut.FaultLines/Items";
    private const string GrinderTexture = "Mods/NsTut.FaultLines/Grinder";
    internal static readonly string[] Assets = { "Data/Objects", "Data/BigCraftables", "Data/CraftingRecipes", "Data/Machines", "Data/NPCGiftTastes" };

    private record Metal(string Name, int Ore, int Bar, int Sprite, int GrindMinutes)
    {
        public string Dust => Prefix + Name + "Dust";
    }
    private static readonly Metal[] Metals =
    {
        new("Copper",378,334,7,10), new("Iron",380,335,8,20), new("Gold",384,336,9,30),
        new("Iridium",386,337,10,60), new("Radioactive",909,910,11,120)
    };

    internal static void Edit(object? sender, AssetRequestedEventArgs e)
    {
        var name = e.NameWithoutLocale;
        if (name.IsEquivalentTo(Stations.Jeweler.Texture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/bench.png", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo(ItemsTexture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/items.png", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo(GrinderTexture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/grinder.png", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo("Data/NPCGiftTastes"))
            e.Edit(a => JewelryCategories.AddGiftTastes(a.AsDictionary<string,string>().Data), AssetEditPriority.Late);
        else if (name.IsEquivalentTo("Data/Objects"))
            e.Edit(a =>
            {
                var objects = a.AsDictionary<string,ObjectData>().Data;
                foreach (var d in Stations.Jeweler.Recipes)
                    objects[d.OutputId] = new ObjectData
                    {
                        Name=Prefix+d.Key, DisplayName=d.Name, Type="Basic", Category=JewelryCategories.Jewelry,
                        Description=d.Description+" Ship it or give it as a gift.", Price=d.Price,
                        Texture=ItemsTexture, SpriteIndex=d.Sprite, ExcludeFromRandomSale=true,
                        ExcludeFromShippingCollection=true
                    };
                foreach (var m in Metals)
                    objects[m.Dust] = new ObjectData
                    {
                        Name=m.Dust, DisplayName=m.Name+" Dust", Type="Basic", Category=-15,
                        Description=$"Grinding time: {Stations.Duration(m.GrindMinutes)}. Smelt 4 dust with 1 coal, or 20 with 3 coal in a Heavy Furnace.",
                        Price=1, Texture=ItemsTexture, SpriteIndex=m.Sprite,
                        ExcludeFromRandomSale=true, ExcludeFromShippingCollection=true
                    };
            });
        else if (name.IsEquivalentTo("Data/BigCraftables"))
        {
            e.Edit(a => a.AsDictionary<string,BigCraftableData>().Data[Stations.Jeweler.Id] = Stations.Jeweler.Data);
            e.Edit(a => a.AsDictionary<string,BigCraftableData>().Data[Grinder] = new BigCraftableData
            {
                Name=Grinder, DisplayName="Ore Grinder", Texture=GrinderTexture, SpriteIndex=0,
                Description="Grind 4 matching ore with 1 Stone into 4 dust. Rarer metals take longer.",
                CanBePlacedIndoors=true, CanBePlacedOutdoors=true
            });
        }
        else if (name.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(a =>
            {
                var recipes = a.AsDictionary<string,string>().Data;
                recipes.Remove("Transmute (Fe)");
                recipes.Remove("Transmute (Au)");
                var bench=Stations.Jeweler;
                recipes[bench.Id] = $"388 30 334 2 335 1/Home/{bench.Id}/true/s Mining {bench.Level}/{bench.Name}";
                recipes[Grinder] = $"390 50 335 3 334 2/Home/{Grinder}/true/s Mining 7/Ore Grinder";
            }, AssetEditPriority.Late);
        else if (name.IsEquivalentTo("Data/Machines"))
            e.Edit(a => Machines(a.AsDictionary<string,MachineData>().Data),AssetEditPriority.Late);
    }

    // Existing farmers may have passed the level-up screen before installing the mod.
    internal static void LearnRecipes(Farmer farmer)
    {
        int level = farmer.GetUnmodifiedSkillLevel(Farmer.miningSkill);
        var bench=Stations.Jeweler;
        if (!farmer.craftingRecipes.ContainsKey(bench.Id) && (level >= bench.Level || RingDesigns.HasDesign(farmer))) farmer.craftingRecipes.TryAdd(bench.Id,0);
        if (level >= 7) farmer.craftingRecipes.TryAdd(Grinder,0);
    }

    private static void Machines(IDictionary<string,MachineData> machines)
    {
        machines["(BC)"+Stations.Jeweler.Id] = Stations.Jeweler.Manual;
        var grinder = new MachineData
        {
            OutputRules=new(), ShowNextIndexWhileWorking=true,
            AdditionalConsumedItems=new() { new() { ItemId="(O)390", RequiredCount=1 } },
            InvalidCountMessage="Requires 4 matching ore and 1 Stone.",
            InvalidItemMessage="Load metal ore with 1 Stone in your backpack."
        };
        machines["(BC)"+Grinder] = grinder;
        foreach (var metal in Metals)
        {
            string ore = "(O)"+metal.Ore, dust = "(O)"+metal.Dust;
            grinder.OutputRules.Add(new MachineOutputRule
            {
                Id=metal.Dust, MinutesUntilReady=metal.GrindMinutes,
                Triggers=new() { new() { Trigger=MachineOutputTrigger.ItemPlacedInMachine, RequiredItemId=ore, RequiredCount=4 } },
                OutputItem=new() { new() { ItemId=dust, MinStack=4, MaxStack=4 } }
            });
            // Reuse the furnace's coal cost, smelting time and output roll.
            foreach (string id in new[]{"(BC)13","(BC)HeavyFurnace"})
            {
                if (!machines.TryGetValue(id,out var furnace)) continue;
                var rule=furnace.OutputRules.FirstOrDefault(r=>r.Triggers.Any(t=>t.RequiredItemId==ore)
                    && r.OutputItem.Any(item=>item.ItemId=="(O)"+metal.Bar));
                if (rule==null || rule.Triggers.Any(t=>t.RequiredItemId==dust)) continue;
                rule.Triggers.Add(new MachineOutputTriggerRule
                {
                    Id=metal.Dust, Trigger=MachineOutputTrigger.ItemPlacedInMachine,
                    RequiredItemId=dust, RequiredCount=id=="(BC)13"?4:20
                });
            }
        }
    }
}
