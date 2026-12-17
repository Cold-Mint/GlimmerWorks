using System.Numerics;
using GlimmerWorks.Core;
using GlimmerWorks.Core.Items;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Visual.Ecs.Components;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Items;
using GlimmerWorks.Visual.Services;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Visual.Ecs.Debugging;

/// <summary>
/// <para>
/// Draws the current melee hitbox, including rotation, in world space.
/// </para>
/// <para>
/// 在世界空间中绘制当前近战命中矩形，包含旋转。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class MeleeRangeDebugOption : IDebugOption
{
    private ResourceRef? _emptyUseItemReference;
    private BaseItem? _emptyUseItem;

    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowMeleeRange;
    }

    public void Update(DebugDrawContext context)
    {
        if (context.World is not GameWorldContext world ||
            context.PlayerPosition is not { } playerPosition)
        {
            return;
        }

        var selected = world.Inventory.SelectedItem;
        var melee = FindMelee(selected) ?? FindMelee(GetEmptyItem(context, world));
        if (melee == null)
        {
            return;
        }

        var resource = (MeleeAbilityItemResource)melee.Definition;
        var hitboxSize = new Vector2(resource.HitboxSize.X, resource.HitboxSize.Y);
        var hitboxOffset = new Vector2(resource.HitboxOffset.X, resource.HitboxOffset.Y);
        if (hitboxSize.X <= 0.0F || hitboxSize.Y <= 0.0F)
        {
            return;
        }

        SDL.GetMouseState(out var mouseX, out var mouseY);
        var target = ScreenCoordinateConverter.ScreenToTile(mouseX, mouseY, context.Renderer);
        var targetCenter = new Vector2(
            (target.X + 0.5F) * EngineConstant.TilePixelSize,
            (target.Y + 0.5F) * EngineConstant.TilePixelSize);
        var hitbox = MeleeAttackService.ComputeHitbox(
            playerPosition, targetCenter, hitboxSize, hitboxOffset, resource.RotateToCursor);

        DrawHitbox(context.Renderer, hitbox);
    }

    private static MeleeAbilityItem? FindMelee(BaseItem? item)
    {
        switch (item)
        {
            case MeleeAbilityItem melee:
                return melee;
            case ComposableItem composable:
                foreach (var ability in composable.Abilities)
                {
                    if (ability is MeleeAbilityItem childMelee)
                    {
                        return childMelee;
                    }
                }

                break;
        }

        return null;
    }

    private BaseItem? GetEmptyItem(DebugDrawContext context, GameWorldContext world)
    {
        if (world.PlayerEntity is not { } player ||
            !world.EntityManager.TryGetComponent<MobComponent>(player, out var creature))
        {
            return null;
        }

        var definition = creature.EmptyUseItem;
        if (!ReferenceEquals(definition, _emptyUseItemReference))
        {
            _emptyUseItemReference = definition;
            _emptyUseItem = ItemFactory.Create(context.AppContext, definition);
        }

        return _emptyUseItem;
    }

    private static void DrawHitbox(Renderer2D renderer, MeleeHitbox hitbox)
    {
        var corners = hitbox.GetCorners();
        var color = new Color(255, 215, 80, 240);
        for (var index = 0; index < corners.Length; index++)
        {
            var start = ToScreen(renderer, corners[index]);
            var end = ToScreen(renderer, corners[(index + 1) % corners.Length]);
            renderer.DrawLine(start, end, color, 2.0F);
        }

        renderer.DrawLine(
            ToScreen(renderer, hitbox.Center - hitbox.AxisX * 3.0F),
            ToScreen(renderer, hitbox.Center + hitbox.AxisX * 3.0F),
            color,
            1.0F);
    }

    private static Vector2 ToScreen(Renderer2D renderer, Vector2 worldPosition)
    {
        var view = renderer.ViewSize;
        var zoom = renderer.CameraZoom;
        var camera = renderer.CameraPosition;
        return new Vector2(
            (worldPosition.X - camera.X) * zoom + view.X * 0.5F,
            view.Y * 0.5F - (worldPosition.Y - camera.Y) * zoom);
    }
}