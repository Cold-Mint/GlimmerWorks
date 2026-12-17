using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Visual.Attributes;
using GlimmerWorks.Visual.Graphics;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Mods.assetsParser;

/// <summary>
/// <para>TextureAssetsParser</para>
/// <para>纹理资源解析器（PNG）。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("texture")]
public class TextureAssetsParser : BaseAssetsParser<TextureData>
{
    public override string GetFolderName()
    {
        return "textures";
    }

    public override string GetFileTypeName()
    {
        return "png";
    }

    public override TextureData? Parser(GameAppContext appContext, FileEntry fileEntry,
        string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var bytes = appContext.VirtualFileSystem.ReadAllBytes(path);
        if (bytes == null)
        {
            LogCat.Error($"Failed to read texture: {path.Path}");
            return null;
        }

        return SdlImageDecoder.DecodePng(bytes, fileEntry.Name ?? path.Path);
    }
}
