using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>SpriteRenderSystem</para>
/// <para>绘制世界空间中的精灵。没有材质时使用纯色矩形占位。</para>
/// </summary>
[UsedImplicitly]
public class SpriteRenderSystem : GameSystem
{
    private readonly List<Entity> _entities = [];
    private readonly List<(Entity Entity, SpriteComponent Sprite)> _sprites = [];

    public override int Order => 100;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(Transform2D), typeof(SpriteComponent)];

    public override void OnDraw(Renderer2D renderer)
    {
        Entities.Query<SpriteComponent>(_entities);
        _sprites.Clear();
        foreach (var entity in _entities)
        {
            _sprites.Add((entity, Entities.GetComponent<SpriteComponent>(entity)));
        }

        _sprites.Sort(static (left, right) => left.Sprite.ZOrder.CompareTo(right.Sprite.ZOrder));

        var snapshot = GameWorld.RenderSnapshot.Current;
        var alpha = renderer.InterpolationAlpha;
        foreach (var (entity, sprite) in _sprites)
        {
            var size = sprite.Size;
            if (size.X <= 0 || size.Y <= 0)
            {
                continue;
            }

            if (!snapshot.Transforms.TryGetValue(entity, out var renderTransform))
            {
                continue;
            }

            var position = renderTransform.Interpolate(alpha);
            var worldRect = new WorldRect(
                position.X - size.X * 0.5F,
                position.Y - size.Y * 0.5F,
                size.X,
                size.Y);

            if (sprite.Material is { IsValid: true } materialRef)
            {
                var material = renderer.LoadMaterial(materialRef);
                renderer.DrawMaterialWorld(material, worldRect, sprite.Tint);
                continue;
            }

            renderer.FillWorldRectangle(worldRect, sprite.Tint);
        }
    }
}
