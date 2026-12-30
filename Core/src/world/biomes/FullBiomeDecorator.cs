using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Mods.Resources.biomeDecorators;
using GlimmerWorks.Core.World.Chunks;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.World.Biomes;

/// <summary>
/// <para>FullBiomeDecorator</para>
/// <para>填充装饰器</para>
/// </summary>
/// <remarks>
///<para>This decorator will unconditionally fill each tile cell.</para>
///<para>这个装饰器会无条件的填充每个瓦片格子。</para>
/// </remarks>
[UsedImplicitly]
[BiomeDecorator<FullBiomeDecoratorResource>]
public class FullBiomeDecorator : IBiomeDecorator<FullBiomeDecoratorResource>
{
    public void Decorator(FullBiomeDecoratorResource biomeDecoratorResource,
        IReadOnlyList<BiomeBlockCell> biomeBlockCells)
    {
        foreach (var biomeBlockCell in biomeBlockCells)
        {
            biomeBlockCell.TileResourceRef = biomeDecoratorResource.TileResourceRef;
        }
    }
}