namespace GlimmerWorks.Core.Configuration;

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
