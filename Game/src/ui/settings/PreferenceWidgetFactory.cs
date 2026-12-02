using System.Globalization;
using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Configuration;
using GlimmerWorks.Game.Ui.Theme;
using GlimmerWorks.Game.Widgets;
using Myra.Graphics2D.UI;
using CheckBox = GlimmerWorks.Game.Widgets.CheckBox;
using InputText = GlimmerWorks.Game.Widgets.InputText;
using Label = GlimmerWorks.Game.Widgets.Label;
using ListView = GlimmerWorks.Game.Widgets.ListView;

namespace GlimmerWorks.Game.Ui.Settings;

/// <summary>
/// <para>PreferenceWidgetFactory</para>
/// <para>根据设置的编辑类型创建对应的 Myra 控件。</para>
/// </summary>
public static class PreferenceWidgetFactory
{
    public static Widget Create(GameAppContext appContext, PreferenceEntry entry, Action<string> onError)
    {
        var theme = appContext.Theme;
        var binding = new PreferenceBinding(entry);

        return entry.Editor switch
        {
            PreferenceEditor.Switch => CreateSwitch(theme, binding, onError),
            PreferenceEditor.InputText => CreateInputText(theme, binding, onError),
            PreferenceEditor.Number => CreateNumber(theme, binding, onError),
            PreferenceEditor.Enum => CreateEnum(appContext, binding, onError),
            PreferenceEditor.Flags => CreateFlags(appContext, binding, onError),
            _ => CreateInputText(theme, binding, onError)
        };
    }

    private static Widget CreateSwitch(GameTheme theme, PreferenceBinding binding, Action<string> onError)
    {
        var checkBox = new CheckBox(theme)
        {
            IsChecked = binding.GetValue() is true
        };
        checkBox.IsCheckedChanged += (_, _) =>
            Report(binding.TrySetValue(checkBox.IsChecked, out var error), error, onError);
        return checkBox;
    }

    private static Widget CreateInputText(GameTheme theme, PreferenceBinding binding, Action<string> onError)
    {
        var input = new InputText(theme)
        {
            Text = binding.GetValue()?.ToString() ?? string.Empty,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        input.TextChanged += (_, _) =>
            Report(binding.TrySetValue(input.Text, out var error), error, onError);
        return input;
    }

    private static Widget CreateNumber(GameTheme theme, PreferenceBinding binding, Action<string> onError)
    {
        var input = new InputText(theme)
        {
            Text = Convert.ToString(binding.GetValue(), CultureInfo.InvariantCulture) ?? string.Empty,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        input.TextChanged += (_, _) =>
            Report(binding.TrySetValue(input.Text, out var error), error, onError);
        return input;
    }

    private static Widget CreateEnum(GameAppContext appContext, PreferenceBinding binding,
        Action<string> onError)
    {
        var theme = appContext.Theme;
        var enumType = Nullable.GetUnderlyingType(binding.Entry.ValueType) ?? binding.Entry.ValueType;
        var values = Enum.GetValues(enumType);
        var listView = new ListView(theme)
        {
            MinHeight = theme.MinHeight * 3,
            MinWidth = theme.InputTextMinWidth
        };

        foreach (var value in values)
        {
            listView.Widgets.Add(new Label(theme)
            {
                Text = GetOptionLabel(appContext, enumType, value)
            });
        }

        var currentIndex = Array.IndexOf(values, binding.GetValue());
        if (currentIndex >= 0)
        {
            listView.SelectedIndex = currentIndex;
        }

        listView.SelectedIndexChanged += (_, _) =>
        {
            if (listView.SelectedIndex is not { } selected ||
                selected < 0 || selected >= values.Length)
            {
                return;
            }

            Report(binding.TrySetValue(values.GetValue(selected), out var error), error, onError);
        };
        return listView;
    }

    private static Widget CreateFlags(GameAppContext appContext, PreferenceBinding binding,
        Action<string> onError)
    {
        var theme = appContext.Theme;
        var enumType = Nullable.GetUnderlyingType(binding.Entry.ValueType) ?? binding.Entry.ValueType;
        var panel = new VerticalStackPanel
        {
            Spacing = 6,
            MinWidth = theme.InputTextMinWidth
        };

        var currentBits = Convert.ToInt64(binding.GetValue() ?? 0, CultureInfo.InvariantCulture);
        foreach (var value in Enum.GetValues(enumType))
        {
            var flag = Convert.ToInt64(value, CultureInfo.InvariantCulture);
            if (flag == 0)
            {
                continue;
            }

            var row = new HorizontalStackPanel { Spacing = 8 };
            var checkBox = new CheckBox(theme)
            {
                IsChecked = (currentBits & flag) == flag
            };
            row.Widgets.Add(checkBox);
            row.Widgets.Add(new Label(theme)
            {
                Text = GetOptionLabel(appContext, enumType, value)
            });
            panel.Widgets.Add(row);

            checkBox.IsCheckedChanged += (_, _) =>
            {
                var bits = Convert.ToInt64(binding.GetValue() ?? 0, CultureInfo.InvariantCulture);
                bits = checkBox.IsChecked ? bits | flag : bits & ~flag;
                Report(binding.TrySetValue(Enum.ToObject(enumType, bits), out var error), error, onError);
            };
        }

        return panel;
    }

    private static string GetOptionLabel(GameAppContext appContext, Type enumType, object? value)
    {
        var key = $"Settings.Option.{enumType.Name}.{value}";
        var text = appContext.Localizer[key].Value;
        return text == key ? value?.ToString() ?? string.Empty : text;
    }

    private static void Report(bool success, string? error, Action<string> onError)
    {
        if (!success)
        {
            onError(error ?? "Invalid value.");
        }
    }
}
