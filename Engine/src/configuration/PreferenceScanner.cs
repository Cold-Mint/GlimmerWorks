using System.Reflection;
using System.Text;
using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Log;

namespace GlimmerWorks.Engine.Configuration;

/// <summary>
/// <para>PreferenceScanner</para>
/// <para>扫描配置对象上的 <see cref="PreferenceAttribute"/>，并整理成设置分组。</para>
/// </summary>
public static class PreferenceScanner
{
    private const string DefaultGroup = "General";

    public static IReadOnlyList<PreferenceGroup> Scan(object root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var groups = new Dictionary<string, PreferenceGroup>(StringComparer.Ordinal);
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        ScanType(root.GetType(), root, string.Empty, groups, visited);

        foreach (var group in groups.Values)
        {
            group.Items.Sort(static (left, right) =>
            {
                var order = left.Order.CompareTo(right.Order);
                if (order != 0)
                {
                    return order;
                }

                var token = GetMetadataToken(left.Member).CompareTo(GetMetadataToken(right.Member));
                return token != 0 ? token : string.Compare(left.Key, right.Key, StringComparison.Ordinal);
            });
        }

        var result = groups.Values.Where(static group => group.Items.Count > 0).ToList();
        result.Sort(static (left, right) =>
        {
            var order = left.Order.CompareTo(right.Order);
            return order != 0
                ? order
                : string.Compare(left.LabelKey, right.LabelKey, StringComparison.Ordinal);
        });
        return result;
    }

    private static void ScanType(Type type, object owner, string groupPath,
        Dictionary<string, PreferenceGroup> groups, HashSet<object> visited)
    {
        if (!visited.Add(owner))
        {
            return;
        }

        // Scan from the base type to the derived type so inherited fields appear first.
        // 从基类到派生类扫描，使继承字段先出现。
        var hierarchy = new Stack<Type>();
        for (var current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            hierarchy.Push(current);
        }

        foreach (var current in hierarchy)
        {
            ScanDeclaredMembers(current, owner, groupPath, groups, visited);
        }
    }

    private static void ScanDeclaredMembers(Type type, object owner, string groupPath,
        Dictionary<string, PreferenceGroup> groups, HashSet<object> visited)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        foreach (var property in type.GetProperties(flags).OrderBy(static member => member.MetadataToken))
        {
            if (property.GetIndexParameters().Length != 0 ||
                property.SetMethod is not { IsPublic: true } ||
                property.GetCustomAttribute<PreferenceAttribute>(false) is not { } attribute)
            {
                continue;
            }

            AddMember(property, property.PropertyType, owner, groupPath, groups, visited, attribute);
        }

        foreach (var field in type.GetFields(flags).OrderBy(static member => member.MetadataToken))
        {
            if (field.IsStatic || field.IsLiteral ||
                field.GetCustomAttribute<PreferenceAttribute>(false) is not { } attribute)
            {
                continue;
            }

            AddMember(field, field.FieldType, owner, groupPath, groups, visited, attribute);
        }
    }

    private static void AddMember(MemberInfo member, Type memberType, object owner, string groupPath,
        Dictionary<string, PreferenceGroup> groups, HashSet<object> visited, PreferenceAttribute attribute)
    {
        var editor = attribute.Editor == PreferenceEditor.Auto
            ? InferEditor(memberType)
            : attribute.Editor;

        if (editor == PreferenceEditor.Group)
        {
            var value = GetValue(member, owner);
            if (value == null)
            {
                LogCat.Warn($"Preference group '{member.Name}' is null and was skipped.");
                return;
            }

            var nestedGroupPath = CombineGroup(groupPath, attribute.Group ?? member.Name);
            GetOrCreateGroup(groups, nestedGroupPath, attribute.Order);
            ScanType(value.GetType(), value, nestedGroupPath, groups, visited);
            return;
        }

        if (editor == PreferenceEditor.Auto)
        {
            LogCat.Warn($"Preference '{member.Name}' has an unsupported type {memberType.Name}.");
            return;
        }

        var entryGroupPath = string.IsNullOrWhiteSpace(attribute.Group)
            ? groupPath
            : CombineGroup(groupPath, attribute.Group);
        if (string.IsNullOrWhiteSpace(entryGroupPath))
        {
            entryGroupPath = DefaultGroup;
        }

        var key = CombineGroup(entryGroupPath, member.Name);
        var group = GetOrCreateGroup(groups, entryGroupPath, attribute.Order);
        group.Items.Add(new PreferenceEntry
        {
            Owner = owner,
            Member = member,
            Attribute = attribute,
            Key = key,
            GroupPath = entryGroupPath,
            LabelKey = attribute.DisplayName ?? Humanize(member.Name),
            Editor = editor,
            Order = attribute.Order,
            RestartRequired = attribute.RestartRequired
        });
    }

    private static PreferenceEditor InferEditor(Type memberType)
    {
        var type = Nullable.GetUnderlyingType(memberType) ?? memberType;
        if (type == typeof(bool))
        {
            return PreferenceEditor.Switch;
        }

        if (type == typeof(string))
        {
            return PreferenceEditor.InputText;
        }

        if (IsNumeric(type))
        {
            return PreferenceEditor.Number;
        }

        if (type.IsEnum)
        {
            return type.GetCustomAttribute<FlagsAttribute>() != null
                ? PreferenceEditor.Flags
                : PreferenceEditor.Enum;
        }

        return PreferenceEditor.Auto;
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

    private static PreferenceGroup GetOrCreateGroup(Dictionary<string, PreferenceGroup> groups,
        string groupPath, int order)
    {
        if (!groups.TryGetValue(groupPath, out var group))
        {
            group = new PreferenceGroup
            {
                Key = groupPath,
                LabelKey = Humanize(GetLastGroupSegment(groupPath)),
                Order = order
            };
            groups[groupPath] = group;
            return group;
        }

        if (order < group.Order)
        {
            group.Order = order;
        }

        return group;
    }

    private static string CombineGroup(string parent, string child)
    {
        parent = parent.Trim();
        child = child.Trim();
        if (string.IsNullOrEmpty(parent))
        {
            return child;
        }

        if (string.IsNullOrEmpty(child))
        {
            return parent;
        }

        if (child.Equals(parent, StringComparison.Ordinal) ||
            child.StartsWith(parent + ".", StringComparison.Ordinal))
        {
            return child;
        }

        return parent + "." + child;
    }

    private static object? GetValue(MemberInfo member, object owner)
    {
        return member switch
        {
            PropertyInfo property => property.GetValue(owner),
            FieldInfo field => field.GetValue(owner),
            _ => null
        };
    }

    private static string GetLastGroupSegment(string groupPath)
    {
        var separator = groupPath.LastIndexOf('.');
        return separator >= 0 ? groupPath[(separator + 1)..] : groupPath;
    }

    private static string Humanize(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var character = name[i];
            if (i > 0 && char.IsUpper(character) &&
                (char.IsLower(name[i - 1]) || char.IsDigit(name[i - 1])))
            {
                builder.Append(' ');
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static int GetMetadataToken(MemberInfo member)
    {
        try
        {
            return member.MetadataToken;
        }
        catch (InvalidOperationException)
        {
            return 0;
        }
    }
}
