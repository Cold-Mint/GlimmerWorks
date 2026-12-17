namespace GlimmerWorks.Visual.Mods;

/// <summary>
/// <para>Raw font bytes loaded from an asset pack.</para>
/// <para>从资源包加载的字体原始字节。</para>
/// </summary>
public sealed class FontAsset
{
    public byte[] Data { get; init; } = [];
}
