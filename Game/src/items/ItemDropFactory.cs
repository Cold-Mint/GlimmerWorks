using System.Numerics;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Creates dropped item entities in the world.</para>
/// <para>在世界中创建掉落物实体。</para>
/// </summary>
public static class ItemDropFactory
{
    public static Entity Spawn(GameWorldContext world, Vector2 position, ItemStack stack)
    {
        var entityManager = world.EntityManager;
        var entity = entityManager.CreateEntity(new Transform2D
        {
            Position = position,
            PreviousPosition = position
        });

        entityManager.AddComponent(entity, new VelocityComponent
        {
            Value = new Vector2(
                Random.Shared.NextSingle() * 70.0F - 35.0F,
                120.0F + Random.Shared.NextSingle() * 70.0F)
        });
        entityManager.AddComponent(entity, new DroppedItemComponent
        {
            Stack = stack,
            PickupDelaySeconds = 0.35F,
            PickupRadiusTiles = 1.6F,
            AgeSeconds = 0.0F,
            LifetimeSeconds = 300.0F
        });

        var materials = ItemAssembly.GetMaterialList((GameAppContext)world.AppContext, stack);
        var material = materials.Count > 0 ? materials[0].Clone() : null;
        entityManager.AddComponent(entity, new SpriteComponent
        {
            Material = material,
            Size = new Size(10, 10),
            Tint = new Color(255, 255, 255),
            ZOrder = 6
        });

        LogCat.Info(
            $"[ItemDrop] spawn item={stack.Item.ResourceId} count={stack.Count} " +
            $"at=({position.X:F1},{position.Y:F1})");
        return entity;
    }
}
