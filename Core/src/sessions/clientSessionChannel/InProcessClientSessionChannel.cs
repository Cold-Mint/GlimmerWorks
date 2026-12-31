using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Core.Sessions.Transport;

namespace GlimmerWorks.Core.Sessions.ClientSessionChannel;

/// <summary>
/// <para>InProcessClientSessionChannel</para>
/// <para>进程内客户端会话通道</para>
/// </summary>
public class InProcessClientSessionChannel(ISessionTransport transport) : IClientSessionChannel
{
    public ISessionTransport Transport { get; } = transport;

    public Task SendToServer(ISessionMessage message)
    {
        return Transport.Send(message);
    }

    public IAsyncEnumerable<ISessionMessage> ReceiveFromServer()
    {
        return Transport.Receive();
    }
}
