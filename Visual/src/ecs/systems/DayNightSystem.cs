using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>
/// Advances the world's normalized time of day. The clock runs independently from the
/// lighting quality setting so time-based visual and gameplay systems keep working even
/// when the light map is disabled.
/// </para>
/// <para>
/// 推进世界的归一化昼夜时间。时钟独立于光照质量设置运行，因此即使关闭光照图，依赖时间的
/// 视觉与玩法系统仍然正常工作。
/// </para>
/// </summary>
[UsedImplicitly]
public class DayNightSystem : GameSystem
{
    /// <summary>
    /// <para>Runs before lighting and timed gameplay systems.</para>
    /// <para>在光照和时间玩法系统之前运行。</para>
    /// </summary>
    public override int Order => -350;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var lighting = World.Dimension.Lighting;
        var time = GameWorld.TimeOfDay;
        if (time < 0.0F)
        {
            time = lighting.StartTime;
        }

        if (lighting.DayLengthSeconds > 0.0001F && deltaMs > 0)
        {
            time += deltaMs / 1000.0F / lighting.DayLengthSeconds;
        }

        time %= 1.0F;
        if (time < 0.0F)
        {
            time += 1.0F;
        }

        GameWorld.TimeOfDay = time;
    }
}
