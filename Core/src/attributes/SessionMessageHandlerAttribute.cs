using GlimmerWorks.Core.Sessions.Messages;
using JetBrains.Annotations;

namespace GlimmerWorks.Core.Attributes;

/// <summary>
/// <para>For use after reflection by BiomeDecoratorManager</para>
/// <para>供BiomeDecoratorManager反射后使用</para>
/// </summary>
[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public abstract class SessionMessageHandlerAttribute(bool clientToServer) : Attribute
{
    public bool ClientToServer { get; } = clientToServer;

    public abstract Type SessionMessageType { get; }
}

/// <summary>
/// <para>This generic type is for use with class annotations</para>
/// <para>此泛型类型供类标注使用</para>
/// </summary>
/// <typeparam name="T"></typeparam>
[UsedImplicitly]
[AttributeUsage(AttributeTargets.Class)]
public class SessionMessageHandlerAttribute<T>(bool clientToServer) : SessionMessageHandlerAttribute(clientToServer)
    where T : ISessionMessage
{
    public override Type SessionMessageType { get; } = typeof(T);
}