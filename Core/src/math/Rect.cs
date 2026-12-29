namespace GlimmerWorks.Core.Math;

/// <summary>
/// <para>Rect</para>
/// <para>矩形</para>
/// </summary>
/// <param name="X"></param>
/// <param name="Y"></param>
/// <param name="W"></param>
/// <param name="H"></param>
public readonly record struct Rect(int X, int Y, int W, int H)
{
    /// <summary>
    /// <para>Determine whether a point is contained within a rectangle.</para>
    /// <para>判断某个点是否包含在矩形内。</para>
    /// </summary>
    /// <param name="tileVector"></param>
    /// <returns></returns>
    public bool ContainTileVector(TileVector tileVector)
    {
        return tileVector.X >= X
               && tileVector.X < X + W
               && tileVector.Y >= Y
               && tileVector.Y < Y + H;
    }
}