using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    // The investigation belongs to the farmer. A farm-wide volcano shortcut
    // doesn't establish that this particular player has reached the summit.
    private const string OrderDay = Key + "ForkDay";
    private const string PitchIndex = Key + "Pitch";
    private const string RefundBar = Key + "RefundForkBar";
    private const string RefundShards = Key + "RefundForkShards";
    private const string OpeningClaim = Key + "OpeningClaim";
    // Fault Lines' Mining skill definition has vanilla level 10 at 15,000
    // XP, then 5,000 XP for Mining 11. Valley Skills' GetLevel is screen-local.
    private const int OpeningRankXp = 20000;
    private const int SkullCavernFloor = 50;
    private const int SkullCavernMineLevelOffset = 120;
    private const string IridiumBarId = "(O)337";
    private const string Cinders = "(O)848";
    private static readonly TaskStep[] Investigation = {
        new(11, "Listen", "A hollow sound",
            "Clint found a turquoise vein beside the ladder at the bottom of the Mines. Something on the other side answered his hammer.",
            "Inspect the turquoise crack on floor 120.", 0),
        new(11, "Desert", "An echo beneath the sand",
            "A low note travels up through the stone. Gil once heard that same rumble fifty floors below the desert.",
            $"Reach floor {SkullCavernFloor} of Skull Cavern.", 0),
        new(11, "Summit", "The singing forge",
            "A high, clear note hangs in the air after the rumble. Clint thinks the old forge at the top of Ginger Island's volcano rings like that.",
            "Reach the Volcano Caldera on Ginger Island.", 0),
        new(11, "Order", "A fork of star metal",
            "The desert and the volcano are ringing through the same stone. Clint can make a tuning fork that carries both notes. He left an order slip at his shop.",
            "Enter the Blacksmith with 1 Iridium Bar and 5 Cinder Shards.", 0),
        new(11, "Temper", "A night in the coals",
            "Clint has the metal. He needs to let the fork cool slowly or it will lose its voice.",
            "Wait until tomorrow for Clint's tuning fork.", 0),
        new(11, "Tune", "The third voice",
            "The desert rumbles low. The volcano rings high. The old mine sits between them. Use Clint's fork to answer the three echoes, one at a time.",
            "Interact with the turquoise crack on floor 120.", 0)
    };

    private static bool ReadOpeningClaim(Farmer farmer, out int day, out string token)
    {
        day = -1;
        token = "";
        if (!farmer.modData.TryGetValue(OpeningClaim, out string raw)) return false;
        var parts = raw.Split('/');
        if (parts.Length != 2 || !int.TryParse(parts[0], out day)
            || !Guid.TryParseExact(parts[1], "N", out _)) return false;
        token = parts[1];
        return true;
    }

    // FarmOpened carries the accepted farmer and request ID atomically in
    // one host-owned synchronized key; legacy migration uses the value "1".
    private static bool ConfirmedOpener(Farmer farmer) =>
        Game1.MasterPlayer.modData.TryGetValue(FarmOpened, out var decision)
        && decision.Split('/') is {Length:2} parts
        && long.TryParse(parts[0], out long winner) && winner == farmer.UniqueMultiplayerID
        && Guid.TryParseExact(parts[1], "N", out _);

    private static bool CanClaimOpening(Farmer f, int day) =>
        day == Game1.Date.TotalDays && f.health > 0
        && f.experiencePoints[Farmer.miningSkill] >= OpeningRankXp
        && f.currentLocation is MineShaft {mineLevel:120}
        && Utility.tileWithinRadiusOfPlayer((int)Fissure.X, (int)Fissure.Y, 1, f)
        && f.modData.ContainsKey(Key + "Done/Listen")
        && CommissionReady(f) && EchoIndex(f) == Echoes.Length - 1;

    private static bool AcceptOpeningClaim(Farmer farmer)
    {
        if (!Context.IsMainPlayer || Game1.MasterPlayer.modData.ContainsKey(FarmOpened)
            || !ReadOpeningClaim(farmer, out int day, out string token)
            || !CanClaimOpening(farmer, day)) return false;
        Game1.MasterPlayer.modData[FarmOpened] = farmer.UniqueMultiplayerID + "/" + token;
        return true;
    }

    private static void ProcessOpeningClaims()
    {
        if (!Context.IsMainPlayer || Game1.MasterPlayer.modData.ContainsKey(FarmOpened)) return;
        RefreshSharedEntrance();
        foreach (var farmer in Game1.getOnlineFarmers())
            if (AcceptOpeningClaim(farmer)) break;
    }

    private static void SubmitOpeningClaim(Farmer farmer)
    {
        if (farmer != Game1.player || SharedEntranceOpen || !CanClaimOpening(farmer, Game1.Date.TotalDays)) return;
        if (!ReadOpeningClaim(farmer, out int day, out _) || day != Game1.Date.TotalDays)
            farmer.modData[OpeningClaim] = Game1.Date.TotalDays + "/" + Guid.NewGuid().ToString("N");
        // In co-op every screen submits the same durable claim protocol.
        // The host resolves them on its next shared update. Solo entry can
        // resolve immediately without waiting on a network cycle.
        if (Context.IsMainPlayer && Game1.getOnlineFarmers().Count() == 1)
        {
            ProcessOpeningClaims();
            CompleteOpeningClaim();
        }
        else Game1.showGlobalMessage("The final note hangs in the air. Waiting for the passage...");
    }

    private static void CompleteOpeningClaim()
    {
        var farmer = Game1.player;
        if (ConfirmedOpener(farmer))
        {
            farmer.modData.Remove(OpeningClaim);
            farmer.modData.Remove(PitchIndex);
            if (farmer.modData.ContainsKey(Opened)) return;
            farmer.modData[Opened] = "1";
            if (farmer.currentLocation is MineShaft {mineLevel:120} && Near(Fissure))
            {
                farmer.currentLocation.playSound("boulderBreak");
                Game1.createRadialDebris(farmer.currentLocation, 14, 13, 5, 8, false);
            }
            OfferLessons();
            Game1.showGlobalMessage("The last note fades. A cool draft rises from the Upper Faults.");
            return;
        }
        if (SharedEntranceOpen || !ReadOpeningClaim(farmer, out int day, out _) || !CanClaimOpening(farmer, day))
            farmer.modData.Remove(OpeningClaim);
    }

    private static bool CommissionReady(Farmer f) =>
        f.modData.TryGetValue(OrderDay, out var value) && int.TryParse(value, out int day)
        && Game1.Date.TotalDays > day;

    private static string? NextClue(Farmer f)
    {
        if (SharedEntranceOpen || f.modData.ContainsKey(Opened)) return null;
        if (!f.modData.ContainsKey(Key + "Done/Listen")) return "Listen";
        if (f.modData.ContainsKey(OrderDay)) return CommissionReady(f) ? "Tune" : "Temper";
        // Skull Cavern starts at mine level 121. The game excludes side branches.
        if (f.deepestMineLevel < SkullCavernMineLevelOffset + SkullCavernFloor
            && !f.mailReceived.Contains("qiCave")) return "Desert";
        if (!f.locationsVisited.Contains("Caldera") && !f.mailReceived.Contains("CalderaTreasure"))
            return "Summit";
        return "Order";
    }

    private static void SyncInvestigation()
    {
        CompleteOpeningClaim();
        var f = Game1.player;
        var next = NextClue(f);
        // Basic quests can retain their cached description/objective in older
        // saves. Refresh the existing item in place, preserving quest state.
        var desert = Investigation.Single(t => t.Id == "Desert");
        foreach (var quest in f.questLog.Where(q => q.id.Value == Tag + desert.Id && !q.completed.Value))
        {
            if (quest.questDescription == "A low note travels up through the stone. Gil once heard that same rumble a hundred floors below the desert.")
                quest.questDescription = desert.Story;
            if (quest.currentObjective == "Reach floor 100 of Skull Cavern.")
                quest.currentObjective = desert.Objective;
        }
        // Another farmer's investigation removes redundant objectives without
        // crediting this farmer with personal completions they never performed.
        bool unlockedByAnother = SharedEntranceOpen && !f.modData.ContainsKey(Opened);
        if (unlockedByAnother) CancelUnusedCommission(f);
        foreach (var step in Investigation)
            if (step.Id != next && f.hasQuest(Tag + step.Id))
            {
                if (unlockedByAnother) f.removeQuest(Tag + step.Id);
                else f.completeQuest(Tag + step.Id);
            }
        if (next == null) return;
        // Older playtests assigned the final entry objective immediately.
        if (f.hasQuest(Tag + "Open"))
        {
            f.removeQuest(Tag + "Open");
            f.modData.Remove(Key + "Done/Offered/Open");
        }
        if (!f.hasQuest(Tag + next)) f.addQuest(Tag + next);
    }

    // Commissions debit the owning inventory, which can race a remote
    // farmer opening the entrance. Refund only a paid, unused personal order;
    // keep each remainder in the owning farmer's save until space is available.
    private static void CancelUnusedCommission(Farmer f)
    {
        if (f != Game1.player || !SharedEntranceOpen || f.modData.ContainsKey(Opened) || ConfirmedOpener(f)) return;
        if (f.modData.TryGetValue(OrderDay, out var paid) && int.TryParse(paid, out _))
        {
            f.modData[RefundBar] = "1";
            f.modData[RefundShards] = "5";
        }
        f.modData.Remove(OrderDay);
        f.modData.Remove(PitchIndex);
        foreach (string letter in new[] {"Invitation", "Echoes", "Fork"})
        {
            f.mailbox.Remove(Tag + letter);
            f.mailForTomorrow.Remove(Tag + letter);
        }
        if (!Context.IsPlayerFree) return;
        bool pending = f.modData.ContainsKey(RefundBar) || f.modData.ContainsKey(RefundShards);
        RefundRemaining(f, RefundBar, IridiumBarId, 1);
        RefundRemaining(f, RefundShards, Cinders, 5);
        if (pending && !f.modData.ContainsKey(RefundBar) && !f.modData.ContainsKey(RefundShards))
            Game1.showGlobalMessage("Clint returned the materials for your unused tuning fork.");
    }

    private static void RefundRemaining(Farmer f, string key, string itemId, int max)
    {
        if (!f.modData.TryGetValue(key, out var raw)) return;
        if (!int.TryParse(raw, out var count) || count <= 0 || count > max)
        {
            f.modData.Remove(key);
            return;
        }
        // Vanilla returns only the uninserted portion, including partial
        // stack merges. Never leave the refund in a transient overflow menu.
        var remainder = f.addItemToInventory(ItemRegistry.Create(itemId, count));
        if (remainder == null) f.modData.Remove(key);
        else f.modData[key] = remainder.Stack.ToString();
    }

    private static bool HasMaterials(Farmer f) =>
        f.Items.CountId(IridiumBarId) >= 1 && f.Items.CountId(Cinders) >= 5;

    private static bool Commission(Farmer f, string answer)
    {
        if (answer != "forge" || f != Game1.player || !Eligible || f.currentLocation?.Name != "Blacksmith"
            || NextClue(f) != "Order" || !HasMaterials(f)) return false;
        f.Items.ReduceId(IridiumBarId, 1);
        f.Items.ReduceId(Cinders, 5);
        f.modData[OrderDay] = Game1.Date.TotalDays.ToString();
        Mail("Fork");
        SyncInvestigation();
        return true;
    }

    private static void CheckOrder()
    {
        var f = Game1.player;
        if (Game1.currentLocation.Name != "Blacksmith")
        {
            askedThisVisit.Value = false;
            return;
        }
        if (askedThisVisit.Value || !Context.IsPlayerFree || Game1.fadeToBlack
            || NextClue(f) != "Order" || !HasMaterials(f)) return;
        askedThisVisit.Value = true;
        Game1.currentLocation.createQuestionDialogue(
            "Clint left a slip on the counter. 'For the singing stone. Leave the metal here and I'll send the fork tomorrow.'",
            new Response[] { new("forge", "Leave 1 Iridium Bar and 5 Cinder Shards."), new("later", "Keep them for now.") },
            (who, answer) => { if (Commission(who, answer)) Game1.playSound("hammer"); });
    }

    private static readonly StardewModdingAPI.Utilities.PerScreen<bool> askedThisVisit = new(() => false);

    private static void InspectSeal()
    {
        if (ReadOpeningClaim(Game1.player, out int day, out _) && day == Game1.Date.TotalDays)
        {
            Game1.showGlobalMessage("Waiting for the passage to open.");
            return;
        }
        if (!Done("Listen"))
        {
            Record("Listen");
            Learn("entry");
            Mail("Echoes", true);
            SyncInvestigation();
            Game1.playSound("hammer", 650);
            Game1.drawObjectDialogue("The stone hums beneath your hand. A low rumble, then a ringing note... and a third sound, like a hammer on iron. There's a hollow space behind it.");
            return;
        }
        var next = NextClue(Game1.player);
        if (next == "Tune") { AskEcho(); return; }
        if (next != null) Game1.drawObjectDialogue(Investigation.Single(t => t.Id == next).Objective);
    }

    // The matching clues are visible as well as audible. No timed input.
    private static readonly (string Clue, string Answer, int Pitch)[] Echoes = {
        ("Sand trickles from the crack. The ground shakes like the depths of Skull Cavern.", "low", 500),
        ("Hot air brushes your cheek. You hear steel ringing at the island forge.", "high", 1600),
        ("The old rails hum with the rhythm of a miner's hammer.", "middle", 1000)
    };
    private static int EchoIndex(Farmer f) =>
        f.modData.TryGetValue(PitchIndex, out var raw) && int.TryParse(raw, out int i) && i >= 0 && i < Echoes.Length ? i : 0;

    private static void AskEcho()
    {
        var step = EchoIndex(Game1.player);
        var echo = Echoes[step];
        Game1.playSound("hammer", echo.Pitch);
        Game1.currentLocation.createQuestionDialogue($"Echo {step+1} of 3. {echo.Clue}",
            new Response[] { new("low", "Play the low note."), new("middle", "Play the middle note."),
                new("high", "Play the high note."), new("stop", "Put the fork away.") },
            (who, answer) => AnswerEcho(who, step, answer));
    }

    private static void AnswerEcho(Farmer f, int step, string answer)
    {
        if (answer == "stop" || f != Game1.player || !Eligible || SharedEntranceOpen || !Entrance(Game1.currentLocation)
            || !Near(Fissure) || NextClue(f) != "Tune" || EchoIndex(f) != step) return;
        if (answer != Echoes[step].Answer)
        {
            f.modData.Remove(PitchIndex);
            Game1.playSound("cancel");
            Game1.showGlobalMessage("The notes clash. The first echo returns.");
            return;
        }
        if (step + 1 < Echoes.Length)
        {
            f.modData[PitchIndex] = (step + 1).ToString();
            Game1.playSound("hammer", Echoes[step].Pitch);
            Game1.showGlobalMessage("The seam widens. Listen again.");
            return;
        }
        SubmitOpeningClaim(f);
    }
}
