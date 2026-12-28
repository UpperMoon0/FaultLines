using System.Text.Json;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace FaultLines;

public interface IValleySkills
{
    void RegisterSkill(string json, string provider);
}

public sealed class ModEntry : Mod
{
    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            var api = helper.ModRegistry.GetApi<IValleySkills>("NsTut.ValleySkills")
                ?? throw new InvalidOperationException("Valley Skills API unavailable.");
            using var skills = JsonDocument.Parse(File.ReadAllText(Path.Combine(helper.DirectoryPath, "skills.json")));
            foreach (var skill in skills.RootElement.EnumerateArray())
                api.RegisterSkill(skill.GetRawText(), ModManifest.Name);

            helper.Events.Content.AssetRequested += RemoveTransmutation;
            helper.GameContent.InvalidateCache("Data/CraftingRecipes");
        };
    }

    private static void RemoveTransmutation(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
            return;

        e.Edit(asset =>
        {
            var recipes = asset.AsDictionary<string, string>().Data;
            recipes.Remove("Transmute (Fe)");
            recipes.Remove("Transmute (Au)");
        }, AssetEditPriority.Late);
    }
}
