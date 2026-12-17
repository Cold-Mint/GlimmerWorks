using GlimmerWorks.Visual.Attributes;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Mods.assetsParser;

[UsedImplicitly]
[AssetsPaster("shader_frag")]
public class FragmentShaderAssetsParser : ShaderAssetsParser
{
    public override string GetFileTypeName()
    {
        return "frag";
    }

    protected override bool IsVertexShader()
    {
        return false;
    }
}