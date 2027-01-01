using System.Reflection;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Resources;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.Mods.Packs;

/// <summary>
/// <para>DataPack</para>
/// <para>数据包</para>
/// </summary>
/// <param name="virtualFileSystem"></param>
/// <param name="dataRepository"></param>
/// <param name="packRootPath"></param>
/// <param name="manifest"></param>
public class DataPack(
    VirtualFileSystem virtualFileSystem,
    DataRepository dataRepository,
    VirtualPath packRootPath,
    PackManifest manifest)
    : BasePack(virtualFileSystem, dataRepository, packRootPath, manifest)
{
    private readonly VirtualFileSystem _virtualFileSystem = virtualFileSystem;
    private readonly DataRepository _dataRepository = dataRepository;

    protected override bool ShouldScanFiles()
    {
        return true;
    }


    private bool CheckPath(VirtualPath path,
        string[] pathSpitArray, int suffixLength)
    {
        for (var i = 0; i < pathSpitArray.Length; i++)
        {
            var fragment = pathSpitArray[i];
            if (i == pathSpitArray.Length - 1)
            {
                fragment = fragment[..^suffixLength];
            }

            if (fragment.IsSnakeCase())
            {
                continue;
            }

            OnMessage?.Invoke(new PackMessage(
                "Path segment {0} in template must use snake_case (expected: {1}, actual: {2}).", fragment,
                fragment.ToSnakeCase(), fragment)
            {
                Path = path,
                Level = LogLevels.Error
            });
            return false;
        }

        return true;
    }

    protected override List<TemplateResource>? LoadTemplate()
    {
        var templateEntryList =
            _virtualFileSystem.List(PackRootPath, "*.template.toml", recurseSubdirectories: true);
        if (templateEntryList == null)
        {
            return null;
        }

        List<TemplateResource> templateResourcesList = [];
        var suffixLength = ".template.toml".Length;
        foreach (var path in templateEntryList.Select(fileEntry => fileEntry.Path))
        {
            if (path == null)
            {
                continue;
            }

            var relativePath = path.GetRelativePath(PackRootPath);
            var pathSpitArray = relativePath.SplitPath();
            if (!CheckPath(path, pathSpitArray, suffixLength))
            {
                continue;
            }

            var text = _virtualFileSystem.ReadAllText(path);
            if (text == null)
            {
                continue;
            }

            templateResourcesList.Add(new TemplateResource
            {
                VirtualPath = path,
                ResourceId = relativePath.Substring(0, relativePath.Length - suffixLength).Replace('\\', '/'),
                Content = text
            });
        }

        return templateResourcesList;
    }

    public override void RegisterResourceType(Dictionary<string, Type> resourceTypeDictionary)
    {
        base.RegisterResourceType(resourceTypeDictionary);
        var resourceType = typeof(Resource);
        foreach (var type in resourceType.Assembly.GetTypes())
        {
            if (type.IsAbstract || !resourceType.IsAssignableFrom(type))
            {
                continue;
            }

            var attr = type.GetCustomAttribute<DataPackResourceAttribute>();
            if (attr is null)
            {
                continue;
            }

            if (!attr.AutoDeserialization)
            {
                continue;
            }

            resourceTypeDictionary.Add(attr.ResourceType, type);
        }
    }

    protected override void RegisterDependencies()
    {
        var dependencies = Manifest.PackDependencies;
        _dataRepository.SetDependencies(Manifest.Id,
            dependencies.Select(static dependency =>
                dependency.PackId));
    }

    protected override void StartLoadMessage()
    {
        OnMessage?.Invoke(new PackMessage("Load Data Pack:{0}...", Manifest.Id));
    }
}