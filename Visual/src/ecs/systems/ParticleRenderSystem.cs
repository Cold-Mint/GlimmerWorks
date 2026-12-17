using System.Numerics;
using GlimmerWorks.Visual.Graphics.Rendering;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>Draws world-space particle snapshots.</para>
/// <para>绘制世界空间粒子快照。</para>
/// </summary>
[UsedImplicitly]
public class ParticleRenderSystem : GameSystem
{
    public override int Order => 110;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnDraw(Renderer2D renderer)
    {
        var snapshot = GameWorld.RenderSnapshot.Current;
        var particles = snapshot.Particles;
        if (particles.Count == 0)
        {
            return;
        }

        var alpha = renderer.InterpolationAlpha;
        foreach (var particle in particles)
        {
            var material = renderer.LoadMaterial(particle.Material);
            if (material?.Texture is not { Width: > 0, Height: > 0 } texture)
            {
                continue;
            }

            var width = texture.Width * particle.Scale;
            var height = texture.Height * particle.Scale;
            if (width <= 0.0001F || height <= 0.0001F)
            {
                continue;
            }

            var position = Vector2.Lerp(particle.PreviousPosition, particle.Position, alpha);
            var rect = new WorldRect(
                position.X - width * 0.5F,
                position.Y - height * 0.5F,
                width,
                height);
            renderer.DrawMaterialWorld(material, rect, particle.Color,
                rotationDegrees: particle.RotationDegrees);
        }
    }
}
