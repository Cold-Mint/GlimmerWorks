using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Ecs.systems.Crafting;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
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

        var target = ScreenCoordinateConverter.ScreenToTile(sdlEvent.Button.X,
            sdlEvent.Button.Y, snapshot.CameraCurrent, snapshot.CameraZoom);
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
        var existingStorage = station.UsesPlayerInventory
            ? null
            : GameWorld.Containers.Get(tile);
        var storage = station.UsesPlayerInventory
            ? null
            : existingStorage ?? GameWorld.Containers.GetOrCreate(tile, station);
        if (storage != null)
        {
            if (existingStorage == null)
            {
                PopulateWorldContainerLoot(tile, storage);
            }

            ItemDurabilityService.UpdateContainer(GameWorld, storage, GameWorld.GlobalTick);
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

    /// <summary>
    /// <para>
    /// Fill a newly created world container with its configured loot table. Player-crafted
    /// containers have no container loot and start empty.
    /// </para>
    /// <para>
    /// 使用配置的战利品表填充新生成的世界容器。玩家制作的容器没有容器战利品，初始为空。
    /// </para>
    /// </summary>
    private void PopulateWorldContainerLoot(TileVector tile, StationStorage storage)
    {
        foreach (var layer in StationLayerOrder)
        {
            var tileResource = World.GetTileStatus(tile, layer)?.TileResource;
            if (tileResource == null)
            {
                continue;
            }

            var drops = LootTableService.Roll(AppContext, tileResource.ContainerLoot);
            foreach (var drop in drops)
            {
                if (storage.TryAddItem(drop))
                {
                    continue;
                }

                var position = new System.Numerics.Vector2(
                    (tile.X + 0.5F) * EngineConstant.TilePixelSize,
                    (tile.Y + 0.5F) * EngineConstant.TilePixelSize);
                ItemDropFactory.Spawn(GameWorld, position, drop);
            }

            return;
        }
    }

    private bool TryGetStation(TileVector tile, out StationResource station)
    {
        foreach (var layer in StationLayerOrder)
        {
            var status = World.GetTileStatus(tile, layer);
            var stationRef = status?.TileResource?.Station;
            if (stationRef == null)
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
}