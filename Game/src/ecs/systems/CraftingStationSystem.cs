using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Ecs.systems.Crafting;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.Ui.Tools;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>
/// Opens crafting stations and hosts their recipe, storage and scheduling components.
/// </para>
/// <para>
/// 打开加工站，并组合它的配方页、存储页与调度逻辑。
/// </para>
/// </summary>
[UsedImplicitly]
public class CraftingStationSystem : GameSystem
{
    private static readonly TileLayerTypes[] StationLayerOrder =
    [
        TileLayerTypes.Ground,
        TileLayerTypes.BackgroundDecoration,
        TileLayerTypes.BackGroud
    ];

    private StationCraftingScheduler? _scheduler;
    private CraftingPage? _recipePage;

    public override int Order => 190;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnAttach(WorldContext worldContext)
    {
        base.OnAttach(worldContext);
        if (_recipePage != null)
        {
            return;
        }

        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[CraftingStation] tool window was not initialized.");
            return;
        }

        _scheduler = new StationCraftingScheduler(GameWorld);
        var recipeSource = new StationCraftingPageSource(GameWorld, _scheduler);
        _recipePage = new CraftingPage(
            AppContext,
            "station.recipes",
            AppContext.Localizer["crafting.recipes"].Value,
            20,
            GetRecipeGroups,
            recipeSource);
        var storagePage = new StationStoragePage(GameWorld,
            AppContext.Localizer["crafting.storage"].Value);

        toolWindow.RegisterPage(_recipePage);
        toolWindow.RegisterPage(storagePage);
    }

    private static IReadOnlyList<string> GetRecipeGroups(ToolWindowContext? context)
    {
        if (context?.Station is not { IsCrafting: true } station ||
            string.IsNullOrWhiteSpace(station.RecipeGroup))
        {
            return [];
        }

        return station.IsAutoRecipeSelection
            ? [station.RecipeGroup]
            : [station.RecipeGroup, RecipeGroups.Hand];
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.MouseButtonDown ||
            sdlEvent.Button.Button != 3)
        {
            return false;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return false;
        }

        var target = GetTargetTile(sdlEvent.Button.X, sdlEvent.Button.Y,
            snapshot.CameraCurrent, snapshot.CameraZoom);
        if (!TryGetStation(target, out var station))
        {
            return false;
        }

        OpenStation(target, station);
        return true;
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        _scheduler?.Tick(globalTick);
    }

    public void Close()
    {
        GameWorld.ToolWindow?.Close();
    }

    private void OpenStation(TileVector tile, StationResource station)
    {
        var pageId = !string.IsNullOrWhiteSpace(station.RecipeGroup)
            ? "station.recipes"
            : "station.storage";
        var storage = station.UsesPlayerInventory
            ? null
            : GameWorld.Containers.GetOrCreate(tile, station);
        if (storage != null)
        {
            ItemDurabilityService.UpdateContainer(GameWorld, storage, GameWorld.CurrentTick);
        }

        var context = new ToolWindowContext
        {
            Station = station,
            StationTile = tile,
            Storage = storage
        };
        var toolWindow = GameWorld.ToolWindow;
        if (toolWindow == null)
        {
            LogCat.Error("[CraftingStation] tool window was not initialized.");
            return;
        }

        toolWindow.Open(pageId, context);
    }

    private bool TryGetStation(TileVector tile, out StationResource station)
    {
        foreach (var layer in StationLayerOrder)
        {
            var status = World.GetTileStatus(tile, layer);
            var stationRef = status?.TileResource?.Station;
            if (stationRef is not { IsValid: true })
            {
                continue;
            }

            var resource = AppContext.DataRepository.Get<StationResource>(stationRef);
            if (resource is { IsCrafting: true })
            {
                station = resource;
                return true;
            }
        }

        station = null!;
        return false;
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY,
        System.Numerics.Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom;
        var worldY = cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom;
        return new TileVector(
            FloorToInt(worldX / EngineConstant.TilePixelSize),
            FloorToInt(worldY / EngineConstant.TilePixelSize));
    }

    private static int FloorToInt(float value)
    {
        return (int)MathF.Floor(value);
    }
}