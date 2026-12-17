using JetBrains.Annotations;

using System.Globalization;

namespace GlimmerWorks.Visual.Ecs.Debugging;

/// <summary>
/// <para>FrameRateDebugOption</para>
/// <para>显示当前渲染帧率。</para>
/// </summary>
[UsedImplicitly]
public sealed class FrameRateDebugOption : IDebugOption
{
    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowFrameRate;
    }

    public void Update(DebugDrawContext context)
    {
        context.Lines.Add(context.AppContext.Localizer[
            "FPS: {0}",
            context.FramesPerSecond.ToString("F0", CultureInfo.InvariantCulture)].Value);
    }
}
