using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using Placed=StardewValley.Object;

namespace FaultLines;

internal static class GemSettings
{
    private const string Key="NsTut.FaultLines/GemGrade";
    private static readonly string[] Names={"Raw","Chipped","Standard","Fine","Flawless"};
    internal static int Percent(int index)=>index switch {1=>90,2=>125,3=>150,4=>200,_=>100};

    internal static string Available(StationRecipe recipe) =>
        recipe.GemInputs.FirstOrDefault(id=>Game1.player.Items.Where(i=>i?.QualifiedItemId==id).Sum(i=>i.Stack)>=recipe.Inputs[recipe.Primary])
        ??recipe.GemInputs.FirstOrDefault(id=>Game1.player.Items.Any(i=>i?.QualifiedItemId==id && i.Stack>0))
        ??recipe.Primary;

    internal static void Apply(Placed piece,StationRecipe design,string gem)
    {
        int grade=Array.IndexOf(design.GemInputs,gem);
        if(grade<0) return;
        piece.modData[Key]=Names[grade];
        piece.Price=design.PriceFor(gem);
    }

    internal static void Register(Harmony harmony)
    {
        harmony.Patch(AccessTools.Method(typeof(Item),nameof(Item.canStackWith)),
            postfix:new HarmonyMethod(typeof(GemSettings),nameof(Stack)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Placed),nameof(Placed.getDescription)),
            postfix:new HarmonyMethod(typeof(GemSettings),nameof(Describe)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Placed),nameof(Placed.drawInMenu),
            new[]{typeof(SpriteBatch),typeof(Vector2),typeof(float),typeof(float),typeof(float),
                typeof(StackDrawType),typeof(Color),typeof(bool)}),
            postfix:new HarmonyMethod(typeof(GemSettings),nameof(Draw)));
    }

    // Original pieces without a grade remain compatible with raw settings.
    private static int Grade(Item item)=>item.modData.TryGetValue(Key,out string grade)
        ? Math.Max(0,Array.IndexOf(Names,grade)):0;

    private static void Stack(Item __instance,object __0,ref bool __result)
    {
        if(__result && __0 is Item other && __instance.Category==JewelryCategories.Jewelry)
            __result=Grade(__instance)==Grade(other);
    }

    private static void Describe(Placed __instance,ref string __result)
    {
        if(__instance.modData.TryGetValue(Key,out string grade))
            __result+="\nGem cut: "+grade;
    }

    private static void Draw(Placed __instance,SpriteBatch __0,Vector2 __1,float __2,float __3,float __4)
    {
        if(__instance.Category!=JewelryCategories.Jewelry) return;
        int grade=Grade(__instance);
        DrawMark(__0,grade,__1+new Vector2(32)+new Vector2(-20,__instance.Quality>0?-20:20)*__2,__2,__3,__4);
    }

    internal static void DrawMark(SpriteBatch batch,int grade,Vector2 center,float scale,float alpha=1f,float depth=1f)
    {
        if(grade<=0) return;
        batch.Draw(Game1.content.Load<Texture2D>(Workshops.Texture),center,
            new Rectangle((grade-1)*8,80,8,8),Color.White*alpha,0f,new Vector2(4),3f*scale,
            SpriteEffects.None,Math.Min(1f,depth+0.0001f));
    }
}
