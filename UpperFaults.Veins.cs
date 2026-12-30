using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Constants;
using StardewValley.GameData.Objects;

namespace FaultLines;

internal sealed partial class UpperFaults
{
    private const string VeinPrefix = "NsTut.FaultLines_Vein_";
    private const string VeinTexture = "Mods/NsTut.FaultLines/Veins";
    private sealed record Vein(string Name, string Drop)
    {
        public string Id => VeinPrefix + Drop;
    }

    // Atlas rows follow Mineral. Each row has a signature, secondary and rare stone.
    private static readonly Vein[] Veins =
    {
        new("Pyrite", "559"), new("Hematite", "573"), new("Tigerseye", "562"),
        new("Opal", "564"), new("Fluorapatite", "545"), new("Ghost Crystal", "561"),
        new("Obsidian", "575"), new("Basalt", "570"), new("Fire Opal", "565"),
        new("Petrified Slime", "557"), new("Fairy Stone", "577"), new("Star Shards", "578")
    };

    private void LoadVeins(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(VeinTexture))
            e.LoadFromModFile<Texture2D>("assets/veins.png", AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, ObjectData>().Data;
                for (int i = 0; i < Veins.Length; i++)
                {
                    Vein vein = Veins[i];
                    data[vein.Id] = new ObjectData
                    {
                        Name = "Stone", Category = -999, Type = "Basic",
                        DisplayName = vein.Name + " Node", Description = "",
                        Texture = VeinTexture, SpriteIndex = i, Price = 0,
                        CanBeGivenAsGift = false, ExcludeFromRandomSale = true,
                        ExcludeFromShippingCollection = true
                    };
                }
            });
    }

    private static StardewValley.Object MakeVein(Mineral route, int ordinal, Random rng)
    {
        int variant = ordinal < 2 ? ordinal : rng.Next(5) switch
        {
            0 => 2,
            1 or 2 => 1,
            _ => 0
        };
        return new StardewValley.Object(Veins[(int)route * 3 + variant].Id, 1)
            { MinutesUntilReady = variant == 2 ? 7 : 5, Flipped = rng.Next(2) == 0 };
    }

    // Loose veins share the chamber turn, but never count as deposit sockets.
    private static bool IsVein(GameLocation cave, Vector2 tile) =>
        cave.objects.TryGetValue(tile, out var rock) && rock.modData.ContainsKey(Loose)
        && rock.ItemId.StartsWith(VeinPrefix, StringComparison.Ordinal);

    private static bool NeedsMiningTurn(GameLocation cave, Vector2 tile) =>
        IsNode(cave, tile, out _) || (InFaults(cave) && IsVein(cave, tile));

    private static bool HarvestVein(GameLocation cave, Vector2 tile, string stoneId, Farmer? who)
    {
        if (!stoneId.StartsWith(VeinPrefix, StringComparison.Ordinal)
            || !cave.objects.TryGetValue(tile, out var rock) || rock.ItemId != stoneId
            || !rock.modData.ContainsKey(Loose)) return false;
        var vein = Array.Find(Veins, v => v.Id == stoneId);
        if (vein == null) return false;
        int x = (int)tile.X, y = (int)tile.Y;
        int count = who != null && who.stats.Get(StatKeys.Mastery(Farmer.miningSkill)) > 0 ? 2 : 1;
        if (who != null && who.professions.Contains(Farmer.geologist)
            && Utility.CreateDaySaveRandom(x * 4000, y).Next(2) == 0) count *= 2;
        Game1.createMultipleObjectDebris("(O)" + vein.Drop, x, y, count, who?.UniqueMultiplayerID ?? 0, cave);
        who?.gainExperience(Farmer.miningSkill, 20);
        return true;
    }
}
