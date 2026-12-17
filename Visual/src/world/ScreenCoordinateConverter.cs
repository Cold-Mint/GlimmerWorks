using System.Numerics;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Graphics.Uniform;

namespace GlimmerWorks.Visual.World;

/// <summary>
/// <para>
/// Converts screen-space mouse positions to world tiles using the active camera and
/// viewport size.
/// </para>
/// <para>
/// 使用当前相机与视口尺寸把屏幕鼠标位置转换为世界瓦片坐标。
/// </para>
/// </summary>
public static class ScreenCoordinateConverter
{
    private const float FallbackViewWidth = 1920.0F;
    private const float FallbackViewHeight = 1080.0F;

    /// <summary>
    /// <para>
    /// Convert a screen-space position to a tile using the runtime view size.
    /// </para>
    /// <para>
    /// 使用运行时视口尺寸把屏幕位置转换为瓦片坐标。
    /// </para>
    /// </summary>
    public static TileVector ScreenToTile(float screenX, float screenY, Vector2 cameraPosition,
        float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : FallbackViewWidth;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : FallbackViewHeight;
        return CoordinateConverter.ScreenToTile(new Vector2(screenX, screenY),
            new Vector2(viewWidth, viewHeight), cameraPosition, cameraZoom);
    }

    /// <summary>
    /// <para>Convert a screen-space position to a tile using the renderer's camera and view.</para>
    /// <para>使用渲染器的相机与视口把屏幕位置转换为瓦片坐标。</para>
    /// </summary>
    public static TileVector ScreenToTile(float screenX, float screenY, Renderer2D renderer)
    {
        return CoordinateConverter.ScreenToTile(new Vector2(screenX, screenY), renderer.ViewSize,
            renderer.CameraPosition, renderer.CameraZoom);
    }
}
