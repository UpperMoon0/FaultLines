using StardewValley;
using StardewValley.Objects;

namespace FaultLines;

internal static class RingDesigns
{
    // Recipe keys are stable across languages. Limit shipping to these base rings.
    private static readonly Dictionary<string,string> Designs = new()
    {
        ["Glowstone Ring"]="(O)888", ["Sturdy Ring"]="(O)525", ["Warrior Ring"]="(O)521",
        ["Thorns Ring"]="(O)839", ["Ring of Yoba"]="(O)524", ["Iridium Band"]="(O)527",
        ["Wedding Ring"]="(O)801"
    };

    internal static IEnumerable<StationRecipe> Learned()
    {
        foreach (var (key,id) in Designs)
        {
            if (!Known(key)) continue;
            var native = new CraftingRecipe(key,false);
            if (native.createItem() is not Ring ring || ring.QualifiedItemId != id ||
                native.recipeList.Count is <1 or >3 || native.recipeList.Keys.Any(k=>k.StartsWith("-"))) continue;
            var inputs = native.recipeList.ToDictionary(p=>ItemRegistry.QualifyItemId(p.Key)!,p=>p.Value);
            yield return new StationRecipe(key,ring.DisplayName,0,0,inputs,ring.sellToStorePrice(),0,ring.getDescription())
                { RingId=id };
        }
    }

    internal static bool Known(string key) => Designs.ContainsKey(key) &&
        Game1.player.craftingRecipes.ContainsKey(key) && CraftingRecipe.craftingRecipes.ContainsKey(key);

    // Keep Data/CraftingRecipes intact for native level-ups, shop purchases and perfection.
    internal static void HideBenchRecipes(List<string> __result) => __result.RemoveAll(Designs.ContainsKey);

    internal static void AllowShipping(Item __instance,ref bool __result)
    {
        if (!__result && __instance is Ring ring && ring.GetType()==typeof(Ring) &&
            Designs.ContainsValue(ring.QualifiedItemId) && ring.canBeTrashed() &&
            ring.sellToStorePrice()>0)
            __result=true;
    }

    internal static bool Craft(StationRecipe design)
    {
        if (!Known(design.Key) || Designs[design.Key]!=design.RingId) return false;
        var recipe = new CraftingRecipe(design.Key,false);
        var player = Game1.player;
        if (recipe.createItem() is not Ring ring || ring.QualifiedItemId!=design.RingId ||
            !recipe.doesFarmerHaveIngredientsInInventory() || !player.couldInventoryAcceptThisItem(ring)) return false;
        recipe.consumeIngredients(null);
        if (!player.addItemToInventoryBool(ring)) Game1.createItemDebris(ring,player.Position,player.FacingDirection);
        player.craftingRecipes[design.Key]++;
        Game1.stats.checkForCraftingAchievements();
        return true;
    }
}
