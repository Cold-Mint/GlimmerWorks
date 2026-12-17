using FontStashSharp;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Ui;

/// <summary>
/// <para>Shared modal dialogs for every scene.</para>
/// <para>供所有场景使用的通用模态对话框。</para>
/// </summary>
public sealed class GameDialogService(GameAppContext appContext)
{
    /// <summary>
    /// <para>Show a confirmation dialog above the current scene.</para>
    /// <para>在当前场景上方显示确认对话框。</para>
    /// </summary>
    public bool ShowConfirm(string title, string message, string confirmText, string cancelText,
        Action onConfirm, Action? onCancel = null)
    {
        var desktop = appContext.Ui?.Desktop;
        if (desktop == null)
        {
            return false;
        }

        var theme = appContext.Theme;
        var messageLabel = new Label(theme)
        {
            Text = message,
            Font = theme.GetFont(ThemeFontKind.Normal),
            TextColor = theme.OnSurface,
            TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Left,
            MinHeight = 0,
            Padding = new Thickness(8, 4)
        };

        var dialog = Dialog.CreateMessageBox(title, messageLabel);
        dialog.TitleFont = theme.GetFont(ThemeFontKind.Small);
        dialog.TitleTextColor = theme.OnSurface;
        dialog.Width = 620;
        dialog.Background = new RoundedCornersSolidBrush(new FSColor(255, 255, 255))
            { Radius = theme.Radius };
        dialog.TitlePanel.Background = new SolidBrush(new FSColor(245, 245, 250));

        var confirmButton = new FilledButton(theme, confirmText);
        var cancelButton = new OutlinedButton(theme, cancelText);
        var buttonPanel = dialog.ButtonOk.Parent as HorizontalStackPanel;
        dialog.ButtonOk.RemoveFromParent();
        dialog.ButtonCancel.RemoveFromParent();
        if (buttonPanel != null)
        {
            buttonPanel.Widgets.Add(confirmButton);
            buttonPanel.Widgets.Add(cancelButton);
        }

        confirmButton.Click += (_, _) =>
        {
            dialog.Result = true;
            dialog.Close();
        };
        cancelButton.Click += (_, _) =>
        {
            dialog.Result = false;
            dialog.Close();
        };

        dialog.Closed += (_, _) =>
        {
            if (dialog.Result)
            {
                onConfirm();
            }
            else
            {
                onCancel?.Invoke();
            }
        };

        dialog.ShowModal(desktop);
        return true;
    }
}
