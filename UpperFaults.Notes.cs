using System.Text.Json;
using StardewModdingAPI;
using StardewValley;

namespace FaultLines;

public interface IFieldNotes
{
    void RegisterFieldNotes(string id, string json);
    bool DiscoverFieldNote(string id, string noteId);
}

internal sealed partial class UpperFaults
{
    private static IFieldNotes? notes;
    private static void Learn(string id)
    {
        if (notes?.DiscoverFieldNote("Mining", id) == true) hazard.Value.NoteTicks = 240;
    }
    private void RegisterNotes()
    {
        // Leave the playable cave available with earlier Valley Skills installations.
        notes = helper.ModRegistry.GetApi<IFieldNotes>("NsTut.ValleySkills");
        if (notes == null) return;
        string overlay = helper.ModContent.GetInternalAssetName("assets/supports.png").BaseName;
        string core = helper.ModContent.GetInternalAssetName("assets/deposit-cores.png").BaseName;
        object Item(string id, int x, int y) => new { Item = id, X = x, Y = y, Motion = x is 1 or 6 ? "bob" : null };
        object MarkAt(int cell, int x, int y) => new { Texture = overlay, Cell = cell, X = x, Y = y, Motion = cell switch { 5 => "wire", 9 => "swing", 8 or 12 or 13 or 15 => "pulse", _ => null } };
        object Frame(string caption, params object[] extra) => Scene(caption, null, null, extra);
        object Compare(string caption, int from, int to, params object[] extra) => Scene(caption, "-" + from, "-" + to, extra);
        object Scene(string caption, string? before, string? after, object[] extra) => new
        {
            Before = before,
            After = after,
            Caption = caption,
            Sprites = new object[]{
                new{Texture=core,Cell=0,Pixels=32,X=3,Y=2,Size=2},
                Item("(O)290",3,1),Item("(O)764",4,1),Item("(O)668",2,2),Item("(O)670",2,3),
                Item("(O)765",5,2),Item("(O)764",5,3),Item("(O)668",3,4),Item("(O)290",4,4)
            }.Concat(extra).ToArray()
        };
        var entries = new List<(int Level, object Note)>();
        void Add(string id, int level, string title, string icon, string text, bool hidden, params object[] frames) =>
            entries.Add((level, new { Id = id, Title = title, Icon = icon, Text = text, Level = level, Hidden = hidden, Frames = frames }));

        Add("entry", 11, "Clint's sketch", "(T)Pickaxe",
            "On floor 120, strike the glowing north wall just right of the ladder. Interact to enter. Break one core to open both routes.", false,
            Frame("Clear one edge of the deposit.", MarkAt(13, 3, 1), MarkAt(9, 3, 0)),
            Frame("Swing at any part of the glowing seam.", MarkAt(9, 3, 2), MarkAt(15, 4, 2)),
            Frame("Inspect both ladders before choosing a route.", MarkAt(15, 0, 2), MarkAt(15, 7, 2)));
        Add("stability", 11, "Stability", "(O)390",
            "The whole chamber shares 100 stability. At zero you lose the chamber for the day. Step clear of red crosses. Blasts destroy gems and core rewards.", true,
            Frame("A normal outer rock costs 5.", MarkAt(13, 3, 1)),
            Frame("An amber beam carries 10 extra stress.", MarkAt(6, 3, 1)),
            Frame("Break it and its neighbors crack.", MarkAt(7, 2, 2), MarkAt(7, 4, 1)));
        foreach (var kit in Kits)
        {
            string text = kit.Kind switch
            {
                Support.Wood => "Hold 10 Wood and interact with an outer rock. A prop protects the core and one neighbor each way for three breaks.",
                Support.Iron => "Hold an Iron Bar with 5 Slime. Protect two neighbors each way. Use an axe or empty hand to remove it. The materials and socket are lost.",
                Support.Anchor => "Set a Topaz on a rim rock. It shatters to reduce the next impact of 12 or more on this deposit to 1.",
                Support.Gold => "Place a Gold Bar to gain one extra item per covered hand extraction. The core and rocks within two steps cost 4 more.",
                _ => "Place an Iridium Bar for protection across the whole deposit. It locks the rock beneath it until dismantled."
            };
            int cost = kit.Kind switch
            {
                Support.Gold => BaseCore + 4,
                Support.Anchor => 1,
                _ => Reduced(BaseCore, StrengthOf(kit, true, false, true))
            };
            Add("kit." + kit.Kind, kit.Level, kit.Name, kit.Material, text, false,
                Frame("Target an amber beam. This rock will be locked.", MarkAt(6, 3, 1), Item(kit.Material, 1, 1)),
                Frame("Interact to install. Two supports fit per deposit.", MarkAt((int)kit.Kind, 3, 1), MarkAt(13, 4, 1), MarkAt(13, 2, 2)),
                Compare("Stability lost when the core breaks.", BaseCore, cost, MarkAt((int)kit.Kind, 3, 1), MarkAt(9, 3, 2), MarkAt(15, 4, 2)));
        }
        Add("survey", 12, "Prospecting", "(T)Pickaxe",
            "Interact with a pickaxe for 5 energy. Survey the entire deposit once. A glint marks extra loot and a red fissure warns of stress.", false,
            Frame("Interact without swinging.", MarkAt(9, 3, 1)),
            Frame("Inspect the blue glint.", MarkAt(8, 2, 2), MarkAt(7, 5, 2)));
        var a = MarkAt(0, 3, 1); var b = MarkAt(1, 5, 2);
        int pair = StrengthOf(Kits[0], false, false, true) + StrengthOf(Kits[1], false, false, true);
        Add("copper", 13, "Copper links", "(O)334",
            "Use a Copper Bar on either of two supports. The cable protects the shorter arc and blocks fractures. Opposite anchors protect both paths.", false,
            Frame($"Two ordinary supports. Core cost {Reduced(BaseCore, pair)}.", a, b),
            Frame("Use copper on either anchor.", a, b, Item("(O)334", 3, 0), MarkAt(13, 4, 1)),
            Compare("Core cost with the link. Removing either prop cuts it.", Reduced(BaseCore, pair), Reduced(BaseCore, pair + WireSaving), a, b, MarkAt(5, 3, 1), MarkAt(5, 4, 1), MarkAt(5, 5, 2)));
        Add("pressure", 14, "Pressure mining", "(O)749",
            "Lower stability improves the chance of bonus loot. Check the forecast before committing. A collapse may bury drops.", false,
            Frame("At 75 or less, bonus drops become possible.", MarkAt(9, 3, 1)),
            Frame("At 50 or less, look for geodes.", Item("(O)749", 6, 2)),
            Frame("At 25 or less, look for iridium.", Item("(O)386", 6, 2), MarkAt(11, 3, 1)));
        Add("deep", 17, "Deep survey", "(T)GoldPickaxe",
            "A survey now costs 2 energy. Aim with your pickaxe after surveying to see the pressure roll and where a chain fracture will reach.", false,
            Frame("A crack can travel through a weakened stone.", MarkAt(6, 3, 1), MarkAt(7, 4, 1)),
            Frame("Look for amber corners before swinging.", MarkAt(7, 4, 1), MarkAt(12, 5, 2)));
        Add("shard", 14, "Under strain", "(O)74",
            "Below 11 stability even a small break can expose a shard. The chamber must survive that break.", true,
            Frame("Check the cost first.", MarkAt(11, 3, 1)), Frame("A rare find!", Item("(O)74", 6, 2)));
        string[] geo ={
            "Adjacent uncovered minerals give one bonus item for 3 extra stress. Mining or covering the neighbor can change the price.",
            "One rock per rim hides a cavity worth 8 extra stress. Survey it before taking risks.",
            "A support on a gemstone reaches one extra step around the rim. The gem stays locked until dismantled.",
            "Count breaks, not swings. When the counter reaches 1 the next break costs 14 extra. Choose a cheap rock.",
            "Every broken rim rock spreads cracks. Fractures travel through existing cracks. Supports and linked arcs block the spread.",
            "Each other extracted core adds 3 stress to your next break here. Consider opening paths before collecting any cores.",
            "Blue pockets pay two extra items only if stability is already 25 or lower before the break."};
        foreach (var effect in Enum.GetValues<Condition>())
        {
            int i = (int)effect;
            Add("geo." + effect, 11, Conditions[i], "(O)390", geo[i], true,
                Frame("Check the chamber conditions.", MarkAt(9, 3, 1)),
                Frame(new[] { "Check neighboring ore.", "Watch for hidden cavities.", "Use a gem as an anchor.", "Watch the tremor counter.", "Stop the crack with a brace.", "Plan which core to take last.", "Leave this pocket for later." }[i],
                    MarkAt(new[] { 13, 7, 1, 11, 7, 11, 8 }[i], 4, 1), MarkAt(effect == Condition.Brittle ? 0 : 15, 5, 2)));
        }
        string[] properties ={
            "Mine above 75 stability for two bonus items. Consider taking this seam first.",
            "Keep bombs away from the surrounding rocks to earn one extra item.",
            "Every pair of intact gems adds one item. Open a path through an ordinary stone.",
            "Expect a longer extraction and 8 extra stress. Three extra items await.",
            "Budget 14 additional stress for the final blow. Gain two extra items.",
            "Wait until stability is 25 or lower for four extra items. A brace can help you survive.",
            "After mining the seam, interact with the exposed crystals for three Iridium Ore. This costs another 22 stability."};
        foreach (var trait in Enum.GetValues<Trait>())
            Add("core." + trait, 11, trait + " core", "(O)80", properties[(int)trait], true,
                Frame("Approach the seam to read its property.", MarkAt(9, 3, 2)),
                Frame("Check the forecast before the final blow.", MarkAt(trait == Trait.Twin ? 10 : 15, 3, 2)));
        notes.RegisterFieldNotes("Mining", JsonSerializer.Serialize(entries.OrderBy(e => e.Level).Select(e => e.Note)));
    }
}
