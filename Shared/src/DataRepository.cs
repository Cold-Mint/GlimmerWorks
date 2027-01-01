using System.Reflection;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Reflection;
using GlimmerWorks.Shared.Resources;

namespace GlimmerWorks.Shared;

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

    private int _scanResourceTypeCount;

    private readonly HashSet<Type> _patchResourceSet = [];

    private readonly List<object> _patchList = [];

    /// <summary>
    /// <para>packDependencies</para>
    /// <para>包依赖关系</para>
    /// </summary>
    private readonly Dictionary<string, HashSet<string>> _packDependencies = new();

    /// <summary>
    /// <para>ScanResourceType</para>
    /// <para>扫描资源类型</para>
    /// </summary>
    /// <param name="assemblyWhiteList"></param>
    public void ScanResourceType(List<string> assemblyWhiteList)
    {
        _resourceTypeDictionary.Clear();
        var types = ReflectionHelper.Scan(assemblyWhiteList,
            ReflectionHelper.Create().AddTypeFilter<Resource>().AddTypeFilter<ResourcePatch>()
                .SetTypeFilterAnyMatch(true)
                .AddAttributeFilter<DataPackResourceAttribute>());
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

        _scanResourceTypeCount++;
    }

    public void ApplyPatch()
    {
        var resourcePatches = _patchList.OfType<ResourcePatch>().ToArray();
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


    /// <summary>
    /// <para>ToResourceType</para>
    /// <para>字符串的资源到对应类型</para>
    /// </summary>
    /// <param name="resourceType"></param>
    /// <returns></returns>
    public Type? ToResourceType(string resourceType)
    {
        if (_scanResourceTypeCount == 0)
        {
            throw new InvalidOperationException("At least one resource type needs to be scanned.");
        }

        return _resourceTypeDictionary.GetValueOrDefault(resourceType);
    }

    /// <summary>
    /// <para>Get a resource by reference</para>
    /// <para>根据引用获取某个资源</para>
    /// </summary>
    /// <param name="resourceRef"></param>
    /// <returns></returns>
    public Resource? Get(ResourceRef resourceRef)
    {
        return GetResource(resourceRef, null);
    }

    /// <summary>
    /// <para>Get a resource by reference and expected type</para>
    /// <para>根据引用和期望类型获取某个资源</para>
    /// </summary>
    /// <param name="resourceRef"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public T? Get<T>(ResourceRef resourceRef) where T : Resource
    {
        return GetResource(resourceRef, typeof(T)) as T;
    }

    private Resource? GetResource(ResourceRef resourceRef, Type? expectType)
    {
        if (string.IsNullOrEmpty(resourceRef.RequesterPackId) ||
            string.IsNullOrEmpty(resourceRef.ResourceId) ||
            string.IsNullOrEmpty(resourceRef.ResourceType))
        {
            LogCat.Warn("Illegal resourceRef.");
            return null;
        }

        if (_scanResourceTypeCount == 0)
        {
            throw new InvalidOperationException("At least one resource type needs to be scanned.");
        }

        if (!_resourceTypeDictionary.TryGetValue(resourceRef.ResourceType, out var actualType))
        {
            LogCat.Warn($"Unknown resource type {resourceRef.ResourceType}.");
            return null;
        }

        if (expectType != null && !expectType.IsAssignableFrom(actualType))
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
            return resource;
        }

        var reportedType = expectType ?? actualType;
        LogCat.Warn(
            $"Resource not found (Package: {resourceRef.TargetPackId}, Resource Type: {reportedType.FullName ?? reportedType.Name}, Resource ID: {resourceRef.ResourceId}).");
        return null;
    }
}