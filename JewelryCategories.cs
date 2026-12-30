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
        Pieces.UnionWith(Stations.Jeweler.Recipes.Where(r=>r.Result==null).Select(r => "(O)" + r.OutputId));
        harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.getCategoryName), Type.EmptyTypes),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Label)));
        harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.getCategoryColor), Type.EmptyTypes),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Tint)));
        harmony.Patch(AccessTools.Method(typeof(ShippingMenu), nameof(ShippingMenu.getCategoryIndexForObject), new[]{typeof(Item)}),
            postfix: new HarmonyMethod(typeof(JewelryCategories), nameof(Group)));
    }

    internal static void AddGiftTastes(IDictionary<string,string> tastes)
    {
        // Personal taste rows alternate dialogue with lists of unqualified item IDs.
        // Preserve existing opinions, localized dialogue and any extra fields.
        foreach (var design in Stations.Jeweler.Recipes.Where(r=>r.Result==null))
        {
            foreach (var npc in design.LovedBy) Add(npc, 1, design.OutputId);
            foreach (var npc in design.LikedBy) Add(npc, 3, design.OutputId);
        }

        void Add(string npc, int slot, string id)
        {
            if (!tastes.TryGetValue(npc, out var row)) return;
            var fields = row.Split('/');
            if (fields.Length < 10) return;
            for (int i = 1; i < 10; i += 2)
                if (fields[i].Split(' ').Any(token => token == id || token == "(O)" + id)) return;
            fields[slot] = (fields[slot] + " " + id).Trim();
            tastes[npc] = string.Join("/", fields);
        }
    }

    // Older saves can still have the former category stored on the item.
    private static void Label(Placed __instance, ref string __result)
    {
        if (Pieces.Contains(__instance.QualifiedItemId)) __result = "Fine Jewelry";
    }

    private static void Tint(Placed __instance, ref Color __result)
    {
        if (Pieces.Contains(__instance.QualifiedItemId)) __result = new Color(132, 54, 146);
    }

    private static void Group(Item __0, ref int __result)
    {
        if (__0 != null && Pieces.Contains(__0.QualifiedItemId))
            __result = ShippingMenu.mining_category;
    }
}
