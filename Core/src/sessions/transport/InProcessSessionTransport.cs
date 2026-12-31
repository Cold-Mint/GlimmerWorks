using System.Threading.Channels;
using GlimmerWorks.Core.Sessions.Messages;

namespace GlimmerWorks.Core.Sessions.Transport;

/// <summary>
/// <para>InProcessSessionTransport</para>
/// <para>进程内会话传输</para>
/// </summary>
public class InProcessSessionTransport : ISessionTransport
{
    private readonly ChannelReader<ISessionMessage> _reader;
    private readonly ChannelWriter<ISessionMessage> _writer;

    internal InProcessSessionTransport(
        ChannelReader<ISessionMessage> reader,
        ChannelWriter<ISessionMessage> writer)
    {
        _reader = reader;
        _writer = writer;
    }

    public Task Send(ISessionMessage message)
    {
        return _writer.WriteAsync(message).AsTask();
    }

    public IAsyncEnumerable<ISessionMessage> Receive()
    {
        return _reader.ReadAllAsync();
    }

    public bool TryReceive(out ISessionMessage? message)
    {
        return _reader.TryRead(out message);
    }
}
