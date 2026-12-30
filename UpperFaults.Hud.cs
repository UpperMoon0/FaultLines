using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private Texture2D? noteIcons;
    private static readonly Color Ink = new(79, 35, 21), Rust = new(157, 43, 25), Pine = new(30, 101, 73);

    private static void Frame(SpriteBatch b, Rectangle r) =>
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            r.X, r.Y, r.Width, r.Height, Color.White, .75f, true);

    private static void Bar(SpriteBatch b, Rectangle r, int current, int total, Color color)
    {
        void Fill(int x, int y, int w, int h, Color tint)
        {
            if (w > 0 && h > 0) b.Draw(Game1.staminaRect, new Rectangle(r.X + x, r.Y + y, w, h), tint);
        }
        int width = r.Width - 4;
        int filled = (int)Math.Ceiling(width * Math.Clamp((double)current / total, 0, 1));
        Fill(0, 0, r.Width, r.Height, Ink);
        Fill(2, 2, width, r.Height - 4, new(151, 83, 46));
        Fill(2, 2, filled, r.Height - 4, color);
        Fill(2, 2, filled, 2, Color.White * .4f);
        if (total == 100)
            for (int j = 1; j < 4; j++) Fill(2 + j * width / 4, 2, 2, r.Height - 4, Ink * .65f);
    }

    private void Icon(SpriteBatch b, Readout item, int x, int y, int size)
    {
        if (item.Item != null)
        {
            var data = ItemRegistry.GetDataOrErrorItem(item.Item);
            b.Draw(data.GetTexture(), new Rectangle(x, y, size, size), data.GetSourceRect(), Color.White);
            return;
        }
        var texture = item.Equipment ? supportSheet ??= helper.ModContent.Load<Texture2D>("assets/supports.png")
            : noteIcons ??= helper.ModContent.Load<Texture2D>("assets/field-notes.png");
        b.Draw(texture, new Rectangle(x, y, size, size), new Rectangle(item.Icon * 16, 0, 16, 16), Color.White);
    }

    private static void Letter(SpriteBatch b, string text, int x, int center, int width, Color color, float scale = 1)
    {
        var font = Game1.smallFont;
        var measure = font.MeasureString(text);
        scale = Math.Min(scale, width / Math.Max(1, measure.X));
        b.DrawString(font, text, new Vector2(x, center - (int)(measure.Y * scale / 2)), color, 0,
            Vector2.Zero, scale, SpriteEffects.None, 1);
    }

    private void SurveyHud(SpriteBatch b, GameLocation c)
    {
        var tile = helper.Input.GetCursorPosition().GrabTile;
        DrawInstruments(b, c, tile, Game1.uiViewport.Width, Game1.uiViewport.Height);
    }

    private void DrawInstruments(SpriteBatch b, GameLocation c, Vector2 tile, int screenWidth, int screenHeight)
    {
        int stability = Stability(c), countdown = Countdown(c);
        // Keep ordinary exploration quiet. Detailed forecasts require a deliberate action.
        var layout = LayoutOf(c);
        bool targeted = Locate(c, tile, out var origin, out int slot);
        bool close = Near(tile);
        bool inspect = helper.Input.IsDown(StardewModdingAPI.SButton.LeftShift) ||
            helper.Input.IsDown(StardewModdingAPI.SButton.LeftStick);
        bool placing = HeldGear(Game1.player) is string held && Gear.Any(k => k.Item == held);
        bool mining = Game1.player.CurrentTool is StardewValley.Tools.Pickaxe;
        var focus = close ? Inspect(c, tile) : null;
        if (!inspect && !placing && !(mining && targeted && Mark(c, "Survey", origin)))
            focus = focus != null && focus.Lines.Any(row => row.Danger)
                ? new Focus(focus.Title, focus.Lines.Where(row => row.Danger).ToArray()) : null;
        bool hasCore = close && targeted && CoreAt(c, origin, out _) &&
            (inspect || slot < 0 && mining && (Mark(c, "Survey", origin) || c.objects[origin].MinutesUntilReady < Strength(c, origin)));
        int route = close && c.modData.ContainsKey(Unlocked) ? Array.IndexOf(layout.Exits, tile) : -1;
        var conditions = new List<Readout>();
        if (!IntroRoom(c))
            foreach (var condition in Enum.GetValues<Condition>())
                if (Has(c, condition))
                    conditions.Add(new(7 + (int)condition, condition == Condition.Aftershock
                        ? countdown == 1 ? "Tremor on next break!" : $"Tremor in {countdown} breaks"
                        : Conditions[(int)condition], false, condition == Condition.Aftershock && countdown == 1));

        int width = Math.Clamp(screenWidth / 3, 306, 352);
        int x = 14, y = 16;
        int bottom = screenHeight - 16;
        foreach (var menu in Game1.onScreenMenus)
        {
            if (menu is not Toolbar toolbar || toolbar.buttons.Count == 0) continue;
            var first = toolbar.buttons[0].bounds;
            if (first.Left > x + width + 24) continue;
            if (first.Center.Y < screenHeight / 2) y = Math.Max(y, first.Bottom + 26);
            else bottom = Math.Min(bottom, first.Top - 26);
        }
        int height = 114 + conditions.Count * 30;
        // Keep the play area visible when the camera stops at the left edge of the map.
        var player = Game1.GlobalToLocal(Game1.viewport, Game1.player.getStandingPosition());
        float px = player.X * screenWidth / Game1.viewport.Width;
        float py = player.Y * screenHeight / Game1.viewport.Height;
        if (px < width + 118 && py < y + height + 360 && screenWidth >= width * 2 + 210 && bottom >= 680)
            x = screenWidth - width - 94;
        if (x > 14) y = Math.Max(y, 272);
        int rows = (focus?.Lines.Length ?? 0) + (hasCore ? 1 : 0);
        int detail = focus == null && !hasCore ? 0 : 70 + rows * 32 + (hasCore ? 38 : 0);
        int needed = height + detail + 12;
        int pitch = rows > 0 ? Math.Clamp(32 - Math.Max(0, needed - (bottom - y) + rows - 1) / rows, 23, 32) : 32;
        detail -= rows * (32 - pitch);
        // Short split-screen viewports keep the hazard and targeted action ahead of secondary details.
        if (y + height + detail + 10 > bottom && hasCore && focus != null)
        {
            hasCore = false;
            detail -= pitch + 38;
        }
        bool compact = y + height + detail + 10 > bottom && conditions.Count > 1;
        if (compact) height -= (conditions.Count - 1) * 30;
        if (focus != null && y + height + detail + 10 > bottom)
        {
            // Keep collapse warnings first even when there is only space for a single line.
            int capacity = Math.Max(1, (bottom - y - height - 80) / pitch);
            var visible = focus.Lines.OrderByDescending(r => r.Danger).Take(capacity).ToArray();
            detail -= (focus.Lines.Length - visible.Length) * pitch;
            focus = focus with { Lines = visible };
        }
        void Row(Readout item, int center, bool heading = false, int reserve = 0)
        {
            int size = heading ? 32 : Math.Min(26, pitch);
            Icon(b, item, x + 18 + (32 - size) / 2, center - size / 2, size);
            if (item.Before is int before && item.After is int after)
            {
                int arrow = x + width - 75;
                reserve = 125;
                Letter(b, before.ToString(), arrow - 55, center, 44, Ink, .94f);
                var tint = after > before ? Pine : after < before ? Rust : Ink;
                b.Draw(Game1.staminaRect, new Rectangle(arrow - 8, center - 2, 14, 4), tint);
                for (int j = 0; j < 4; j++)
                    b.Draw(Game1.staminaRect, new Rectangle(arrow + j * 2, center - 8 + j * 2, 2, 16 - 4 * j), tint);
                Right(after.ToString(), center, tint);
            }
            Letter(b, item.Text, x + 58, center, width - 76 - reserve,
                item.Danger ? Rust : heading ? Pine : Ink, heading ? 1 : Math.Min(.94f, pitch / 30f));
        }
        void Right(string text, int center, Color color)
        {
            int w = (int)Math.Ceiling(Game1.smallFont.MeasureString(text).X * .9f);
            Letter(b, text, x + width - 19 - w, center, w, color, .9f);
        }
        Frame(b, new(x, y, width, height));
        Row(new(0, route < 0 ? "Upper Faults" : Destination(c, route).ToString()), y + 32, true, 95);
        Right($"Depth {Depth(c)}", y + 32, Ink);
        Row(new(1, "Stability"), y + 63, false, 105);
        Right($"{stability} / 100", y + 63, stability <= 25 ? Rust : Ink);
        Bar(b, new(x + 20, y + 80, width - 40, 14), stability, 100,
            stability <= 25 ? new(215, 56, 43) : stability <= 50 ? new(240, 152, 26) : new(77, 169, 89));
        if (compact)
        {
            for (int j = 0; j < conditions.Count; j++) Icon(b, conditions[j], x + 20 + j * 34, y + 101, 26);
            if (countdown > 0) Right($"Tremor in {countdown}", y + 114, countdown == 1 ? Rust : Ink);
        }
        else
            for (int j = 0; j < conditions.Count; j++) Row(conditions[j], y + 114 + 30 * j);
        y += height + 10;
        if (detail > 0)
        {
            Frame(b, new(x, y, width, detail));
            var title = focus?.Title ?? new Readout(14 + (int)Property(c, origin), $"{TypeAt(c, origin)} core");
            if (hasCore && (focus == null || targeted && slot < 0))
            {
                sheet ??= helper.ModContent.Load<Texture2D>("assets/deposit-cores.png");
                b.Draw(sheet, new Rectangle(x + 18, y + 16, 32, 32),
                    new Rectangle((int)TypeAt(c, origin) * 32, 0, 32, 32), Color.White);
                Letter(b, title.Text, x + 58, y + 32, width - 76, Pine);
            }
            else Row(title, y + 32, true);
            int line = y + 51 + pitch / 2;
            if (focus != null)
                foreach (var entry in focus.Lines)
                {
                    Row(entry, line);
                    line += pitch;
                }
            if (hasCore)
            {
                int hp = c.objects[origin].MinutesUntilReady, max = Strength(c, origin);
                b.Draw(Game1.staminaRect, new Rectangle(x + 18, line - pitch / 2 + 1, width - 36, 2), Ink * .29f);
                line += 6;
                bool unsafeBreak = focus?.Lines.Any(row => row.Danger) == true;
                Row(new(14 + (int)Property(c, origin), unsafeBreak ? $"{Property(c, origin)} core" : TraitHint(c, origin)), line);
                line += pitch / 2 + 6;
                Letter(b, "Core", x + 20, line + 6, 55, Ink, .84f);
                Bar(b, new(x + 78, line + 1, width - 176, 12), hp, max, new(86, 155, 196));
                Right($"{hp}/{max}", line + 6, Ink);
            }
            y += detail + 10;
        }
    }
}
