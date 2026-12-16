using System.Collections.Concurrent;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Ecs.systems.Crafting;
using GlimmerWorks.Engine.Input;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Tools;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>BackpackSystem</para>
/// <para>向统一工具窗口注册背包和手工合成两个页面，并按 E 打开/关闭背包。</para>
/// </summary>
[UsedImplicitly]
public class BackpackSystem : GameSystem
{
    private readonly ConcurrentQueue<RecipeResource> _pendingCrafts = [];

    public override int Order => 960;

    public override void OnAttach(GlimmerWorks.Engine.World.WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[Backpack] tool window was not initialized.");
            return;
        }

        var backpackPage = new BackpackPage(
            GameWorld,
            AppContext,
            AppContext.Localizer["backpack"].Value,
            AppContext.Localizer["backpack_hint"].Value);
        toolWindow.RegisterPage(backpackPage);

        var craftingSource = new HandCraftingPageSource(GameWorld, recipe =>
        {
            if (!recipe.IsDelayed)
            {
                _pendingCrafts.Enqueue(recipe);
            }
        });
        toolWindow.RegisterPage(new CraftingPage(
            AppContext,
            "hand_crafting",
            AppContext.Localizer["crafting.hand"].Value,
            10,
            [RecipeGroups.Hand],
            craftingSource));
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        while (_pendingCrafts.TryDequeue(out var recipe))
        {
            if (recipe.IsDelayed || !GameWorld.Crafting.TryCraftInstant(recipe))
            {
                continue;
            }

            LogCat.Info($"[Crafting] hand complete recipe={recipe.ResourceId}");
        }
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.KeyDown ||
            sdlEvent.Key.Repeat ||
            !AppContext.InputMapping.Matches(InputAction.Backpack, sdlEvent.Key.Scancode))
        {
            return false;
        }

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            return false;
        }

        toolWindow.Toggle("backpack");
        return true;
    }
}
