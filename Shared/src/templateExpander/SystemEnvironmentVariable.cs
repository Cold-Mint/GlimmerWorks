using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.TemplateExpander;

/// <summary>
/// <para>System environment variables that are available while expanding a template.</para>
/// <para>展开模板时可用的系统环境变量。</para>
/// </summary>
internal class SystemEnvironmentVariable(string fileName, string packId)
{
    /// <summary>
    /// <para>System variables are prefixed with "@" to distinguish them from user variables.</para>
    /// <para>系统变量以 "@" 开头，以便与用户变量区分。</para>
    /// </summary>
    private const string SystemVariablePrefix = "@";

    /// <summary>
    /// <para>Variable that expands to the name of the template file.</para>
    /// <para>展开为模板文件名的变量。</para>
    /// </summary>
    private const string FileNameKey = $"{SystemVariablePrefix}fileName";

    /// <summary>
    /// <para>Variable that expands to the requester pack id.</para>
    /// <para>展开为请求者资产包 ID 的变量。</para>
    /// </summary>
    private const string PackIdKey = $"{SystemVariablePrefix}packId";

    /// <summary>
    /// <para>Variable that expands to the resource name parsed from the file name.</para>
    /// <para>展开为从文件名中解析出的资源名的变量。</para>
    /// </summary>
    private const string ResourceNameKey = $"{SystemVariablePrefix}resourceName";

    /// <summary>
    /// <para>Name of the template file being expanded, including its extension.</para>
    /// <para>正在展开的模板文件名，包含扩展名。</para>
    /// </summary>
    public string FileName { get; } = fileName;

    /// <summary>
    /// <para>Resource name parsed from the file name, e.g. <c>air</c> for <c>air.tile.toml</c>.</para>
    /// <para>从文件名中解析出的资源名，例如 <c>air.tile.toml</c> 对应 <c>air</c>。</para>
    /// </summary>
    public string ResourceName { get; } = GetResourceName(fileName);

    /// <summary>
    /// <para>Id of the pack that requested the expansion.</para>
    /// <para>请求展开的资产包 ID。</para>
    /// </summary>
    public string PackId { get; } = packId;

    /// <summary>
    /// <para>Create the system environment variables for a template file.</para>
    /// <para>为模板文件创建系统环境变量。</para>
    /// </summary>
    /// <param name="virtualPath">Path of the template file. / 模板文件路径。</param>
    /// <param name="packId">Requester pack id. / 请求者资产包 ID。</param>
    /// <returns></returns>
    public static SystemEnvironmentVariable FromPath(VirtualPath virtualPath, string packId)
    {
        return new SystemEnvironmentVariable(Path.GetFileName(virtualPath.Path), packId);
    }

    /// <summary>
    /// <para>GetValue</para>
    /// <para>获取变量值</para>
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public string? GetValue(string key)
    {
        return key switch
        {
            FileNameKey => FileName,
            PackIdKey => PackId,
            ResourceNameKey => ResourceName,
            _ => null
        };
    }

    /// <summary>
    /// <para>ContainsKey</para>
    /// <para>是否包含某个变量</para>
    /// </summary>
    /// <param name="key"></param>
    /// <returns></returns>
    public static bool ContainsKey(string key) => key is FileNameKey or PackIdKey or ResourceNameKey;

    /// <summary>
    /// <para>Replace system environment variables in the given text.</para>
    /// <para>替换给定文本中的系统环境变量。</para>
    /// </summary>
    /// <param name="text"></param>
    /// <returns></returns>
    public string Apply(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        return text
            .Replace($"{{{FileNameKey}}}", FileName, StringComparison.Ordinal)
            .Replace($"{{{PackIdKey}}}", PackId, StringComparison.Ordinal)
            .Replace($"{{{ResourceNameKey}}}", ResourceName, StringComparison.Ordinal);
    }

    /// <summary>
    /// <para>Parse the resource name from a template file path.</para>
    /// <para>从模板文件路径中解析资源名。</para>
    /// </summary>
    /// <param name="virtualPath"></param>
    /// <returns></returns>
    public static string GetResourceName(VirtualPath virtualPath)
    {
        return GetResourceName(Path.GetFileName(virtualPath.Path));
    }

    /// <summary>
    /// <para>Parse the resource name from a template file name such as <c>air.tile.toml</c>.</para>
    /// <para>从 <c>air.tile.toml</c> 这类模板文件名中解析资源名。</para>
    /// </summary>
    /// <param name="fileName"></param>
    /// <returns></returns>
    private static string GetResourceName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        var lastDot = name.LastIndexOf('.');
        return lastDot < 0 ? name : name[..lastDot];
    }
}