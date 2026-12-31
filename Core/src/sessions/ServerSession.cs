namespace GlimmerWorks.Core.Sessions;

/// <summary>
/// <para>ServerSession</para>
/// <para>服务端会话</para>
/// </summary>
public sealed class ServerSession
{
    public string Id { get; } = Guid.NewGuid().ToString();
    public SessionInfo Info { get; set; }
    
    /// <summary>
    /// <para>Certified</para>
    /// <para>此会话是否已通过认证</para>
    /// </summary>
    public bool Certified { get; set; }

    /// <summary>
    /// <para>Permissions</para>
    /// <para>会话权限</para>
    /// </summary>
    /// <remarks>
    ///<para>It must be set by the server; permissions sent by the client are not feasible.</para>
    ///<para>必须由服务端设置，客户端发送的权限不可行。</para>
    /// </remarks>
    public string[] Permissions { get; set; } = [];
}