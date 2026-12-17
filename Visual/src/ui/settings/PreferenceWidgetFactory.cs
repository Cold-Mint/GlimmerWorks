using System.Globalization;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Configuration;
using GlimmerWorks.Visual.Ui.Theme;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using CheckBox = GlimmerWorks.Visual.Widgets.CheckBox;
using InputText = GlimmerWorks.Visual.Widgets.InputText;
using Label = GlimmerWorks.Visual.Widgets.Label;
using ListView = GlimmerWorks.Visual.Widgets.ListView;

namespace GlimmerWorks.Visual.Ui.Settings;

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
        var attribute = binding.Entry.Attribute;
        var valueType = Nullable.GetUnderlyingType(binding.Entry.ValueType) ?? binding.Entry.ValueType;
        var integral = IsIntegral(valueType);
        var step = Math.Max(0.0001, attribute.Step);
        if (integral)
        {
            step = Math.Max(1.0, step);
        }

        var current = binding.GetValue() == null
            ? 0.0
            : Convert.ToDouble(binding.GetValue(), CultureInfo.InvariantCulture);
        var min = attribute.Min > double.MinValue ? attribute.Min : current - 100.0;
        var max = attribute.Max < double.MaxValue ? attribute.Max : current + 100.0;
        if (max <= min)
        {
            max = min + 100.0;
        }

        var value = Math.Clamp(current, min, max);
        var slider = new HorizontalSlider((string?)null)
        {
            Minimum = (float)min,
            Maximum = (float)max,
            Value = (float)value,
            WheelAdjustment = true,
            WheelStep = (float)step,
            Width = 360,
            MinWidth = 360,
            Height = theme.MinHeight,
            MinHeight = theme.MinHeight,
            VerticalAlignment = VerticalAlignment.Center,
            Background = new RoundedCornersSolidBrush(theme.InputTextBackground) { Radius = theme.Radius }
        };

        var knob = slider.ImageButton;
        knob.Content = null;
        knob.Width = 26;
        knob.Height = 26;
        knob.MinWidth = 26;
        knob.MinHeight = 26;
        knob.HorizontalAlignment = HorizontalAlignment.Left;
        knob.VerticalAlignment = VerticalAlignment.Center;
        knob.Background = new RoundedCornersSolidBrush(theme.Primary) { Radius = 13 };
        knob.OverBackground = new RoundedCornersSolidBrush(theme.PrimaryOver()) { Radius = 13 };
        knob.PressedBackground = new RoundedCornersSolidBrush(theme.PrimaryPressed()) { Radius = 13 };
        knob.MouseCursor = MouseCursorType.Hand;

        var input = new InputText(theme)
        {
            Text = FormatNumber(value, integral, step),
            Width = 110,
            MinWidth = 110,
            HorizontalAlignment = HorizontalAlignment.Left
        };

        var updating = false;
        input.TextChanged += (_, _) =>
        {
            if (updating)
            {
                return;
            }

            if (!binding.TrySetValue(input.Text, out var error))
            {
                Report(false, error, onError);
                return;
            }

            if (!double.TryParse(input.Text, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out var parsed))
            {
                return;
            }

            updating = true;
            slider.Value = (float)Math.Clamp(parsed, min, max);
            updating = false;
        };

        slider.ValueChangedByUser += (_, args) =>
        {
            var snapped = SnapToStep(args.NewValue, min, step, integral);
            snapped = Math.Clamp(snapped, min, max);
            if (MathF.Abs(slider.Value - (float)snapped) > 0.0001F)
            {
                updating = true;
                slider.Value = (float)snapped;
                updating = false;
            }

            if (!binding.TrySetValue(snapped, out var error))
            {
                Report(false, error, onError);
                return;
            }

            updating = true;
            input.Text = FormatNumber(snapped, integral, step);
            updating = false;
        };

        var row = new HorizontalStackPanel
        {
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Widgets.Add(slider);
        row.Widgets.Add(input);
        return row;
    }

    private static double SnapToStep(double value, double min, double step, bool integral)
    {
        var snapped = min + Math.Round((value - min) / step) * step;
        return integral ? Math.Round(snapped) : snapped;
    }

    private static string FormatNumber(double value, bool integral, double step)
    {
        if (integral)
        {
            return Convert.ToInt64(value, CultureInfo.InvariantCulture)
                .ToString(CultureInfo.InvariantCulture);
        }

        var decimals = CountDecimalPlaces(step);
        var format = decimals <= 0 ? "0" : "0." + new string('#', decimals);
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    private static int CountDecimalPlaces(double step)
    {
        var text = step.ToString("0.################", CultureInfo.InvariantCulture);
        var dot = text.IndexOf('.');
        return dot < 0 ? 0 : text.Length - dot - 1;
    }

    private static bool IsIntegral(Type type)
    {
        return type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(short) || type == typeof(ushort) ||
               type == typeof(int) || type == typeof(uint) ||
               type == typeof(long) || type == typeof(ulong);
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
