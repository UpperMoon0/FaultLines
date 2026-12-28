using System.Text.Json;
using StardewModdingAPI;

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

            helper.Events.Content.AssetRequested += Production.Edit;
            foreach (var asset in Production.Assets) helper.GameContent.InvalidateCache(asset);
            helper.Events.GameLoop.SaveLoaded += (_, _) => Production.LearnRecipes(StardewValley.Game1.player);
        };
    }
}
