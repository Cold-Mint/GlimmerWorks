namespace GlimmerWorks.Core.Sessions.Certification;

public interface ICertificationHandler
{
    /// <summary>
    /// <para>Is it certified?</para>
    /// <para>是否通过认证</para>
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    public bool Pass(ServerSession session);
}