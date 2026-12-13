using System.Collections.Concurrent;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Owns crafting-station queues, delayed jobs and automatic recipe selection. The UI
/// pages only read snapshots; all crafting state changes happen here on the tick thread.
/// </para>
/// <para>
/// 负责加工站的合成队列、延迟任务与自动配方选择。界面页面只读取快照，所有合成状态
/// 变化都在 Tick 线程中发生。
/// </para>
/// </summary>
public sealed class StationCraftingScheduler(GameWorldContext world)
{
    private readonly ConcurrentQueue<CraftRequest> _craftRequests = new();
    private readonly ConcurrentQueue<RecipeResource> _handCraftRequests = new();
    private readonly object _stateSync = new();
    private readonly Dictionary<TileVector, StationJobQueue> _stationJobs = [];

    private long _currentTick;

    /// <summary>
    /// <para>The latest tick processed by the scheduler.</para>
    /// <para>调度器最近处理的 Tick。</para>
    /// </summary>
    public long CurrentTick => Volatile.Read(ref _currentTick);

    /// <summary>
    /// <para>Process queued craft requests and advance every station queue.</para>
    /// <para>处理制作请求，并推进所有加工站队列。</para>
    /// </summary>
    public void Tick(long globalTick)
    {
        Volatile.Write(ref _currentTick, globalTick);

        while (_handCraftRequests.TryDequeue(out var handRecipe))
        {
            if (handRecipe.IsDelayed || !world.Crafting.TryCraftInstant(handRecipe))
            {
                continue;
            }

            LogCat.Info($"[Crafting] hand complete recipe={handRecipe.ResourceId}");
        }

        while (_craftRequests.TryDequeue(out var request))
        {
            ProcessCraftRequest(request, globalTick);
        }

        ProcessStationQueues(globalTick);
    }

    /// <summary>
    /// <para>Queue a hand-crafting recipe, which consumes the player inventory on the next tick.</para>
    /// <para>加入一个手工制作配方，在下一个 Tick 从玩家物品栏消耗材料并产出。</para>
    /// </summary>
    public void RequestHandCraft(RecipeResource recipe)
    {
        _handCraftRequests.Enqueue(recipe);
    }

    /// <summary>
    /// <para>Queue a craft request. Instant recipes complete on the next tick.</para>
    /// <para>加入一个制作请求。瞬发配方会在下一个 Tick 完成。</para>
    /// </summary>
    public void RequestCraft(TileVector tile, RecipeResource recipe, StationResource station,
        StationStorage? storage)
    {
        _craftRequests.Enqueue(new CraftRequest(tile, recipe, station, storage));
    }

    /// <summary>
    /// <para>Keep the queue bound to the currently opened station and storage.</para>
    /// <para>让队列与当前打开的加工站和存储保持一致。</para>
    /// </summary>
    public void Synchronize(TileVector tile, StationResource station, StationStorage? storage)
    {
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(tile, out var existing) &&
                (!ReferenceEquals(existing.Station, station) ||
                 !ReferenceEquals(existing.Storage, storage)))
            {
                _stationJobs.Remove(tile);
            }

