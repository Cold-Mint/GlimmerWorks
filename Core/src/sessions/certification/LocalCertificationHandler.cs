using GlimmerWorks.Core.Attributes;

namespace GlimmerWorks.Core.Sessions.Certification;

/// <summary>
/// <para>LocalCertificationHandler</para>
/// <para>本地认证</para>
/// </summary>
[CertificationHandler(CertificationType.Local)]
public class LocalCertificationHandler : ICertificationHandler
{
    public bool Pass(ServerSession session)
    {
        return true;
    }
}