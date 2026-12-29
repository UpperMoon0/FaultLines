using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private sealed class Hazard
    {
        internal int Last = 100;
        internal string Hint = "";
        internal int HintTicks;
        internal int NoteTicks;
        internal int Remaining;
        internal Vector2 Target;
        internal bool Leaving;
    }

    private static void Hint(string text)
    {
        hazard.Value.Hint = text;
        hazard.Value.HintTicks = 200;
    }

    private void Tick(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady) return;
        var current = Game1.currentLocation;
        if (Context.IsMainPlayer && e.IsMultipleOf(6))
        {
            foreach (var farmer in Game1.getOnlineFarmers())
            {
                var cave = farmer.currentLocation;
                if (!InFaults(cave)) continue;
                if (IntroRoom(cave) && !Game1.MasterPlayer.modData.ContainsKey(Visited)) Game1.MasterPlayer.modData[Visited] = "1";
                if (cave.modData.ContainsKey(Closed) || Stability(cave) != 0) continue;
                cave.modData[Closed] = "1";
                foreach (var pair in cave.objects.Pairs.Where(p => p.Value.modData.ContainsKey(Node)).ToArray())
                    cave.objects.Remove(pair.Key);
            }
        }
        if (!InFaults(current) || Game1.fadeToBlack || Game1.locationRequest != null) return;
        var state = hazard.Value;
        if (current.modData.ContainsKey(Closed))
        {
            if (state.Leaving || !Context.IsPlayerFree) return;
            state.Leaving = true;
            Struggle("Collapse", "Brace", 2);
            Game1.playSound("explosion");
            Game1.showGlobalMessage("Cave-in! This chamber is sealed until tomorrow.");
            Leave();
            return;
        }
        if (!Context.IsPlayerFree) return;
        if (state.HintTicks > 0) state.HintTicks--;
        if (state.NoteTicks > 0) state.NoteTicks--;
        int value = Stability(current);
        if (state.Last > value && (value <= 30 || state.Last - value >= 12 || state.Last > 60 && value <= 60)
            && state.Remaining == 0)
        {
            state.Remaining = 100;
            state.Target = Game1.player.Tile;
            Game1.playSound("thunder_small");
        }
        state.Last = value;
        if (state.Remaining == 0 || --state.Remaining > 0) return;
        Game1.playSound("boulderBreak");
        Game1.createRadialDebris(current, 14, (int)state.Target.X, (int)state.Target.Y, 10, false);
        if (Vector2.DistanceSquared(state.Target, Game1.player.Tile) <= 1)
        {
            int health = Game1.player.health;
            Game1.player.takeDamage(35, false, null);
            if (Game1.player.health < health) Struggle("Danger", null, 2);
        }
    }

    private static void Pixel(SpriteBatch b, Vector2 tile, int x, int y, int width, int height, Color color)
    {
        Vector2 pos = Game1.GlobalToLocal(Game1.viewport, tile * 64);
        b.Draw(Game1.staminaRect, new Rectangle((int)pos.X + x * 4, (int)pos.Y + y * 4, width * 4, height * 4), color);
    }

    private void DrawWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.game1.takingMapScreenshot) return;
        var b = e.SpriteBatch;
        var location = Game1.currentLocation;
        if (Entrance(location))
        {
            bool open = Game1.player.modData.ContainsKey(Opened);
            int[] edges = { 9, 9, 8, 7, 7, 6, 7, 8, 8, 7, 6, 6, 5, 5, 4, 4 };
            for (int i = 0; i < edges.Length; i++)
            {
                int w = open ? Math.Min(5, 1 + i / 2) : 1;
                Pixel(b, Fissure, edges[i] - w + 1, i, 2 * w, 1, new Color(33, 17, 38));
                Pixel(b, Fissure, edges[i] + w, i, 1, 1, i % 4 == 0 ? Color.Gold : Color.Coral);
            }
            if (Near(Fissure)) Label(b, Fissure, open ? "Upper Faults" : "Use pickaxe");
            return;
        }
        if (!InFaults(location)) return;
        var layout = LayoutOf(location);
        if (Near(layout.Ladder)) Label(b, layout.Ladder, Depth(location) == 1 ? "Return to floor 120" : "Back / Exit");
        DrawSurvey(b, location);
        for (int i = 0; i < 2 && hazard.Value.Remaining == 0; i++)
        {
            var tile = layout.Exits[i];
            if (Vector2.DistanceSquared(tile, Game1.player.Tile) <= 16 && !layout.Centers.Any(c => c.Y == tile.Y && CoreAt(location, c, out _) && Quarters.Any(q => Near(c + q))))
                Label(b, tile, location.modData.ContainsKey(Unlocked) ? $"Descend: {Destination(location, i)}" : "Break a core");
        }
        var state = hazard.Value;
        if (state.Remaining <= 0) return;
        foreach (var offset in new[] { Vector2.Zero, Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY })
        {
            var tile = state.Target + offset;
            Pixel(b, tile, 0, 0, 16, 16, new Color(233, 61, 28) * (state.Remaining % 20 < 10 ? .45f : .25f));
            for (int i = 4; i < 12; i++)
            {
                Pixel(b, tile, i - 1, i - 1, 3, 3, new Color(92, 25, 22));
                Pixel(b, tile, i - 1, 14 - i, 3, 3, new Color(92, 25, 22));
            }
            for (int i = 4; i < 12; i++)
            {
                Pixel(b, tile, i, i, 1, 1, new Color(255, 116, 62));
                Pixel(b, tile, i, 15 - i, 1, 1, new Color(255, 116, 62));
            }
        }
        Label(b, state.Target, "Falling rocks!", true);
    }

    private Texture2D? sheet;
    private Texture2D? ladderSheet;

    private void DrawDeposits(object? sender, RenderingStepEventArgs e)
    {
        if (e.Step != RenderSteps.World_Sorted || !Context.IsWorldReady || !InFaults(Game1.currentLocation)) return;
        var cave = Game1.currentLocation;
        var layout = LayoutOf(cave);
        sheet ??= helper.ModContent.Load<Texture2D>("assets/deposit-cores.png");
        ladderSheet ??= helper.GameContent.Load<Texture2D>("Maps/Mines/mine");
        foreach (var center in layout.Centers)
        {
            if (!CoreAt(cave, center, out _)) continue;
            var pos = Game1.GlobalToLocal(Game1.viewport, center * 64);
            var source = new Rectangle(32 * (int)TypeAt(cave, center), 0, 32, 32);
            e.SpriteBatch.Draw(sheet, pos, source, Color.White, 0, Vector2.Zero, 4, SpriteEffects.None, 0.0001f);
        }
        foreach (var tile in layout.Exits)
            e.SpriteBatch.Draw(ladderSheet, Game1.GlobalToLocal(Game1.viewport, tile * 64),
                Game1.getSourceRectForStandardTileSheet(ladderSheet, 173, 16, 16),
                cave.modData.ContainsKey(Unlocked) ? Color.White : Color.DimGray,
                0, Vector2.Zero, 4, SpriteEffects.None, 0.0001f);
    }

    private static void Label(SpriteBatch b, Vector2 tile, string text, bool danger = false)
    {
        if (Game1.activeClickableMenu != null || !Game1.displayHUD) return;
        var pos = Game1.GlobalToLocal(Game1.viewport, tile * 64);
        int w = (int)Math.Ceiling(Game1.smallFont.MeasureString(text).X * .94f) + 38;
        int x = Math.Clamp((int)pos.X + 32 - w / 2, 4, Math.Max(4, Game1.viewport.Width - w - 4));
        int y = (int)pos.Y - (danger ? 132 : 66);
        if ((!danger && Game1.player.Tile.Y <= tile.Y && Math.Abs(Game1.player.Tile.X - tile.X) <= 1) || y < 6)
            y = (int)pos.Y + (danger ? 132 : 68);
        y = Math.Clamp(y, 4, Math.Max(4, Game1.viewport.Height - 64));
        Frame(b, new(x, y, w, 54));
        Letter(b, text, x + 19, y + 27, w - 38, danger ? Rust : Ink, .94f);
    }

    private void DrawHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.displayHUD || Game1.game1.takingMapScreenshot || !InFaults(Game1.currentLocation) || Game1.activeClickableMenu != null) return;
        SurveyHud(e.SpriteBatch, Game1.currentLocation);
    }
}
