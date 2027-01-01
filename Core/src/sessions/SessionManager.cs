using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.Sessions;

public class ServerSessionManager
{
    /// <summary>
    /// <para>sessions</para>
    /// <para>会话</para>
    /// </summary>
    private readonly Dictionary<string, ServerSession> _sessions = new();

    private readonly List<ServerSession> _sessionList = [];

    private readonly AppContext _appContext;

    internal ServerSessionManager(AppContext appContext)
    {
        _appContext = appContext;
    }

    /// <summary>
    /// <para>Sessions</para>
    /// <para>获取所有的会话</para>
    /// </summary>
    public IReadOnlyList<ServerSession> Sessions => _sessionList;


    /// <summary>
    /// <para>GetSession</para>
    /// <para>获取会话</para>
    /// </summary>
    /// <param name="sessionId"></param>
    /// <returns></returns>
    public ServerSession? GetSession(string sessionId)
    {
        return _sessions.GetValueOrDefault(sessionId);
    }
    
    /// <summary>
    /// <para>AddSession</para>
    /// <para>添加会话</para>
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    public bool AddSession(ServerSession session)
    {
        var certificationType = session.Info.CertificationType;
        var certificationHandler =
            _appContext.CertificationHandlerManager.GetHandlers(certificationType);
        if (certificationHandler == null)
        {
            return false;
        }

        if (!certificationHandler.Pass(session))
        {
            return false;
        }

        var add = _sessions.TryAdd(session.Id, session);
        if (add)
        {
            _sessionList.Add(session);
        }

        return add;
    }

    /// <summary>
    /// <para>RemoveSession</para>
    /// <para>移除会话</para>
    /// </summary>
    /// <param name="sessionId"></param>
    /// <returns></returns>
    public bool RemoveSession(string sessionId)
    {
        return _sessions.Remove(sessionId);
    }
}