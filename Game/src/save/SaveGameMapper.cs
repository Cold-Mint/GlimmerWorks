using System.Numerics;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Circuits;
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

        if (world.PlayerEntity is { } playerEntity &&
            world.EntityManager.IsAlive(playerEntity) &&
            world.EntityManager.TryGetComponent<CreatureComponent>(playerEntity, out var creature))
        {
            data.Health = creature.Health;
            data.Hunger = creature.Hunger;
            data.Magic = creature.Magic;
        }

        foreach (var stack in world.Inventory.GetHotbarSnapshot())
        {
            data.Hotbar.Add(stack == null ? new SavedItem() : SaveItem(stack));
        }

        foreach (var stack in world.Inventory.GetBackpackSnapshot())
        {
            data.Backpack.Add(stack == null ? new SavedItem() : SaveItem(stack));
        }

        return data;
    }

    public static void RestorePlayer(GameAppContext appContext, GameWorldContext world, PlayerSaveData data)
    {
        world.Inventory.Clear();
        for (var index = 0; index < data.Hotbar.Count && index < PlayerInventory.HotbarSize; index++)
        {
            world.Inventory.SetHotbarSlot(index, LoadItem(appContext, data.Hotbar[index]));
        }

        for (var index = 0; index < data.Backpack.Count && index < PlayerInventory.BackpackSize; index++)
        {
            world.Inventory.SetBackpackSlot(index, LoadItem(appContext, data.Backpack[index]));
        }

        world.Inventory.SelectedIndex = data.SelectedHotbarIndex;

        if (world.PlayerEntity is { } playerEntity &&
            world.EntityManager.IsAlive(playerEntity) &&
            world.EntityManager.TryGetComponent<CreatureComponent>(playerEntity, out var creature))
        {
            creature.Health = Math.Clamp(data.Health, 0.0F, MathF.Max(0.0F, creature.MaxHealth));
            creature.Hunger = Math.Clamp(data.Hunger, 0.0F, MathF.Max(0.0F, creature.MaxHunger));
            creature.Magic = Math.Clamp(data.Magic, 0.0F, MathF.Max(0.0F, creature.MaxMagic));

            world.EntityManager.SetComponent(playerEntity, creature);
        }
    }

    public static DimensionSaveData CaptureDimension(GameWorldContext world, DimensionResource dimension)
    {
        var data = new DimensionSaveData
        {
            PackId = dimension.PackId,
            ResourceId = dimension.ResourceId,
            TimeOfDay = world.TimeOfDay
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
                LargeOriginY = edit.Status.LargeTileOrigin.Y,
                Rotation = (int)edit.Status.Rotation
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
                !world.EntityManager.TryGetComponent<DroppedItemComponent>(entity, out var drop))
            {
                continue;
            }

            data.DroppedItems.Add(new SavedDrop
            {
                X = transform.Position.X,
                Y = transform.Position.Y,
                Item = SaveItem(drop.Stack)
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
                    Item = SaveItem(stack)
                });
            }

            data.Containers.Add(saved);
        }

        foreach (var state in world.CircuitRuntime.CaptureStateSnapshot())
        {
            data.CircuitStates.Add(new SavedCircuitState
            {
                X = state.Key.Tile.X,
                Y = state.Key.Tile.Y,
                Layer = (int)state.Key.Layer,
                DeviceSlot = state.Key.DeviceSlot,
                Device = SavedResourceRef.From(state.Device),
                State = state.State.ToList()
            });
        }

        return data;
    }

    public static void RestoreDimension(GameAppContext appContext, GameWorldContext world,
        DimensionSaveData data)
    {
        if (data.TimeOfDay >= 0.0F)
        {
            world.TimeOfDay = data.TimeOfDay % 1.0F;
        }

        if (data.CircuitStates is { Count: > 0 })
        {
            var states = new List<CircuitStateSnapshot>(data.CircuitStates.Count);
            foreach (var saved in data.CircuitStates)
            {
                states.Add(new CircuitStateSnapshot(
                    new CircuitNodeKey(
                        new TileVector(saved.X, saved.Y),
                        (TileLayerTypes)saved.Layer,
                        saved.DeviceSlot),
                    (saved.Device ?? new SavedResourceRef()).ToResourceRef(),
                    saved.State is null ? [] : saved.State.ToArray()));
            }

            world.CircuitRuntime.RestoreStateSnapshot(states);
        }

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
                    LargeTileOrigin = new TileVector(edit.LargeOriginX, edit.LargeOriginY),
                    Rotation = (TileRotation)System.Math.Clamp(edit.Rotation, 1, 4)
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
            var stack = LoadItem(appContext, drop.Item);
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
            foreach (var zone in station.Zones)
            {
                slotCount += System.Math.Max(0, zone.GetMaxSlots());
            }

            var slots = new BaseItem?[slotCount];
            foreach (var savedSlot in saved.Slots)
            {
                if (savedSlot.Index < 0 || savedSlot.Index >= slots.Length)
                {
                    continue;
                }

                slots[savedSlot.Index] = LoadItem(appContext, savedSlot.Item);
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

    private static SavedItem SaveItem(BaseItem item)
    {
        var saved = new SavedItem
        {
            Item = SavedResourceRef.From(item.DefinitionRef),
            Count = item.Count,
            CustomName = item.CustomName,
            Durability = item.Durability
        };
        if (item is ComposableItem composable)
        {
            foreach (var ability in composable.Abilities)
            {
                saved.Abilities.Add(SavedResourceRef.From(ability.DefinitionRef));
                saved.AbilityDurabilities.Add(ability.Durability);
            }
        }

        return saved;
    }

    private static BaseItem? LoadItem(GameAppContext appContext, SavedItem saved)
    {
        if (string.IsNullOrEmpty(saved.Item.ResourceId))
        {
            return null;
        }

        var item = ItemFactory.Create(appContext, saved.Item.ToResourceRef(),
            System.Math.Max(1, saved.Count));
        if (item == null)
        {
            return null;
        }

        item.CustomName = saved.CustomName ?? string.Empty;
        item.Durability = saved.Durability;
        item.DurabilityUpdatedTick = -1;

        if (item is ComposableItem composable)
        {
            for (var index = 0; index < saved.Abilities.Count; index++)
            {
                if (ItemFactory.Create(appContext, saved.Abilities[index].ToResourceRef()) is not AbilityItem abilityItem)
                {
                    continue;
                }

                abilityItem.Durability = saved.AbilityDurabilities[index];
                abilityItem.DurabilityUpdatedTick = -1;
                composable.Abilities.Add(abilityItem);
            }
        }

        return item;
    }
}
