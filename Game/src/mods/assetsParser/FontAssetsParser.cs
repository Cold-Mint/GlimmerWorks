using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Vfs;
using GlimmerWorks.Game.Attributes;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Mods.assetsParser;

/// <summary>
/// <para>FontAssetsParser</para>
/// <para>字体资源解析器（TTF）。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("font")]
public class FontAssetsParser : BaseAssetsParser<FontAsset>
{
    public override string GetFolderName()
    {
        return "fonts";
    }

    public override string GetFileTypeName()
    {
        return "ttf";
    }

    public override FontAsset? Parser(GameAppContext appContext, FileEntry fileEntry, string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var bytes = appContext.VirtualFileSystem.ReadAllBytes(path);
        if (bytes is not { Length: > 0 })
        {
            LogCat.Error($"Failed to read font: {path.Path}");
            return null;
        }

        return new FontAsset { Data = bytes };
    }
}
