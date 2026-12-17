using FontStashSharp.RichText;
using GlimmerWorks.Visual.Ui.Theme;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace GlimmerWorks.Visual.Widgets;

public sealed class OutlinedButton : Button
{
    public OutlinedButton(GameTheme theme, string text)
    {
        Background = new RoundedCornersHollowBrush(theme.Primary, GameTheme.Transparent, theme.BorderWidth)
            { Radius = theme.Radius };
        OverBackground = new RoundedCornersHollowBrush(theme.PrimaryOver(), GameTheme.Transparent, theme.BorderWidth)
            { Radius = theme.Radius };
        PressedBackground = new RoundedCornersHollowBrush(theme.PrimaryPressed(), GameTheme.Transparent, theme.BorderWidth)
            { Radius = theme.Radius };
        MouseCursor = MouseCursorType.Hand;
        Content = new Myra.Graphics2D.UI.Label
        {
            Text = text,
            TextColor = theme.Primary,
            Padding = theme.ButtonPadding,
            Font = theme.GetFont(ThemeFontKind.Normal),
            TextAlign = TextHorizontalAlignment.Center,
            MinHeight = theme.MinHeight,
            MinWidth = theme.ButtonMinWidth,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }
}