using GlimmerWorks.Core;
using GlimmerWorks.Core.Sessions;
using GlimmerWorks.Core.Sessions.Certification;
using GlimmerWorks.Core.Sessions.Messages.Client.Archive;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

public class SessionMessageHandlerManagerTests
{
    /// <summary>
    /// <para>Handler is discovered and permission is required before dispatch</para>
    /// <para>处理器会被扫描，分发前会检查权限</para>
    /// </summary>
    [Fact]
    public void CreateArchiveHandlerRequiresPermission()
    {
        var appContext = new AppContext();
        var manager = appContext.SessionMessageHandlerManager;
        var message = new CreateArchiveMessage();

        var handler = manager.GetHandler(typeof(CreateArchiveMessage));
        Assert.NotNull(handler);
        Assert.Contains(Permission.CreateArchive, handler.Permissions);

        var session = new ServerSession
        {
            Info = new SessionInfo()
        };

        Assert.False(manager.Dispatch(appContext, session, message));

        session.Permissions = [Permission.CreateArchive];
        Assert.True(manager.Dispatch(appContext, session, message));
    }
}