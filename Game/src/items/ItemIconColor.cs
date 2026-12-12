using FontStashSharp;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Returns a representative color for an item's first material, ignoring transparent pixels.</para>
/// <para>返回物品第一个材质的代表色，并忽略透明像素。</para>
/// </summary>
public static class ItemIconColor
{
    public static FSColor Get(GameAppContext appContext, BaseItem? item)
    {
        if (item == null)
        {
            return new FSColor(70, 70, 70, 255);
        }

        return Get(appContext, item.GetMaterialLayers());
    }

    public static FSColor Get(GameAppContext appContext, IReadOnlyList<MaterialLayer> materialLayers)
    {
        if (materialLayers.Count == 0)
        {
            return new FSColor(128, 128, 128, 255);
        }

        var material = appContext.AssetsPackManager
            .FindAsset<Material>(appContext, materialLayers[0].Material).Result;
        var pixels = material?.Texture?.Pixels;
        if (pixels is not { Length: >= 4 })
        {
            return new FSColor(128, 128, 128, 255);
        }

        long red = 0;
        long green = 0;
        long blue = 0;
        long weight = 0;
        for (var index = 0; index + 3 < pixels.Length; index += 4)
        {
            var alpha = pixels[index + 3];
            if (alpha == 0)
            {
                continue;
            }

            red += (long)pixels[index] * alpha;
            green += (long)pixels[index + 1] * alpha;
            blue += (long)pixels[index + 2] * alpha;
            weight += alpha;
        }

        if (weight == 0)
        {
            return new FSColor(128, 128, 128, 255);
        }

        return new FSColor((byte)(red / weight), (byte)(green / weight), (byte)(blue / weight), (byte)255);
    }
}
