using System.Numerics;
using GlimmerWorks.Engine.World.Ecs;

namespace GlimmerWorks.Engine.Items.Abilities;

/// <summary>
/// <para>Snapshot of a projectile that can be considered for detonation.</para>
/// <para>可供引爆判定的抛射体快照。</para>
/// </summary>
public readonly record struct DetonatableProjectile(
    Entity Entity,
    Vector2 Position,
    Entity Owner,
    bool IsStuck);
