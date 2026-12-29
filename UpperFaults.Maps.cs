using Microsoft.Xna.Framework;
using StardewModdingAPI.Events;
using xTile;
using xTile.Layers;
using xTile.Tiles;
using Size = xTile.Dimensions.Size;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string MapRoot = "Maps/NsTut.FaultLines/";
    private static string MapAsset(int layout, Mineral route) => $"{MapRoot}{route}_{layout}";

    private void LoadChamberMap(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.StartsWith(MapRoot)) return;
        foreach (var route in Enum.GetValues<Mineral>())
        for (int i = 0; i < Layouts.Length; i++)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo(MapAsset(i, route))) continue;
            int layout = i;
            string texture = helper.ModContent.GetInternalAssetName($"assets/cave-{route}.png").BaseName;
            e.LoadFrom(() => BuildChamber(layout, route, texture), AssetLoadPriority.Exclusive);
            return;
        }
    }

    // Only the terrain is shared by rooms with the same route and layout. Exits,
    // deposits and supports stay location-specific and never mutate a cached map.
    private static Map BuildChamber(int index, Mineral route, string texture)
    {
        const int width = 46, height = 41;
        var layout = Layouts[index];
        var map = new Map();
        var sheet = new TileSheet("Fault", map, texture, new Size(8, 8), new Size(16, 16));
        map.AddTileSheet(sheet);
        Layer Add(string name)
        {
            var layer = new Layer(name, map, new Size(width, height), new Size(16, 16));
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
        void Passage(Vector2 from, Vector2 to)
        {
            var mid = (from + to) / 2;
            switch (route)
            {
                case Mineral.Ancient:
                    var corner = new Vector2(to.X, from.Y);
                    Tunnel(from, corner, 1.35f);
                    Tunnel(corner, to, 1.35f);
                    break;
                case Mineral.Volcanic:
                    mid += new Vector2(rng.Next(-4,5),rng.Next(-3,4));
                    Tunnel(from, mid, 1.4f);
                    Tunnel(mid, to, 1.65f);
                    break;
                default:
                    Tunnel(from, to, route == Mineral.Metallic ? 2.2f : 1.8f);
                    break;
            }
        }

        var entry = layout.Ladder + Vector2.UnitY;
        var centers = layout.Centers;
        Vector2 Nearest(Vector2 t) => centers.MinBy(c => Vector2.DistanceSquared(t,c));
        Carve(entry, 3.6f, 2.2f);
        foreach (var c in centers) Carve(c + new Vector2(.5f), 6.7f, 5.4f, true);
        Passage(entry, Nearest(entry));
        Passage(centers[0], centers[1]);
        Passage(centers[1], centers[2]);
        if (route != Mineral.Ancient) Passage(centers[2], centers[0]);
        foreach (var point in layout.Guards.Concat(layout.Exits))
            Tunnel(point, Nearest(point), 1.65f);
        if (index == 0) Tunnel(Crate, centers[2], 1.6f);
        int lx = (int)layout.Ladder.X, ly = (int)layout.Ladder.Y;
        floor[lx,ly] = floor[lx,ly-1] = false;
        bool Open(int x, int y) => x >= 0 && x < width && y >= 0 && y < height && floor[x,y];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (floor[x,y])
            {
                int ground = !Open(x,y-1) ? 12 + rng.Next(4) : rng.Next(12);
                Put(back,x,y,ground);
                continue;
            }
            int sides = (Open(x-1,y) ? 1 : 0) | (Open(x+1,y) ? 2 : 0)
                | (Open(x,y-1) ? 4 : 0) | (Open(x,y+1) ? 8 : 0);
            int wall = Open(x,y+1) ? 16 + rng.Next(16)
                : sides != 0 ? 32 + sides : Open(x,y+2) ? 48 + rng.Next(4) : 52;
            Put(back,x,y,52);
            Put(buildings,x,y,wall);
        }
        Put(buildings,lx,ly-1,53);
        Put(buildings,lx,ly,54);
        return map;
    }
}
