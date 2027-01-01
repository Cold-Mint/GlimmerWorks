using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Shared.Reflection;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Sessions.Certification;

/// <summary>
/// <para>CertificationHandlerManager</para>
/// <para>认证处理管理器</para>
/// </summary>
public class CertificationHandlerManager
{
    private readonly Dictionary<CertificationType, ICertificationHandler> _handlers = [];

    internal CertificationHandlerManager(AppContext appContext)
    {
        var types = ReflectionHelper.Scan(appContext.Config.AssemblyWhiteList,
            ReflectionHelper.Create().AddTypeFilter<ICertificationHandler>()
                .AddAttributeFilter<CertificationHandlerAttribute>());
        foreach (var type in types)
        {
            var attr = type.GetCustomAttribute<CertificationHandlerAttribute>();
            if (attr == null)
            {
                continue;
            }

            var certificationHandlerObj = Activator.CreateInstance(type);
            if (certificationHandlerObj == null)
            {
                continue;
            }

            var certificationHandler = certificationHandlerObj as ICertificationHandler;
            if (certificationHandler == null)
            {
                continue;
            }

            _handlers[attr.CertificationType] = certificationHandler;
        }
    }

    /// <summary>
    /// <para>GetHandlers</para>
    /// <para>获取认证处理器</para>
    /// </summary>
    /// <param name="certificationType"></param>
    /// <returns></returns>
    public ICertificationHandler? GetHandlers(CertificationType certificationType)
    {
        return _handlers.GetValueOrDefault(certificationType);
    }
}