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
        internal int Remaining;
        internal int Dust;
        internal Vector2 Target;
        internal bool Leaving;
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
        var farmerHere = Game1.player;
        if (Game1.killScreen || farmerHere.health <= 0) return;
        if (current.modData.ContainsKey(Closed) || Stability(current) == 0)
        {
            if (state.Leaving || !Context.IsPlayerFree || !farmerHere.CanBeDamaged()) return;
            state.Leaving = true;
            Struggle("Collapse", "Brace", 2);
            Game1.playSound("explosion");
            Game1.showGlobalMessage("Cave-in! This chamber is sealed until tomorrow.");
            // Allow vanilla to apply rings, death, rescue and inventory penalties once.
            farmerHere.takeDamage(2 * (farmerHere.health + Math.Max(0, farmerHere.buffs.Defense) + 1), true, null);
            if (farmerHere.health > 0) Leave(); // A protection or revival saved this farmer.
            return;
        }
        if (!Context.IsPlayerFree) return;
        if (state.Dust > 0) state.Dust--;
        int value = Stability(current);
        if (state.Last > value && (value <= 30 || state.Last - value >= 12 || state.Last > 60 && value <= 60)
            && state.Remaining == 0)
        {
            state.Dust = 0;
            state.Remaining = WarningTicks;
            state.Target = Game1.player.Tile;
            Game1.playSound("thunder_small");
        }
        state.Last = value;
        if (state.Remaining == 0 || --state.Remaining > 0) return;
        Game1.playSound("boulderBreak");
        state.Dust = DustTicks;
        if (RockfallTiles.Contains(Game1.player.Tile - state.Target))
        {
            int health = Game1.player.health;
            Game1.player.takeDamage(35 + 10 * DangerTier(current), false, null);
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
            if (Near(Fissure))
                Label(b, Fissure - Vector2.UnitY, Game1.player.modData.ContainsKey(Opened) ? "Upper Faults" : NextClue(Game1.player) == "Tune" ? "Use tuning fork" : "Inspect seam");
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
                Label(b, tile, location.modData.ContainsKey(Unlocked) ? $"Descend: {Destination(location, i)}" : "Locked");
        }
    }

    private const int WarningTicks = 100;
    private const int DustTicks = 18;
    private static readonly Vector2[] RockfallTiles =
        { Vector2.Zero, Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY };
    private Texture2D? rockfall;

    // Draw in the lit world pass. Ground shadows sit below farmers and loose stones fall in front.
    private void DrawRockfall(SpriteBatch batch, Hazard state)
    {
        if (state.Remaining <= 0 && state.Dust <= 0) return;
        var sprites = rockfall ??= helper.ModContent.Load<Texture2D>("assets/rockfall.png");
        var center = Game1.GlobalToLocal(Game1.viewport, state.Target * 64 + new Vector2(32));
        void Draw(int frame, Vector2 position, float scale, float opacity, float depth, bool flip = false)
        {
            batch.Draw(sprites, new Vector2(MathF.Round(position.X), MathF.Round(position.Y)),
                new Rectangle(frame * 16, 0, 16, 16), Color.White * opacity, 0f, new Vector2(8),
                scale, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth);
        }

        int elapsed = WarningTicks - state.Remaining;
        float progress = elapsed / (float)WarningTicks;
        for (int i = 0; i < RockfallTiles.Length; i++)
        {
            var ground = center + RockfallTiles[i] * 64;
            if (state.Dust > 0)
            {
                float t = 1 - state.Dust / (float)DustTicks;
                Draw(5, ground - new Vector2(0, 24 * t), 3 + 2 * t, .75f * (1 - t), .999f, i % 2 == 1);
                for (int side = -1; side <= 1; side += 2)
                    Draw(3, ground + new Vector2(side * (6 + 26 * t), -92 * t * (1 - t)),
                        2, 1 - t, .999f, side < 0);
                continue;
            }

            Draw(4, ground, 2.7f + 1.2f * progress, .32f + .34f * progress, .0002f);
            Draw(4, ground, 1.6f + 1.3f * progress, .35f, .0003f);
            // Stagger the grit without consuming gameplay RNG or advancing during a pause.
            for (int j = 0; j < 3; j++)
            {
                int age = elapsed + 11 * j + 7 * i;
                int phase = age % 33;
                float drift = (i * 17 + j * 13 + age / 33 * 7) % 39 - 19;
                if (phase < 24)
                    Draw(3, ground + new Vector2(drift, -64 + phase * phase / 9f),
                        1 + j % 2, Math.Min(1f, phase / 6f), .999f);
                else
                    Draw(5, ground + new Vector2(drift, 21 - phase), 1, (33 - phase) / 12f, .999f);
            }

            int fallTicks = 22 + i * 2;
            if (state.Remaining > fallTicks) continue;
            float fall = 1 - state.Remaining / (float)fallTicks;
            Draw(i == 0 ? 0 : 1 + i % 2, ground - new Vector2(0, 184 * (1 - fall * fall) + 10),
                4, Math.Min(1, fall * 5), .9995f, i >= 3);
        }
    }

    private Texture2D? sheet;
    private Texture2D? ladderSheet;
    private Texture2D? fissureSheet;

    private void DrawDeposits(object? sender, RenderingStepEventArgs e)
    {
        if (e.Step != RenderSteps.World_Sorted || !Context.IsWorldReady) return;
        if (Entrance(Game1.currentLocation))
        {
            // Draw after the mine wall and behind farmers, even at the threshold.
            fissureSheet ??= helper.ModContent.Load<Texture2D>("assets/fissure.png");
            var threshold = Game1.GlobalToLocal(Game1.viewport, (Fissure + new Vector2(.5f, 1)) * 64);
            var frame = Game1.player.modData.ContainsKey(Opened) ? 36 : 0;
            e.SpriteBatch.Draw(fissureSheet, threshold - new Vector2(14, 38) * 4,
                new Rectangle(frame, 0, 36, 48), Color.White, 0, Vector2.Zero, 4, SpriteEffects.None, .0001f);
            return;
        }
        if (!InFaults(Game1.currentLocation)) return;
        DrawRockfall(e.SpriteBatch, hazard.Value);
        var cave = Game1.currentLocation;
        var layout = LayoutOf(cave);
        sheet ??= helper.ModContent.Load<Texture2D>("assets/deposit-cores.png");
        ladderSheet ??= helper.ModContent.Load<Texture2D>("assets/ladders.png");
        foreach (var center in layout.Centers)
        {
            if (!CoreAt(cave, center, out _)) continue;
            var pos = Game1.GlobalToLocal(Game1.viewport, center * 64);
            var source = new Rectangle(32 * (int)TypeAt(cave, center), 0, 32, 32);
            e.SpriteBatch.Draw(sheet, pos, source, Color.White, 0, Vector2.Zero, 4, SpriteEffects.None, 0.0001f);
        }
        bool open = cave.modData.ContainsKey(Unlocked);
        for (int side = 0; side < layout.Exits.Length; side++)
        {
            var pos = Game1.GlobalToLocal(Game1.viewport, layout.Exits[side] * 64);
            var source = new Rectangle(24 * (int)Destination(cave, side), open ? 0 : 24, 24, 24);
            e.SpriteBatch.Draw(ladderSheet, pos - new Vector2(16), source, Color.White, 0, Vector2.Zero, 4, SpriteEffects.None, .0001f);
        }
    }

    private static void Label(SpriteBatch b, Vector2 tile, string text)
    {
        if (Game1.activeClickableMenu != null || !Game1.displayHUD) return;
        var pos = Game1.GlobalToLocal(Game1.viewport, tile * 64);
        int w = (int)Math.Ceiling(Game1.smallFont.MeasureString(text).X * .94f) + 38;
        int x = Math.Clamp((int)pos.X + 32 - w / 2, 4, Math.Max(4, Game1.viewport.Width - w - 4));
        int y = (int)pos.Y - 66;
        if ((Game1.player.Tile.Y <= tile.Y && Math.Abs(Game1.player.Tile.X - tile.X) <= 1) || y < 6)
            y = (int)pos.Y + 68;
        y = Math.Clamp(y, 4, Math.Max(4, Game1.viewport.Height - 64));
        Frame(b, new(x, y, w, 54));
        Letter(b, text, x + 19, y + 27, w - 38, Ink, .94f);
    }

    private void DrawHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.displayHUD || Game1.game1.takingMapScreenshot || !InFaults(Game1.currentLocation) || Game1.activeClickableMenu != null) return;
        SurveyHud(e.SpriteBatch, Game1.currentLocation);
    }
}
