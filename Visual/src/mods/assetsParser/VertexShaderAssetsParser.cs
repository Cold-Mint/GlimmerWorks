using GlimmerWorks.Visual.Attributes;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Mods.assetsParser;

/// <summary>
/// <para>VertexShaderAssetsParser</para>
/// <para>顶点着色器资源解析器</para>
/// </summary>
[UsedImplicitly]
[AssetsPaster("shader_vert")]
public class VertexShaderAssetsParser : ShaderAssetsParser
{
    public override string GetFileTypeName()
    {
        return "vert";
    }

    protected override bool IsVertexShader()
    {
        return true;
    }
}