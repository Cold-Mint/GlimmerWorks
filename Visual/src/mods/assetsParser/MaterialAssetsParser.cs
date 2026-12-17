using GlimmerWorks.Core;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Visual.Attributes;
using GlimmerWorks.Visual.Graphics;
using GlimmerWorks.Visual.Graphics.Pipeline;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Mods.assetsParser;

/// <summary>
/// <para>MaterialAssetsParser</para>
/// <para>材质资源解析器。</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("material")]
public class MaterialAssetsParser : BaseAssetsParser<Material>
{
    public override string GetFolderName()
    {
        return "materials";
    }

    public override string GetFileTypeName()
    {
        return "material.toml";
    }

    public override Material? Parser(GameAppContext appContext, FileEntry fileEntry, string requesterPackId)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }
        var definition = appContext.VirtualFileSystem.ReadToml<MaterialDefinition>(path, new PackContext
        {
            AppContext = appContext,
            RequesterPackId = requesterPackId
        });
        if (definition == null)
        {
            LogCat.Error($"Failed to read material: {path.Path}");
            return null;
        }

        var texture = Resolve<TextureData>(appContext, definition.Texture, ResourceType.Texture,
            requesterPackId);
        if (texture == null)
        {
            LogCat.Error($"Material '{path.Path}' has no valid texture.");
            return null;
        }

        var pipeline = Resolve<GraphicsPipeline>(appContext, definition.Pipeline, ResourceType.Pipeline,
            requesterPackId);
        if (pipeline == null)
        {
            LogCat.Error($"Material '{path.Path}' has no valid pipeline.");
            return null;
        }

        var tint = ResolveTint(appContext, definition.Tint, requesterPackId, path.Path);
        var light = LightDefinitionResolver.Resolve(appContext, definition.Light, definition.LightRef,
            requesterPackId, $"Material '{path.Path}'");

        return new Material
        {
            Texture = texture,
            Pipeline = pipeline,
            Tint = tint,
            Light = light
        };
    }

    private static GlimmerWorks.Core.Mods.Color? ResolveTint(GameAppContext appContext,
        ResourceRef? reference, string requesterPackId, string materialPath)
    {
        if (reference == null || string.IsNullOrWhiteSpace(reference.ResourceId))
        {
            return null;
        }

        reference.RequesterPackId = requesterPackId;
        if (string.IsNullOrWhiteSpace(reference.ResourceType))
        {
            reference.ResourceType = ResourceType.Color;
        }

        var result = appContext.AssetsPackManager.FindAsset<ColorAsset>(appContext, reference);
        if (!result.Exist || result.Result == null)
        {
            LogCat.Error($"Material '{materialPath}': failed to resolve tint color '{reference.ResourceId}'.");
            return null;
        }

        return result.Result.ToColor();
    }


    private static T? Resolve<T>(GameAppContext appContext, ResourceRef? reference, string defaultResourceType,
        string requesterPackId)
    {
        if (reference == null || string.IsNullOrWhiteSpace(reference.ResourceId))
        {
            return default;
        }

        reference.RequesterPackId = requesterPackId;
        if (string.IsNullOrWhiteSpace(reference.ResourceType))
        {
            reference.ResourceType = defaultResourceType;
        }

        var result = appContext.AssetsPackManager.FindAsset<T>(appContext, reference);
        return result.Exist ? result.Result : default;
    }
}