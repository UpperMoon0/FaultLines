using Microsoft.Xna.Framework;
using StardewValley;
using StardewModdingAPI;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private record Impact(int Cost, int Bonus, int Chance, int Fuse, bool Shock);
    private static int IntAt(GameLocation c, string key, Vector2 t) =>
        c.modData.TryGetValue(At(key, t), out string v) ? int.Parse(v) : 0;
    // Valley Skills 0.1.0 exposes a screen-local API; its persisted choice keys
    // are synchronized through the Farmer modData. Native explosions resolve on the host.
    private static bool Choice(Farmer? actor, int level, string id) =>
        actor == null || actor == Game1.player
            ? skills.GetChoice("Mining", level) == id
            : actor.modData.TryGetValue("NsTut.ValleySkills/Mining/" + level, out string choice) && choice == id;
    private static int Charges(GameLocation c, Vector2 o) =>
        LayoutOf(c).Centers.Count(other => other != o && Mark(c, "Change/Hit", other));
    private static bool LinkedOre(GameLocation c, Vector2 o, int i) =>
        new[] { (i + 1) % 8, (i + 7) % 8 }.Any(n => c.objects.TryGetValue(o + Rim[n], out var rock)
            && rock.ItemId is not ("668" or "670") && Installed(c, o + Rim[n]) == null);
    private const int BaseCore = 18, WireSaving = 6;
    private static int StrengthOf(Kit kit, bool bearing, bool engineer, bool core) =>
        kit.Relief + (bearing ? 2 : 0) + (engineer ? 1 : 0) + (core ? (kit.Kind == Support.Pillar ? 5 : 2) : 0);
    private static int Reduced(int cost, int relief) => Math.Max(1, cost - relief);
    private static Impact Predict(GameLocation c, Vector2 o, int i, bool bomb) => Forecast(c, o, i, bomb, null, false);
    // A hollow may trigger a fuse and cost less than solid stone.
    private static int UnsurveyedCost(GameLocation c, Vector2 o, int i) =>
        Math.Max(Forecast(c, o, i, false, null, false, false).Cost,
                 Forecast(c, o, i, false, null, false, true).Cost);

    private static Impact Forecast(GameLocation c, Vector2 o, int i, bool bomb, (int Slot, Kit Kit)? proposed, bool link, bool? hollow = null, Farmer? actor = null)
    {
        bool core = i < 0;
        Vector2 tile = core ? o : o + Rim[i];
        int stability = Stability(c);
        int cost = core ? (bomb ? 30 : BaseCore) : (bomb ? 12 : 5);
        int bonus = 0, fuse = -1, relief = 0;
        if (core)
        {
            switch (Property(c, o))
            {
                case Trait.Pristine: if (stability > 75) bonus += 2; break;
                case Trait.Delicate: if (!Mark(c, "Blasted", o)) bonus++; break;
                case Trait.Resonant: bonus += Rim.Count(r => IsNode(c, o + r, out var role) && role == "gem") / 2; break;
                case Trait.Massive: cost += 8; bonus += 3; break;
                case Trait.Unstable: cost += 14; bonus += 2; break;
                case Trait.Pressurized: if (stability <= 25) bonus += 4; break;
            }
        }
        else
        {
            if (Mark(c, "Load", tile)) cost += 10;
            if (hollow ?? Mark(c, "Void", tile)) cost += 8;
            if (Mark(c, "Cracked", tile)) cost += 5;
            if (Mark(c, "Pocket", tile) && (!Has(c, Condition.Compressed) || stability <= 25)) bonus += 2;
            if (Has(c, Condition.Rich) && c.objects[tile].ItemId is not ("668" or "670") && LinkedOre(c, o, i))
            { bonus++; cost += 3; }
        }
        if (Has(c, Condition.Pressure)) cost += Charges(c, o) * 3;
        bool shock = Countdown(c) == 1;
        if (shock) cost += 14;
        var supports = Supports(c, o);
        if (proposed.HasValue) supports = supports.Append(proposed.Value);
        foreach (var (slot, kit) in supports)
        {
            if (!Covers(c, o, slot, i, kit)) continue;
            var t = o + Rim[slot];
            if (kit.Kind == Support.Anchor) { if (fuse < 0) fuse = slot; continue; }
            if (kit.Kind == Support.Gold) { bonus++; cost += 4; continue; }
            relief += StrengthOf(kit, Mark(c, "Load", t), Choice(actor, 15, "fault.engineer"), core);
        }
        if (link || Wired(c, o, i)) relief += core ? WireSaving : 3;
        cost = Reduced(cost, relief);
        if (fuse >= 0 && cost >= 12) cost = 1;
        else fuse = -1;
        int chance = bomb || skills.GetLevel("Mining") < 14 ? 0 : stability switch
        {
            <= 10 => 100,
            <= 25 => 65,
            <= 50 => 35,
            <= 75 => 15,
            _ => 0
        };
        if (stability <= 50 && Choice(actor, 15, "fault.gambler")) chance = Math.Min(100, chance + 20);
        if (stability <= 25 && Choice(actor, 20, "fault.diver")) bonus++;
        if (cost >= 12 && Choice(actor, 20, "fault.warden")) cost -= 4;
        return new(cost, bomb ? 0 : bonus, bomb ? 0 : chance, fuse, shock);
    }

    private static IEnumerable<Vector2> Fractures(GameLocation c, Vector2 o, int i)
    {
        if (i < 0 || Installed(c, o + Rim[i]) != null || !(Mark(c, "Load", o + Rim[i]) || Has(c, Condition.Brittle))) yield break;
        foreach (int direction in new[] { -1, 1 })
        {
            for (int step = 1; step <= 4; step++)
            {
                int j = (i + direction * step + 8) % 8;
                var next = o + Rim[j];
                if (!IsNode(c, next, out _) || Installed(c, next) != null || Wired(c, o, j)) break;
                if (!Mark(c, "Cracked", next)) { yield return next; break; }
                if (!Has(c, Condition.Brittle)) break;
            }
        }
    }

    private const string RemoteGearEffect = Key + "RemoteGearEffect/";
    private const string GearEffectAcknowledged = Key + "GearEffectAcknowledged/";
    private enum GearEncounter { Fuse, Gold }

    private static int GearEncounterRank(GearEncounter effect) => effect == GearEncounter.Fuse ? 16 : 18;
    private static string GearEncounterNote(GearEncounter effect) => effect == GearEncounter.Fuse ? "kit.Anchor" : "kit.Gold";
    // Match the Mining provider's explicit 11–20 XP costs in skills.json.
    // Valley Skills exposes local-screen GetLevel but no remote Farmer rank.
    private static bool RemoteMiningRankAtLeast(Farmer actor, int level)
    {
        int threshold = OpeningRankXp;
        for (int rank = 12; rank <= level; rank++) threshold += 5000 + 500 * (rank - 11);
        return actor.experiencePoints[Farmer.miningSkill] >= threshold;
    }

    private static int GearEffectStage(Farmer farmer, string key) =>
        farmer.modData.TryGetValue(key, out string raw) && int.TryParse(raw, out int stage) ? Math.Clamp(stage,0,2) : 0;

    private static void RecordGearEncounter(Farmer actor, GearEncounter effect, bool lesson)
    {
        if (actor == Game1.player)
        {
            Learn(GearEncounterNote(effect));
            if (lesson) Achieve(effect.ToString());
            return;
        }
        if (!Context.IsMainPlayer) return;
        // Native blasts are authoritative on the host but the field-note and
        // lesson APIs act on the owning screen. Persist a monotonic outcome
        // (discovered=1, also rank-qualified lesson=2) by actor and encounter.
        // Like the owner's note/Done keys, this survives disconnects/reloads
        // and never needs a new entry for repeating an already-known effect.
        string key = RemoteGearEffect + actor.UniqueMultiplayerID + "/" + effect;
        int stage = lesson && RemoteMiningRankAtLeast(actor, GearEncounterRank(effect)) ? 2 : 1;
        if (stage > GearEffectStage(Game1.MasterPlayer, key))
            Game1.MasterPlayer.modData[key] = stage.ToString();
    }

    private static void DeliverRemoteGearEffects()
    {
        foreach (var effect in Enum.GetValues<GearEncounter>())
        {
            var farmer = Game1.player;
            int stage = GearEffectStage(Game1.MasterPlayer, RemoteGearEffect + farmer.UniqueMultiplayerID + "/" + effect);
            string ack = GearEffectAcknowledged + effect;
            int delivered = GearEffectStage(farmer, ack);
            if (stage <= delivered || delivered == 1 && stage == 2
                && skills.GetLevel("Mining") < GearEncounterRank(effect)) continue;
            Learn(GearEncounterNote(effect));
            // If the owner is not presently eligible, retain the qualified
            // outcome for a later update. Early-stage discoveries never become
            // lesson credit merely because the owner has since advanced.
            if (stage == 2 && skills.GetLevel("Mining") >= GearEncounterRank(effect))
            {
                Achieve(effect.ToString());
                farmer.modData[ack] = "2";
            }
            else farmer.modData[ack] = "1";
        }
    }

    private static void ResolveHit(GameLocation c, Vector2 o, int i, Farmer who, bool bomb)
    {
        bool core = i < 0;
        Vector2 tile = core ? o : o + Rim[i];
        if (Mark(c, "Change/Hit", tile)) return;
        var impact = Forecast(c, o, i, bomb, null, false, actor: who);
        // A support protects this impact even when the hit spends its last charge.
        var fractures = core ? Array.Empty<Vector2>() : Fractures(c, o, i).ToArray();
        int before = Stability(c);
        c.modData[At("Change/Hit", tile)] = (-impact.Cost).ToString();
        if (bomb) c.modData[At("Blasted", o)] = "1";
        if (impact.Shock) c.playSound("thunder_small");
        if (impact.Fuse >= 0)
        {
            RemoveSupport(c, o, o + Rim[impact.Fuse]);
            c.playSound("stoneCrack");
        }
        foreach (var (slot, kit) in Supports(c, o).ToArray())
        {
            if (kit.Kind != Support.Wood || !Covers(c, o, slot, i, kit)) continue;
            Vector2 t = o + Rim[slot];
            int left = IntAt(c, "Life", t) - 1;
            if (left == 0) RemoveSupport(c, o, t);
            else c.modData[At("Life", t)] = left.ToString();
        }
        if (!core)
        {
            foreach (var next in fractures) c.modData[At("Cracked", next)] = "1";
        }
        // Fuse consumption is an actual effect regardless of the actor's
        // rank or whether it was triggered by a pick or a host-owned blast.
        if (impact.Fuse >= 0) RecordGearEncounter(who, GearEncounter.Fuse, lesson:true);
        // A Gold Resonator raises core stress for bombs too, but bombs
        // deliberately receive no bonus payout and cannot complete Gold's
        // hand-mined resonance lesson.
        if (core && Supports(c, o).Any(p => p.Kit.Kind == Support.Gold))
            RecordGearEncounter(who, GearEncounter.Gold, lesson:!bomb);
        if (who == Game1.player)
        {
            if (before <= 50 || before - impact.Cost is > 0 and <= 50) Learn("pressure");
            if (!core && Mark(c, "Load", tile)) Struggle("BearingTip", null, 3);
            if (core && !bomb)
            {
                Achieve("Core");
                Learn("core." + Property(c, o));
                if (before <= 50 && before > impact.Cost && skills.GetLevel("Mining") >= 14) Achieve("Pressure");
            }
        }
        if (bomb) return;
        if (core && Property(c, o) == Trait.Twin) c.modData[At("Twin", o)] = "1";
        int roll = IntAt(c, "Roll", tile);
        // Fixed rolls on generation prevent rerolling by walking out and back.
        string item = TypeAt(c, o) switch
        {
            Mineral.Metallic => "384",
            Mineral.Crystalline => "66",
            Mineral.Volcanic => "382",
            _ => "749"
        };
        void Drop(string id, int count) => Game1.createMultipleObjectDebris("(O)" + id, (int)tile.X, (int)tile.Y,
            count, who.UniqueMultiplayerID, c);
        if (impact.Bonus > 0) Drop(item, impact.Bonus);
        if (who == Game1.player && before <= 10 && roll < 7 && impact.Cost < before && impact.Chance > 0) Learn("shard");
        if (roll < impact.Chance) Drop(before <= 10 && roll < 7 && impact.Cost < before ? "74" : before <= 25 ? "386" : before <= 50 ? "749" : item, 1);
    }

    private static string? TakeTwin(GameLocation c, Vector2 t, Farmer who)
    {
        if (!SharedEntranceOpen || !Near(t) || !Mark(c, "Twin", t) || Stability(c) == 0) return "Out of reach.";
        c.modData.Remove(At("Twin", t));
        c.modData[At("Change/Twin", t)] = "-22";
        Game1.createMultipleObjectDebris("(O)386", (int)t.X, (int)t.Y, 3, who.UniqueMultiplayerID, c);
        c.playSound("discoverMineral");
        return null;
    }
}
