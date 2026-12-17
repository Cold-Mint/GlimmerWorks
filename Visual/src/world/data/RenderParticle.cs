using System.Numerics;
using GlimmerWorks.Core.Mods;

namespace GlimmerWorks.Visual.World.Data;

/// <summary>
/// <para>One world-space particle captured for render interpolation.</para>
/// <para>为渲染插值捕获的一个世界空间粒子。</para>
/// </summary>
public readonly record struct RenderParticle(
    Vector2 PreviousPosition,
    Vector2 Position,
    float RotationDegrees,
    float Scale,
    Color Color,
    ResourceRef Material);