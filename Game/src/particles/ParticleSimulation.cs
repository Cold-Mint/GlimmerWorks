using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Particles;

/// <summary>
/// <para>
/// Per-world visual particle simulation. Particles are lightweight structs updated on the
/// tick thread and copied into the render snapshot for interpolation.
/// </para>
/// <para>
/// 每个世界的视觉粒子模拟。粒子使用轻量结构体在 Tick 线程更新，并复制到渲染快照中进行插值。
/// </para>
/// </summary>
public sealed class ParticleSimulation(GameAppContext appContext)
{
    private const int MaxParticles = 4096;

    private struct Particle
    {
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 Velocity;
        public float Age;
        public float Lifetime;
        public float Gravity;
        public float Drag;
        public float StartScale;
        public float EndScale;
        public float RotationDegrees;
        public float SpinDegreesPerSecond;
        public Color StartColor;
        public Color EndColor;
        public ResourceRef Material;
    }

    private readonly List<Particle> _particles = [];

    /// <summary>
    /// <para>Emit a particle effect at a world position.</para>
    /// <para>在世界坐标处发射一个粒子效果。</para>
    /// </summary>
    public void Emit(ResourceRef effectReference, Vector2 position, Vector2 direction,
        float scale = 1.0F)
    {
        if (!effectReference.IsValid || _particles.Count >= MaxParticles)
        {
            return;
        }

        var effect = appContext.DataRepository.Get<ParticleEffectResource>(effectReference);
        if (effect == null)
        {
            return;
        }

        var hasDirection = direction.LengthSquared() > 0.0001F;
        var normalizedDirection = hasDirection ? Vector2.Normalize(direction) : Vector2.UnitX;
        var baseAngle = hasDirection ? MathF.Atan2(normalizedDirection.Y, normalizedDirection.X) : 0.0F;
        var effectScale = MathF.Max(0.0F, scale);

        foreach (var emitter in effect.Emitters)
        {
            if (!emitter.Material.IsValid || _particles.Count >= MaxParticles)
            {
                continue;
            }

            var count = RollInt(emitter.CountMin, emitter.CountMax, 1, 256);
            var spreadRadians = MathF.Abs(emitter.DirectionSpreadDegrees) * (MathF.PI / 180.0F);
            var startColor = ColorParser.Parse(emitter.StartColor, new Color(255, 255, 255, 255));
            var endColor = ColorParser.Parse(emitter.EndColor, new Color(255, 255, 255, 0));

            for (var index = 0; index < count && _particles.Count < MaxParticles; index++)
            {
                var lifetime = MathF.Max(0.02F,
                    RandomRange(emitter.LifetimeSecondsMin, emitter.LifetimeSecondsMax, 0.4F));
                var speed = MathF.Max(0.0F,
                    RandomRange(emitter.SpeedMin, emitter.SpeedMax, 60.0F)) * effectScale;
                var angle = spreadRadians >= MathF.Tau - 0.0001F
                    ? Random.Shared.NextSingle() * MathF.Tau
                    : baseAngle + (Random.Shared.NextSingle() - 0.5F) * spreadRadians;
                var spawnPosition = position;
                var positionSpread = MathF.Max(0.0F, emitter.PositionSpreadPixels) * effectScale;
                if (positionSpread > 0.0F)
                {
                    var radius = MathF.Sqrt(Random.Shared.NextSingle()) * positionSpread;
                    var offsetAngle = Random.Shared.NextSingle() * MathF.Tau;
                    spawnPosition += new Vector2(MathF.Cos(offsetAngle), MathF.Sin(offsetAngle)) * radius;
                }

                _particles.Add(new Particle
                {
                    Position = spawnPosition,
                    PreviousPosition = spawnPosition,
                    Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed,
                    Age = 0.0F,
                    Lifetime = lifetime,
                    Gravity = emitter.Gravity * effectScale,
                    Drag = MathF.Max(0.0F, emitter.Drag),
                    StartScale = MathF.Max(0.0F,
                        RandomRange(emitter.ScaleStartMin, emitter.ScaleStartMax, 1.0F)) * effectScale,
                    EndScale = MathF.Max(0.0F,
                        RandomRange(emitter.ScaleEndMin, emitter.ScaleEndMax, 0.0F)) * effectScale,
                    RotationDegrees = RandomRange(emitter.RotationDegreesMin,
                        emitter.RotationDegreesMax, 0.0F),
                    SpinDegreesPerSecond = RandomRange(emitter.SpinDegreesPerSecondMin,
                        emitter.SpinDegreesPerSecondMax, 0.0F),
                    StartColor = startColor,
                    EndColor = endColor,
                    Material = emitter.Material
                });
            }
        }
    }

