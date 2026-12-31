using GlimmerWorks.Core.Sessions.ClientSessionChannel;
using GlimmerWorks.Core.Sessions.Messages.Client.Archive;
using GlimmerWorks.Core.Sessions.ServerSessionChannel;
using GlimmerWorks.Core.Sessions.Transport;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

public class InProcessSessionChannelTests
{
    /// <summary>
    /// <para>Client and server in-process channels can exchange messages</para>
    /// <para>客户端和服务端进程内通道可以双向收发消息</para>
    /// </summary>
    [Fact]
    public async Task ClientAndServerChannelsCanExchangeMessages()
    {
        var transportPair = SessionTransportPair.CreateInProcessSessionPair();
        var clientChannel = new InProcessClientSessionChannel(transportPair.Client);
        var appContext = new AppContext
        {
            ServerSessionChannel = new InProcessServerSessionChannel(transportPair.Server)
        };
        var serverChannel = appContext.ServerSessionChannel;
        Assert.NotNull(serverChannel);
        await clientChannel.SendToServer(new ListArchiveMessage());
        await using (var serverEnumerator = serverChannel.ReceiveFromClient().GetAsyncEnumerator())
        {
            Assert.True(await serverEnumerator.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.IsType<ListArchiveMessage>(serverEnumerator.Current);
        }

        await serverChannel.SendToClient(new CreateArchiveMessage());
        await using (var clientEnumerator = clientChannel.ReceiveFromServer().GetAsyncEnumerator())
        {
            Assert.True(await clientEnumerator.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.IsType<CreateArchiveMessage>(clientEnumerator.Current);
        }
    }
}