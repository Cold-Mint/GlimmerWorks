using GlimmerWorks.Engine.Input;

namespace GlimmerWorks.Engine.Attributes;

/// <summary>
/// <para>
/// Binds a configuration member or handler method to a logical input action. Multiple
/// attributes may be applied when one method handles several actions.
/// </para>
/// <para>
/// 把配置成员或处理方法绑定到某个逻辑输入动作。一个方法处理多个动作时可以重复添加。
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
public sealed class BindInputAttribute(InputAction action) : Attribute
{
    /// <summary>
    /// <para>The logical input action bound to the member or method.</para>
    /// <para>绑定到该成员或方法的逻辑输入动作。</para>
    /// </summary>
    public InputAction Action { get; } = action;
}