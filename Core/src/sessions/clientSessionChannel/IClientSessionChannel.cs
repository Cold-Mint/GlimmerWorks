using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Core.Sessions.Transport;

namespace GlimmerWorks.Core.Sessions.ClientSessionChannel;

/// <summary>
/// <para>IClientSessionChannel</para>
/// <para>客户端会话通道</para>
/// </summary>
public interface IClientSessionChannel
{
    ISessionTransport Transport { get; }

    /// <summary>
    /// <para>SendToServer</para>
    /// <para>发送消息到服务器</para>
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    Task SendToServer(ISessionMessage message);

    /// <summary>
    /// <para>Receive messages from the server</para>
    /// <para>接收来自服务端的消息</para>
    /// </summary>
    /// <returns></returns>
    IAsyncEnumerable<ISessionMessage> ReceiveFromServer();
}