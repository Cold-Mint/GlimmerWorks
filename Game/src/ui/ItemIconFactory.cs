using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Items;
using Myra;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;
using Rectangle = System.Drawing.Rectangle;

namespace GlimmerWorks.Game.Ui;

/// <summary>
/// <para>Creates item icon widgets from the first material in an item stack.</para>
/// <para>根据物品堆叠的第一个材质创建图标控件。</para>
/// </summary>
public static class ItemIconFactory
{
    private static readonly Dictionary<string, TextureRegion?> TextureCache = [];

    /// <summary>
    /// <para>Create an icon widget, or <c>null</c> for an empty stack.</para>
    /// <para>创建图标控件；空堆叠返回 <c>null</c>。</para>
    /// </summary>
    public static Widget? Create(GameAppContext appContext, ItemStack? stack, int size)
    {
        if (stack == null)
        {
            return null;
        }

        var region = GetTextureRegion(appContext, stack);
        if (region != null)
        {
            return new Image
            {
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Renderable = region,
                ResizeMode = ImageResizeMode.Stretch
            };
        }

        return new Panel
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Background = new SolidBrush(ItemIconColor.Get(appContext, stack))
        };
    }

    private static TextureRegion? GetTextureRegion(GameAppContext appContext, ItemStack stack)
    {
        var materials = ItemAssembly.GetMaterialList(appContext, stack);
        if (materials.Count == 0)
        {
            return null;
        }

        var materialReference = materials[0];
        var key = $"{materialReference.TargetPackId}:{materialReference.ResourceId}";
        if (TextureCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var material = appContext.AssetsPackManager.FindAsset<Material>(appContext, materialReference).Result;
        var region = CreateTextureRegion(material?.Texture);
        TextureCache[key] = region;
        return region;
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
