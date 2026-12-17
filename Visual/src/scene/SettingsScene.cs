using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Core.Configuration;
using GlimmerWorks.Visual.Ui.Settings;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Scene;

/// <summary>
/// <para>SettingsScene</para>
/// <para>根据配置类上的 PreferenceAttribute 动态生成设置页面。</para>
/// </summary>
public class SettingsScene(GameAppContext appContext) : BaseScene(appContext)
{
    private readonly Label _statusLabel = new(appContext.Theme)
    {
        Font = appContext.Theme.GetFont(ThemeFontKind.Small),
        HorizontalAlignment = HorizontalAlignment.Left
    };

    public override void OnCreate()
    {
        base.OnCreate();

        var groups = PreferenceScanner.Scan(AppContext.GameConfig);

        var panel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        var card = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 900,
            MaxHeight = 900,
            Padding = new Thickness(36, 28),
            Background = new RoundedCornersSolidBrush(new FSColor(255, 255, 255)) { Radius = 16 }
        };
        panel.Widgets.Add(card);

        var content = new VerticalStackPanel { Spacing = 16 };
        card.Widgets.Add(content);

        content.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["Settings"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextAlign = TextHorizontalAlignment.Left
        });

        var settingsStack = new VerticalStackPanel { Spacing = 18 };
        var scrollViewer = new ScrollViewer
        {
            Content = settingsStack,
            MinHeight = 320,
            MaxHeight = 520,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        if (groups.Count == 0)
        {
            settingsStack.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["No settings available"].Value,
                TextAlign = TextHorizontalAlignment.Left
            });
        }
        else
        {
            foreach (var group in groups)
            {
                settingsStack.Widgets.Add(new Label(AppContext.Theme)
                {
                    Text = AppContext.Localizer[group.LabelKey].Value,
                    Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
                    TextAlign = TextHorizontalAlignment.Left,
                    Margin = new Thickness(0, 8, 0, 0)
                });

                foreach (var entry in group.Items)
                {
                    settingsStack.Widgets.Add(CreatePreferenceRow(entry));
                }
            }
        }

        content.Widgets.Add(scrollViewer);
        content.Widgets.Add(_statusLabel);

        var buttonRow = new HorizontalStackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0),
            MinHeight = AppContext.Theme.MinHeight * 2
        };

        var backButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Back"].Value)
        {
            MinHeight = AppContext.Theme.MinHeight * 2
        };
        backButton.Click += BackButtonOnClick;
        buttonRow.Widgets.Add(backButton);

        var saveButton = new FilledButton(AppContext.Theme, AppContext.Localizer["Save"].Value)
        {
            MinHeight = AppContext.Theme.MinHeight * 2
        };
        saveButton.Click += SaveButtonOnClick;
        buttonRow.Widgets.Add(saveButton);

        content.Widgets.Add(buttonRow);
        SetWidget(panel);
    }

    private Widget CreatePreferenceRow(PreferenceEntry entry)
    {
        var row = new HorizontalStackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        row.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer[entry.LabelKey].Value,
            MinWidth = 280,
            TextAlign = TextHorizontalAlignment.Left
        });

        var editor = PreferenceWidgetFactory.Create(AppContext, entry, ShowError);
        editor.HorizontalAlignment = HorizontalAlignment.Stretch;
        row.Widgets.Add(editor);

        if (entry.RestartRequired)
        {
            row.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["Restart required"].Value,
                Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
                TextColor = AppContext.Theme.Warn
            });
        }

        return row;
    }

    private void SaveButtonOnClick(object sender, MyraEventArgs e)
    {
        if (AppContext.SavePreferences())
        {
            _statusLabel.Text = AppContext.Localizer["Settings saved"].Value;
            _statusLabel.TextColor = AppContext.Theme.OnSurface;
            return;
        }

        ShowError(AppContext.Localizer["Failed to save settings"].Value);
    }

    private void BackButtonOnClick(object sender, MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(new SceneStackTask { Type = StackType.Pop });
    }

    private void ShowError(string message)
    {
        _statusLabel.Text = message;
        _statusLabel.TextColor = AppContext.Theme.Error;
    }
}
