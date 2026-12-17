using JetBrains.Annotations;
using System.Globalization;

namespace GlimmerWorks.Visual.Ecs.Debugging;

/// <summary>
/// <para>PlayerPositionDebugOption</para>
/// <para>显示玩家世界坐标。</para>
/// </summary>
[UsedImplicitly]
public sealed class PlayerPositionDebugOption : IDebugOption
{
    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowPlayerPosition;
    }

    public void Update(DebugDrawContext context)
    {
        context.Lines.Add(context.PlayerPosition is { } position
            ? context.AppContext.Localizer["Position: {0}, {1}",
                position.X.ToString("F1", CultureInfo.InvariantCulture),
                position.Y.ToString("F1", CultureInfo.InvariantCulture)].Value
            : context.AppContext.Localizer["Position: --"].Value);
    }
}