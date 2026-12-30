using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string Intro = Key + "Lesson";
    private const string Visited = Key + "Taught";
    private const string Tag = "NsTut.FaultLines_";
    private static readonly Vector2 Crate = new(29, 28);
    private record TaskStep(int Level, string Id, string Name, string Story, string Objective, int Reward);
    private static readonly TaskStep[] Tasks = {
        new(11,"Open","Beyond the echo","Cold air curls from the gap beside the ladder. The way through is open.","Enter the Upper Faults.",0),
        new(11,"Core","A way through","Find a glowing seam inside a ring of rocks. Walk over the rocks and mine the seam by hand to unlock both ladders down.","Extract a mineral core by hand.",150),
        new(11,"Brace","A helping hand","Craft a Timber Prop or take one from the supply crate. Hold it and interact with an outer rock. A prop locks that rock but protects the seam.","Place a support.",100),
        new(12,"Survey","Beneath the surface","Interact with a deposit while holding your pickaxe. Blue glints mark hidden pockets.","Survey a deposit.",100),
        new(13,"Link","Holding it together","Mount two supports on one deposit. Hold a Copper Link and interact with either support.","Link two supports.",150),
        new(14,"Pressure","Under pressure","Marlon recommends waiting until stability is 50 or less. Leave enough stability to survive the extraction.","Mine a core at low stability and survive the break.",250),
        new(16,"Fuse","A crystal's sacrifice","Place a Topaz Fuse on a rim rock. A heavy impact on this deposit can consume it.","Absorb an impact with a Topaz fuse.",200),
        new(18,"Gold","Golden opportunity","Place a Gold Resonator on an outer rock. Mine the core for a bonus at the cost of 4 extra stability.","Mine a core with a gold resonator.",300),
        new(19,"Pillar","Built to last","An Iridium Pillar shores up all eight sides. Interact with a rim rock while holding one.","Install an iridium pillar.",400)
    };
    private static readonly Dictionary<string, string> Letters = new()
    {
        ["Invitation"] = "Dear @,^I went down to check the old supports on floor 120. I hit a loose spike once. Something in the wall hit back three times.^There's a turquoise vein just right of the ladder. Put your ear to it. I'm starting to think I imagined the whole thing.^   -Clint",
        ["Echoes"] = "@,^Gil remembers that low rumble from a hundred floors down in Skull Cavern. The high note sounds like the forge at the top of the island volcano.^Once you know both places, bring 1 Iridium Bar and 5 Cinder Shards into my shop. I'll leave an order slip on the counter. I think I can make that wall sing.^   -Clint",
        ["Fork"] = "Dear @,^I've wrapped the fork in this letter. Hold it to the vein on floor 120 and listen between each note.^The desert is low. The island forge is high. The old rails here in town ring somewhere in between. Match what you hear.^I left a spare Timber Prop in the supply crate. Take it easy down there.^   -Clint",
        ["Collapse"] = "@,^Word got around about those cave-ins. Try putting a prop on an amber beam. It takes the weight off the core. Here are two spare props.^   -Clint^%item object NsTut.FaultLines_TimberProp 2 %%",
        ["SurveyTip"] = "@,^That hollow sound means there's a gap in the rock. Hold your pickaxe and interact instead of swinging. You'll hear where the pockets are.^   -Clint",
        ["WireTip"] = "@,^Got two props on the same seam? Try a Copper Link on one of them. The wire follows the shorter route around the seam. Look for Copper links in your Mining notes.^   -Clint",
        ["BearingTip"] = "@,^Those amber marks are carrying the roof. Break one and the stones on either side can crack. Try leaving it in place until last.^   -Gil",
        ["Danger"] = "@,^I heard you took a knock underground. When grit starts falling, step clear of the shadows. Don't wait for another swing.^   -Marlon"
    };
    private void RegisterLessons()
    {
        helper.Events.Content.AssetRequested += (_, e) =>
        {
            if (e.NameWithoutLocale.IsEquivalentTo("Data/mail"))
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, string>().Data;
                    foreach (var (id, body) in Letters) data[Tag + id] = body + "[#]" + (id == "Invitation" ? "A strange discovery" : "Notes from the mines");
                });
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Quests"))
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, string>().Data;
                    foreach (var t in Tasks.Concat(Investigation))
                        data[Tag + t.Id] = $"Basic/{t.Name}/{t.Story}/{t.Objective}/-1/-1/{(t.Reward > 0 ? t.Reward : -1)}/-1/{(Investigation.Contains(t) ? "false" : "true")}";
                });
        };
        helper.GameContent.InvalidateCache("Data/mail");
        helper.GameContent.InvalidateCache("Data/Quests");
        helper.Events.GameLoop.DayStarted += (_, _) => OfferLessons();
        helper.Events.GameLoop.OneSecondUpdateTicked += (_, _) =>
        {
            if (!Context.IsWorldReady) return;
            Observe(Game1.player);
            if (!Eligible) return;
            CheckOrder();
            if (!Game1.player.modData.ContainsKey(Opened)) SyncInvestigation();
            if (!Done("Invitation") || !Done("Rank" + skills.GetLevel("Mining"))) OfferLessons();
        };
    }

    private static bool Done(string id) => Game1.player.modData.ContainsKey(Key + "Done/" + id);
    private static void Record(string id) => Game1.player.modData[Key + "Done/" + id] = "1";
    private static void Mail(string id, bool today = false)
    {
        if (Done(id)) return;
        var f = Game1.player;
        if (!f.hasOrWillReceiveMail(Tag + id))
        {
            if (today) f.mailbox.Add(Tag + id);
            else f.mailForTomorrow.Add(Tag + id);
        }
        Record(id);
    }
    private static void OfferLessons()
    {
        if (!Context.IsWorldReady || !Eligible) return;
        if (!Game1.player.modData.ContainsKey(Opened)) Mail("Invitation", true);
        else Record("Invitation");
        // Earlier builds recorded these individual encounters as quest milestones.
        if (Done("Open")) Learn("stability");
        if (Done("Survey")) { Learn("survey"); Learn("deep"); }
        if (Done("Link")) Learn("copper");
        if (Done("Pressure")) Learn("pressure");
        if (Done("Fuse")) Learn("kit.Anchor");
        if (Done("Gold")) Learn("kit.Gold");
        if (Done("Pillar")) Learn("kit.Pillar");
        SyncInvestigation();
        int level = skills.GetLevel("Mining");
        Record("Rank" + level);
        if (!Game1.player.modData.ContainsKey(Opened)) return;
        foreach (var t in Tasks)
        {
            if (level < t.Level || Done(t.Id)) continue;
            string id = Tag + t.Id;
            if (Game1.player.hasQuest(id)) return;
            if (Done("Offered/" + t.Id)) continue; // Respect dismissed quests.
            Game1.player.addQuest(id);
            Record("Offered/" + t.Id);
            return;
        }
    }
    private static void Achieve(string id)
    {
        if (Done(id)) return;
        Record(id);
        if (Game1.player.hasQuest(Tag + id)) Game1.player.completeQuest(Tag + id);
        OfferLessons();
    }
    private static void Struggle(string id, string? solved, int limit)
    {
        if (Done(id) || (solved != null && Done(solved))) return;
        var data = Game1.player.modData;
        var key = Key + "Attempts/" + id;
        int n = data.TryGetValue(key, out string raw) && int.TryParse(raw, out int old) ? old + 1 : 1;
        data[key] = n.ToString();
        if (n >= limit) Mail(id);
    }

    private static bool IntroRoom(GameLocation c) => c.modData.ContainsKey(Intro);
    private static void StartLesson(GameLocation c)
    {
        c.modData[Intro] = "1";
        c.modData[Weather] = "0";
        var centers = LayoutOf(c).Centers;
        foreach (var o in centers)
        {
            foreach (var r in Rim) c.modData.Remove(At("Load", o + r));
            c.modData[At("Trait", o)] = Trait.Delicate.ToString();
        }
        var example = centers[1] + Rim[5];
        c.modData[At("Kit", example)] = "0";
        c.modData[At("Life", example)] = "3";
        c.modData[At("Spent", example)] = "1";
        c.modData[At("Load", centers[2] + Rim[0])] = "1";
    }
    private static void OnVisit(GameLocation c)
    {
        if (IntroRoom(c) && Context.IsMainPlayer) Game1.MasterPlayer.modData[Visited] = "1";
        Achieve("Open");
        Learn("entry");
        Learn("stability");
        foreach (var effect in Enum.GetValues<Condition>()) if (Has(c, effect)) Learn("geo." + effect);
        if (skills.GetLevel("Mining") >= 12) Struggle("SurveyTip", "Survey", 4);
    }
    private static bool HasCrate(GameLocation c) => IntroRoom(c) && !Done("Supplies");
    private static void TakeSupplies(GameLocation c)
    {
        if (!HasCrate(c) || !Near(Crate)) return;
        var prop = ItemRegistry.Create(Kits[0].Item);
        if (!Game1.player.couldInventoryAcceptThisItem(prop)) { Game1.showRedMessage("Inventory full."); return; }
        Game1.player.addItemToInventory(prop);
        Record("Supplies");
        c.playSound("coin");
    }
    private static void DrawCrate(SpriteBatch b, GameLocation c)
    {
        if (!HasCrate(c)) return;
        Pixel(b, Crate, 1, 3, 14, 12, new Color(51, 24, 33));
        for (int y = 4; y <= 12; y += 4)
        {
            Pixel(b, Crate, 2, y, 12, 3, new Color(181, 89, 39));
            Pixel(b, Crate, 2, y, 12, 1, new Color(245, 170, 79));
        }
        for (int x = 3; x <= 12; x += 9) Pixel(b, Crate, x, 4, 1, 10, new Color(105, 49, 30));
        for (int x = 0; x < 9; x++) Pixel(b, Crate, 3 + x, 12 - x, 2, 2, new Color(255, 194, 98));
        var data = ItemRegistry.GetDataOrErrorItem(Kits[0].Item);
        b.Draw(data.GetTexture(), Game1.GlobalToLocal(Game1.viewport, Crate * 64) + new Vector2(16, -20), data.GetSourceRect(), Color.White, 0, Vector2.Zero, 2, SpriteEffects.None, 0);
        if (Near(Crate)) Label(b, Crate, Kits[0].Name);
    }
}
