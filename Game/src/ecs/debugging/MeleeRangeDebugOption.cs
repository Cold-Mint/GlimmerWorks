using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Items;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.Debugging;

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
        var target = GetTargetTile(mouseX, mouseY, context.Renderer);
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
            !world.EntityManager.TryGetComponent<CreatureComponent>(player, out var creature))
        {
            return null;
        }

        var definition = creature.EmptyUseItem;
        if (!ReferenceEquals(definition, _emptyUseItemReference))
        {
            _emptyUseItemReference = definition;
            _emptyUseItem = definition.IsValid
                ? ItemFactory.Create(context.AppContext, definition)
                : null;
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

    private static TileVector GetTargetTile(float mouseX, float mouseY, Renderer2D renderer)
    {
        var viewSize = renderer.ViewSize;
        var zoom = renderer.CameraZoom > 0.0001F ? renderer.CameraZoom : 1.0F;
        var worldX = renderer.CameraPosition.X + (mouseX - viewSize.X * 0.5F) / zoom;
        var worldY = renderer.CameraPosition.Y - (mouseY - viewSize.Y * 0.5F) / zoom;
        return new TileVector(
            (int)MathF.Floor(worldX / EngineConstant.TilePixelSize),
            (int)MathF.Floor(worldY / EngineConstant.TilePixelSize));
    }
}
