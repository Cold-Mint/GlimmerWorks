using GlimmerWorks.Core.Contexts;
using GlimmerWorks.Core.Extensions;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Mods.Packs;

public abstract class BasePack(
    AppContext appContext,
    VirtualPath packRootPath,
    PackManifest manifest)
{
    /// <summary>
    /// <para>resourceTypeDictionary</para>
    /// <para>资源类型转需要序列化的目标类型</para>
    /// </summary>
    private readonly Dictionary<string, Type> _resourceTypeDictionary = new();

    protected AppContext AppContext => appContext;

    protected VirtualPath PackRootPath => packRootPath;

    public Action<PackMessage>? OnMessage { get; set; }

    public Dictionary<string, Type> ResourceTypeDictionary => _resourceTypeDictionary;

    /// <summary>
    /// <para>Whether the pack is read-only (a built-in pack).</para>
    /// <para>该包是否为只读包（内置包）。</para>
    /// </summary>
    public bool IsReadOnly { get; internal set; }


    /// <summary>
    /// <para>RegisterResourceType</para>
    /// <para>注册资源类型</para>
    /// </summary>
    /// <param name="resourceTypeDictionary"></param>
    public virtual void RegisterResourceType(Dictionary<string, Type> resourceTypeDictionary)
    {
    }

    /// <summary>
    /// <para>Manually register resources from the file</para>
    /// <para>手动从文件注册资源</para>
    /// </summary>
    /// <param name="fileEntry"></param>
    /// <param name="resourceType"></param>
    /// <returns></returns>
    protected virtual List<Resource>? RegisterResourceManually(string resourceType,
        FileEntry fileEntry)
    {
        return null;
    }

    /// <summary>
    /// <para>LoadAllTemplate</para>
    /// <para>加载并注册全部模板</para>
    /// </summary>
    /// <returns></returns>
    public void LoadAllTemplate()
    {
        var templateResourceList = LoadTemplate();
        if (templateResourceList == null)
        {
            return;
        }

        foreach (var templateResource in templateResourceList)
        {
            RegisterResource(templateResource);
        }
    }

    /// <summary>
    /// <para>LoadTemplate</para>
    /// <para>加载模板</para>
    /// </summary>
    /// <returns></returns>
    protected virtual List<TemplateResource>? LoadTemplate()
    {
        return null;
    }

    /// <summary>
    /// <para>Load</para>
    /// <para>加载</para>
    /// </summary>
    /// <returns></returns>
    public bool Load()
    {
        StartLoadMessage();
        RegisterDependencies();
        if (!ShouldScanFiles())
        {
            return true;
        }

        var fileEntryList = appContext.VirtualFileSystem.List(packRootPath, recurseSubdirectories: true);
        if (fileEntryList == null)
        {
            return false;
        }

        var resourceCount = 0;
        foreach (var fileEntry in fileEntryList)
        {
            if (fileEntry.IsDirectory)
            {
                continue;
            }

            resourceCount += HandleSingleFile(fileEntry);
        }

        var afterScanFiles = AfterScanFiles();
        if (afterScanFiles != null)
        {
            resourceCount += afterScanFiles.Count(RegisterResource);
        }

        return resourceCount > 0;
    }

    private int HandleSingleFile(FileEntry fileEntry)
    {
        var resourceType = fileEntry.GetResourceType();
        if (resourceType == null)
        {
            return 0;
        }

        if (_resourceTypeDictionary.TryGetValue(resourceType, out var type))
        {
            //For resources that have specified the conversion type, automatic registration is performed.
            //对于指定了转换类型的资源，自动注册。
            var path = fileEntry.Path;
            if (path == null)
            {
                return 0;
            }

            var typeObj = appContext.VirtualFileSystem.ReadToml(path, type, new TomlContext
            {
                AppContext = appContext,
                RequesterPackId = manifest.Id
            });
            if (typeObj is not Resource resource)
            {
                return 0;
            }

            if (RegisterResource(resource))
            {
                return 1;
            }
        }
        else
        {
            var resources =
                RegisterResourceManually(resourceType, fileEntry);
            if (resources == null)
            {
                return 0;
            }

            return resources.Count(RegisterResource);
        }

        return 0;
    }

    /// <summary>
    /// <para>AfterScanFiles</para>
    /// <para>扫描文件之后</para>
    /// </summary>
    protected virtual List<Resource>? AfterScanFiles()
    {
        return null;
    }

    /// <summary>
    /// <para>RegisterResource</para>
    /// <para>注册资源</para>
    /// </summary>
    /// <param name="resource"></param>
    /// <returns></returns>
    private bool RegisterResource(Resource resource)
    {
        resource.PackId = manifest.Id;
        if (resource is not TemplateResource && !resource.ResourceId.IsSnakeCase())
        {
            OnMessage?.Invoke(new PackMessage(
                "{0} must use snake_case (expected: {1}, actual: {2}).", "resource_id",
                resource.ResourceId.ToSnakeCase(), resource.ResourceId)
            {
                Path = resource.VirtualPath,
                Level = LogLevels.Error
            });
            return false;
        }

        OnMessage?.Invoke(new PackMessage(
            "Register resource{0}：{1}:{2}", resource.GetType().Name, resource.PackId,
            resource.ResourceId));
        return appContext.DataRepository.Register(resource);
    }

    /// <summary>
    /// <para>ShouldScanFiles</para>
    /// <para>是否需要扫描文件</para>
    /// </summary>
    /// <returns></returns>
    protected abstract bool ShouldScanFiles();

    /// <summary>
    /// <para>StartLoadMessage</para>
    /// <para>开始加载时的消息</para>
    /// </summary>
    /// <returns></returns>
    protected virtual void StartLoadMessage()
    {
    }

    /// <summary>
    /// <para>RegisterDependencies</para>
    /// <para>注册清单中声明的包依赖</para>
    /// </summary>
    protected virtual void RegisterDependencies()
    {
    }

    public PackManifest Manifest => manifest;
}