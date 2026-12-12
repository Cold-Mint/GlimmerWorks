using FontStashSharp;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Items;
using Myra;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using Rectangle = System.Drawing.Rectangle;
using GlimmerWorks.Engine.Items;

namespace GlimmerWorks.Game.Ui;

/// <summary>
/// <para>Creates item icon widgets by compositing every material layer of an item.</para>
/// <para>通过叠加物品的全部材质图层来创建图标控件。</para>
/// </summary>
public static class ItemIconFactory
{
    private readonly record struct IconSource(TextureRegion? Region, FSColor Color);

    private static readonly Dictionary<string, IconSource> TextureCache = [];

    /// <summary>
    /// <para>Create an icon widget, or <c>null</c> for an empty stack.</para>
    /// <para>创建图标控件；空堆叠返回 <c>null</c>。</para>
    /// </summary>
    public static Widget? Create(GameAppContext appContext, BaseItem? item, int size)
    {
        return item == null ? null : Create(appContext, item.GetMaterialLayers(), size);
    }

    /// <summary>
    /// <para>Create an icon widget from an explicit material layer list.</para>
    /// <para>使用显式的材质图层列表创建图标控件。</para>
    /// </summary>
    public static Widget? Create(GameAppContext appContext, IReadOnlyList<MaterialLayer> materialLayers,
        int size)
    {
        if (materialLayers.Count == 0)
        {
            return CreateColorPanel(new FSColor(128, 128, 128, 255), size);
        }

        var scale = size / (float)EngineConstant.TilePixelSize;
        var panel = new Panel
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var rendered = false;
        foreach (var layer in materialLayers)
        {
            var source = GetIconSource(appContext, layer.Material);
            if (source.Region == null)
            {
                continue;
            }

            panel.Widgets.Add(new Image
            {
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Left = (int)MathF.Round(layer.OffsetPixels.X * scale),
                Top = (int)MathF.Round(layer.OffsetPixels.Y * scale),
                Renderable = source.Region,
                Color = source.Color,
                ResizeMode = ImageResizeMode.Stretch
            });
            rendered = true;
        }

        return rendered
            ? panel
            : CreateColorPanel(ItemIconColor.Get(appContext, materialLayers), size);
    }

    private static Panel CreateColorPanel(FSColor color, int size)
    {
        return new Panel
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Background = new SolidBrush(color)
        };
    }

    private static IconSource GetIconSource(GameAppContext appContext, ResourceRef materialReference)
    {
        var key = $"{materialReference.TargetPackId}:{materialReference.ResourceId}";
        if (TextureCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var material = appContext.AssetsPackManager.FindAsset<Material>(appContext, materialReference).Result;
        var region = CreateTextureRegion(material?.Texture);
        var tint = material?.Tint;
        var color = tint is { } value
            ? new FSColor(value.R, value.G, value.B, value.A)
            : FSColor.White;
        var source = new IconSource(region, color);
        TextureCache[key] = source;
        return source;
    }

    private static TextureRegion? CreateTextureRegion(TextureData? texture)
    {
        if (texture == null || texture.Width <= 0 || texture.Height <= 0)
        {
            return null;
        }

        var textureManager = MyraEnvironment.Platform.Renderer.TextureManager;
        var uiTexture = textureManager.CreateTexture(texture.Width, texture.Height);
        textureManager.SetTextureData(uiTexture,
            new Rectangle(0, 0, texture.Width, texture.Height), texture.Pixels);
        return new TextureRegion(uiTexture);
    }
}
