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
        Trait.Pristine => "Pristine: +2 above 75",
        Trait.Delicate => Mark(c, "Blasted", o) ? "Delicate: shattered" : "Delicate: +1 without blasts",
        Trait.Resonant => "Resonant: +1 per gem pair",
        Trait.Massive => "Massive: +3, heavier impact",
        Trait.Unstable => "Unstable: +2, heavy shock",
        Trait.Pressurized => "Pressurized: +4 at 25 or less",
        _ => "Twin: second seam takes 22 stability"
    };

    private static string Inspect(GameLocation c, Vector2 tile)
    {
        if (Mark(c, "Twin", tile)) return "Twin seam   |   Interact for 3 Iridium Ore   |   -22 stability";
        if (!Locate(c, tile, out var o, out int i)) return "";
        string Preview(Impact after)
        {
            var before = Predict(c, o, -1, false);
            return $"Stability lost on core break: {before.Cost} -> {after.Cost}" + (after.Bonus > before.Bonus ? "   +1 loot" : "");
        }
        if (Installed(c, tile) is { } kit)
        {
            if (Game1.player.ActiveObject?.QualifiedItemId == "(O)334" && skills.GetLevel("Mining") >= 13 && !Mark(c, "Wire", o))
                return Supports(c, o).Count() < 2 ? "Place a second support before linking." : CoreAt(c, o, out _) ?
                    "Copper link    " + Preview(Forecast(c, o, -1, false, null, true)) : "Link the shorter arc for 1 Copper Bar.";
            string life = kit.Kind == Support.Wood ? $" ({IntAt(c, "Life", tile)} left)" : "";
            return kit.Name + life + (Mark(c, "Wire", o) ? "  |  Linked" : "  |  Copper link at Lv 13") + "  |  Axe removes";
        }
        int level = skills.GetLevel("Mining");
        var held = Kits.FirstOrDefault(k => k.Material == Game1.player.ActiveObject?.QualifiedItemId);
        if (i >= 0 && held != null)
        {
            if (Mark(c, "Spent", tile)) return "Spent socket";
            if (Supports(c, o).Count() >= 2) return "Both sockets occupied";
            if (level < held.Level) return held.Name + "   |   Mining Lv " + held.Level;
            var f = Game1.player;
            if (f.ActiveObject!.Stack < held.Count) return $"Hold {held.Count} Wood together.";
            if (held.Kind == Support.Iron && f.Items.CountId("(O)766") < 5) return "Iron brace   |   Also needs 5 Slime";
            string price = held.Kind switch
            {
                Support.Wood => "10 Wood",
                Support.Iron => "1 Iron + 5 Slime",
                Support.Anchor => "1 Topaz",
                Support.Gold => "1 Gold",
                _ => "1 Iridium"
            };
            string forecast = CoreAt(c, o, out _) ? Preview(Forecast(c, o, -1, false, (i, held), false)) : "Protect rim";
            return $"{held.Name}   |   {price}   |   {forecast}   |   Locks rock";
        }
        bool seen = Mark(c, "Survey", o);
        var hit = Predict(c, o, i, false);
        string info = i < 0 ? "Core" : Mark(c, "Load", tile) ? "Bearing rock" :
            seen && Mark(c, "Void", tile) ? "Hollow rock" : seen && Mark(c, "Pocket", tile) ? "Mineral pocket" : "Rim rock";
        if (!seen && i >= 0 && Has(c, Condition.Hollow))
        {
            int potential = hit.Cost + (Mark(c, "Void", tile) ? 0 : 8);
            return info + "   |   Unknown stability loss   |   Survey at Lv 12" + (potential >= Stability(c) ? "   |   COLLAPSE RISK" : "");
        }
        string extra = hit.Chance == 0 ? "" : level >= 17 && seen ?
            IntAt(c, "Roll", i < 0 ? o : tile) < hit.Chance ? "   |   Rich strike" : "   |   No pressure drop" : $"   |   {hit.Chance}% extra";
        return info + $"   |   Stability {Stability(c)} -> {Math.Max(0, Stability(c) - hit.Cost)}" + (hit.Bonus > 0 ? $"   +{hit.Bonus} loot" : "") + extra +
            (hit.Fuse >= 0 ? "   |   Fuse" : "") + (hit.Cost >= Stability(c) ? "   |   COLLAPSE" : "");
    }

    private void SurveyHud(SpriteBatch b, GameLocation c)
    {
        int value = Stability(c), countdown = Countdown(c);
        var tile = helper.Input.GetCursorPosition().GrabTile;
        var lines = new List<string> { $"Faults {Depth(c)}    Stability {value}"+
            (countdown>0?$"    Tremor in {countdown}":""),
            IntroRoom(c)?LessonLine(c):string.Join("  /  ",Enum.GetValues<Condition>().Where(k=>Has(c,k)).Select(k=>Conditions[(int)k])) };
        foreach (var o in LayoutOf(c).Centers)
            if (CoreAt(c, o, out _) && Quarters.Any(q => Near(o + q)))
                lines.Add($"{TypeAt(c, o)}   {c.objects[o].MinutesUntilReady}/{Strength(c, o)}   |   {TraitHint(c, o)}");
        string detail = Inspect(c, tile);
        if (detail.Length > 0) lines.Add(detail);
        if (Game1.player.CurrentTool is Pickaxe && skills.GetLevel("Mining") >= 12 &&
            Locate(c, tile, out var origin, out _) && !Mark(c, "Survey", origin))
            lines.Add("Interact to survey   |   " + (skills.GetLevel("Mining") >= 17 ? 2 : 5) + " energy");
        if (hazard.Value.HintTicks > 0) lines.Add(hazard.Value.Hint);
        else if (hazard.Value.NoteTicks > 0) lines.Add("New field notes    Skills > Mining > Notes");
        int width = Math.Min(Math.Max(310, (int)lines.Max(s => Game1.smallFont.MeasureString(s).X) + 32), Math.Max(180, Game1.uiViewport.Width - 312));
        int y = 105;
        b.Draw(Game1.staminaRect, new Rectangle(14, y, width, lines.Count * 29 + 22), new Color(25, 16, 36) * .88f);
        var tint = value <= 25 ? Color.Salmon : value <= 50 ? Color.Gold : Color.Aquamarine;
        for (int j = 0; j < lines.Count; j++)
        {
            var line = lines[j];
            float scale = Math.Min(1, (width - 24) / Math.Max(1, Game1.smallFont.MeasureString(line).X));
            b.DrawString(Game1.smallFont, line, new Vector2(26, y + 6 + j * 29), j == 0 ? tint : j == 1 ? Color.Wheat : Color.White,
                0, Vector2.Zero, scale, SpriteEffects.None, 1);
        }
        int bottom = y + lines.Count * 29 + 9;
        b.Draw(Game1.staminaRect, new Rectangle(26, bottom, width - 24, 6), Color.SlateGray);
        b.Draw(Game1.staminaRect, new Rectangle(26, bottom, (width - 24) * Math.Clamp(value, 0, 100) / 100, 6), tint);
    }
}
