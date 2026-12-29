using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;
using Placed = StardewValley.Object;

namespace FaultLines;

internal static class JewelryCategories
{
    // Keep finished pieces out of ingredient categories such as gems and monster loot.
    internal const int Jewelry = -947215;
    private static readonly HashSet<string> Pieces = new(StringComparer.Ordinal);

    internal static void Register(Harmony harmony)
    {
        Pieces.UnionWith(Stations.Jeweler.Recipes.Select(r => "(O)" + r.OutputId));
        harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.getCategoryName), Type.EmptyTypes),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Label)));
        harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.getCategoryColor), Type.EmptyTypes),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Tint)));
        harmony.Patch(AccessTools.Method(typeof(ShippingMenu), nameof(ShippingMenu.getCategoryIndexForObject), new[]{typeof(Item)}),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Group)));
    }

    // Older saves can still have the former category stored on the item.
    private static void Label(Placed __instance, ref string __result)
    {
        if (Pieces.Contains(__instance.QualifiedItemId)) __result = "Jewelry";
    }

    private static void Tint(Placed __instance, ref Color __result)
    {
        if (Pieces.Contains(__instance.QualifiedItemId)) __result = new Color(132, 54, 146);
    }

    private static void Group(Item __0, ref int __result)
    {
        if (__0 != null && (Pieces.Contains(__0.QualifiedItemId) || RingDesigns.IsBenchRing(__0)))
            __result = ShippingMenu.mining_category;
    }
}
