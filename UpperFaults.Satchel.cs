using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Rock = StardewValley.Object;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string BagId = "NsTut.FaultLines_MinersSatchel";
    private const string BagItem = "(O)" + BagId;
    private const string Pocket = Key + "Satchel/";
    private const string Selection = Pocket + "Selected";
    private const int Capacity = 999;

    private static void RegisterSatchel(Harmony harmony)
    {
        void Patch(string method, string handler) =>
            harmony.Patch(AccessTools.Method(typeof(Rock), method),
                postfix: new HarmonyMethod(typeof(UpperFaults), handler));
        Patch(nameof(Rock.maximumStackSize), nameof(BagLimit));
        Patch(nameof(Rock.canBeGivenAsGift), nameof(ProtectBag));
        Patch(nameof(Rock.canBeShipped), nameof(ProtectBag));
        Patch(nameof(Rock.canBeTrashed), nameof(ProtectContents));
    }

    private static void BagLimit(Item __instance, ref int __result)
    {
        if (__instance.QualifiedItemId == BagItem) __result = 1;
    }

    private static void ProtectBag(Item __instance, ref bool __result)
    {
        if (__instance.QualifiedItemId == BagItem) __result = false;
    }

    private static void ProtectContents(Item __instance, ref bool __result)
    {
        if (__instance.QualifiedItemId == BagItem && Gear.Any(k => CountInBag(__instance, k) > 0))
            __result = false;
    }

    private static int CountInBag(Item bag, Kit kit) =>
        bag.modData.TryGetValue(Pocket + kit.Key, out var raw) && int.TryParse(raw, out int count)
            ? Math.Clamp(count, 0, Capacity) : 0;

    private static void Store(Item bag, Kit kit, int amount)
    {
        if (amount == 0) bag.modData.Remove(Pocket + kit.Key);
        else bag.modData[Pocket + kit.Key] = amount.ToString();
    }

    private static Kit Selected(Item bag) =>
        bag.modData.TryGetValue(Selection, out string key) && Gear.FirstOrDefault(k => k.Key == key) is { } kit
            ? kit : Kits[0];

    private static string? HeldGear(Farmer who)
    {
        var item = who.ActiveObject;
        if (item?.QualifiedItemId != BagItem) return item?.QualifiedItemId;
        var kit = Selected(item);
        return CountInBag(item, kit) > 0 ? kit.Item : null;
    }

    private static void SpendGear(Farmer who, Kit kit)
    {
        if (who.ActiveObject is { QualifiedItemId: BagItem } bag)
            Store(bag, kit, CountInBag(bag, kit) - 1);
        else who.reduceActiveItemByOne();
    }

    // Only standard crafted items are interchangeable. Leave customized stacks alone.
    private static int PackGear(Farmer who, Item bag)
    {
        int total = 0;
        for (int i = 0; i < who.Items.Count; i++)
        {
            if (who.Items[i] is not Rock { Quality: 0 } item || item.modData.Any()) continue;
            var kit = Gear.FirstOrDefault(k => k.Item == item.QualifiedItemId);
            if (kit == null) continue;
            int count = CountInBag(bag, kit);
            int move = Math.Min(item.Stack, Capacity - count);
            if (move <= 0) continue;
            if (move == item.Stack) who.Items[i] = null;
            else item.Stack -= move;
            Store(bag, kit, count + move);
            total += move;
        }
        return total;
    }

    private static int UnpackGear(Farmer who, Item bag, Kit kit)
    {
        int count = CountInBag(bag, kit);
        if (count == 0) return 0;
        var remainder = who.addItemToInventory(ItemRegistry.Create(kit.Item, count));
        int left = remainder?.Stack ?? 0;
        Store(bag, kit, left);
        return count - left;
    }

    private void OpenSatchel(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsUseToolButton() || helper.Input.IsSuppressed(e.Button)
            || Game1.player.ActiveObject is not { QualifiedItemId: BagItem } bag) return;
        if (e.Button == SButton.MouseLeft && Game1.onScreenMenus.OfType<StardewValley.Menus.Toolbar>()
            .Any(bar => bar.buttons.Any(slot => slot.bounds.Contains(Game1.getMouseX(), Game1.getMouseY())))) return;
        helper.Input.Suppress(e.Button);
        Game1.activeClickableMenu = new SatchelMenu(bag);
    }
}
