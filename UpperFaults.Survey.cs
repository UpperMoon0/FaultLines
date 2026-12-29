using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Tools;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private Texture2D? supportSheet;

    private void Stamp(SpriteBatch b, int cell, Vector2 tile, float alpha = 1, int dy = 0)
    {
        supportSheet ??= helper.ModContent.Load<Texture2D>("assets/supports.png");
        var p = Game1.GlobalToLocal(Game1.viewport, tile * 64);
        b.Draw(supportSheet, new Rectangle((int)p.X, (int)p.Y + dy, 64, 64),
            new Rectangle(cell * 16, 0, 16, 16), Color.White * alpha);
    }

    private static void DrawLink(SpriteBatch b, GameLocation c, Vector2 o)
    {
        if (!Mark(c, "Wire", o)) return;
        var anchors = Supports(c, o).Select(s => s.Slot).ToArray();
        if (anchors.Length != 2) return;
        for (int i = 0; i < 8; i++)
        {
            int next = (i + 1) % 8;
            if (!Wired(c, o, i) || !Wired(c, o, next)) continue;
            var start = o + Rim[i];
            var delta = Rim[next] - Rim[i];
            // Layer native pixels so diagonals keep the same scale as the sockets.
            for (int layer = 0; layer < 3; layer++)
                for (int step = 0; step <= 16; step++)
                {
                    int x = 8 + (int)delta.X * step, y = 12 + (int)delta.Y * step;
                    if (layer == 0) Pixel(b, start, x - 1, y - 1, 3, 3, new Color(55, 25, 42));
                    if (layer == 1) Pixel(b, start, x, y, 1, 1, new Color(222, 103, 43));
                    if (layer == 2 && step % 4 == 1) Pixel(b, start, x, y, 1, 1, new Color(255, 216, 122));
                }
        }
    }

    private void DrawSurvey(SpriteBatch b, GameLocation c)
    {
        DrawCrate(b, c);
        var cursor = helper.Input.GetCursorPosition().GrabTile;
        var held = Game1.player.ActiveObject?.QualifiedItemId;
        var ghost = Kits.FirstOrDefault(k => k.Material == held && skills.GetLevel("Mining") >= k.Level);
        int clock = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 100);
        foreach (var o in LayoutOf(c).Centers)
        {
            if (!Utility.isOnScreen(o * 64, 320)) continue;
            DrawLink(b, c, o);
            if (Mark(c, "Twin", o)) Stamp(b, 10, o, 1, 14 + clock % 4);
            bool surveyed = Mark(c, "Survey", o);
            int hover = Array.IndexOf(Rim, cursor - o);
            bool place = hover >= 0 && ghost != null && Game1.player.ActiveObject!.Stack >= ghost.Count &&
                (ghost.Kind != Support.Iron || Game1.player.Items.CountId("(O)766") >= 5) && Near(cursor) && IsNode(c, cursor, out _)
                && !Mark(c, "Spent", cursor) && Supports(c, o).Count() < 2;
            var fracturePreview = hover >= 0 && Near(cursor) && (Mark(c, "Load", cursor) || surveyed && skills.GetLevel("Mining") >= 17) &&
                IsNode(c, cursor, out _) && Game1.player.CurrentTool is Pickaxe ? Fractures(c, o, hover).ToArray() : Array.Empty<Vector2>();
            if (surveyed && Game1.player.freezePause > 0 && Near(cursor) && (hover >= 0 || Quarters.Contains(cursor - o)))
                Stamp(b, 9, cursor, 1, -40);
            bool exposed = CoreAt(c, o, out _);
            if (exposed && place)
                foreach (var q in Quarters) Stamp(b, 13, o + q, .7f);
            if (exposed && Property(c, o) == Trait.Pressurized && Stability(c) <= 25)
                Stamp(b, 15, o + new Vector2(.5f, .5f), clock % 8 < 4 ? 1 : .45f);
            for (int i = 0; i < 8; i++)
            {
                var t = o + Rim[i];
                if (!IsNode(c, t, out _)) continue;
                if (Installed(c, t) is { } kit)
                {
                    int shake = kit.Kind == Support.Wood && IntAt(c, "Life", t) == 1 ? clock % 3 - 1 : 0;
                    Stamp(b, (int)kit.Kind, t, 1, shake);
                }
                else
                {
                    if (Mark(c, "Cracked", t) || surveyed && Mark(c, "Void", t))
                    {
                        Stamp(b, 7, t);
                        if (clock % 12 < 6) Pixel(b, t, 5 + clock % 3, 9 + clock % 6, 1, 1, Color.Bisque * .8f);
                    }
                    if (surveyed && Mark(c, "Pocket", t)) Stamp(b, 8, t, clock % 10 < 5 ? 1 : .6f, -8);
                    if (Mark(c, "Load", t)) Stamp(b, 6, t, 1, -6);
                    if (place && i == hover) Stamp(b, (int)ghost!.Kind, t, .65f);
                    if (place && Covers(c, o, hover, i, ghost!)) Stamp(b, ghost!.Kind == Support.Gold ? 12 : 13, t);
                    if (fracturePreview.Contains(t))
                        Stamp(b, 12, t);
                }
                if (Mark(c, "Wire", o) && Installed(c, t) != null) Stamp(b, 5, t);
            }
        }
    }

    private static string TraitHint(GameLocation c, Vector2 o) => Property(c, o) switch
    {
        Trait.Pristine => "Pristine  +2 above 75",
        Trait.Delicate => Mark(c, "Blasted", o) ? "Delicate: shattered" : "Delicate  +1 if intact",
        Trait.Resonant => "Resonant: +1 per gem pair",
        Trait.Massive => "Massive  +3 loot",
        Trait.Unstable => "Unstable  +2 loot",
        Trait.Pressurized => "Pressurized  +4 at 25 or less",
        _ => "Twin  -22 for extra ore"
    };

    // Icons use FieldNotes.png, or Supports.png for the in-world equipment and warning symbols.
    private sealed record Readout(int Icon, string Text, bool Equipment = false, bool Danger = false, string? Item = null, int? Before = null, int? After = null);
    private sealed record Focus(Readout Title, params Readout[] Lines);
    private static Readout Remaining(int stability, int loss) =>
        loss >= stability ? Warning("Cave will collapse!") :
            new(1, "Stability", Before: stability, After: stability - loss);
    private static Readout Warning(string text) => new(11, text, true, true);

    private static Focus? Inspect(GameLocation c, Vector2 tile)
    {
        int stability = Stability(c);
        if (Mark(c, "Twin", tile))
            return new(new(20, "Twin seam"), new(20, "Collect 3 Iridium Ore", Item: "(O)386"),
                Remaining(stability, 22));
        if (!Locate(c, tile, out var o, out int i)) return null;
        int level = skills.GetLevel("Mining");
        var f = Game1.player;
        var id = f.ActiveObject?.QualifiedItemId;
        bool core = CoreAt(c, o, out _);
        Readout Preview(Impact after)
        {
            int loss = Predict(c, o, -1, false).Cost;
            return new(1, "On core break", Before: -loss, After: -after.Cost);
        }
        if (Installed(c, tile) is { } kit)
        {
            var title = new Readout((int)kit.Kind, kit.Name, true);
            if (id == "(O)334" && level >= 13 && !Mark(c, "Wire", o))
            {
                if (Supports(c, o).Count() < 2) return new(title, new Readout(3, "Place a second support first."));
                var link = new Readout(3, "Link with 1 Copper Bar");
                if (!core) return new(link);
                var linked = Forecast(c, o, -1, false, null, true);
                return linked.Cost >= stability ? new(link, Preview(linked), Warning("Core would collapse cave!"))
                    : new(link, Preview(linked));
            }
            if (kit.Kind == Support.Wood) title = title with { Text = $"Timber prop   {IntAt(c, "Life", tile)}/3" };
            return new(title, new(3, Mark(c, "Wire", o) ? "Copper link active" : level < 13 ? "Link at Mining 13" : "Link with a Copper Bar"),
                new(9, "Remove with axe or hand", Item: "(T)Axe"));
        }
        var held = Kits.FirstOrDefault(k => k.Material == id);
        if (i >= 0 && held != null)
        {
            var title = new Readout((int)held.Kind, held.Name, true);
            if (Mark(c, "Spent", tile)) return new(title, Warning("Socket already used"));
            if (Supports(c, o).Count() >= 2) return new(title, Warning("Both sockets occupied"));
            if (level < held.Level) return new(title, Warning($"Requires Mining {held.Level}"));
            if (f.ActiveObject!.Stack < held.Count) return new(title, Warning($"Hold {held.Count} Wood together."));
            if (held.Kind == Support.Iron && f.Items.CountId("(O)766") < 5) return new(title, Warning("Also needs 5 Slime"));
            string price = held.Kind switch
            {
                Support.Wood => "10 Wood",
                Support.Iron => "1 Iron Bar + 5 Slime",
                Support.Anchor => "1 Topaz",
                Support.Gold => "1 Gold Bar",
                _ => "1 Iridium Bar"
            };
            var lines = new List<Readout> { new(0, price, Item: held.Material) };
            if (core)
            {
                var after = Forecast(c, o, -1, false, (i, held), false);
                lines.Add(Preview(after));
                if (after.Cost >= stability) lines.Add(Warning("Core would collapse cave!"));
            }
            if (held.Kind == Support.Gold && !lines.Any(row => row.Danger)) lines.Add(new(7, "+1 item per covered break"));
            lines.Add(new(6, "Locks this rock", true));
            return new(title, lines.ToArray());
        }
        bool seen = Mark(c, "Survey", o);
        var hit = Predict(c, o, i, false);
        var heading = i < 0 ? new Readout(0, $"{TypeAt(c, o)} core") :
            Mark(c, "Load", tile) ? new(6, "Bearing rock", true) :
            Mark(c, "Cracked", tile) ? new(11, "Cracked rock") :
            seen && Mark(c, "Void", tile) ? new(8, "Hollow rock") :
            seen && Mark(c, "Pocket", tile) ? new(13, "Mineral pocket") : new(2, "Outer rock");
        var details = new List<Readout>();
        if (!seen && i >= 0 && Has(c, Condition.Hollow))
        {
            int potential = hit.Cost + (Mark(c, "Void", tile) ? 0 : 8);
            details.Add(potential >= stability ? Warning("Risk of collapse!") : new(8, "Unknown stability loss"));
            if (level < 12) details.Add(new(2, "Survey at Mining 12"));
        }
        else
        {
            details.Add(Remaining(stability, hit.Cost));
            if (hit.Cost < stability && hit.Bonus > 0) details.Add(new(7, $"+{hit.Bonus} bonus loot"));
            if (hit.Cost < stability && hit.Chance > 0) details.Add(new(4, level >= 17 && seen ?
                IntAt(c, "Roll", i < 0 ? o : tile) < hit.Chance ? "Rich strike" : "No pressure drop" : $"{hit.Chance}% extra drop chance"));
            if (hit.Fuse >= 0) details.Add(new(2, "Consumes Topaz fuse", true));
        }
        if (!seen && level >= 12 && f.CurrentTool is Pickaxe)
            details.Add(new(2, $"Survey for {(level >= 17 ? 2 : 5)} energy", Item: "(T)Pickaxe"));
        return new(heading, details.ToArray());
    }
}
