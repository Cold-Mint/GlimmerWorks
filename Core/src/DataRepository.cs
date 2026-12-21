using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.reflection;
using Tomlyn.Serialization;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core;

/// <summary>
/// <para>DataRepository</para>
/// <para>数据仓库</para>
/// </summary>
public class DataRepository
{
    /// <summary>
    /// <para>Resource Dictionary</para>
    /// <para>资源字典</para>
    /// </summary>
    private readonly Dictionary<(string PackId, Type Type, string ResourceId), Resource?> _resources = new();

    private readonly Dictionary<Type, List<Resource>> _typeToResources = new();

    private readonly Dictionary<string, Type> _resourceTypeDictionary = new();

    private readonly HashSet<Type> _patchResourceSet = [];

    private readonly List<Resource> _patchList = [];

    /// <summary>
    /// <para>packDependencies</para>
    /// <para>包依赖关系</para>
    /// </summary>
    private readonly Dictionary<string, HashSet<string>> _packDependencies = new();

    public DataRepository(AppContext appContext)
    {
        var types = ReflectionHelper.Scan(appContext.Config.AssemblyWhiteList,
            ReflectionHelper.Create().AddTypeFilter<Resource>().AddAttributeFilter<DataPackResourceAttribute>());
        foreach (var type in types)
        {
            var attr = type.GetCustomAttribute<DataPackResourceAttribute>();
            if (attr == null)
            {
                continue;
            }

            if (attr.Patch)
            {
                //If it is a patch resource, then it is prohibited to export it as a resource reference.
                //如果是补丁资源，那么禁止导出到资源引用。
                _patchResourceSet.Add(type);
                continue;
            }

            if (!attr.ExportResourceReferences)
            {
                continue;
            }

            LogCat.Info($"Register resource type: {attr.ResourceType}");
            _resourceTypeDictionary.Add(attr.ResourceType, type);
        }
    }

    public void ApplyPatch()
    {
        var resourcePatches = _patchList.OfType<IResourcePatch>().ToArray();
        foreach (var resourcePatch in resourcePatches)
        {
            resourcePatch.ApplyPatch(this);
        }

        _patchList.Clear();
    }

