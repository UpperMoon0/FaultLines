using StardewValley;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Placed=StardewValley.Object;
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

    internal static bool HasDesign(Farmer farmer) =>
        Designs.Keys.Any(key => farmer.craftingRecipes.ContainsKey(key) && CraftingRecipe.craftingRecipes.ContainsKey(key));

    // Use standard material and resale values so professions and profit margins don't change time.
    private static int Duration(Dictionary<string,int> inputs, Ring ring)
    {
        long cost=inputs.Sum(pair=>Game1.objectData.TryGetValue(ItemRegistry.GetDataOrErrorItem(pair.Key).ItemId,out var data)
            ? (long)data.Price*pair.Value : 0L);
        int sale=ring.salePrice()/2;
        return 10*(int)Math.Clamp(2+(cost+2L*sale+750)/1500,3,12);
    }

    internal static IEnumerable<StationRecipe> Learned()
    {
        foreach (var (key,id) in Designs)
        {
            if (!Known(key)) continue;
            var native = new CraftingRecipe(key,false);
            if (native.createItem() is not Ring ring || ring.QualifiedItemId != id ||
                native.recipeList.Count is <1 or >3 || native.recipeList.Keys.Any(k=>k.StartsWith("-"))) continue;
            var inputs = native.recipeList.ToDictionary(p=>ItemRegistry.QualifyItemId(p.Key)!,p=>p.Value);
            yield return new StationRecipe(key,ring.DisplayName,0,Duration(inputs,ring),inputs,ring.sellToStorePrice(),0,ring.getDescription())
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

    // heldObject can only hold Object. Store the wearable in the machine's serialized
    // Item field and reserve the bench until pickup, without exposing a fake pipe output.
    internal static bool Pending(Placed bench) => bench.lastInputItem.Value is Ring && Stations.For(bench)!=null;

    internal static bool CanRemove(Placed __instance) => !Pending(__instance);

    internal static void Advance(Placed __instance,int __0)
    {
        if(!Game1.IsMasterGame || !Pending(__instance) || __instance.MinutesUntilReady<=0 || __0<=0) return;
        __instance.MinutesUntilReady=Math.Max(0,__instance.MinutesUntilReady-__0);
        if(__instance.MinutesUntilReady==0)
        {
            __instance.showNextIndex.Value=false;
            __instance.Location?.localSound("dwop");
        }
    }

    internal static void DrawReady(Placed __instance,SpriteBatch __0,int __1,int __2,float __3)
    {
        if(!Pending(__instance) || __instance.MinutesUntilReady>0) return;
        var position=Game1.GlobalToLocal(Game1.viewport,new Vector2(__1*64+32,__2*64-64));
        position.Y+=4*(float)Math.Sin(Game1.currentGameTime.TotalGameTime.TotalMilliseconds/250);
        var data=ItemRegistry.GetDataOrErrorItem(__instance.lastInputItem.Value.QualifiedItemId);
        __0.Draw(Game1.mouseCursors,position-new Vector2(32,40),new Rectangle(141,465,20,24),
            Color.White*__3,0,Vector2.Zero,3.2f,SpriteEffects.None,.98f);
        __0.Draw(data.GetTexture(),position-new Vector2(0,8),data.GetSourceRect(),Color.White*__3,
            0,new Vector2(8),3,SpriteEffects.None,.981f);
    }

    internal static bool Collect(Placed bench)
    {
        if(!Pending(bench) || bench.MinutesUntilReady>0 || !InReach(bench)) return false;
        var ring=bench.lastInputItem.Value;
        if(!Game1.player.couldInventoryAcceptThisItem(ring) || !Game1.player.addItemToInventoryBool(ring)) return false;
        bench.lastInputItem.Value=null;
        return true;
    }

    internal static bool InReach(Placed bench) =>
        Game1.currentLocation.objects.TryGetValue(bench.TileLocation,out var placed) && ReferenceEquals(placed,bench) &&
        Utility.tileWithinRadiusOfPlayer((int)bench.TileLocation.X,(int)bench.TileLocation.Y,1,Game1.player);

    internal static bool Craft(Placed bench,StationRecipe design)
    {
        if (!Stations.CanUse(bench) || !Known(design.Key) || Designs[design.Key]!=design.RingId) return false;
        var recipe = new CraftingRecipe(design.Key,false);
        var player = Game1.player;
        if (recipe.createItem() is not Ring ring || ring.QualifiedItemId!=design.RingId ||
            !recipe.doesFarmerHaveIngredientsInInventory()) return false;
        recipe.consumeIngredients(null);
        bench.lastInputItem.Value=ring;
        bench.lastOutputRuleId.Value=null;
        bench.MinutesUntilReady=design.Minutes;
        bench.showNextIndex.Value=true;
        player.craftingRecipes[design.Key]++;
        Game1.stats.checkForCraftingAchievements();
        return true;
    }
}
