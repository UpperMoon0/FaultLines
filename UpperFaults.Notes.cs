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
        notes?.DiscoverFieldNote("Mining", id);
    }
    private static void LearnGear(Kit kit) => Learn(kit == Link ? "copper" : "kit." + kit.Kind);

    private static void ObserveItem(Item item)
    {
        ObserveWorkshop(item);
        if (item.QualifiedItemId == BagItem)
        {
            foreach (var kit in Gear)
                if (CountInBag(item, kit) > 0) LearnGear(kit);
        }
        else if (Gear.FirstOrDefault(k => k.Item == item.QualifiedItemId) is { } kit)
            LearnGear(kit);
    }

    private static void Observe(Farmer farmer)
    {
        if (notes == null || farmer != Game1.player) return;
        if (Done("Listen") || farmer.modData.ContainsKey(Opened)) Learn("entry");
        foreach (var item in farmer.Items)
            if (item != null) ObserveItem(item);
        ObserveStations(farmer);
        var c = farmer.currentLocation;
        if (!InFaults(c) || c.modData.ContainsKey(Closed) || Stability(c) == 0) return;
        if (c.modData.TryGetValue(Theme, out string theme)) Learn("vein." + theme);
        if (Depth(c) > 1) Learn("descent");
        if (farmer.Items.Any(i => i?.QualifiedItemId is "(O)286" or "(O)287" or "(O)288")) Learn("blast");
        if (Stability(c) <= 50) Learn("pressure");
        foreach (var o in LayoutOf(c).Centers)
        {
            if (Microsoft.Xna.Framework.Vector2.DistanceSquared(o, farmer.Tile) > 25) continue;
            if (CoreAt(c, o, out _))
            {
                Learn("rockfall");
                Learn("survey");
                Learn("core." + Property(c, o));
            }
            if (Mark(c, "Survey", o)) Learn("deep");
            var supports = Supports(c, o).ToArray();
            foreach (var support in supports) LearnGear(support.Kit);
            if (supports.Length >= 2) Learn("copper");
        }
    }

    private void RegisterNotes()
    {
        // Leave the playable cave available with earlier Valley Skills installations.
        notes = helper.ModRegistry.GetApi<IFieldNotes>("NsTut.ValleySkills");
        if (notes == null) return;
        helper.Events.Player.InventoryChanged += (_, e) =>
        {
            if (!Context.IsWorldReady || !e.IsLocalPlayer || e.Player != Game1.player) return;
            foreach (var item in e.Added) ObserveItem(item);
        };
        var entries = new List<(int Level, object Note)>();
        string illustrations = helper.ModContent.GetInternalAssetName("assets/field-notes.png").BaseName;
        string supports = helper.ModContent.GetInternalAssetName("assets/reinforcements.png").BaseName;
        string journal = helper.ModContent.GetInternalAssetName("assets/workshop-notes.png").BaseName;
        var lessons = Lessons.ToDictionary(l => l.Id);
        void Add(string id, int level, string title, string icon, int iconCell, string text, params string[] captions)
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
                IconTexture = lessons.ContainsKey(id) ? journal : id == "copper" || id.StartsWith("kit.", StringComparison.Ordinal) ? supports : illustrations,
                Text = text, Level = level, Hidden = true, Frames = frames,
                Hint = lessons.TryGetValue(id, out var lesson) ? lesson.Hint : id switch
                {
                    "entry" => "Inspect the wall on floor 120.",
                    "stability" => "Enter the Upper Faults.",
                    "survey" => "Approach a mineral deposit.",
                    "deep" => "Examine a surveyed deposit.",
                    "pressure" => "Explore at 50 stability or less.",
                    "shard" => "Discover a rare pressure drop.",
                    "copper" => "Carry a link or place two supports.",
                    _ when id.StartsWith("kit.") => "Find or craft this support.",
                    _ when id.StartsWith("geo.") => "Explore a new chamber.",
                    _ => "Examine an unfamiliar core."
                }
            }));
        }

        Add("entry", 11, "Upper Faults", "(T)Pickaxe", 0,
            "Inspect the turquoise crack on floor 120. Follow Clint's journal quests, then return with his tuning fork to open the passage.",
            "Listen at the crack just right of the ladder.",
            "Mine the glowing core to open both ladders.",
            "The ladder trim shows the next cave’s mineral.");
        Add("stability", 11, "Stability", "(O)390", 1,
            "Start with 100 stability. Rim rocks usually cost 5, cores 18. Loose rocks cost nothing. At zero, everyone here passes out.",
            "The gold stripe warns you this rock costs 15.",
            "Break it and both nearby rocks crack.",
            "Step clear of the shadows and falling grit.");
        foreach (var kit in Kits)
        {
            int RegularLoss(bool amber) => Reduced(BaseCore, StrengthOf(kit, amber, false, true));
            void Guide(string purpose, string prepare, string place, string result) =>
                Add("kit." + kit.Kind, kit.Level, kit.Name, kit.Item, (int)kit.Kind, purpose, prepare, place, result);

            switch (kit.Kind)
            {
                case Support.Wood:
                    Guide($"Breaking a core costs {BaseCore} stability. A prop cuts it to {RegularLoss(false)}, or {RegularLoss(true)} on a striped rock. It covers the core and both neighbors for three breaks.",
                        "Craft 2 props from 20 Wood and 5 Fiber.",
                        "Hold a prop and use it on the striped rock.",
                        $"At 50 stability, breaking this core leaves {50 - RegularLoss(true)}.");
                    break;
                case Support.Iron:
                    Guide("An iron brace lasts until you remove it. It protects the core and the two nearest rocks on each side of the brace.",
                        "Craft with 1 Iron Bar, 5 Slime and 5 Wood.",
                        "Place the brace on the striped rock on the right.",
                        $"Breaking the core costs {RegularLoss(true)} stability instead of {BaseCore}.");
                    break;
                case Support.Anchor:
                    Guide("A Topaz fuse works once. If a break would cost 12 or more stability, the fuse shatters and you lose just 1.",
                        "Craft 2 fuses with 1 Topaz and 1 Refined Quartz.",
                        "Place the fuse before mining the core.",
                        $"The fuse broke. You lost 1 stability instead of {BaseCore}.");
                    break;
                case Support.Gold:
                    Guide("Get one extra item when you mine the core or either of the two closest rocks on each side. Each of those breaks costs 4 extra stability.",
                        "Craft with 1 Gold Bar, 1 Quartz and 2 Solar Essence.",
                        "Place the resonator on the right.",
                        $"One extra item. You lost {BaseCore + 4} stability instead of {BaseCore}.");
                    break;
                case Support.Pillar:
                    Guide("A pillar reduces stability loss across the whole deposit. Remove it to mine the rock underneath.",
                        "Craft with 1 Iridium Bar, 2 Iron Bars and 10 Stone.",
                        "Place the pillar on the striped rock on the left.",
                        $"Breaking the core costs {RegularLoss(true)} stability instead of {BaseCore}.");
                    break;
            }
        }
        Add("survey", 12, "Prospecting", "(T)Pickaxe", 2,
            "Interact with a pickaxe for 5 energy. Survey once per deposit. A glint marks extra loot. A dark hollow costs 8 more stability.",
            "Inspect a rock with the pickaxe in hand.",
            "Look for blue on the left and a fissure on the right.",
            "Take the pocket and leave the cavity intact.");
        int pair = StrengthOf(Kits[0], false, false, true) + StrengthOf(Kits[1], false, false, true);
        Add("copper", Link.Level, Link.Name, Link.Item, (int)Link.Kind,
            "Craft 2 links with 1 Copper Bar and 2 Fiber. Use one on either support to stop cracks between them. Opposite supports protect the whole rim.",
            "Place a timber prop on the left.",
            $"Add a brace opposite. Mining the core costs {Reduced(BaseCore, pair)} stability.",
            $"Link the supports. Now you lose just {Reduced(BaseCore, pair + WireSaving)} stability.");
        Add("pressure", 14, "Pressure mining", "(O)749", 4,
            "Lower stability improves the chance of bonus loot. Check the forecast before committing. A collapse knocks you out.",
            "75 stability: a chance at extra mineral loot.",
            "50 stability: a chance at an Omni Geode.",
            "25 stability: a chance at Iridium Ore.");
        Add("deep", 17, "Deep survey", "(T)GoldPickaxe", 5,
            "A survey now costs 2 energy. Aim with your pickaxe after surveying to see the pressure roll and where a chain fracture will reach.",
            "The left beam sits beside a cracked rock.",
            "Brace the lower neighbor to stop one path.",
            "Follow the cracks up and around the corner.");
        Add("shard", 14, "Under strain", "(O)74", 6,
            "At 10 or less stability even a small break can expose a shard. The chamber must survive that break.",
            "At 10 stability, keep the core intact.",
            "Mine the ordinary rock beside the pillar.",
            "A lucky roll can uncover a Prismatic Shard.");
        string[] geo ={
            "Break ore beside another uncovered mineral to gain one bonus item and lose 3 extra stability.",
            "One rock per rim hides a cavity that costs 8 extra stability. Survey it before taking risks.",
            "A support on a gemstone reaches one extra step around the rim. The gem stays locked until dismantled.",
            "Count breaks, not swings. When the counter reaches 1 the next break takes 14 extra stability. Pick a low-risk rock.",
            "Every broken rim rock spreads cracks. Fractures travel through existing cracks. Supports and linked arcs block the spread.",
            "Each core mined elsewhere in this chamber adds 3 to the stability lost per break here. Mine your favorite rocks first.",
            "Blue pockets pay two extra items only if stability is already 25 or lower before the break."};
        string[][] events = {
            new[] { "Find two neighboring ore nodes.", "Cover one to interrupt the pair.", "Left uncovered, the pair pays extra on a break." },
            new[] { "A cavity looks like an ordinary rock.", "Survey to reveal the hollow on the right.", "Lock the cavity under an iron brace." },
            new[] { "Bring iron and slime to a crystalline deposit.", "Set the brace on a gem for extra reach.", "The third neighbor is still within range." },
            new[] { "One break left. Avoid the amber beam.", "Take the ordinary rock on the right.", "Step clear as the tremor hits." },
            new[] { "Spot the existing crack on the left.", "Place a timber prop below the next break.", "The crack travels upward but stops at the prop." },
            new[] { "Choose the rocks you want to keep.", "Mine the right rock before other cores.", "With one core gone, you lose 3 extra stability." },
            new[] { "Find the blue glint on the left.", "Brace nearby and wait for 25 stability or less.", "Break the pocket for two extra items." }
        };
        foreach (var effect in Enum.GetValues<Condition>())
            Add("geo." + effect, 11, Conditions[(int)effect], "(O)390", 7 + (int)effect, geo[(int)effect], events[(int)effect]);
        string[] properties ={
            "Mine above 75 stability for two bonus items. Consider taking this seam first.",
            "Keep bombs away from the surrounding rocks to earn one extra item.",
            "Every pair of intact gems adds one item. Break a plain rock to reach the core.",
            "This core takes more hits. When it breaks, you lose 8 extra stability and get three extra items.",
            "Budget 14 more stability for the final blow. Gain two extra items.",
            "Wait until stability is 25 or lower for four extra items. A brace can help you survive.",
            "After mining the seam, interact with the exposed crystals for three Iridium Ore. This costs another 22 stability."};
        string[][] seams = {
            new[] { "Choose this seam while the chamber is fresh.", "Keep stability above 75 for the bonus.", "Collect two extra items with the ore." },
            new[] { "Put the bomb away before mining.", "Use the pickaxe on the outer rock.", "Hand mining preserves the extra gem." },
            new[] { "Count the six gems around the seam.", "Remove a plain stone to keep all three pairs.", "Three intact pairs earn three bonus items." },
            new[] { "An iron brace helps offset the extra stability loss.", "This seam takes 30 damage to break.", "The longer extraction earns three extra items." },
            new[] { "Place a pillar before tackling the seam.", "Allow for 14 more stability on the last hit.", "Dodge the falling rocks before collecting loot." },
            new[] { "Wait for low stability before opening the seam.", "At 25 or less the center starts to sparkle.", "Break the glowing core for four extra items." },
            new[] { "Save enough stability for two extractions.", "Mine the glowing core on the right.", "Interact with the small crystals for 3 Iridium Ore." }
        };
        foreach (var trait in Enum.GetValues<Trait>())
            Add("core." + trait, 11, trait + " core", "(O)80", 14 + (int)trait, properties[(int)trait], seams[(int)trait]);
        for (int i = 0; i < Lessons.Length; i++)
        {
            var l = Lessons[i];
            Add(l.Id, l.Level, l.Title, "(T)Pickaxe", i, l.Text, l.First, l.Second, l.Third);
        }
        notes.RegisterFieldNotes("Mining", JsonSerializer.Serialize(entries.OrderBy(e => e.Level).Select(e => e.Note)));
    }
}
