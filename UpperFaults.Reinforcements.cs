using StardewValley;
using StardewValley.GameData.Objects;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    // The first five indices are also persisted socket values and in-world support sprites.
    private enum Support { Wood, Iron, Anchor, Gold, Pillar, Link }
    private sealed record Kit(Support Kind, string Key, string Name, int Level, int Range, int Relief,
        string Ingredients, int Yield, string Description)
    {
        internal string Id { get; } = "NsTut.FaultLines_" + Key;
        internal string Item { get; } = "(O)NsTut.FaultLines_" + Key;
    }

    private static readonly Kit[] Kits = {
        new(Support.Wood, "TimberProp", "Timber Prop", 11, 1, 4, "388 20 771 5", 2,
            "Place on an outer rock. Protects the core and one rock on each side for three covered breaks."),
        new(Support.Iron, "IronBrace", "Iron Brace", 11, 2, 4, "335 1 766 5 388 5", 1,
            "Place on an outer rock. Protects the core and two rocks on each side without wearing out."),
        new(Support.Anchor, "TopazFuse", "Topaz Fuse", 16, 4, 0, "68 1 338 1", 2,
            "Place on an outer rock. Shatters to reduce one loss of 12 or more stability to 1."),
        new(Support.Gold, "GoldResonator", "Gold Resonator", 18, 2, -4, "336 1 80 1 768 2", 1,
            "Place on an outer rock. Covered breaks yield one extra item but cost 4 more stability."),
        new(Support.Pillar, "IridiumPillar", "Iridium Pillar", 19, 4, 4, "337 1 335 2 390 10", 1,
            "Place on an outer rock. Saves 4 stability across the deposit and 9 on the core.")
    };
    private static readonly Kit Link = new(Support.Link, "CopperLink", "Copper Link", 13, 0, 0, "334 1 771 2", 2,
        "Use on either of two installed supports. Stops cracks along the link and saves 6 stability on the core.");

    private static readonly Kit[] Gear = Kits.Append(Link).ToArray();
    private const string GearTexture = "Mods/NsTut.FaultLines/Reinforcements";
    private static void RegisterGear(IDictionary<string, ObjectData> objects)
    {
        objects[BagId] = new ObjectData {
            Name = BagId, DisplayName = "Miner's Satchel", Type = "Basic", Category = -8,
            Texture = GearTexture + "/Satchel", SpriteIndex = 0, Price = 0,
            Description = "Use Tool to pack and select reinforcements. Interact with a deposit to place one.",
            ExcludeFromRandomSale = true, ExcludeFromShippingCollection = true
        };
        foreach (var kit in Gear)
            objects[kit.Id] = new ObjectData {
                Name = kit.Id, DisplayName = kit.Name, Description = kit.Description,
                Type = "Basic", Category = -8, Texture = GearTexture, SpriteIndex = (int)kit.Kind,
                Price = 0, ExcludeFromRandomSale = true, ExcludeFromShippingCollection = true
            };
    }

    private static void RegisterRecipes(IDictionary<string,string> recipes)
    {
        recipes[BagId] = $"428 1 771 10 334 1/Home/{BagId} 1/false/s Mining 11/Miner's Satchel";
        foreach (var kit in Gear)
            recipes[kit.Id] = $"{kit.Ingredients}/Home/{kit.Id} {kit.Yield}/false/s Mining {kit.Level}/{kit.Name}";
    }

    private static void LearnReinforcements()
    {
        int level = skills.GetLevel("Mining");
        if (level >= 11) Game1.player.craftingRecipes.TryAdd(BagId, 0);
        foreach (var kit in Gear)
            if (level >= kit.Level && !Game1.player.craftingRecipes.ContainsKey(kit.Id))
                Game1.player.craftingRecipes.TryAdd(kit.Id, 0);
    }

    private void RegisterReinforcements()
    {
        helper.Events.Content.AssetRequested += (_, e) =>
        {
            var name = e.NameWithoutLocale;
            if (name.IsEquivalentTo(GearTexture + "/Satchel"))
                e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/miners-satchel.png",
                    StardewModdingAPI.Events.AssetLoadPriority.Exclusive);
            else if (name.IsEquivalentTo(GearTexture))
                e.LoadFromModFile<Microsoft.Xna.Framework.Graphics.Texture2D>("assets/reinforcements.png",
                    StardewModdingAPI.Events.AssetLoadPriority.Exclusive);
            else if (name.IsEquivalentTo("Data/Objects"))
                e.Edit(a => RegisterGear(a.AsDictionary<string,ObjectData>().Data));
            else if (name.IsEquivalentTo("Data/CraftingRecipes"))
                e.Edit(a => RegisterRecipes(a.AsDictionary<string,string>().Data));
        };
        helper.Events.GameLoop.SaveLoaded += (_, _) => LearnReinforcements();
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (StardewModdingAPI.Context.IsWorldReady) LearnReinforcements();
        };
    }
}
