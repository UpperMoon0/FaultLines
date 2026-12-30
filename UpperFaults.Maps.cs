using Microsoft.Xna.Framework;
using StardewModdingAPI.Events;
using xTile;
using xTile.Layers;
using xTile.Tiles;
using Size = xTile.Dimensions.Size;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    internal const string MusicCue = "NsTut.FaultLines_SubterraneanLoop";
    private const string MapRoot = "Maps/NsTut.FaultLines/";
    private static string MapAsset(int layout, Mineral route) => $"{MapRoot}{route}_{layout}";

    private void LoadChamberMap(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.StartsWith(MapRoot)) return;
        string[] parts = e.NameWithoutLocale.BaseName[MapRoot.Length..].Split('_');
        if (parts.Length != 2 || !Enum.TryParse(parts[0], true, out Mineral route)
            || !int.TryParse(parts[1], out int layout) || !e.NameWithoutLocale.IsEquivalentTo(MapAsset(layout, route))) return;
        string texture = helper.ModContent.GetInternalAssetName($"assets/cave-{route}.png").BaseName;
        e.LoadFrom(() => BuildChamber(layout, route, texture), AssetLoadPriority.Exclusive);
    }

    // Only keep four-connected walls anchored to a solid 2x2 footprint.
    // This preserves the outer cliff and Ancient columns, including their tips,
    // but removes single tiles and thin floating slivers before baking shadows.
    private static void CleanWallIslands(bool[,] floor)
    {
        int width = floor.GetLength(0), height = floor.GetLength(1);
        var kept = new bool[width,height];
        var queue = new Queue<Point>();
        void Keep(int x, int y)
        {
            if ((uint)x >= width || (uint)y >= height || floor[x,y] || kept[x,y]) return;
            kept[x,y] = true;
            queue.Enqueue(new Point(x,y));
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (x == 0 || y == 0 || x == width-1 || y == height-1 ||
                (!floor[x,y] && !floor[x+1,y] && !floor[x,y+1] && !floor[x+1,y+1]))
                Keep(x,y);
        while (queue.TryDequeue(out var p))
        {
            Keep(p.X-1,p.Y);
            Keep(p.X+1,p.Y);
            Keep(p.X,p.Y-1);
            Keep(p.X,p.Y+1);
        }
        for (int y = 1; y < height-1; y++)
        for (int x = 1; x < width-1; x++)
            floor[x,y] = !kept[x,y];
    }

    // Only the terrain is shared by rooms with the same route and layout. Exits,
    // deposits and supports stay location-specific and never mutate a cached map.
    private static Map BuildChamber(int index, Mineral route, string texture)
    {
        const int width = 66, height = 54;
        var layout = Plan(index, route);
        var map = new Map();
        map.Properties["Music"] = MusicCue;
        var sheet = new TileSheet("Fault", map, texture, new Size(32, ChamberFloor.AtlasRows), new Size(16, 16));
        map.AddTileSheet(sheet);
        Layer Add(string name)
        {
            // The atlas uses 16px source tiles. Camera bounds and tile picking use world pixels.
            var layer = new Layer(name, map, new Size(width, height), new Size(StardewValley.Game1.tileSize, StardewValley.Game1.tileSize));
            map.AddLayer(layer);
            return layer;
        }
        var back = Add("Back");
        var buildings = Add("Buildings");
        Add("Front");
        Add("AlwaysFront");
        void Put(Layer layer, int x, int y, int tile) =>
            layer.Tiles[x,y] = new StaticTile(layer, sheet, BlendMode.Alpha, tile);

        var rng = new Random(21341 + index * 83 + (int)route * 997);
        var floor = new bool[width,height];
        void Carve(Vector2 center, float rx, float ry, bool room = false)
        {
            for (int x = Math.Max(1, (int)(center.X - rx - 1)); x <= Math.Min(width-2, center.X + rx + 1); x++)
            for (int y = Math.Max(2, (int)(center.Y - ry - 1)); y <= Math.Min(height-2, center.Y + ry + 1); y++)
            {
                float u = Math.Abs(x - center.X) / rx, v = Math.Abs(y - center.Y) / ry;
                float distance = route switch
                {
                    Mineral.Ancient => Math.Max(u,v) + .12f * Math.Min(u,v),
                    Mineral.Crystalline => Math.Max(Math.Max(u,v), .73f * (u+v)),
                    _ => MathF.Sqrt(u*u + v*v)
                };
                if (distance <= 1 + (room && route != Mineral.Ancient ? rng.Next(-10,11) / 100f : 0))
                    floor[x,y] = true;
            }
        }
        void Tunnel(Vector2 from, Vector2 to, float radius)
        {
            int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to)));
            for (int i = 0; i <= steps; i++)
                Carve(Vector2.Lerp(from, to, (float)i / steps), radius, radius);
        }
        void Run(params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
                Tunnel(points[i-1], points[i], rng.Next(28,43) / 10f);
        }
        var entry = layout.Ladder + Vector2.UnitY;
        var centers = layout.Centers;
        var a = centers[0];
        var b = centers[1];
        var c = centers[2];
        Vector2 Side(int x, int y) => new(x + rng.Next(-3,4), y + rng.Next(-3,4));
        var west = Side(11,41);
        var east = Side(54,39);
        var hub = Side(32,27);
        Carve(entry, 5, 3);
        switch (route)
        {
            case Mineral.Metallic: // Long parallel galleries and offset crosscuts.
                Run(entry, a, new(36,a.Y), b);
                Run(west, c, east);
                if (rng.Next(3) != 0) Run(a, west);
                else Run(west, Side(16,31), hub);
                if (rng.Next(3) != 0) Run(b, east);
                else Run(east, Side(49,30), hub);
                Run(new(36,a.Y), hub, c);
                foreach (var t in new[] { west, east, hub }) Carve(t, 9, 5, true);
                break;
            case Mineral.Crystalline: // Geode with faceted satellites.
                Carve(hub, 11, 10, true);
                foreach (var t in new[] { a,b,c,Side(54,17),Side(31,44),Side(16,17) })
                {
                    Run(hub,t);
                    Carve(t, 7, 7, true);
                }
                if (rng.Next(2) == 0) Run(entry, a);
                else Run(entry, b);
                if (rng.Next(2) == 0) Run(b, Side(56,24), c);
                else Run(a, Side(28,44), c);
                break;
            case Mineral.Volcanic: // A braided lava tube, with pockets at the bends.
                var bend = Side(56,26);
                Run(entry, Side(30,10), a, bend, hub, b, west, Side(28,43), c);
                if (rng.Next(2) == 0) Run(c, bend);
                else Run(c, Side(39,32), hub);
                if (rng.Next(2) == 0) Run(b, Side(27,19), a);
                foreach (var t in new[] { bend, west, hub }) Carve(t, 6, 7, true);
                break;
            case Mineral.Ancient: // Vaults around a sunken court.
                Run(entry, new(entry.X,a.Y), a, new(c.X,a.Y), c, new(b.X,c.Y), b, new(b.X,a.Y), a);
                if (rng.Next(2) == 0) Run(a, new(a.X,hub.Y), hub, new(hub.X,c.Y));
                else Run(new(b.X,hub.Y), hub, new(c.X,hub.Y));
                Carve(hub, 10, 7);
                Carve(new(c.X,a.Y), 6, 6);
                foreach (int dx in new[] { -6, 6 })
                foreach (int dy in new[] { -4, 4 })
                    for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                        floor[(int)hub.X+dx+x,(int)hub.Y+dy+y] = false;
                break;
        }
        foreach (var t in centers)
        {
            Carve(t + new Vector2(.5f), route == Mineral.Metallic ? 10 : 8, rng.Next(7,9), true);
            var pocket = t + new Vector2(rng.Next(-9,10), rng.Next(2) == 0 ? -7 : 7);
            Carve(pocket, rng.Next(4,7), 4, true);
        }
        foreach (var point in layout.Guards.Concat(layout.Exits))
            Tunnel(point, centers.MinBy(t => Vector2.DistanceSquared(t,point)), 2.8f);
        int lx = (int)layout.Ladder.X, ly = (int)layout.Ladder.Y;
        for (int dx = -3; dx <= 3; dx++)
        {
            for (int dy = 0; dy <= 2; dy++) floor[lx+dx,ly-dy] = false;
            floor[lx+dx,ly+1] = true;
        }
        // Discard isolated pixels left by roughening the outer wall.
        var connected = new bool[width,height];
        var pending = new Queue<Vector2>();
        pending.Enqueue(entry);
        while (pending.TryDequeue(out var t))
        {
            int x = (int)t.X, y = (int)t.Y;
            if (!floor[x,y] || connected[x,y]) continue;
            connected[x,y] = true;
            pending.Enqueue(t + Vector2.UnitX);
            pending.Enqueue(t - Vector2.UnitX);
            pending.Enqueue(t + Vector2.UnitY);
            pending.Enqueue(t - Vector2.UnitY);
        }
        floor = connected;
        CleanWallIslands(floor);
        // Use the detailed variants in the local atlas to trace the geology.
        bool Detailed(int x, int y)
        {
            var t = new Vector2(x,y);
            if (Vector2.DistanceSquared(t,entry) <= 5) return true;
            return route switch
            {
                Mineral.Metallic => centers.Any(p => Math.Abs(x-p.X) < 14 &&
                    Math.Abs(y-p.Y-(int)((x-p.X)/5)) <= 1),
                Mineral.Crystalline => centers.Any(p => Vector2.DistanceSquared(t,p) is >= 16 and <= 32)
                    || Vector2.DistanceSquared(t,hub) is >= 49 and <= 70,
                Mineral.Volcanic => Math.Abs(y-hub.Y-4*Math.Sin((x-hub.X)*.33)) < 1.7
                    || Math.Abs(x-c.X-3*Math.Sin((y-c.Y)*.44)) < 1.4,
                _ => Math.Abs(x-hub.X) <= 1 || Math.Abs(y-hub.Y) <= 1
                    || centers.Any(p => Math.Max(Math.Abs(x-p.X), Math.Abs(y-p.Y)) == 4)
            };
        }
        bool Open(int x, int y) => x >= 0 && x < width && y >= 0 && y < height && floor[x,y];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int sides = (Open(x-1,y) ? 1 : 0) | (Open(x+1,y) ? 2 : 0)
                | (Open(x,y-1) ? 4 : 0) | (Open(x,y+1) ? 8 : 0);
            int mask = sides | (Open(x-1,y-1) ? 16 : 0) | (Open(x+1,y-1) ? 32 : 0)
                | (Open(x-1,y+1) ? 64 : 0) | (Open(x+1,y+1) ? 128 : 0);
            if (floor[x,y])
            {
                bool paved = Detailed(x,y) && rng.Next(5) != 0;
                Put(back,x,y, ChamberFloor.Tile(255-mask, paved, rng.Next(4)));
                continue;
            }
            int wall = mask == 0 && Open(x,y+2) ? 896 + rng.Next(4)
                : 128 + mask*3 + rng.Next(3);
            if (sides == 8 && Math.Abs(x-lx) + Math.Abs(y-ly) > 3 && rng.Next(3) == 0)
                wall = 900 + rng.Next(4);
            // Preserve the original decoration sequence without blanking a real
            // cliff when a passage bends alongside the entrance.
            if (y == ly-1 && Math.Abs(x-lx) <= 3) _ = rng.Next(4);
            Put(back,x,y,128);
            Put(buildings,x,y,wall);
        }
        // A recessed three-tile surround frames the single usable return ladder.
        for (int dx = -1; dx <= 1; dx++)
        {
            Put(buildings,lx+dx,ly-1,905+dx);
            Put(buildings,lx+dx,ly,908+dx);
        }
        return map;
    }
}
