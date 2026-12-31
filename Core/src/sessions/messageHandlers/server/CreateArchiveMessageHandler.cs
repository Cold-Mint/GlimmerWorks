using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Sessions.messageHandlers;
using GlimmerWorks.Core.Sessions.Messages.Client.Archive;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Sessions.MessageHandlers.Server;

/// <summary>
/// <para>Create archive handler</para>
/// <para>创建存档处理器</para>
/// </summary>
[UsedImplicitly]
[SessionMessageHandler<CreateArchiveMessage>(clientToServer: true)]
public class CreateArchiveMessageHandler : ISessionMessageHandler<CreateArchiveMessage>
{
    public string[] Permissions { get; } = [Permission.CreateArchive];

    public void Handle(AppContext appContext, ServerSession session, CreateArchiveMessage sessionMessage)
    {
        var archiveManifest = sessionMessage.ArchiveManifest;
        if (archiveManifest == null)
        {
            return;
        }

        appContext.ArchiveManager.CreateArchive(archiveManifest);
    }
}