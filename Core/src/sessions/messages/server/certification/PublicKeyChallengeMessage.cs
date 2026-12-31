using MemoryPack;

namespace GlimmerWorks.Core.Sessions.Messages.Server.Certification;

/// <summary>
/// <para>PublicKeyChallengeMessage</para>
/// <para>服务端发送给客户端的随机挑战</para>
/// </summary>
[MemoryPackable]
public partial record struct PublicKeyChallengeMessage(byte[] Challenge) : ISessionMessage;