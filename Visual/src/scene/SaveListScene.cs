using FontStashSharp;
using FontStashSharp.RichText;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Core.World;
using GlimmerWorks.Visual.Save;
using GlimmerWorks.Visual.Ui.Theme;
using GlimmerWorks.Visual.Widgets;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Label = GlimmerWorks.Visual.Widgets.Label;

namespace GlimmerWorks.Visual.Scene;

/// <summary>
/// <para>SaveListScene</para>
/// <para>存档列表。支持搜索、选择、载入、删除和新建存档。</para>
/// </summary>
public class SaveListScene(GameAppContext appContext) : BaseScene(appContext)
{
    private readonly List<SaveSlotInfo> _allSlots = [];

    private bool _resumedOnce;
    private SaveSlotInfo? _selectedSlot;

    private VerticalStackPanel? _saveStack;
    private InputText? _searchInput;
    private FilledButton? _loadButton;
    private OutlinedButton? _deleteButton;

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
            MinWidth = 900,
            Padding = new Thickness(36, 28),
            Background = new RoundedCornersSolidBrush(new FSColor(255, 255, 255)) { Radius = 16 }
        };
        panel.Widgets.Add(card);

        var content = new VerticalStackPanel
        {
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Top
        };
        card.Widgets.Add(content);
        content.Widgets.Add(new Label(AppContext.Theme)
        {
            Text = AppContext.Localizer["Save List"].Value,
            Font = AppContext.Theme.GetFont(ThemeFontKind.Large),
            TextAlign = TextHorizontalAlignment.Left
        });

        _searchInput = new InputText(AppContext.Theme)
        {
            HintText = AppContext.Localizer["Search saves"].Value,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _searchInput.TextChanged += (_, _) => RefreshSaveRows();
        content.Widgets.Add(_searchInput);

        _saveStack = new VerticalStackPanel { Spacing = 8 };
        content.Widgets.Add(new ScrollViewer
        {
            Content = _saveStack,
            MinHeight = 180,
            MaxHeight = 300,
            ShowVerticalScrollBar = true,
            ShowHorizontalScrollBar = false
        });

        var actionRow = new HorizontalStackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        _loadButton = new FilledButton(AppContext.Theme, AppContext.Localizer["Load"].Value);
        _loadButton.Click += LoadButtonOnClick;
        actionRow.Widgets.Add(_loadButton);
        _deleteButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Delete"].Value);
        _deleteButton.Click += DeleteButtonOnClick;
        actionRow.Widgets.Add(_deleteButton);

        var actionSection = new VerticalStackPanel { Spacing = 8 };
        actionSection.Widgets.Add(actionRow);

        var buttonRow = new HorizontalStackPanel
        {
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var refreshButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Refresh"].Value);
        refreshButton.Click += (_, _) => RefreshSlots();
        buttonRow.Widgets.Add(refreshButton);

        var newGameButton = new OutlinedButton(AppContext.Theme,
            AppContext.Localizer["New Game"].Value);
        newGameButton.Click += NewGameButtonOnClick;
        buttonRow.Widgets.Add(newGameButton);

        var backButton = new OutlinedButton(AppContext.Theme, AppContext.Localizer["Back"].Value);
        backButton.Click += BackButtonOnClick;
        buttonRow.Widgets.Add(backButton);

        actionSection.Widgets.Add(buttonRow);
        content.Widgets.Add(actionSection);
        SetWidget(panel);
        RefreshSlots();
    }

    private void RefreshSlots(string? preferredSlotId = null)
    {
        var selection = preferredSlotId ?? _selectedSlot?.SlotId;
        _allSlots.Clear();
        _allSlots.AddRange(SaveGameService.ListSlots(AppContext));
        _selectedSlot = selection == null
            ? null
            : _allSlots.FirstOrDefault(slot => slot.SlotId == selection);
        RefreshSaveRows();
    }

    private void RefreshSaveRows()
    {
        if (_saveStack == null)
        {
            return;
        }

        var search = _searchInput?.Text?.Trim() ?? string.Empty;
        _saveStack.Widgets.Clear();

        var filtered = _allSlots
            .Where(slot => MatchesSearch(slot, search))
            .ToArray();
        if (_selectedSlot != null && filtered.All(slot => slot.SlotId != _selectedSlot.SlotId))
        {
            _selectedSlot = null;
        }

        if (filtered.Length == 0)
        {
            _saveStack.Widgets.Add(new Label(AppContext.Theme)
            {
                Text = _allSlots.Count == 0
                    ? AppContext.Localizer["No saves"].Value
                    : AppContext.Localizer["No matching saves"].Value,
                TextAlign = TextHorizontalAlignment.Left
            });
        }
        else
        {
            foreach (var slot in filtered)
            {
                _saveStack.Widgets.Add(CreateSaveRow(slot,
                    _selectedSlot != null && _selectedSlot.SlotId == slot.SlotId));
            }
        }

        UpdateSelectionUi();
    }

    private Button CreateSaveRow(SaveSlotInfo slot, bool selected)
    {
        var theme = AppContext.Theme;
        var title = new Label(theme)
        {
            Text = GetSaveName(slot.Manifest),
            Font = theme.GetFont(ThemeFontKind.Small),
            TextColor = selected ? theme.OnPrimary : theme.OnSurface,
            TextAlign = TextHorizontalAlignment.Left,
            MinHeight = 0
        };
        var details = new Label(theme)
        {
            Text = FormatSaveLabel(slot.Manifest),
            Font = theme.GetFont(ThemeFontKind.Tiny),
            TextColor = selected ? new FSColor(235, 230, 250) : new FSColor(100, 100, 110),
            TextAlign = TextHorizontalAlignment.Left,
            MinHeight = 0
        };
        var content = new VerticalStackPanel { Spacing = 2 };
        content.Widgets.Add(title);
        content.Widgets.Add(details);

        var button = new Button
        {
            Content = content,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinWidth = 0,
            MinHeight = 0,
            Padding = new Thickness(12, 8),
            AcceptsKeyboardFocus = false,
            Background = new SolidBrush(selected
                ? theme.Primary
                : new FSColor(245, 245, 250)),
            OverBackground = new SolidBrush(selected
                ? theme.PrimaryOver()
                : new FSColor(235, 235, 242)),
            PressedBackground = new SolidBrush(selected
                ? theme.PrimaryPressed()
                : new FSColor(225, 225, 235))
        };
        button.Click += (_, _) => SelectSlot(slot);
        return button;
    }

    private void SelectSlot(SaveSlotInfo slot)
    {
        _selectedSlot = slot;
        RefreshSaveRows();
    }

    private void UpdateSelectionUi()
    {
        var hasSelection = _selectedSlot != null;
        if (_loadButton != null)
        {
            _loadButton.Enabled = hasSelection;
        }

        if (_deleteButton != null)
        {
            _deleteButton.Enabled = hasSelection;
        }
    }

    private bool MatchesSearch(SaveSlotInfo slot, string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return true;
        }

        return GetSaveName(slot.Manifest).Contains(term, StringComparison.OrdinalIgnoreCase) ||
               FormatSaveLabel(slot.Manifest).Contains(term, StringComparison.OrdinalIgnoreCase) ||
               slot.SlotId.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    private string GetSaveName(SaveManifest manifest)
    {
        return string.IsNullOrWhiteSpace(manifest.WorldName)
            ? AppContext.Localizer["Unnamed World"].Value
            : manifest.WorldName;
    }

    private string FormatSaveLabel(SaveManifest manifest)
    {
        var time = manifest.UpdatedAtUtcTicks > 0
            ? new DateTime(manifest.UpdatedAtUtcTicks, DateTimeKind.Utc).ToLocalTime()
                .ToString("yyyy-MM-dd HH:mm")
            : "-";
        return $"Seed: {manifest.Seed}    Dimensions: {manifest.Dimensions.Count}    {time}";
    }

    private void LoadButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
    {
        if (_selectedSlot != null)
        {
            LoadSave(_selectedSlot);
        }
    }

    private void DeleteButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
    {
        if (_selectedSlot is not { } slot)
        {
            return;
        }

        AppContext.Dialogs.ShowConfirm(
            AppContext.Localizer["Delete"].Value,
            AppContext.Localizer["Confirm delete save"].Value,
            AppContext.Localizer["Delete"].Value,
            AppContext.Localizer["Cancel"].Value,
            () => DeleteSlot(slot));
    }

    private void DeleteSlot(SaveSlotInfo slot)
    {
        if (SaveGameService.Delete(AppContext, slot.SlotId))
        {
            if (_selectedSlot?.SlotId == slot.SlotId)
            {
                _selectedSlot = null;
            }

            RefreshSlots();
            if (_allSlots.Count == 0)
            {
                AppContext.SceneStack.AddTask(new SceneStackTask
                {
                    Type = StackType.Replace,
                    Scene = new CreateWorldScene(AppContext)
                });
            }
        }
        else
        {
            LogCat.Error($"[Save] failed to delete slot='{slot.SlotId}'.");
        }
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

    private void NewGameButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(new SceneStackTask
        {
            Type = StackType.Push,
            Scene = new CreateWorldScene(AppContext)
        });
    }

    private void BackButtonOnClick(object sender, Myra.Events.MyraEventArgs e)
    {
        AppContext.SceneStack.AddTask(new SceneStackTask { Type = StackType.Pop });
    }
}
