using System.Text.Json.Nodes;
using HarmonyLib;
using StardewValley;
using StardewModdingAPI.Events;
using Microsoft.Xna.Framework;
using Placed = StardewValley.Object;
using StardewModdingAPI;

namespace FaultLines;

public interface IValleySkills
{
    void RegisterSkill(string json, string provider);
    int GetLevel(string id);
    string? GetChoice(string id, int level);
}

public sealed class ModEntry : Mod
{
    public override void Entry(IModHelper helper)
    {
        helper.Events.Content.AssetRequested += (_, e) =>
        {
            if (!e.NameWithoutLocale.IsEquivalentTo("Data/AudioChanges")) return;
            e.Edit(asset =>
            {
                const string cue = UpperFaults.MusicCue;
                asset.AsDictionary<string, StardewValley.GameData.AudioCueData>().Data[cue] = new()
                {
                    Id = cue, Category = "Music", Looped = true, StreamedVorbis = true,
                    FilePaths = new() { Path.Combine(helper.DirectoryPath, "assets", "music", "subterranean-loop.ogg") }
                };
            });
        };
        helper.Events.GameLoop.GameLaunched += (_, _) =>
        {
            var api = helper.ModRegistry.GetApi<IValleySkills>("NsTut.ValleySkills")
                ?? throw new InvalidOperationException("Valley Skills API unavailable.");
            Stations.Load(helper.DirectoryPath,api);
            var skills = JsonNode.Parse(File.ReadAllText(Path.Combine(helper.DirectoryPath, "skills.json")))!.AsArray();
            foreach (var skill in skills)
            {
                if(skill!["Id"]!.GetValue<string>()=="Mining") foreach(var station in Stations.All) station.AddUnlocks(skill.AsObject());
                api.RegisterSkill(skill.ToJsonString(), ModManifest.Name);
            }
            var harmony=new Harmony(ModManifest.UniqueID);
            JewelryCategories.Register(harmony);
            GemSettings.Register(harmony);
            PolishingWheel.Register(harmony);
            harmony.Patch(AccessTools.Method(typeof(Placed),nameof(Placed.PlaceInMachine)),
                postfix:new HarmonyMethod(typeof(Workshops),nameof(Workshops.FinishLoad)));
            new UpperFaults(helper,api).Register(harmony);
            BenchAccess.Register(helper,ModManifest.UniqueID);
            harmony.Patch(AccessTools.Method(typeof(Placed),nameof(Placed.performObjectDropInAction)),
                prefix:new HarmonyMethod(typeof(Stations),nameof(Stations.AllowDropIn)));
            harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.AttemptAutoLoad),new[]{typeof(Farmer)}),
                prefix:new HarmonyMethod(typeof(BenchAccess),nameof(BenchAccess.AutoLoad)));
            harmony.Patch(AccessTools.Method(typeof(Placed), nameof(Placed.GetMachineData)),
                postfix:new HarmonyMethod(typeof(Stations), nameof(Stations.MachineDataForInstance)));
            harmony.Patch(AccessTools.Method(typeof(StardewValley.Menus.CraftingPage),"GetRecipesToDisplay"),
                postfix:new HarmonyMethod(typeof(RingDesigns),nameof(RingDesigns.HideBenchRecipes)));
            harmony.Patch(AccessTools.Method(typeof(Placed),nameof(Placed.minutesElapsed)),
                prefix:new HarmonyMethod(typeof(BenchAccess),nameof(BenchAccess.CanAdvance)),
                postfix:new HarmonyMethod(typeof(RingDesigns),nameof(RingDesigns.Advance)));
            harmony.Patch(AccessTools.Method(typeof(Placed),"CheckForActionOnMachine"),
                prefix:new HarmonyMethod(typeof(BenchAccess),nameof(BenchAccess.MachineAction)));
            harmony.Patch(AccessTools.Method(typeof(Placed),nameof(Placed.performToolAction)),
                prefix:new HarmonyMethod(typeof(RingDesigns),nameof(RingDesigns.CanRemove)));
            harmony.Patch(AccessTools.Method(typeof(Placed),nameof(Placed.draw),new[]{typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch),typeof(int),typeof(int),typeof(float)}),
                postfix:new HarmonyMethod(typeof(RingDesigns),nameof(RingDesigns.DrawReady)));
            helper.Events.GameLoop.DayStarted += (_,_) => Production.LearnRecipes(Game1.player);
            helper.Events.GameLoop.OneSecondUpdateTicked += (_,_) =>
            {
                if(Context.IsWorldReady)
                    Production.LearnRecipes(Game1.player);
            };
            helper.Events.Input.ButtonPressed += OnAction;
            helper.Events.Display.RenderingStep += OnHover;
            helper.Events.Content.AssetRequested += Production.Edit;
            foreach (var asset in Production.Assets) helper.GameContent.InvalidateCache(asset);
            helper.Events.GameLoop.SaveLoaded += (_, _) => Production.LearnRecipes(StardewValley.Game1.player);
        };
    }

    private void OnAction(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !e.Button.IsActionButton() || Helper.Input.IsSuppressed(e.Button)
            || !Game1.currentLocation.objects.TryGetValue(e.Cursor.GrabTile,out var obj)
            || !BenchAccess.Managed(obj)) return;
        if(RingDesigns.Pending(obj) || obj.readyForHarvest.Value)
        {
            if(!RingDesigns.InReach(obj)) return;
            Helper.Input.Suppress(e.Button);
            if(obj.MinutesUntilReady>0) Game1.showRedMessage($"Working - {Stations.Duration(obj.MinutesUntilReady)} remaining");
            else BenchAccess.Interact(obj);
            return;
        }
        if(Stations.CanApplyFairyDust(obj,Game1.player.ActiveObject)) return;
        if (PolishingWheel.IsWheel(obj) ? !Stations.Idle(obj) || !RingDesigns.InReach(obj) : !Stations.CanUse(obj))
        {
            if(obj.heldObject.Value!=null && Utility.tileWithinRadiusOfPlayer((int)obj.TileLocation.X,(int)obj.TileLocation.Y,1,Game1.player))
            {
                Helper.Input.Suppress(e.Button);
                Game1.showRedMessage($"Working - {Stations.Duration(obj.MinutesUntilReady)} remaining");
            }
            return;
        }
        Helper.Input.Suppress(e.Button);
        BenchAccess.Interact(obj);
    }

    private void OnHover(object? sender, RenderingStepEventArgs e)
    {
        if (e.Step != StardewValley.Mods.RenderSteps.World_Sorted || Game1.game1.takingMapScreenshot || !Context.IsPlayerFree) return;
        var tile=Helper.Input.GetCursorPosition().Tile;
        if(!Game1.currentLocation.objects.TryGetValue(tile,out var obj) || Stations.For(obj)==null
            || RingDesigns.Pending(obj) || Stations.Fixed(obj) is not { } recipe || obj.readyForHarvest.Value) return;
        var pos=Game1.GlobalToLocal(Game1.viewport,tile*64)+new Vector2(32,-62);
        bool known=Stations.Unlocked(recipe);
        var data=ItemRegistry.GetDataOrErrorItem(recipe.Mode=="Grind"?recipe.Primary:recipe.Icon);
        float depth=(tile.Y * 64 + 42) / 10000f + tile.X * .00001f;
        e.SpriteBatch.Draw(data.GetTexture(),pos,data.GetSourceRect(),known?Color.White:Color.Black,0,new Vector2(8),2.5f,
            Microsoft.Xna.Framework.Graphics.SpriteEffects.None,depth);
        if(known && recipe.Mode.Length>0)
        {
            var origin=Game1.smallFont.MeasureString(recipe.Mode)/2;
            var label=pos-new Vector2(0,32);
            e.SpriteBatch.DrawString(Game1.smallFont,recipe.Mode,label+new Vector2(2),Color.Black,0,origin,.8f,
                Microsoft.Xna.Framework.Graphics.SpriteEffects.None,depth+.000001f);
            e.SpriteBatch.DrawString(Game1.smallFont,recipe.Mode,label,Color.White,0,origin,.8f,
                Microsoft.Xna.Framework.Graphics.SpriteEffects.None,depth+.000002f);
        }
    }
}
