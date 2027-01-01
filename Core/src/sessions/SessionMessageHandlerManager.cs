using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Shared.Extensions;
using GlimmerWorks.Core.Sessions.messageHandlers;
using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Shared.Reflection;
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
    private readonly AppContext _appContext;

    internal SessionMessageHandlerManager(AppContext appContext)
    {
        _appContext = appContext;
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
    private ISessionMessageHandler? GetHandler(Type messageType, bool clientToServer = true)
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
    /// <param name="message"></param>
    /// <param name="clientToServer"></param>
    /// <returns>Whether a permitted handler handled the message.</returns>
    public bool Dispatch(
        ISessionMessage message,
        bool clientToServer = true)
    {
        var sessionId = message.SessionId;
        if (string.IsNullOrEmpty(sessionId))
        {
            return false;
        }
        var serverSession = _appContext.ServerSessionManager.GetSession(sessionId);
        if (serverSession == null)
        {
            return false;
        }

        var handler = GetHandler(message.GetType(), clientToServer);
        if (handler == null)
        {
            return false;
        }

        if (!HasPermissions(serverSession.Permissions, handler.Permissions))
        {
            return false;
        }

        handler.Handle(_appContext, serverSession, message);
        return true;
    }

    private static bool HasPermissions(string[] sessionPermissions, string[] requiredPermissions)
    {
        return requiredPermissions.All(requiredPermission =>
            sessionPermissions.Any(requiredPermission.WildcardMatch));
    }
}