using GlimmerWorks.Core.Archive;
using MemoryPack;

namespace GlimmerWorks.Core.Sessions.Messages.Client.Archive;

/// <summary>
/// <para>CreateArchiveMessage</para>
/// <para>创建存档</para>
/// </summary>
[MemoryPackable]
public partial record struct CreateArchiveMessage : ISessionMessage
{
    public string? SessionId { get; set; }
    public ArchiveManifest? ArchiveManifest { get; set; }
}