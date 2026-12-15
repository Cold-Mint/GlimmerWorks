using System.Numerics;

namespace GlimmerWorks.Engine.World;

public class ProjectileHitResult
{
    public ProjectileHitType HitType { get; set; }
    public Vector2 Position { get; set; }
}