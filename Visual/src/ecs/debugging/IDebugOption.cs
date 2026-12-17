namespace GlimmerWorks.Visual.Ecs.Debugging;

/// <summary>
/// <para>IDebugOption</para>
/// <para>一个可开关的调试项。实现类负责判断配置是否启用自己，并输出调试内容。</para>
/// </summary>
public interface IDebugOption
{
    /// <summary>
    /// <para>Whether this option is enabled by the current debug configuration.</para>
    /// <para>当前调试配置是否启用了这个选项。</para>
    /// </summary>
    bool IsEnabled(DebugConfig config);

    /// <summary>
    /// <para>Produce text lines and/or draw overlays for this frame.</para>
    /// <para>为当前帧输出文本行和/或绘制覆盖层。</para>
    /// </summary>
    void Update(DebugDrawContext context);
}
