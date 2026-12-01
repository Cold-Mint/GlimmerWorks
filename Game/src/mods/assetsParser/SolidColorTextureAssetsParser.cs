using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Vfs;
using GlimmerWorks.Game.Attributes;
using GlimmerWorks.Game.Graphics;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Mods.assetsParser;

/// <summary>
/// <para>SolidColorTextureAssetsParser</para>
/// <para>纯色纹理资源解析器。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("solid_color_texture")]
public class SolidColorTextureAssetsParser : BaseAssetsParser<TextureData>
{
    public override string GetFolderName()
    {
        return "solid_colors";
    }

    public override string GetFileTypeName()
    {
        return "solid_color.toml";
    }

    public override TextureData? Parser(GameAppContext appContext, FileEntry fileEntry, string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        var definition = appContext.VirtualFileSystem.ReadToml<SolidColorTexture>(path, new PackContext
        {
            AppContext = appContext,
            RequesterPackId = requesterPackId
        });
        if (definition == null)
        {
            LogCat.Error($"Failed to read solid color texture: {path.Path}");
            return null;
        }

        if (definition.Width <= 0 || definition.Height <= 0)
        {
            LogCat.Error(
                $"Solid color texture '{path.Path}' has an invalid size: {definition.Width}x{definition.Height}.");
            return null;
        }

        var pixelCount = (long)definition.Width * definition.Height;
        if (pixelCount > int.MaxValue / 4)
        {
            LogCat.Error($"Solid color texture '{path.Path}' is too large: {definition.Width}x{definition.Height}.");
            return null;
        }

        var pixels = new byte[pixelCount * 4];
        var red = (byte)Math.Clamp(definition.R, 0, 255);
        var green = (byte)Math.Clamp(definition.G, 0, 255);
        var blue = (byte)Math.Clamp(definition.B, 0, 255);
        var alpha = (byte)Math.Clamp(definition.A, 0, 255);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = red;
            pixels[i + 1] = green;
            pixels[i + 2] = blue;
            pixels[i + 3] = alpha;
        }
        return new TextureData
        {
            Width = definition.Width,
            Height = definition.Height,
            Pixels = pixels
        };
    }
}
