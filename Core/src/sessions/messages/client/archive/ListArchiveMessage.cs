using MemoryPack;

namespace GlimmerWorks.Core.Sessions.Messages.Client.Archive;

/// <summary>
/// <para>ListArchiveMessage</para>
/// <para>列出存档</para>
/// </summary>
[MemoryPackable]
public partial record struct ListArchiveMessage : ISessionMessage
{
    public string? SessionId { get; set; }
}