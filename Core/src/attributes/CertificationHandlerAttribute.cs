using GlimmerWorks.Core.Sessions.Certification;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.Attributes;

[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public class CertificationHandlerAttribute(CertificationType certificationType) : Attribute
{
    public CertificationType CertificationType { get; set; } = certificationType;
}