using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Vfs;
using AppContext = GlimmerWorks.Engine.AppContext;

namespace GlimmerWorks.Game.Save;

/// <summary>
/// <para>Reads and writes folder-based save slots.</para>
/// <para>读写基于文件夹的存档槽位。</para>
/// </summary>
public static class SaveGameService
{
    private static readonly VirtualPath SaveRoot = new("runtime", "saves");

    public static bool HasSave(AppContext appContext)
    {
        return ListSlots(appContext).Count > 0;
    }

    public static bool Save(AppContext appContext, SaveManifest manifest, PlayerSaveData player,
        DimensionSaveData dimension)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(manifest.SlotId))
            {
                manifest.SlotId = Guid.NewGuid().ToString("N");
            }

            var slotDirectory = GetSlotDirectory(manifest.SlotId);
            var playerDirectory = slotDirectory.Combine("player");
            appContext.VirtualFileSystem.Mkdir(slotDirectory);
            appContext.VirtualFileSystem.Mkdir(playerDirectory);

            var existing = ReadManifest(appContext, manifest.SlotId);
            var now = DateTime.UtcNow.Ticks;
            manifest.CreatedAtUtcTicks = existing is { CreatedAtUtcTicks: > 0 }
                ? existing.CreatedAtUtcTicks
                : manifest.CreatedAtUtcTicks > 0
                    ? manifest.CreatedAtUtcTicks
                    : now;
            manifest.UpdatedAtUtcTicks = now;

            var dimensions = existing?.Dimensions ?? manifest.Dimensions ?? [];
            manifest.Dimensions = dimensions;
            var dimensionInfo = dimensions.FirstOrDefault(info =>
                info.PackId == dimension.PackId && info.ResourceId == dimension.ResourceId);
            if (dimensionInfo == null)
            {
                dimensionInfo = new SavedDimensionInfo
                {
                    PackId = dimension.PackId,
                    ResourceId = dimension.ResourceId
                };
                dimensions.Add(dimensionInfo);
            }

            dimensionInfo.UpdatedAtUtcTicks = now;
            manifest.ActiveDimensionPackId = dimension.PackId;
            manifest.ActiveDimensionResourceId = dimension.ResourceId;

            WriteDimensionChunks(appContext, manifest.SlotId, dimension);
            appContext.VirtualFileSystem.WriteMemoryPack(playerDirectory.Combine("local_player.bin"), player);
            appContext.VirtualFileSystem.WriteMemoryPack(slotDirectory.Combine("manifest.bin"), manifest);

            LogCat.Info(
                $"[Save] saved slot={manifest.SlotId} dimension={dimension.PackId}:{dimension.ResourceId}");
            return true;
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Save] failed to save world: {exception}");
            return false;
        }
    }

    public static SaveLoadResult? Load(AppContext appContext, string slotId)
    {
        try
        {
            var manifest = ReadManifest(appContext, slotId);
            if (manifest == null)
            {
                return null;
            }

            manifest.SlotId = slotId;
            var player = appContext.VirtualFileSystem.ReadMemoryPack<PlayerSaveData>(
                GetSlotDirectory(slotId).Combine("player", "local_player.bin"));
            if (player == null)
            {
                LogCat.Error($"[Save] player file is missing for slot={slotId}");
                return null;
            }

            var dimensionInfo = manifest.Dimensions.FirstOrDefault(info =>
                                    info.PackId == manifest.ActiveDimensionPackId &&
                                    info.ResourceId == manifest.ActiveDimensionResourceId)
                                ?? manifest.Dimensions.FirstOrDefault();
            DimensionSaveData? dimension = null;
            if (dimensionInfo != null)
            {
                dimension = ReadDimensionChunks(appContext, slotId, dimensionInfo);
            }

            LogCat.Info(
                $"[Save] loaded slot={slotId} world='{manifest.WorldName}' activeDimension=" +
                $"{manifest.ActiveDimensionPackId}:{manifest.ActiveDimensionResourceId}");
            return new SaveLoadResult(slotId, manifest, player, dimension);
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Save] failed to load slot={slotId}: {exception}");
            return null;
        }
    }

    public static IReadOnlyList<SaveSlotInfo> ListSlots(AppContext appContext)
    {
        var result = new List<SaveSlotInfo>();
        var entries = appContext.VirtualFileSystem.List(SaveRoot);
        if (entries == null)
        {
            return result;
        }

        foreach (var entry in entries)
        {
            if (!entry.IsDirectory || entry.Name == null || string.IsNullOrWhiteSpace(entry.Name))
            {
                continue;
            }

            var manifest = ReadManifest(appContext, entry.Name);
            if (manifest == null)
            {
                continue;
            }

            manifest.SlotId = entry.Name;
            result.Add(new SaveSlotInfo(entry.Name, manifest));
        }

        result.Sort(static (left, right) =>
            right.Manifest.UpdatedAtUtcTicks.CompareTo(left.Manifest.UpdatedAtUtcTicks));
        return result;
    }

    /// <summary>
    /// <para>Delete one save slot directory.</para>
    /// <para>删除一个存档槽位目录。</para>
    /// </summary>
    public static bool Delete(AppContext appContext, string slotId)
    {
        if (string.IsNullOrWhiteSpace(slotId))
        {
            return false;
        }

        try
        {
            var deleted = appContext.VirtualFileSystem.Delete(GetSlotDirectory(slotId));
            if (deleted)
            {
                LogCat.Info($"[Save] deleted slot={slotId}");
            }

            return deleted;
        }
        catch (Exception exception)
        {
            LogCat.Error($"[Save] failed to delete slot={slotId}: {exception}");
            return false;
        }
    }

    private static void WriteDimensionChunks(AppContext appContext, string slotId, DimensionSaveData dimension)
    {
        var dimensionDirectory = GetDimensionDirectory(slotId, dimension.PackId, dimension.ResourceId);
        var chunksDirectory = dimensionDirectory.Combine("chunks");
        appContext.VirtualFileSystem.Delete(chunksDirectory);
        appContext.VirtualFileSystem.Mkdir(chunksDirectory);

        var chunks = new Dictionary<(int X, int Y), ChunkSaveData>();
        ChunkSaveData GetChunk(int x, int y)
        {
            var key = (x, y);
            if (!chunks.TryGetValue(key, out var chunk))
            {
                chunk = new ChunkSaveData { ChunkX = x, ChunkY = y };
                chunks[key] = chunk;
            }

            return chunk;
        }

        foreach (var edit in dimension.TileEdits)
        {
            GetChunk(edit.ChunkX, edit.ChunkY).TileEdits.Add(edit);
        }

        foreach (var progress in dimension.MiningProgress)
        {
            GetChunk(progress.ChunkX, progress.ChunkY).MiningProgress.Add(progress);
        }

        foreach (var drop in dimension.DroppedItems)
        {
            var chunk = new TileVector(
                (int)MathF.Floor(drop.X / EngineConstant.TilePixelSize),
                (int)MathF.Floor(drop.Y / EngineConstant.TilePixelSize)).ToChunkVertex();
            GetChunk(chunk.X, chunk.Y).DroppedItems.Add(drop);
        }

        foreach (var container in dimension.Containers)
        {
            var chunk = new TileVector(container.X, container.Y).ToChunkVertex();
            GetChunk(chunk.X, chunk.Y).Containers.Add(container);
        }

        if (dimension.CircuitStates is { } circuitStates)
        {
            foreach (var state in circuitStates)
            {
                var chunk = new TileVector(state.X, state.Y).ToChunkVertex();
                GetChunk(chunk.X, chunk.Y).CircuitStates.Add(state);
            }
        }

        foreach (var ((x, y), chunk) in chunks)
        {
            appContext.VirtualFileSystem.WriteMemoryPack(
                chunksDirectory.Combine($"{x}_{y}.bin"), chunk);
        }

        appContext.VirtualFileSystem.WriteMemoryPack(
            dimensionDirectory.Combine("lighting.bin"),
            new DimensionLightingSaveData { TimeOfDay = dimension.TimeOfDay });

        LogCat.Info(
            $"[Save] wrote dimension={dimension.PackId}:{dimension.ResourceId} chunks={chunks.Count} " +
            $"containers={dimension.Containers.Count}");
    }

    private static DimensionSaveData ReadDimensionChunks(AppContext appContext, string slotId,
        SavedDimensionInfo dimensionInfo)
    {
        var dimension = new DimensionSaveData
        {
            PackId = dimensionInfo.PackId,
            ResourceId = dimensionInfo.ResourceId
        };
        var dimensionDirectory = GetDimensionDirectory(slotId, dimensionInfo.PackId,
            dimensionInfo.ResourceId);
        var lighting = appContext.VirtualFileSystem.ReadMemoryPack<DimensionLightingSaveData>(
            dimensionDirectory.Combine("lighting.bin"));
        if (lighting != null)
        {
            dimension.TimeOfDay = lighting.TimeOfDay;
        }

        var chunksDirectory = dimensionDirectory.Combine("chunks");
        var entries = appContext.VirtualFileSystem.List(chunksDirectory);
        if (entries == null)
        {
            return dimension;
        }

        foreach (var entry in entries)
        {
            if (entry.IsDirectory || entry.Path == null ||
                !string.Equals(Path.GetExtension(entry.Name), ".bin", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var chunk = appContext.VirtualFileSystem.ReadMemoryPack<ChunkSaveData>(entry.Path);
            if (chunk == null)
            {
                continue;
            }

            dimension.TileEdits.AddRange(chunk.TileEdits);
            dimension.MiningProgress.AddRange(chunk.MiningProgress);
            dimension.DroppedItems.AddRange(chunk.DroppedItems);
            dimension.Containers.AddRange(chunk.Containers);
            if (chunk.CircuitStates is { Count: > 0 })
            {
                dimension.CircuitStates.AddRange(chunk.CircuitStates);
            }
        }

        LogCat.Info(
            $"[Save] read dimension={dimensionInfo.PackId}:{dimensionInfo.ResourceId} " +
            $"edits={dimension.TileEdits.Count} containers={dimension.Containers.Count}");
        return dimension;
    }

    private static SaveManifest? ReadManifest(AppContext appContext, string slotId)
    {
        try
        {
            var manifest = appContext.VirtualFileSystem.ReadMemoryPack<SaveManifest>(
                GetSlotDirectory(slotId).Combine("manifest.bin"));
            return manifest is { Version: 1 } ? manifest : null;
        }
        catch (Exception exception)
        {
            LogCat.Warn($"[Save] failed to read manifest slot={slotId}: {exception.Message}");
            return null;
        }
    }

    private static VirtualPath GetSlotDirectory(string slotId)
    {
        return SaveRoot.Combine(slotId);
    }

    private static VirtualPath GetDimensionDirectory(string slotId, string packId, string resourceId)
    {
        return GetSlotDirectory(slotId).Combine("dimensions", MakePathSegment(packId),
            MakePathSegment(resourceId));
    }

    private static string MakePathSegment(string value)
    {
        var result = value.Replace('/', '_').Replace('\\', '_').Replace(':', '_');
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            result = result.Replace(invalid, '_');
        }

        return string.IsNullOrWhiteSpace(result) ? "_" : result;
    }
}
