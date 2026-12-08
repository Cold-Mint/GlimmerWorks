namespace GlimmerWorks.Engine.Attributes;

/// <summary>
/// <para>PreferenceAttribute</para>
/// <para>标记一个配置成员需要显示在设置页面中。没有标记的成员不会显示。</para>
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class PreferenceAttribute(PreferenceEditor editor) : Attribute
{
    /// <summary>
    /// <para>The editor to use.</para>
    /// <para>使用的编辑控件。</para>
    /// </summary>
    public PreferenceEditor Editor { get; } = editor;

    /// <summary>
    /// <para>Optional group name. Nested groups use their member name by default.</para>
    /// <para>可选的分组名称。嵌套分组默认使用成员名。</para>
    /// </summary>
    public string? Group { get; set; }

    /// <summary>
    /// <para>Optional localization key. When omitted, a key is generated from the group and member name.</para>
    /// <para>可选的本地化 key。省略时根据分组和成员名生成。</para>
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// <para>Sort order inside the group.</para>
    /// <para>组内排序顺序。</para>
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// <para>The minimum numeric value.</para>
    /// <para>数值最小值。</para>
    /// </summary>
    public double Min { get; set; } = double.MinValue;

    /// <summary>
    /// <para>The maximum numeric value.</para>
    /// <para>数值最大值。</para>
    /// </summary>
    public double Max { get; set; } = double.MaxValue;

    /// <summary>
    /// <para>The numeric step.</para>
    /// <para>数字调整步长。</para>
    /// </summary>
    public double Step { get; set; } = 1;

    /// <summary>
    /// <para>Whether the change takes effect after restarting the game.</para>
    /// <para>修改是否需要重启游戏后生效。</para>
    /// </summary>
    public bool RestartRequired { get; set; }
}