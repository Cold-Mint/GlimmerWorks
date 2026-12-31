using GlimmerWorks.Core.Sessions.Messages;
using GlimmerWorks.Core.Sessions.Transport;

namespace GlimmerWorks.Core.Sessions.ServerSessionChannel;

/// <summary>
/// <para>InProcessServerSessionChannel</para>
/// <para>进程内服务端会话通道</para>
/// </summary>
public class InProcessServerSessionChannel(ISessionTransport transport) : IServerSessionChannel
{
    public ISessionTransport Transport { get; } = transport;

    public Task SendToClient(ISessionMessage message)
    {
        return Transport.Send(message);
    }

    public IAsyncEnumerable<ISessionMessage> ReceiveFromClient()
    {
        return Transport.Receive();
    }
}