    /// <summary>
    /// <para>SetDependencies</para>
    /// <para>设置包依赖</para>
    /// </summary>
    /// <param name="targetPackId"></param>
    /// <param name="dependencies"></param>
    public void SetDependencies(string targetPackId, IEnumerable<string> dependencies)
    {
        if (string.IsNullOrWhiteSpace(targetPackId))
        {
            return;
        }

        _packDependencies[targetPackId] = dependencies
            .Where(static dependency => !string.IsNullOrWhiteSpace(dependency))
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);
    }

    private void AddToTypeIndex(Resource resource)
    {
        var type = resource.GetType();
        if (!_typeToResources.TryGetValue(type, out var list))
        {
            list = [];
            _typeToResources[type] = list;
        }

        list.Add(resource);
    }

    /// <summary>
    /// <para>GetResourceList</para>
    /// <para>获取资源列表</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public IEnumerable<T> GetResourceList<T>(Func<T, bool>? filter = null) where T : Resource
    {
        foreach (var resource in _resources.Values)
        {
            if (resource is T t && (filter is null || filter(t)))
            {
                yield return t;
            }
        }
    }

    /// <summary>
    /// <para>Get a resource by filter</para>
    /// <para>按照过滤器获取一个资源</para>
    /// </summary>
    /// <param name="filter"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T? FirstOrDefaultResources<T>(Func<T, bool>? filter = null) where T : Resource
    {
        return GetResourceList(filter).FirstOrDefault();
    }

    /// <summary>
    /// <para>Register</para>
    /// <para>注册资源</para>
    /// </summary>
    /// <param name="resource"></param>
    /// <returns></returns>
    public bool Register(Resource resource)
    {
        if (string.IsNullOrWhiteSpace(resource.PackId) || string.IsNullOrWhiteSpace(resource.ResourceId) ||
            resource.ResourceId == Resource.ResourceIdPlaceholder)
        {
            return false;
        }

        SetRequesterPackId(resource, resource.PackId);

        var resourceType = resource.GetType();
        if (_patchResourceSet.Contains(resourceType))
        {
            //If it is a patch resource.
            //如果是补丁资源。
            _patchList.Add(resource);
            return true;
        }

        if (_resources.TryAdd((resource.PackId, resource.GetType(), resource.ResourceId), resource))
        {
            AddToTypeIndex(resource);
            return true;
        }

        LogCat.Warn($"Duplicate resource id rejected: {resource.PackId}:{resource.ResourceId} " +
                    $"({resource.GetType().Name}).");
        return false;
    }

    private static void SetRequesterPackId(Resource resource, string selfPackId)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
        var resourceType = resource.GetType();

        foreach (var property in resourceType.GetProperties(flags))
        {
            if (!property.CanRead || property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            if (property.GetCustomAttribute<TomlPropertyNameAttribute>() is null)
            {
                continue;
            }

            if (!IsResourceRefMember(property.PropertyType))
            {
                continue;
            }

            AssignRequesterPackId(property.GetValue(resource), selfPackId);
        }
    }

    private static bool IsResourceRefMember(Type type)
    {
        if (type == typeof(ResourceRef))
        {
            return true;
        }

        return type.IsGenericType &&
               type.GetGenericTypeDefinition() == typeof(List<>) &&
               type.GetGenericArguments()[0] == typeof(ResourceRef);
    }

    private static void AssignRequesterPackId(object? value, string selfPackId)
    {
        if (value is ResourceRef resourceRef)
        {
            resourceRef.RequesterPackId = selfPackId;
            return;
        }

        if (value is List<ResourceRef?> resourceRefList)
        {
            foreach (var item in resourceRefList)
            {
                if (item == null)
                {
                    continue;
                }

                item.RequesterPackId = selfPackId;
            }
        }
    }


    /// <summary>
    /// <para></para>
    /// <para>Get</para>
    /// <para>获取某个资源</para>
    /// </summary>
    /// <param name="resourceRef"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T? Get<T>(ResourceRef resourceRef) where T : Resource
    {
        if (string.IsNullOrEmpty(resourceRef.RequesterPackId) ||
            string.IsNullOrEmpty(resourceRef.ResourceId) ||
            string.IsNullOrEmpty(resourceRef.ResourceType))
        {
            LogCat.Warn("Illegal resourceRef.");
            return null;
        }

        if (!_resourceTypeDictionary.TryGetValue(resourceRef.ResourceType, out var actualType))
        {
            LogCat.Warn($"Unknown resource type {resourceRef.ResourceType}.");
            return null;
        }

        var expectType = typeof(T);
        if (!expectType.IsAssignableFrom(actualType))
        {
            LogCat.Warn(
                $"Resource type mismatch (actual: {actualType.FullName ?? actualType.Name}, expected: {expectType.FullName ?? expectType.Name}).");
            return null;
        }

        if (resourceRef.RequesterPackId != resourceRef.TargetPackId)
        {
            bool allow;
            if (_packDependencies.TryGetValue(resourceRef.RequesterPackId, out var dependencies))
            {
                allow = dependencies.Contains(resourceRef.TargetPackId);
            }
            else
            {
                allow = false;
            }

            if (!allow)
            {
                LogCat.Warn(string.Format(
                    "Missing package dependency. (Source package {0}, target package {1}. Please add the following to the manifest file of package {0}:\n\n[[pack_dependencies]]\n\npack_id = \"{1}\"\n\nto fix this issue.)",
                    resourceRef.RequesterPackId, resourceRef.TargetPackId));
                return null;
            }
        }

        if (_resources.TryGetValue((resourceRef.TargetPackId, actualType, resourceRef.ResourceId),
                out var resource))
        {
            return resource as T;
        }

        LogCat.Warn(
            $"Resource not found (Package: {resourceRef.TargetPackId}, Resource Type: {expectType.FullName ?? expectType.Name}, Resource ID: {resourceRef.ResourceId}).");
        return null;
    }
}