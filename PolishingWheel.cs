using HarmonyLib;
using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Objects;
using Placed = StardewValley.Object;

namespace FaultLines;

internal static class PolishingWheel
{
    private const string Prefix = "NsTut.FaultLines_";
    internal const string Id = Prefix + "PolishingWheel";
    internal const string Texture = "Mods/NsTut.FaultLines/Polishing";
    internal const int Level = 15;
    internal const string Hint = "Balance the wheel to improve Fine Jewelry. Keeps the gem cut.";

    internal sealed record Finish(string Key, string Name, string Ingredients, int Yield,
        int From, int To, string Tier, int Hours, int Sprite, int Cost)
    {
        public string ItemId => Prefix + Key;
        public MachineData Machine { get; } = new() { OutputRules = new(), ShowNextIndexWhileWorking = true };
        public string Description => $"Polishing Wheel: {Tier}. A balanced steady run takes {Hours} hours.";
    }

    private static readonly Finish[] Steps =
    {
        new("PolishingCompound", "Polishing Compound", "338 1 766 5", 5, 0, 1, "Normal to Silver", 4, 4, 15),
        new("DiamondAbrasive", "Diamond Abrasive", "72 1 "+Prefix+"Abrasive 4", 10, 1, 2, "Silver to Gold", 12, 5, 77),
        new("PrismaticPolish", "Prismatic Polish", "74 1 910 1", 20, 2, 4, "Gold to Iridium", 36, 6, 250)
    };
    private static readonly Dictionary<string,int> BasePrices = new();
    private static readonly MachineData Discovery = new() { OutputRules = new(), ShowNextIndexWhileWorking = true };

    internal static void Register(Harmony harmony)
    {
        foreach (var recipe in Stations.Jeweler.Recipes.Where(r => r.Result == null && r.RingId == null))
            BasePrices.Add(recipe.Icon, recipe.Price);
        foreach (var step in Steps)
        {
            step.Machine.AdditionalConsumedItems = new()
            {
                new() { ItemId = "(O)" + step.ItemId, RequiredCount = 1,
                    InvalidCountMessage = "Requires 1 " + step.Name + "." }
            };
            foreach (string id in BasePrices.Keys)
                step.Machine.OutputRules.Add(new MachineOutputRule
                {
                    Id = step.Key + id, MinutesUntilReady = step.Hours * 60,
                    Triggers = new() { new() { Trigger = MachineOutputTrigger.ItemPlacedInMachine,
                        RequiredItemId = id, RequiredCount = 1 } },
                    OutputItem = new() { new() { ItemId = id, MinStack = 1, MaxStack = 1 } }
                });
        }
        Discovery.OutputRules = Steps[0].Machine.OutputRules.ToList();
        Discovery.AdditionalConsumedItems = Steps.SelectMany(step => step.Machine.AdditionalConsumedItems).ToList();
        harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.PlaceInMachine)),
            prefix: new HarmonyMethod(typeof(PolishingWheel), nameof(SelectFinish)),
            postfix: new HarmonyMethod(typeof(PolishingWheel), nameof(FinishLoad)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Placed), "getPriceAfterMultipliers"),
            prefix: new HarmonyMethod(typeof(PolishingWheel), nameof(PriceBeforeProfessions)));
    }

    // Advertise all designs and tier consumables to filtered pipe discovery. Resolve the actual
    // consumable per input, without mutating the machine shared by other wheels.
    internal static MachineData Machine => Discovery;
    internal static bool IsWheel(Placed obj) => obj.bigCraftable.Value && obj.ItemId == Id;
    internal static Finish? For(Item? item) => item != null && BasePrices.ContainsKey(item.QualifiedItemId)
        ? Steps.FirstOrDefault(s => s.From == item.Quality) : null;

    // At standard margins, relative to selling the current piece and polish ingredients.
    internal static int Net(Item input, Finish step, int quality)
    {
        int price = BasePrices[input.QualifiedItemId];
        return price*quality/4 - price*step.From/4 - step.Cost;
    }

    internal static bool Run(Placed wheel, Placed input, PolishPlan plan, bool fast)
    {
        var step = For(input);
        if (step == null || !BenchAccess.CanEdit(wheel) || !Stations.Idle(wheel)
            || !RingDesigns.InReach(wheel) || Placed.autoLoadFrom != null
            || input.Stack <= 0 || !Game1.player.Items.Any(i => ReferenceEquals(i,input))) return false;
        if (!wheel.PlaceInMachine(step.Machine, input, false, Game1.player)) return false;
        wheel.MinutesUntilReady = plan.Minutes(step.Hours, fast);
        if (fast)
        {
            int roll = Game1.random.Next(100);
            wheel.heldObject.Value.Quality = plan.Result(step.From, step.To, roll);
        }
        return true;
    }

    private static bool SelectFinish(Placed __instance, ref MachineData __0, Item __1, bool __2)
    {
        if (!IsWheel(__instance)) return true;
        if (BenchAccess.Reserved(__instance) && (Placed.autoLoadFrom != null || !BenchAccess.CanEdit(__instance))) return false;
        var step = For(__1);
        if (step == null || __1 is not Placed)
        {
            if (!__2 && Placed.autoLoadFrom == null && __1 != null)
                Game1.showRedMessage(BasePrices.ContainsKey(__1.QualifiedItemId)
                    ? "Already fully polished." : "Use Fine Jewelry.");
            return false;
        }
        __0 = step.Machine;
        return true;
    }

    private static void FinishLoad(Placed __instance, bool __2, bool __result)
    {
        if (!__result || __2 || __instance.QualifiedItemId != "(BC)" + Id) return;
        // Stardew snapshots a single input before debiting the stack.
        var original = __instance.lastInputItem.Value;
        var piece = (Placed)original.getOne();
        piece.Quality = Steps.First(s => s.From == original.Quality).To;
        __instance.heldObject.Value = piece;
        // Unattended wheels use a conservative feed rate.
        __instance.MinutesUntilReady = __instance.MinutesUntilReady * 3 / 2;
    }

    // Vanilla has already multiplied the cut price. Add stars against the
    // raw design instead, before the game applies professions and farm margins.
    private static void PriceBeforeProfessions(Placed __instance, ref float __0)
    {
        if (__instance.Quality > 0 && __instance.Category == JewelryCategories.Jewelry
            && BasePrices.TryGetValue(__instance.QualifiedItemId, out int raw))
            __0 = __instance.Price + raw * __instance.Quality / 4;
    }

    internal static void Objects(IDictionary<string,ObjectData> data)
    {
        foreach (var step in Steps)
            data[step.ItemId] = new ObjectData
            {
                Name = step.ItemId, DisplayName = step.Name, Description = step.Description,
                Texture = Texture, SpriteIndex = step.Sprite, Type = "Basic", Category = -8,
                Price = 1, ExcludeFromRandomSale = true, ExcludeFromShippingCollection = true
            };
    }

    internal static void Recipes(IDictionary<string,string> recipes)
    {
        recipes[Id] = $"388 50 335 3 336 1 338 5 787 1/Home/{Id}/true/null/Polishing Wheel";
        foreach (var step in Steps)
            recipes[step.ItemId] = $"{step.Ingredients}/Home/{step.ItemId} {step.Yield}/false/null/{step.Name}";
    }

    internal static void Learn(Farmer farmer)
    {
        farmer.craftingRecipes.TryAdd(Id, 0);
        foreach (var step in Steps) farmer.craftingRecipes.TryAdd(step.ItemId, 0);
    }
}
