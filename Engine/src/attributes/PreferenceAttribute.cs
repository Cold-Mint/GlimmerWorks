namespace GlimmerWorks.Engine.Attributes;

/// <summary>
/// <para>PreferenceEditor</para>
/// <para>设置页使用的编辑控件类型。</para>
/// </summary>
public enum PreferenceEditor
{
    /// <summary>
    /// <para>Infer the editor from the member type.</para>
    /// <para>根据成员类型自动推断编辑控件。</para>
    /// </summary>
    Auto,

    /// <summary>
    /// <para>A boolean switch.</para>
    /// <para>布尔开关。</para>
    /// </summary>
    Switch,

    /// <summary>
    /// <para>A text input box.</para>
    /// <para>文本输入框。</para>
    /// </summary>
    InputText,

    /// <summary>
    /// <para>A numeric input box.</para>
    /// <para>数字输入框。</para>
    /// </summary>
    Number,

    /// <summary>
    /// <para>A single-value enum selector.</para>
    /// <para>单选枚举选择器。</para>
    /// </summary>
    Enum,

    /// <summary>
    /// <para>A multi-value flags selector.</para>
    /// <para>多选 flags 选择器。</para>
    /// </summary>
    Flags,

    /// <summary>
    /// <para>A nested preference group.</para>
    /// <para>嵌套的设置分组。</para>
    /// </summary>
    Group
}

/// <summary>
/// <para>PreferenceAttribute</para>
/// <para>标记一个配置成员需要显示在设置页面中。没有标记的成员不会显示。</para>
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = true,
    AllowMultiple = false)]
public sealed class PreferenceAttribute : Attribute
{
    public PreferenceAttribute() : this(PreferenceEditor.Auto)
    {
    }

    public PreferenceAttribute(PreferenceEditor editor)
    {
        Editor = editor;
    }

    public PreferenceAttribute(string editor)
    {
        Editor = ParseEditor(editor);
    }

    /// <summary>
    /// <para>The editor to use.</para>
    /// <para>使用的编辑控件。</para>
    /// </summary>
    public PreferenceEditor Editor { get; }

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

    private static PreferenceEditor ParseEditor(string editor)
    {
        return Enum.TryParse<PreferenceEditor>(editor, true, out var result)
            ? result
            : throw new ArgumentException($"Unknown preference editor: {editor}", nameof(editor));
    }
}
