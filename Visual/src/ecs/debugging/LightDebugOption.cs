using GlimmerWorks.Core;
using GlimmerWorks.Visual.World;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.Debugging;

/// <summary>
/// <para>Shows light grid size, rebuild timing and the light at the player tile.</para>
/// <para>显示光照网格尺寸、重算耗时以及玩家所在格子的光照。</para>
/// </summary>
[UsedImplicitly]
public sealed class LightDebugOption : IDebugOption
{
    public bool IsEnabled(DebugConfig config)
    {
        return config.ShowLighting;
    }

    public void Update(DebugDrawContext context)
    {
        if (context.World is not GameWorldContext world)
        {
            return;
        }

        var state = world.Lighting;
        var frame = state.Current;
        context.Lines.Add(
            $"Lighting: {frame.WidthTiles}x{frame.HeightTiles} cells={state.LastCellCount}");
        context.Lines.Add(
            $"Light time={state.TimeOfDay:F3} " +
            $"rebuild={state.LastRebuildMilliseconds:F2}ms avg={state.AverageRebuildMilliseconds:F2}ms");

        if (context.PlayerPosition is not { } position || frame.IsEmpty)
        {
            return;
        }

        var tileX = (int)System.MathF.Floor(position.X / EngineConstant.TilePixelSize);
        var tileY = (int)System.MathF.Floor(position.Y / EngineConstant.TilePixelSize);
        var gridX = tileX - frame.OriginTileX;
        var gridY = tileY - frame.OriginTileY;
        if (gridX < 0 || gridX >= frame.WidthTiles || gridY < 0 || gridY >= frame.HeightTiles)
        {
            context.Lines.Add("Light at player: outside grid");
            return;
        }

        var row = frame.HeightTiles - 1 - gridY;
        var offset = (row * frame.WidthTiles + gridX) * 4;
        context.Lines.Add(
            $"Light at player: {frame.Pixels[offset]},{frame.Pixels[offset + 1]},{frame.Pixels[offset + 2]}");
    }
}
