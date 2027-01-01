namespace GlimmerWorks.Core.Sessions.Messages;

/// <summary>
/// <para>ISessionMessage</para>
/// <para>会话消息</para>
/// </summary>
public interface ISessionMessage
{
    string? SessionId { get; set; }
}