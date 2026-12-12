using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.Vfs;
using GlimmerWorks.Game.Attributes;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Mods.assetsParser;

/// <summary>
/// <para>Parses reusable <c>lights/*.light.toml</c> assets.</para>
/// <para>解析可复用的 <c>lights/*.light.toml</c> 资产。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("light")]
public class LightAssetsParser : BaseAssetsParser<LightEmissionDefinition>
{
    public override string GetFolderName()
    {
        return "lights";
    }

    public override string GetFileTypeName()
    {
        return "light.toml";
    }

    public override LightEmissionDefinition? Parser(GameAppContext appContext, FileEntry fileEntry,
        string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var definition = appContext.VirtualFileSystem.ReadToml<LightEmissionDefinition>(path, new PackContext
        {
            AppContext = appContext,
            RequesterPackId = requesterPackId
        });
        if (definition == null)
        {
            LogCat.Error($"Failed to read light asset: {path.Path}");
            return null;
        }

        if (!definition.IsEmitting)
        {
            LogCat.Error(
                $"Light asset '{path.Path}' has no emission. Set range to a positive number.");
            return null;
        }

        return definition;
    }
}
