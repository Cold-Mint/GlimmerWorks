using System.Numerics;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Engine.World.Terrain;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Save;

/// <summary>
/// <para>Converts runtime world state into save files and back.</para>
/// <para>在运行时世界状态与存档文件模型之间转换。</para>
/// </summary>
public static class SaveGameMapper
{
    public static PlayerSaveData CapturePlayer(GameWorldContext world, Vector2 position)
    {
        var data = new PlayerSaveData
        {
            X = position.X,
            Y = position.Y,
            SelectedHotbarIndex = world.Inventory.SelectedIndex
        };

        foreach (var stack in world.Inventory.GetHotbarSnapshot())
        {
            data.Hotbar.Add(stack == null ? new SavedItemStack() : SaveStack(stack));
        }

        foreach (var stack in world.Inventory.GetBackpackSnapshot())
        {
            data.Backpack.Add(stack == null ? new SavedItemStack() : SaveStack(stack));
        }

        return data;
    }

    public static void RestorePlayer(GameAppContext appContext, GameWorldContext world, PlayerSaveData data)
    {
        world.Inventory.Clear();
        for (var index = 0; index < data.Hotbar.Count && index < PlayerInventory.HotbarSize; index++)
        {
            world.Inventory.SetHotbarSlot(index, LoadStack(data.Hotbar[index]));
        }

        for (var index = 0; index < data.Backpack.Count && index < PlayerInventory.BackpackSize; index++)
        {
            world.Inventory.SetBackpackSlot(index, LoadStack(data.Backpack[index]));
        }

        world.Inventory.SelectedIndex = data.SelectedHotbarIndex;
    }

    public static DimensionSaveData CaptureDimension(GameWorldContext world, DimensionResource dimension)
    {
        var data = new DimensionSaveData
        {
            PackId = dimension.PackId,
            ResourceId = dimension.ResourceId
        };

        foreach (var edit in world.DimensionRuntime.GetTileEditsSnapshot())
        {
            data.TileEdits.Add(new SavedTileEdit
            {
                ChunkX = edit.Chunk.X,
                ChunkY = edit.Chunk.Y,
                Layer = (int)edit.Layer,
                Index = edit.Index,
                Tile = SavedResourceRef.From(edit.Status.TileResourceRef),
                TerrainType = (int)edit.Status.TerrainType,
                IsLargeTilePart = edit.Status.IsLargeTilePart,
                LargeOriginX = edit.Status.LargeTileOrigin.X,
                LargeOriginY = edit.Status.LargeTileOrigin.Y
            });
        }

        foreach (var (chunk, layer, index, progress) in world.DimensionRuntime.GetMiningProgressEntries())
        {
            data.MiningProgress.Add(new SavedMiningProgress
            {
                ChunkX = chunk.X,
                ChunkY = chunk.Y,
                Layer = (int)layer,
                Index = index,
                Progress = progress
            });
        }

        var drops = new List<Entity>();
        world.EntityManager.Query<Transform2D, DroppedItemComponent>(drops);
        foreach (var entity in drops)
        {
            if (!world.EntityManager.TryGetComponent<Transform2D>(entity, out var transform) ||
                !world.EntityManager.TryGetComponent<DroppedItemComponent>(entity, out var drop) ||
                drop.Stack == null)
            {
                continue;
            }

            data.DroppedItems.Add(new SavedDrop
            {
                X = transform.Position.X,
                Y = transform.Position.Y,
                Stack = SaveStack(drop.Stack)
            });
        }

        foreach (var container in world.Containers.CaptureSnapshot())
        {
            var saved = new SavedContainer
            {
                X = container.Tile.X,
                Y = container.Tile.Y,
                Station = SavedResourceRef.From(CreateStationReference(container.Station))
            };
            for (var index = 0; index < container.Slots.Count; index++)
            {
                var stack = container.Slots[index];
                if (stack == null)
                {
                    continue;
                }

                saved.Slots.Add(new SavedContainerSlot
                {
                    Index = index,
                    Stack = SaveStack(stack)
                });
            }

            data.Containers.Add(saved);
        }

        return data;
    }