            if (station.AutoStartsAutomatically && !_stationJobs.ContainsKey(tile))
            {
                _stationJobs[tile] = new StationJobQueue(station, storage);
            }
        }
    }

    /// <summary>
    /// <para>Read a consistent snapshot of one station queue.</para>
    /// <para>读取某个加工站队列的一致快照。</para>
    /// </summary>
    public StationCraftingSnapshot GetSnapshot(TileVector tile)
    {
        lock (_stateSync)
        {
            return _stationJobs.TryGetValue(tile, out var queue)
                ? new StationCraftingSnapshot(queue.Active, queue.Pending.Count, queue.OutputBlocked)
                : default;
        }
    }

    /// <summary>
    /// <para>Get the active recipe, or the next pending recipe when the station is idle.</para>
    /// <para>获取正在制作的配方；空闲时返回队列中的下一个配方。</para>
    /// </summary>
    public RecipeResource? GetCurrentOrPendingRecipe(TileVector tile)
    {
        lock (_stateSync)
        {
            if (!_stationJobs.TryGetValue(tile, out var queue))
            {
                return null;
            }

            return queue.Active?.Recipe ??
                   (queue.Pending.Count > 0 ? queue.Pending.Peek() : null);
        }
    }

    private void ProcessCraftRequest(CraftRequest request, long globalTick)
    {
        var recipe = request.Recipe;
        var storage = request.Storage;
        var station = request.Station;

        if (!recipe.IsDelayed)
        {
            if (storage != null)
            {
                storage.TryCraftInstant(recipe, station);
            }
            else
            {
                world.Crafting.TryCraftInstant(recipe);
            }

            return;
        }

        lock (_stateSync)
        {
            if (!_stationJobs.TryGetValue(request.Tile, out var queue) ||
                !ReferenceEquals(queue.Station, station) ||
                !ReferenceEquals(queue.Storage, storage))
            {
                queue = new StationJobQueue(station, storage);
                _stationJobs[request.Tile] = queue;
            }

            if (queue.TotalCount >= station.EffectiveQueueSize)
            {
                return;
            }
        }

        if (storage != null)
        {
            if (!storage.CanFitRecipeOutputs(recipe) ||
                !storage.TryConsumeOperationInputs(recipe, station))
            {
                RemoveEmptyQueue(request.Tile);
                return;
            }
        }
        else if (!world.Inventory.TryConsumeRecipeInputs((GameAppContext)world.AppContext, recipe))
        {
            RemoveEmptyQueue(request.Tile);
            return;
        }

        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(request.Tile, out var queue))
            {
                queue.Pending.Enqueue(recipe);
            }
        }

        LogCat.Info($"[Crafting] queue recipe={recipe.ResourceId} station={station.ResourceId}");
    }

    private void ProcessStationQueues(long globalTick)
    {
        List<TileVector>? removable = null;
        lock (_stateSync)
        {
            foreach (var (tile, queue) in _stationJobs)
            {
                // Deliver a finished job first. A full output area blocks the queue
                // until the player makes room, so no later job may start.
                // 先交付已完成的任务。输出区已满时队列会保持阻塞，后续任务不会开始。
                while (true)
                {
                    if (queue.Active != null && queue.Active.IsComplete(globalTick))
                    {
                        if (!TryDeliverActiveJob(queue))
                        {
                            queue.OutputBlocked = true;
                            break;
                        }

                        queue.Active = null;
                    }

                    if (queue.Active != null)
                    {
                        break;
                    }

                    if (queue.Pending.Count > 0)
                    {
                        var nextRecipe = queue.Pending.Peek();
                        if (queue.Storage != null && !queue.Storage.CanFitRecipeOutputs(nextRecipe))
                        {
                            queue.OutputBlocked = true;
                            break;
                        }

                        queue.Pending.Dequeue();
                        queue.Active = new CraftingJob(nextRecipe, globalTick,
                            queue.Storage ?? (IItemStore)world.Inventory);
                        queue.OutputBlocked = false;
                        LogCat.Info($"[Crafting] start recipe={nextRecipe.ResourceId}");
                        continue;
                    }

                    if (!queue.Station.AutoStartsAutomatically)
                    {
                        break;
                    }

                    var autoResult = TryStartAutomaticJob(queue, globalTick);
                    if (autoResult == AutoStartResult.Delayed)
                    {
                        continue;
                    }

                    if (autoResult == AutoStartResult.Blocked)
                    {
                        queue.OutputBlocked = true;
                    }

                    break;
                }

                if (queue.Active == null && queue.Pending.Count == 0 &&
                    !queue.Station.AutoStartsAutomatically)
                {
                    removable ??= [];
                    removable.Add(tile);
                }
            }

            if (removable != null)
            {
                foreach (var tile in removable)
                {
                    _stationJobs.Remove(tile);
                }
            }
        }
    }

    private AutoStartResult TryStartAutomaticJob(StationJobQueue queue, long globalTick)
    {
        var store = queue.Storage ?? (IItemStore)world.Inventory;
        var recipe = world.Crafting.FindBestRecipe(store, queue.Station.RecipeGroup);
        if (recipe == null)
        {
            queue.OutputBlocked = false;
            return AutoStartResult.None;
        }

        if (queue.Storage != null && !queue.Storage.CanFitRecipeOutputs(recipe))
        {
            return AutoStartResult.Blocked;
        }

        if (!recipe.IsDelayed)
        {
            var crafted = queue.Storage != null
                ? queue.Storage.TryCraftInstant(recipe, queue.Station)
                : world.Crafting.TryCraftInstant(recipe);
            if (!crafted)
            {
                return AutoStartResult.None;
            }

            LogCat.Info($"[Crafting] auto complete recipe={recipe.ResourceId}");
            return AutoStartResult.Instant;
        }

        if (queue.Storage != null)
        {
            if (!queue.Storage.TryConsumeOperationInputs(recipe, queue.Station))
            {
                return AutoStartResult.None;
            }
        }
        else if (!world.Inventory.TryConsumeRecipeInputs((GameAppContext)world.AppContext, recipe))
        {
            return AutoStartResult.None;
        }

        queue.Active = new CraftingJob(recipe, globalTick, store);
        queue.OutputBlocked = false;
        LogCat.Info($"[Crafting] auto start recipe={recipe.ResourceId}");
        return AutoStartResult.Delayed;
    }

    private bool TryDeliverActiveJob(StationJobQueue queue)
    {
        var job = queue.Active;
        if (job == null)
        {
            return true;
        }

        if (queue.Storage != null)
        {
            if (!queue.Storage.TryAddRecipeOutputs(job.Recipe))
            {
                return false;
            }
        }
        else
        {
            world.Crafting.GiveOutputs(job.Recipe);
        }

        LogCat.Info($"[Crafting] complete recipe={job.Recipe.ResourceId}");
        return true;
    }

    private void RemoveEmptyQueue(TileVector tile)
    {
        lock (_stateSync)
        {
            if (_stationJobs.TryGetValue(tile, out var queue) &&
                queue.Active == null && queue.Pending.Count == 0 &&
                !queue.Station.AutoStartsAutomatically)
            {
                _stationJobs.Remove(tile);
            }
        }
    }

    private enum AutoStartResult
    {
        None,
        Delayed,
        Instant,
        Blocked
    }

    private readonly record struct CraftRequest(TileVector Tile, RecipeResource Recipe,
        StationResource Station, StationStorage? Storage);

    private sealed class StationJobQueue(StationResource station, StationStorage? storage)
    {
        public StationResource Station { get; } = station;

        public StationStorage? Storage { get; } = storage;

        public Queue<RecipeResource> Pending { get; } = new();

        public CraftingJob? Active { get; set; }

        public bool OutputBlocked { get; set; }

        public int TotalCount => Pending.Count + (Active != null ? 1 : 0);
    }
}

/// <summary>
/// <para>A consistent snapshot of one station queue.</para>
/// <para>某个加工站队列的一致快照。</para>
/// </summary>
public readonly record struct StationCraftingSnapshot(CraftingJob? ActiveJob, int PendingCount,
    bool OutputBlocked)
{
    /// <summary>
    /// <para>Active and pending job count.</para>
    /// <para>正在执行与排队的任务总数。</para>
    /// </summary>
    public int QueuedCount => PendingCount + (ActiveJob != null ? 1 : 0);
}
