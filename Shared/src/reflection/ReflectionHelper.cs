using System.Reflection;
using GlimmerWorks.Shared.Extensions;

namespace GlimmerWorks.Shared.Reflection;

/// <summary>
/// <para>Reflection Helper</para>
/// <para>反射助理</para>
/// </summary>
public static class ReflectionHelper
{
    public static ReflectionHelperBuilder Create()
    {
        return new ReflectionHelperBuilder();
    }

    public static Type[] Scan(List<string> assemblyWhiteList, ReflectionHelperBuilder builder)
    {
        var selfAssembly = typeof(ReflectionHelper).Assembly;
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => InWhiteList(assembly.GetName().Name, assemblyWhiteList)).ToArray();
        var typeFilter = builder.GetTypeFilter();
        var attributeFilter = builder.GetAttributeFilter();
        var classFilters = builder.ClassFilters;
        List<Type> list = [];
        foreach (var assembly in assemblies)
        {
            //For third parties, the assembly retrieves only public types (types with the public modifier).
            //对于第三方，程序集仅获取公共类型（带有public修饰符的类型）。
            var types = selfAssembly == assembly ? assembly.GetTypes() : assembly.GetExportedTypes();
            foreach (var type in types)
            {
                if (!classFilters.HasFlag(ClassFilters.Static) && type is { IsSealed: true, IsAbstract: true })
                {
                    continue;
                }

                if (!classFilters.HasFlag(ClassFilters.Abstract) && type.IsAbstract)
                {
                    continue;
                }

                if (!classFilters.HasFlag(ClassFilters.Interface) && type.IsInterface)
                {
                    continue;
                }

                if (builder.TypeFilterAnyMatch)
                {
                    if (!typeFilter.Any(childType => childType.IsAssignableFrom(type)))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!typeFilter.All(childType => childType.IsAssignableFrom(type)))
                    {
                        continue;
                    }
                }


                if (attributeFilter.Any(attributeType => type.GetCustomAttribute(attributeType) == null))
                {
                    continue;
                }

                list.Add(type);
            }
        }

        return [.. list];
    }


    /// <summary>
    /// <para>InWhiteList</para>
    /// <para>类型是否在白名单内</para>
    /// </summary>
    /// <param name="assemblyName"></param>
    /// <param name="assemblyWhiteList"></param>
    /// <returns></returns>
    private static bool InWhiteList(string? assemblyName, List<string> assemblyWhiteList)
    {
        if (assemblyName == null)
        {
            return false;
        }

        foreach (var listItem in assemblyWhiteList)
        {
            if (assemblyName.WildcardMatch(listItem))
            {
                return true;
            }
        }

        return false;
    }
}