    public static void RestoreDimension(GameAppContext appContext, GameWorldContext world,
        DimensionSaveData data)
    {
        foreach (var edit in data.TileEdits)
        {
            var reference = edit.Tile.ToResourceRef();
            var tileResource = appContext.DataRepository.Get<TileResource>(reference);
            world.DimensionRuntime.RestoreTileEdit(
                new ChunkVertexVector(edit.ChunkX, edit.ChunkY),
                (TileLayerTypes)edit.Layer,
                edit.Index,
                new TileStatus
                {
                    TerrainType = (TerrainType)edit.TerrainType,
                    TileResourceRef = reference,
                    TileResource = tileResource,
                    CollisionMask = tileResource?.EffectiveCollisionMask ?? TileCollisionMask.None,
                    IsLargeTilePart = edit.IsLargeTilePart,
                    LargeTileOrigin = new TileVector(edit.LargeOriginX, edit.LargeOriginY)
                });
        }

        foreach (var progress in data.MiningProgress)
        {
            world.DimensionRuntime.RestoreMiningProgress(
                new ChunkVertexVector(progress.ChunkX, progress.ChunkY),
                (TileLayerTypes)progress.Layer,
                progress.Index,
                progress.Progress);
        }

        RestoreContainers(appContext, world, data);

        foreach (var drop in data.DroppedItems)
        {
            var stack = LoadStack(drop.Stack);
            if (stack == null)
            {
                continue;
            }

            ItemDropFactory.Spawn(world, new Vector2(drop.X, drop.Y), stack);
        }

        LogCat.Info(
            $"[Save] restored dimension={data.PackId}:{data.ResourceId} " +
            $"edits={data.TileEdits.Count} progress={data.MiningProgress.Count} " +
            $"drops={data.DroppedItems.Count} containers={data.Containers.Count}");
    }

    private static void RestoreContainers(GameAppContext appContext, GameWorldContext world,
        DimensionSaveData data)
    {
        var snapshots = new List<ContainerSnapshot>(data.Containers.Count);
        foreach (var saved in data.Containers)
        {
            var station = appContext.DataRepository.Get<StationResource>(saved.Station.ToResourceRef());
            if (station == null)
            {
                continue;
            }

            var slotCount = 0;
            foreach (var zone in station.GetEffectiveZones())
            {
                slotCount += System.Math.Max(0, zone.GetMaxSlots());
            }

            var slots = new ItemStack?[slotCount];
            foreach (var savedSlot in saved.Slots)
            {
                if (savedSlot.Index < 0 || savedSlot.Index >= slots.Length)
                {
                    continue;
                }

                slots[savedSlot.Index] = LoadStack(savedSlot.Stack);
            }

            snapshots.Add(new ContainerSnapshot
            {
                Tile = new TileVector(saved.X, saved.Y),
                Station = station,
                Slots = slots
            });
        }

        world.Containers.RestoreSnapshot(snapshots);
    }

    private static ResourceRef CreateStationReference(StationResource station)
    {
        return new ResourceRef
        {
            RequesterPackId = station.PackId,
            TargetPackId = station.PackId,
            ResourceType = "station",
            ResourceId = station.ResourceId
        };
    }

    private static SavedItemStack SaveStack(ItemStack stack)
    {
        var saved = new SavedItemStack
        {
            Item = SavedResourceRef.From(stack.Item),
            Count = stack.Count
        };
        foreach (var ability in stack.Abilities)
        {
            saved.Abilities.Add(SavedResourceRef.From(ability));
        }

        if (stack.CapturedCreature != null)
        {
            saved.CapturedCreature = new SavedCapturedCreature
            {
                Definition = SavedResourceRef.From(stack.CapturedCreature.Definition)
            };
            foreach (var part in stack.CapturedCreature.Parts)
            {
                saved.CapturedCreature.Parts.Add(new SavedCapturedPart
                {
                    SlotPath = part.SlotPath,
                    Part = SavedResourceRef.From(part.Part)
                });
            }
        }

        return saved;
    }

    private static ItemStack? LoadStack(SavedItemStack saved)
    {
        if (string.IsNullOrEmpty(saved.Item.ResourceId))
        {
            return null;
        }

        var stack = new ItemStack
        {
            Item = saved.Item.ToResourceRef(),
            Count = System.Math.Max(1, saved.Count)
        };
        foreach (var ability in saved.Abilities)
        {
            stack.Abilities.Add(ability.ToResourceRef());
        }

        if (saved.CapturedCreature != null)
        {
            var captured = new CapturedCreatureData
            {
                Definition = saved.CapturedCreature.Definition.ToResourceRef()
            };
            foreach (var part in saved.CapturedCreature.Parts)
            {
                captured.Parts.Add(new CapturedPartInstallation
                {
                    SlotPath = part.SlotPath,
                    Part = part.Part.ToResourceRef()
                });
            }

            stack.CapturedCreature = captured;
        }

        return stack;
    }
}
