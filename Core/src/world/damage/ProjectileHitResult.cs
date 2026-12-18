using System.Numerics;

namespace GlimmerWorks.Core.World.Damage;

public class ProjectileHitResult
{
    public ProjectileHitType HitType { get; set; }
    public Vector2 Position { get; set; }
}