using System.Globalization;
using System.Reflection;
using GlimmerWorks.Engine.Attributes;

namespace GlimmerWorks.Engine.Configuration;

/// <summary>
/// <para>PreferenceEntry</para>
/// <para>一个可编辑的配置项。它保存目标对象、成员和注解信息。</para>
/// </summary>
public sealed class PreferenceEntry
{
    public required object Owner { get; init; }

    public required MemberInfo Member { get; init; }

    public required PreferenceAttribute Attribute { get; init; }

    /// <summary>
    /// <para>Stable key, for example <c>Window.VSync</c>.</para>
    /// <para>稳定键，例如 <c>Window.VSync</c>。</para>
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// <para>The group path, for example <c>Window</c> or <c>Paths</c>.</para>
    /// <para>分组路径，例如 <c>Window</c> 或 <c>Paths</c>。</para>
    /// </summary>
    public required string GroupPath { get; init; }

    /// <summary>
    /// <para>The localization key of the label.</para>
    /// <para>标签的本地化 key。</para>
    /// </summary>
    public required string LabelKey { get; init; }

    public required PreferenceEditor Editor { get; init; }

    public required int Order { get; init; }

    public required bool RestartRequired { get; init; }

    public Type ValueType => Member switch
    {
        PropertyInfo property => property.PropertyType,
        FieldInfo fieldInfo => fieldInfo.FieldType,
        _ => typeof(object)
    };

    public object? GetValue()
    {
        return Member switch
        {
            PropertyInfo property => property.GetValue(Owner),
            FieldInfo field => field.GetValue(Owner),
            _ => null
        };
    }

    /// <summary>
    /// <para>Convert, validate and write a value back to the configuration object.</para>
    /// <para>转换、校验并把值写回配置对象。</para>
    /// </summary>
    public bool TrySetValue(object? value, out string? error)
    {
        try
        {
            var targetType = Nullable.GetUnderlyingType(ValueType) ?? ValueType;
            var converted = ConvertValue(value, targetType);
            if (converted == null && ValueType.IsValueType && Nullable.GetUnderlyingType(ValueType) == null)
            {
                error = "Value cannot be null.";
                return false;
            }

            if (converted != null && IsNumeric(targetType))
            {
                var number = Convert.ToDouble(converted, CultureInfo.InvariantCulture);
                if (number < Attribute.Min || number > Attribute.Max)
                {
                    error = $"Value must be between {Attribute.Min} and {Attribute.Max}.";
                    return false;
                }
            }

            switch (Member)
            {
                case PropertyInfo property:
                    property.SetValue(Owner, converted);
                    break;
                case FieldInfo field:
                    field.SetValue(Owner, converted);
                    break;
                default:
                    error = "Unsupported member type.";
                    return false;
            }

            error = null;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.GetBaseException().Message;
            return false;
        }
    }

    private static object? ConvertValue(object? value, Type targetType)
    {
        if (value == null)
        {
            return null;
        }

        if (targetType == typeof(string))
        {
            return value.ToString();
        }

        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }

        if (targetType.IsEnum)
        {
            return value is string text
                ? Enum.Parse(targetType, text, true)
                : Enum.ToObject(targetType, value);
        }

        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }

    private static bool IsNumeric(Type type)
    {
        return type == typeof(byte) || type == typeof(sbyte) ||
               type == typeof(short) || type == typeof(ushort) ||
               type == typeof(int) || type == typeof(uint) ||
               type == typeof(long) || type == typeof(ulong) ||
               type == typeof(float) || type == typeof(double) ||
               type == typeof(decimal);
    }
}
