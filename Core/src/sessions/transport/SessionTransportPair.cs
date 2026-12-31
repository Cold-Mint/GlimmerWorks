using System.Threading.Channels;
using GlimmerWorks.Core.Sessions.Messages;

namespace GlimmerWorks.Core.Sessions.Transport;

/// <summary>
/// <para>SessionTransportPair</para>
/// <para>一对相互连通的客户端/服务端会话传输</para>
/// </summary>
public sealed class SessionTransportPair(ISessionTransport client, ISessionTransport server)
{
    public ISessionTransport Client { get; } = client;

    public ISessionTransport Server { get; } = server;

    /// <summary>
    /// <para>CreatePair</para>
    /// <para>创建一对相互连通的客户端/服务端传输</para>
    /// </summary>
    /// <returns></returns>
    public static SessionTransportPair CreateInProcessSessionPair()
    {
        var clientToServer = Channel.CreateUnbounded<ISessionMessage>();
        var serverToClient = Channel.CreateUnbounded<ISessionMessage>();

        var clientTransport = new InProcessSessionTransport(
            serverToClient.Reader,
            clientToServer.Writer);
        var serverTransport = new InProcessSessionTransport(
            clientToServer.Reader,
            serverToClient.Writer);

        return new SessionTransportPair(clientTransport, serverTransport);
    }
}