using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Visual.Attributes;
using GlimmerWorks.Visual.Audio;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Mods.assetsParser;

/// <summary>
/// <para>Loads OGG audio bytes from an asset pack.</para>
/// <para>从资源包读取 OGG 音频字节。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("audio")]
public class AudioAssetsParser : BaseAssetsParser<AudioAsset>
{
    public override string GetFolderName()
    {
        return "audio";
    }

    public override string GetFileTypeName()
    {
        return "ogg";
    }

    public override AudioAsset? Parser(GameAppContext appContext, FileEntry fileEntry, string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var bytes = appContext.VirtualFileSystem.ReadAllBytes(path);
        if (bytes is not { Length: > 0 })
        {
            LogCat.Error($"Failed to read audio: {path.Path}");
            return null;
        }

        return new AudioAsset { Data = bytes };
    }
}
