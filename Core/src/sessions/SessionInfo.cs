using GlimmerWorks.Core.Sessions.Certification;
using MemoryPack;

namespace GlimmerWorks.Core.Sessions;

[MemoryPackable]
public partial record struct SessionInfo(
    CertificationType CertificationType = CertificationType.Local
);