using FontStashSharp;
using GlimmerWorks.Shared;

namespace GlimmerWorks.Visual.Extensions;

/// <summary>
/// <para>ColorExtensions</para>
/// <para>颜色扩展函数</para>
/// </summary>
public static class ColorExtensions
{
    /// <summary>
    /// <para>ToColor</para>
    /// <para>FsColor到颜色</para>
    /// </summary>
    /// <param name="fsColor"></param>
    /// <returns></returns>
    public static Color ToColor(this FSColor fsColor)
    {
        return new Color(fsColor.R, fsColor.G, fsColor.B, fsColor.A);
    }

    /// <summary>
    /// <para>ToFsColor</para>
    /// <para>颜色到FsColor</para>
    /// </summary>
    /// <param name="color"></param>
    /// <returns></returns>
    public static FSColor ToFsColor(this Color color)
    {
        return new FSColor(color.R, color.G, color.B, color.A);
    }
}