using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.Save;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using Myra.Events;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Game.Widgets.Label;

namespace GlimmerWorks.Game.Scene;

/// <summary>
/// <para>SaveListScene</para>
/// <para>存档列表。当前使用单存档槽位。</para>
/// </summary>
public class SaveListScene(GameAppContext appContext) : BaseScene(appContext)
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

        BuildUi();
    }

    private void BuildUi()
    {
        var panel = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        var card = new Panel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MinWidth = 680,
            Padding = new Thickness(36, 28),
            Background = new RoundedCornersSolidBrush(new FSColor(255, 255, 255)) { Radius = 16 }
        };
        panel.Widgets.Add(card);

        var content = new VerticalStackPanel { Spacing = 16 };
        card.Widgets.Add(content);
        content.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["Save List"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextAlign = TextHorizontalAlignment.Left
        });

        var slots = SaveGameService.ListSlots(AppContext);
        if (slots.Count > 0)
        {
            var saveStack = new VerticalStackPanel { Spacing = 8 };
            foreach (var slot in slots)
            {
                var saveButton = new FilledButton(AppContext.Theme, FormatSaveLabel(slot.Manifest))
                {
                    MinWidth = 560
                };
                saveButton.Click += (_, _) => LoadSave(slot);
                saveStack.Widgets.Add(saveButton);
            }

            content.Widgets.Add(new ScrollViewer
            {
                Content = saveStack,
                MaxHeight = 520,
                ShowVerticalScrollBar = true,
                ShowHorizontalScrollBar = false
            });
        }
        else
        {
            content.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = AppContext.Localizer["No saves"].Value,
                TextAlign = TextHorizontalAlignment.Left
            });
        }

        var buttonRow = new HorizontalStackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var newGameButton = new OutlinedButton(AppContext.Theme,
            AppContext.Localizer["New Game"].Value);
        newGameButton.Click += NewGameButtonOnClick;
        buttonRow.Widgets.Add(newGameButton);

        var backButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Back"].Value);
        backButton.Click += BackButtonOnClick;
        buttonRow.Widgets.Add(backButton);

        content.Widgets.Add(buttonRow);
        SetWidget(panel);
    }

    private string FormatSaveLabel(SaveManifest manifest)
    {
        var name = string.IsNullOrWhiteSpace(manifest.WorldName)
            ? AppContext.Localizer["Unnamed World"].Value
            : manifest.WorldName;
        var time = manifest.UpdatedAtUtcTicks > 0
            ? new DateTime(manifest.UpdatedAtUtcTicks, DateTimeKind.Utc).ToLocalTime()
                .ToString("yyyy-MM-dd HH:mm")
            : "-";
        return $"{name}    Seed: {manifest.Seed}    Dimensions: {manifest.Dimensions.Count}    {time}";
    }

    private void LoadSave(SaveSlotInfo slot)
    {
        var loaded = SaveGameService.Load(AppContext, slot.SlotId);
        if (loaded == null)
        {
            LogCat.Error($"[Save] slot '{slot.SlotId}' could not be loaded.");
            return;
        }

        var manifest = loaded.Manifest;
        var dimension = AppContext.DataRepository.Get<DimensionResource>(new ResourceRef
        {
            RequesterPackId = manifest.ActiveDimensionPackId,
            TargetPackId = manifest.ActiveDimensionPackId,
            ResourceType = "dimension",
            ResourceId = manifest.ActiveDimensionResourceId
        });
        if (dimension == null)
        {
            LogCat.Error(
                $"[Save] dimension '{manifest.ActiveDimensionPackId}:{manifest.ActiveDimensionResourceId}' was not found.");
            return;
        }

        var settings = new WorldSettings
        {
            WorldName = manifest.WorldName,
            Seed = manifest.Seed,
            Width = manifest.Width,
            Height = manifest.Height
        };
        AppContext.SceneStack.AddTask(new SceneStackTask
        {
            Type = StackType.Replace,
            Scene = new GameScene(AppContext, dimension, settings, loaded)
        });
    }

    private void NewGameButtonOnClick(object sender, MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(new SceneStackTask
        {
            Type = StackType.Push,
            Scene = new CreateWorldScene(AppContext)
        });
    }

    private void BackButtonOnClick(object sender, MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(new SceneStackTask { Type = StackType.Pop });
    }
}
