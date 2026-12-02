using GlimmerWorks.Engine.Configuration;

namespace GlimmerWorks.Game.Ui.Settings;

/// <summary>
/// <para>PreferenceBinding</para>
/// <para>设置控件与配置成员之间的绑定。</para>
/// </summary>
public sealed class PreferenceBinding(PreferenceEntry entry)
{
    public PreferenceEntry Entry { get; } = entry;

    public object? GetValue()
    {
        return Entry.GetValue();
    }

    public bool TrySetValue(object? value, out string? error)
    {
        return Entry.TrySetValue(value, out error);
    }
}
