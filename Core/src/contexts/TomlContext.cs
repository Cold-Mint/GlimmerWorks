namespace GlimmerWorks.Core.Contexts;

/// <summary>
/// <para>TomlContext</para>
/// <para>Toml解析上下文</para>
/// </summary>
public class TomlContext
{
    public AppContext? AppContext { get; set; }

    public string? RequesterPackId { get; set; }
}