using System.Collections.ObjectModel;
using FontStashSharp;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Ui.Tooltip;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Tomlyn;

namespace GlimmerWorks.Visual.Ui;

public static class TooltipCreator
{
    private static readonly List<Label> RainbowLabelList = [];
    private static readonly ReadOnlyCollection<Label> RainbowLabelView = RainbowLabelList.AsReadOnly();

    internal static IReadOnlyList<Label> RainbowLabels => RainbowLabelView;

    private static void ClearRainbowLabels()
    {
        RainbowLabelList.Clear();
    }

    private static void AddRainbowLabel(Label label)
    {
        RainbowLabelList.Add(label);
    }

    /// <summary>
    /// <para>Build the tooltip widget for <paramref name="source"/>.</para>
    /// <para>为 <paramref name="source"/> 构建 Tooltip 控件。</para>
    /// </summary>
    public static Widget Create(Widget source, GameTheme theme)
    {
        ClearRainbowLabels();
        var content = new VerticalStackPanel { Spacing = 2 };
        var panel = new Panel
        {
            // Myra identifies the owning widget by Tooltip.Tag when hiding on MouseLeft.
            // 离开控件时 Myra 会通过 Tooltip.Tag 判断 Tooltip 的归属并隐藏它。
            Tag = source,
            Background = new SolidBrush(new FSColor(20, 20, 24, 240)),
            Padding = new Thickness(8, 4),
            Widgets = { content }
        };
        var tooltip = source.Tooltip;
        if (!string.IsNullOrEmpty(tooltip) &&
            tooltip.StartsWith(AdvancedTooltipData.Prefix, StringComparison.Ordinal))
        {
            var toml = tooltip[AdvancedTooltipData.Prefix.Length..];
            try
            {
                var data = TomlSerializer.Deserialize<AdvancedTooltipData>(toml);
                if (data != null && AdvancedTooltipDataToWidget(data, content.Widgets, theme))
                {
                    return panel;
                }
            }
            catch (Exception exception)
            {
                LogCat.Error(exception.ToString());
            }
        }

        content.Widgets.Add(new Label
        {
            Text = tooltip ?? string.Empty,
            Font = theme.GetFont(ThemeFontKind.Small),
            MinHeight = 0
        });
        return panel;
    }

    private static bool AdvancedTooltipDataToWidget(AdvancedTooltipData advancedTooltipData,
        IList<Widget> widgets, GameTheme theme)
    {
        var count = advancedTooltipData.AdvancedTooltipItemList.Count;
        if (count == 0)
        {
            return false;
        }

        var horizontalStackPanel = new HorizontalStackPanel();
        foreach (var advancedTooltipItem in advancedTooltipData.AdvancedTooltipItemList)
        {
            var text = advancedTooltipItem.Text;
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            var label = new Label
            {
                Text = text,
                TextColor = GetColor(advancedTooltipItem.Style),
                Font = theme.GetFont(advancedTooltipItem.Size),
                MinHeight = 0
            };
            if (advancedTooltipItem.Style == TooltipTextStyle.RainBow)
            {
                AddRainbowLabel(label);
            }

            horizontalStackPanel.Widgets.Add(label);
            if (advancedTooltipItem.LineBreak)
            {
                widgets.Add(horizontalStackPanel);
                horizontalStackPanel = new HorizontalStackPanel();
            }
        }

        if (horizontalStackPanel.Widgets.Count > 0)
        {
            widgets.Add(horizontalStackPanel);
        }

        return true;
    }

    private static FSColor GetColor(TooltipTextStyle style)
    {
        return style switch
        {
            TooltipTextStyle.Positive or TooltipTextStyle.Uncommon => new FSColor(80, 220, 100),
            TooltipTextStyle.Negative => new FSColor(255, 80, 80),
            TooltipTextStyle.RainBow => new FSColor(255, 105, 180),
            TooltipTextStyle.Poor => new FSColor(160, 160, 160),
            TooltipTextStyle.Rare => new FSColor(80, 160, 255),
            TooltipTextStyle.Epic => new FSColor(200, 120, 255),
            TooltipTextStyle.Legendary => new FSColor(255, 170, 60),
            TooltipTextStyle.Mythic => new FSColor(255, 215, 0),
            _ => new FSColor(255, 255, 255)
        };
    }
}