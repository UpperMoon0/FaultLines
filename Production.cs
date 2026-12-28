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
    internal static readonly string[] Assets = { "Data/Objects", "Data/BigCraftables", "Data/CraftingRecipes", "Data/Machines" };

    private record Design(string Key, string Name, int Bar, int Gem, int Price, int Sprite, string Description);
    private static readonly Design[] Designs =
    {
        new("TopazCuff", "Topaz Cuff", 334, 68, 225, 0, "Hammered copper catches the honey glow of a topaz."),
        new("AmethystPendant", "Amethyst Pendant", 334, 66, 260, 1, "A violet drop on a fine copper chain."),
        new("AquamarineBrooch", "Aquamarine Brooch", 335, 62, 480, 2, "Polished iron petals frame a sea-blue stone."),
        new("JadeBangle", "Jade Bangle", 335, 70, 520, 3, "A smooth jade cabochon set in dark iron."),
        new("RubyPendant", "Ruby Pendant", 336, 64, 800, 4, "A gold chain holds a deep red ruby."),
        new("EmeraldBrooch", "Emerald Brooch", 336, 60, 800, 5, "A green heart inside a golden star."),
        new("DiamondDiadem", "Diamond Diadem", 337, 72, 2800, 6, "Tiny iridium spires surround a brilliant diamond.")
    };

    private record Metal(string Name, int Ore, int Bar, int Sprite)
    {
        public string Dust => Prefix + Name + "Dust";
    }
    private static readonly Metal[] Metals =
    {
        new("Copper",378,334,7), new("Iron",380,335,8), new("Gold",384,336,9),
        new("Iridium",386,337,10), new("Radioactive",909,910,11)
    };

    internal static void Edit(object? sender, AssetRequestedEventArgs e)
    {
        var name = e.NameWithoutLocale;
        if (name.IsEquivalentTo(ItemsTexture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/items.png", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo(GrinderTexture))
            e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/grinder.png", AssetLoadPriority.Exclusive);
        else if (name.IsEquivalentTo("Data/Objects"))
            e.Edit(a =>
            {
                var objects = a.AsDictionary<string,ObjectData>().Data;
                foreach (var d in Designs)
                    objects[Prefix+d.Key] = new ObjectData
                    {
                        Name=Prefix+d.Key, DisplayName=d.Name, Type="Basic", Category=-28,
                        Description=d.Description+" Crafted for sale.", Price=d.Price,
                        Texture=ItemsTexture, SpriteIndex=d.Sprite, ExcludeFromRandomSale=true,
                        ExcludeFromShippingCollection=true
                    };
                foreach (var m in Metals)
                    objects[m.Dust] = new ObjectData
                    {
                        Name=m.Dust, DisplayName=m.Name+" Dust", Type="Basic", Category=-15,
                        Description="Smelt 4 dust with 1 coal, or 20 with 3 coal in a Heavy Furnace.",
                        Price=1, Texture=ItemsTexture, SpriteIndex=m.Sprite,
                        ExcludeFromRandomSale=true, ExcludeFromShippingCollection=true
                    };
            });
        else if (name.IsEquivalentTo("Data/BigCraftables"))
            e.Edit(a => a.AsDictionary<string,BigCraftableData>().Data[Grinder] = new BigCraftableData
            {
                Name=Grinder, DisplayName="Ore Grinder", Texture=GrinderTexture, SpriteIndex=0,
                Description="Grind 4 matching ore into 4 dust in 40 minutes. Smelt 4 dust and 1 coal for a bar.",
                CanBePlacedIndoors=true, CanBePlacedOutdoors=true
            });
        else if (name.IsEquivalentTo("Data/CraftingRecipes"))
            e.Edit(a =>
            {
                var recipes = a.AsDictionary<string,string>().Data;
                recipes.Remove("Transmute (Fe)");
                recipes.Remove("Transmute (Au)");
                foreach (var d in Designs)
                    recipes[Prefix+d.Key] = $"{d.Bar} 1 {d.Gem} 1/Home/{Prefix+d.Key}/false/s Mining 4/{d.Name}";
                recipes[Grinder] = $"390 50 335 3 334 2/Home/{Grinder}/true/s Mining 7/Ore Grinder";
            }, AssetEditPriority.Late);
        else if (name.IsEquivalentTo("Data/Machines"))
            e.Edit(a => Machines(a.AsDictionary<string,MachineData>().Data),AssetEditPriority.Late);
    }

    // Existing farmers may have passed the level-up screen before installing the mod.
    internal static void LearnRecipes(Farmer farmer)
    {
        int level = farmer.GetUnmodifiedSkillLevel(Farmer.miningSkill);
        if (level >= 4)
            foreach (var d in Designs) farmer.craftingRecipes.TryAdd(Prefix+d.Key,0);
        if (level >= 7) farmer.craftingRecipes.TryAdd(Grinder,0);
    }

    private static void Machines(IDictionary<string,MachineData> machines)
    {
        var grinder = new MachineData
        {
            OutputRules=new(), ShowNextIndexWhileWorking=true,
            InvalidCountMessage="Load 4 of the same ore.", InvalidItemMessage="Requires metal ore."
        };
        machines["(BC)"+Grinder] = grinder;
        foreach (var metal in Metals)
        {
            string ore = "(O)"+metal.Ore, dust = "(O)"+metal.Dust;
            grinder.OutputRules.Add(new MachineOutputRule
            {
                Id=metal.Dust, MinutesUntilReady=40,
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
