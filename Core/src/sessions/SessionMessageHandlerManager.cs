using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Reflection;
using GlimmerWorks.Core.Sessions.messageHandlers;
using GlimmerWorks.Core.Sessions.Messages;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Sessions;

/// <summary>
/// <para>SessionMessageHandlerManager</para>
/// <para>会话消息处理器管理器</para>
/// </summary>
public class SessionMessageHandlerManager
{
    private readonly Dictionary<Type, ISessionMessageHandler> _clientToServerHandlers = [];
    private readonly Dictionary<Type, ISessionMessageHandler> _serverToClientHandlers = [];

    internal SessionMessageHandlerManager(AppContext appContext)
    {
        var types = ReflectionHelper.Scan(appContext.Config.AssemblyWhiteList,
            ReflectionHelper.Create().AddTypeFilter<ISessionMessageHandler>()
                .AddAttributeFilter<SessionMessageHandlerAttribute>());
        foreach (var type in types)
        {
            var attr = type.GetCustomAttribute<SessionMessageHandlerAttribute>();
            if (attr == null)
            {
                continue;
            }

            if (Activator.CreateInstance(type) is not ISessionMessageHandler handler)
            {
                continue;
            }

            var handlers = attr.ClientToServer
                ? _clientToServerHandlers
                : _serverToClientHandlers;
            handlers[attr.SessionMessageType] = handler;
        }
    }

    /// <summary>
    /// <para>GetHandler</para>
    /// <para>获取消息处理器</para>
    /// </summary>
    /// <param name="messageType"></param>
    /// <param name="clientToServer"></param>
    /// <returns></returns>
    public ISessionMessageHandler? GetHandler(Type messageType, bool clientToServer = true)
    {
        var handlers = clientToServer
            ? _clientToServerHandlers
            : _serverToClientHandlers;
        return handlers.GetValueOrDefault(messageType);
    }

    /// <summary>
    /// <para>Dispatch</para>
    /// <para>分发消息到对应的处理器</para>
    /// </summary>
    /// <param name="appContext"></param>
    /// <param name="session"></param>
    /// <param name="message"></param>
    /// <param name="clientToServer"></param>
    /// <returns>Whether a permitted handler handled the message.</returns>
    public bool Dispatch(
        AppContext appContext,
        ServerSession session,
        ISessionMessage message,
        bool clientToServer = true)
    {
        var handler = GetHandler(message.GetType(), clientToServer);
        if (handler == null)
        {
            return false;
        }

        if (!HasPermissions(session, handler.Permissions))
        {
            return false;
        }

        handler.Handle(appContext, session, message);
        return true;
    }

    private static bool HasPermissions(ServerSession session, string[] requiredPermissions)
    {
        return requiredPermissions.All(permission => session.Permissions.Contains(permission));
    }
}