    /// <summary>
    /// <para>Advance all active particles by one simulation step.</para>
    /// <para>按一个模拟步长更新所有活动粒子。</para>
    /// </summary>
    public void Update(float deltaSeconds)
    {
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        for (var index = _particles.Count - 1; index >= 0; index--)
        {
            var particle = _particles[index];
            particle.Age += deltaSeconds;
            if (particle.Age >= particle.Lifetime)
            {
                var lastIndex = _particles.Count - 1;
                if (index != lastIndex)
                {
                    _particles[index] = _particles[lastIndex];
                }

                _particles.RemoveAt(lastIndex);
                continue;
            }

            particle.PreviousPosition = particle.Position;
            if (particle.Drag > 0.0F)
            {
                particle.Velocity *= MathF.Exp(-particle.Drag * deltaSeconds);
            }

            particle.Velocity += new Vector2(0.0F, -particle.Gravity) * deltaSeconds;
            particle.Position += particle.Velocity * deltaSeconds;
            particle.RotationDegrees += particle.SpinDegreesPerSecond * deltaSeconds;
            _particles[index] = particle;
        }
    }

    /// <summary>
    /// <para>Create an immutable render snapshot of all active particles.</para>
    /// <para>为所有活动粒子创建不可变渲染快照。</para>
    /// </summary>
    public List<RenderParticle> CreateRenderSnapshot()
    {
        var result = new List<RenderParticle>(_particles.Count);
        foreach (var particle in _particles)
        {
            var progress = particle.Lifetime > 0.0001F
                ? Math.Clamp(particle.Age / particle.Lifetime, 0.0F, 1.0F)
                : 1.0F;
            result.Add(new RenderParticle(
                particle.PreviousPosition,
                particle.Position,
                particle.RotationDegrees,
                Lerp(particle.StartScale, particle.EndScale, progress),
                LerpColor(particle.StartColor, particle.EndColor, progress),
                particle.Material));
        }

        return result;
    }

    private static float RandomRange(float min, float max, float fallback)
    {
        if (float.IsNaN(min) || float.IsInfinity(min))
        {
            min = fallback;
        }

        if (float.IsNaN(max) || float.IsInfinity(max))
        {
            max = fallback;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        return min + Random.Shared.NextSingle() * (max - min);
    }

    private static int RollInt(int min, int max, int fallback, int cap)
    {
        if (min <= 0 && max <= 0)
        {
            min = fallback;
            max = fallback;
        }

        if (min > max)
        {
            (min, max) = (max, min);
        }

        min = Math.Clamp(min, 0, cap);
        max = Math.Clamp(max, min, cap);
        return Random.Shared.Next(min, max + 1);
    }

    private static float Lerp(float start, float end, float progress)
    {
        return start + (end - start) * progress;
    }

    private static Color LerpColor(Color start, Color end, float progress)
    {
        return new Color(
            (int)MathF.Round(Lerp(start.R, end.R, progress)),
            (int)MathF.Round(Lerp(start.G, end.G, progress)),
            (int)MathF.Round(Lerp(start.B, end.B, progress)),
            (int)MathF.Round(Lerp(start.A, end.A, progress)));
    }
}
