using System.Reflection;
using GlimmerWorks.Visual.Save;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Scene;

public class MainScene(GameAppContext appContext) : BaseScene(appContext)
{
    private bool _resumedOnce;

    public override void OnCreate()
    {
        base.OnCreate();
        BuildUi();
    }

    public override void OnResumeScene()
    {
        base.OnResumeScene();
        if (!_resumedOnce)
        {
            _resumedOnce = true;
            return;
        }

        // The save slot may have been created or overwritten while the game scene was open.
        // 返回主菜单时刷新，使“开始游戏”能根据存档存在与否选择正确入口。
        BuildUi();
    }

    private void BuildUi()
    {
        var panel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var buttonStack = new VerticalStackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Top = 80
        };

        var startButton = new FilledButton(AppContext.Theme, AppContext.Localizer["Start Game"].Value);
        startButton.Click += StartButtonOnClick;
        buttonStack.Widgets.Add(startButton);
        var settingsButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Settings"].Value);
        settingsButton.Click += SettingsButtonOnClick;
        buttonStack.Widgets.Add(settingsButton);
        var exitButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Exit Game"].Value);
        exitButton.Click += ExitButtonOnClick;
        buttonStack.Widgets.Add(exitButton);

        panel.Widgets.Add(buttonStack);

        var copyrightLabel = new Label(AppContext.Theme)
        {
            Text = GetCopyright(),
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(16, 0, 0, 16)
        };
        panel.Widgets.Add(copyrightLabel);

        var versionLabel = new Label(AppContext.Theme)
        {
            Text = GetGameVersion(),
            Font = AppContext.Theme.GetFont(ThemeFontKind.Small),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 16, 16, 0)
        };
        panel.Widgets.Add(versionLabel);

        var linksStack = new HorizontalStackPanel
        {
            Spacing = 20,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 16, 16)
        };

        foreach (var link in AppContext.GameConfig.Links)
        {
            var linkLabel = new HyperlinkLabel(theme: AppContext.Theme)
                { Link = link, Font = AppContext.Theme.GetFont(ThemeFontKind.Small) };
            linksStack.Widgets.Add(linkLabel);
        }

        panel.Widgets.Add(linksStack);
        SetWidget(panel);
    }

    private static string GetCopyright()
    {
        const int copyrightStartYear = 2025;
        var currentYear = Math.Max(DateTime.Now.Year, copyrightStartYear);
        return currentYear == copyrightStartYear
            ? $"Copyright (C) {copyrightStartYear} Cold-Mint"
            : $"Copyright (C) {copyrightStartYear}-{currentYear} Cold-Mint";
    }

    private static string GetGameVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var info = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (!string.IsNullOrWhiteSpace(info))
        {
            var plusIndex = info.IndexOf('+');
            if (plusIndex >= 0)
                info = info[..plusIndex];

            return $"v{info}";
        }

        var ver = assembly.GetName().Version;
        return ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "v0.0.0";
    }

    private void ExitButtonOnClick(object sender, MyraEventArgs e)
    {
        var shown = AppContext.Dialogs.ShowConfirm(
            AppContext.Localizer["Exit Game"].Value,
            AppContext.Localizer["Confirm exit game"].Value,
            AppContext.Localizer["Exit Game"].Value,
            AppContext.Localizer["Cancel"].Value,
            () => AppContext.SceneStack.AddTask(
                new SceneStackTask { Type = StackType.Pop }));
        if (!shown)
        {
            AppContext.SceneStack.AddTask(new SceneStackTask { Type = StackType.Pop });
        }
    }

    private void StartButtonOnClick(object sender, MyraEventArgs e)
    {
        BaseScene scene = SaveGameService.HasSave(AppContext)
            ? new SaveListScene(AppContext)
            : new CreateWorldScene(AppContext);
        AppContext.SceneStack.AddTask(
            new SceneStackTask { Type = StackType.Push, Scene = scene });
    }

    private void SettingsButtonOnClick(object sender, MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(
            new SceneStackTask { Type = StackType.Push, Scene = new SettingsScene(AppContext) });
    }
}