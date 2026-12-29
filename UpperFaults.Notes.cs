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
        var entries = new List<(int Level, object Note)>();
        string illustrations = helper.ModContent.GetInternalAssetName("assets/field-notes.png").BaseName;
        string supports = helper.ModContent.GetInternalAssetName("assets/supports.png").BaseName;
        void Add(string id, int level, string title, string icon, int iconCell, string text, bool hidden, params string[] captions)
        {
            var frames = captions.Select((caption, index) => new
            {
                Caption = caption,
                Scene = helper.ModContent.GetInternalAssetName($"assets/notes/{id}-{index}.png").BaseName,
                Sprites = Array.Empty<object>()
            }).ToArray();
            entries.Add((level, new
            {
                Id = id, Title = title, Icon = icon, IconCell = iconCell,
                IconTexture = id.StartsWith("kit.", StringComparison.Ordinal) ? supports : illustrations,
                Text = text, Level = level, Hidden = hidden, Frames = frames
            }));
        }

        Add("entry", 11, "Upper Faults", "(T)Pickaxe", 0,
            "On floor 120, strike the glowing north wall just right of the ladder. Interact to enter. Break one core to open both routes.", false,
            "Find the bright seam inside the ring of rocks.",
            "Clear one side and strike the exposed core.",
            "Read the ladder label to choose your next deposit.");
        Add("stability", 11, "Stability", "(O)390", 1,
            "The whole chamber shares 100 stability. At zero you lose the chamber for the day. Step clear of red crosses. Blasts destroy gems and core rewards.", true,
            "The amber beam adds 10 to the usual cost of 5.",
            "Breaking the beam cracks both neighboring rocks.",
            "Move outside the red crosses before the rocks fall.");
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
            Add("kit." + kit.Kind, kit.Level, kit.Name, kit.Material, (int)kit.Kind, text, false,
                "Hold the material beside a beam on the rim.",
                $"Interact to place the {kit.Name.ToLowerInvariant()} on the stone.",
                $"Core cost with this support: {cost} instead of {BaseCore}.");
        }
        Add("survey", 12, "Prospecting", "(T)Pickaxe", 2,
            "Interact with a pickaxe for 5 energy. Survey the entire deposit once. A glint marks extra loot and a red fissure warns of stress.", false,
            "Inspect a rock with the pickaxe in hand.",
            "Look for blue on the left and a fissure on the right.",
            "Take the pocket and leave the cavity intact.");
        int pair = StrengthOf(Kits[0], false, false, true) + StrengthOf(Kits[1], false, false, true);
        Add("copper", 13, "Copper links", "(O)334", 3,
            "Use a Copper Bar on either of two supports. The cable protects the shorter arc and blocks fractures. Opposite anchors protect both paths.", false,
            "Place a timber prop on the left.",
            $"Add the opposite brace. Core cost: {Reduced(BaseCore, pair)}.",
            $"Link them with copper. Core cost: {Reduced(BaseCore, pair + WireSaving)}.");
        Add("pressure", 14, "Pressure mining", "(O)749", 4,
            "Lower stability improves the chance of bonus loot. Check the forecast before committing. A collapse may bury drops.", false,
            "75 stability: a chance at extra mineral loot.",
            "50 stability: a chance at an Omni Geode.",
            "25 stability: a chance at Iridium Ore.");
        Add("deep", 17, "Deep survey", "(T)GoldPickaxe", 5,
            "A survey now costs 2 energy. Aim with your pickaxe after surveying to see the pressure roll and where a chain fracture will reach.", false,
            "The left beam sits beside a cracked rock.",
            "Brace the lower neighbor to stop one path.",
            "Follow the cracks up and around the corner.");
        Add("shard", 14, "Under strain", "(O)74", 6,
            "At 10 or less stability even a small break can expose a shard. The chamber must survive that break.", true,
            "At 10 stability, keep the core intact.",
            "Break a cheap rock beside the pillar.",
            "A lucky roll can uncover a Prismatic Shard.");
        string[] geo ={
            "Adjacent uncovered minerals give one bonus item for 3 extra stress. Mining or covering the neighbor can change the price.",
            "One rock per rim hides a cavity worth 8 extra stress. Survey it before taking risks.",
            "A support on a gemstone reaches one extra step around the rim. The gem stays locked until dismantled.",
            "Count breaks, not swings. When the counter reaches 1 the next break costs 14 extra. Choose a cheap rock.",
            "Every broken rim rock spreads cracks. Fractures travel through existing cracks. Supports and linked arcs block the spread.",
            "Each other extracted core adds 3 stress to your next break here. Consider opening paths before collecting any cores.",
            "Blue pockets pay two extra items only if stability is already 25 or lower before the break."};
        string[][] events = {
            new[] { "Find two neighboring ore nodes.", "Cover one to interrupt the pair.", "Left uncovered, the pair pays extra on a break." },
            new[] { "A cavity looks like an ordinary rock.", "Survey to reveal the red fissure on the right.", "Lock the cavity under an iron brace." },
            new[] { "Bring iron and slime to a crystalline deposit.", "Set the brace on a gem for extra reach.", "The third neighbor is still within range." },
            new[] { "One break left. Avoid the amber beam.", "Take the cheaper rock on the right.", "Step clear as the tremor hits." },
            new[] { "Spot the existing crack on the left.", "Place a timber prop below the next break.", "The crack travels upward but stops at the prop." },
            new[] { "Plan a route through the outer rocks.", "Open the right side before extracting other cores.", "One earlier core adds 3 stress to this extraction." },
            new[] { "Find the blue glint on the left.", "Brace nearby and wait for 25 stability or less.", "Break the pocket for two extra items." }
        };
        foreach (var effect in Enum.GetValues<Condition>())
            Add("geo." + effect, 11, Conditions[(int)effect], "(O)390", 7 + (int)effect, geo[(int)effect], true, events[(int)effect]);
        string[] properties ={
            "Mine above 75 stability for two bonus items. Consider taking this seam first.",
            "Keep bombs away from the surrounding rocks to earn one extra item.",
            "Every pair of intact gems adds one item. Open a path through an ordinary stone.",
            "Expect a longer extraction and 8 extra stress. Three extra items await.",
            "Budget 14 additional stress for the final blow. Gain two extra items.",
            "Wait until stability is 25 or lower for four extra items. A brace can help you survive.",
            "After mining the seam, interact with the exposed crystals for three Iridium Ore. This costs another 22 stability."};
        string[][] seams = {
            new[] { "Choose this seam while the chamber is fresh.", "Open one side and stay above 75 stability.", "Collect two extra items with the ore." },
            new[] { "Put the bomb away before clearing a path.", "Use the pickaxe on the outer rock.", "Hand mining preserves the extra gem." },
            new[] { "Count the six gems around the seam.", "Remove a plain stone to keep all three pairs.", "Three intact pairs earn three bonus items." },
            new[] { "An iron brace helps offset the extra stress.", "This seam takes 30 damage to break.", "The longer extraction earns three extra items." },
            new[] { "Place a pillar before tackling the seam.", "Allow for 14 extra stress on the last hit.", "Dodge the falling rocks before collecting loot." },
            new[] { "Wait for low stability before opening the seam.", "At 25 or less the center starts to sparkle.", "Break the glowing core for four extra items." },
            new[] { "Save enough stability for two extractions.", "Open the right side and break the first seam.", "Interact with the small crystals for 3 Iridium Ore." }
        };
        foreach (var trait in Enum.GetValues<Trait>())
            Add("core." + trait, 11, trait + " core", "(O)80", 14 + (int)trait, properties[(int)trait], true, seams[(int)trait]);
        notes.RegisterFieldNotes("Mining", JsonSerializer.Serialize(entries.OrderBy(e => e.Level).Select(e => e.Note)));
    }
}
