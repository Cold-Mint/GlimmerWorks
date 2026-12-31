using GlimmerWorks.Core.Sessions.Messages;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Sessions.messageHandlers;

/// <summary>
/// <para>Session message handler</para>
/// <para>会话消息处理器</para>
/// </summary>
public interface ISessionMessageHandler
{
    string[] Permissions { get; }

    Type MessageType { get; }

    void Handle(AppContext appContext, ServerSession session, ISessionMessage message);
}

public interface ISessionMessageHandler<T> : ISessionMessageHandler where T : ISessionMessage
{
    void Handle(AppContext appContext, ServerSession session, T sessionMessage);

    Type ISessionMessageHandler.MessageType => typeof(T);

    void ISessionMessageHandler.Handle(AppContext appContext, ServerSession session, ISessionMessage message)
    {
        if (message is T typedMessage)
        {
            Handle(appContext, session, typedMessage);
            return;
        }

        throw new ArgumentException(
            $"Message must be of type {typeof(T).FullName}.",
            nameof(message));
    }
}
