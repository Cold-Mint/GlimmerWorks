using GlimmerWorks.Core.Sessions.Messages;

namespace GlimmerWorks.Core.Sessions.Transport;

/// <summary>
/// <para>SessionTransport</para>
/// <para>会话传输</para>
/// </summary>
public interface ISessionTransport
{
    /// <summary>
    /// <para>Send</para>
    /// <para>发送</para>
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    Task Send(ISessionMessage message);

    /// <summary>
    /// <para>Receive</para>
    /// <para>接受</para>
    /// </summary>
    /// <returns></returns>
    IAsyncEnumerable<ISessionMessage> Receive();

    /// <summary>
    /// <para>Try to receive a message without waiting</para>
    /// <para>尝试非阻塞地接收一条消息</para>
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    bool TryReceive(out ISessionMessage? message);
}