using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

[UsedImplicitly]
public class TileLayerSystem : GameSystem
{
    private readonly uint TILE_SIZE = 16;
    public override IReadOnlyList<Type> DependentComponents { get; } = [typeof(TileLayerComponent)];

    public override void OnDraw(Renderer2D renderer)
    {
    }
}