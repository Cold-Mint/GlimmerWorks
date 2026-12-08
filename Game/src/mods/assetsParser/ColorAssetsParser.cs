using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Vfs;
using GlimmerWorks.Game.Attributes;
using GlimmerWorks.Game.Graphics;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Mods.assetsParser;

/// <summary>
/// <para>ColorAssetsParser</para>
/// <para>颜色资源解析器。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("color")]
public class ColorAssetsParser : BaseAssetsParser<ColorAsset>
{
    public override string GetFolderName()
    {
        return "colors";
    }

    public override string GetFileTypeName()
    {
        return "color.toml";
    }

    public override ColorAsset? Parser(GameAppContext appContext, FileEntry fileEntry, string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var color = appContext.VirtualFileSystem.ReadToml<ColorAsset>(path, new PackContext
        {
            AppContext = appContext,
            RequesterPackId = requesterPackId
        });
        if (color == null)
        {
            LogCat.Error($"Failed to read color asset: {path.Path}");
        }

        return color;
    }
}
