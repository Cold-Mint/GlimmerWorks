using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Core.Sessions.Transport;

namespace GlimmerWorks.Core.Sessions.ServerSessionChannel;

/// <summary>
/// <para>IServerSessionChannel</para>
/// <para>服务端会话通道</para>
/// </summary>
public interface IServerSessionChannel
{
    ISessionTransport Transport { get; }

    /// <summary>
    /// <para>SendToClient</para>
    /// <para>发送到客户端</para>
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    Task SendToClient(ISessionMessage message);

    /// <summary>
    /// <para>Receive messages sent by the client</para>
    /// <para>接收客户端发来的消息</para>
    /// </summary>
    /// <returns></returns>
    IAsyncEnumerable<ISessionMessage> ReceiveFromClient();
}