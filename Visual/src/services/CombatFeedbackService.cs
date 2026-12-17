using System.Collections.Concurrent;
using System.Numerics;
using GlimmerWorks.Core;

namespace GlimmerWorks.Visual.Feedback;

/// <summary>
/// <para>Style of one floating damage number.</para>
/// <para>浮动伤害数字的样式。</para>
/// </summary>
public enum DamageFeedbackKind
{
    Normal,
    PlayerHurt,
    Explosion,
    Heal
}

/// <summary>
/// <para>One damage event queued by the tick thread for the render-side feedback system.</para>
/// <para>Tick 线程排入、供渲染侧反馈系统消费的一次伤害事件。</para>
/// </summary>
public readonly record struct DamageFeedbackEvent(Vector2 WorldPosition, float Amount,
    DamageFeedbackKind Kind, DamageType DamageType);

/// <summary>
/// <para>
/// Thread-safe queue for combat feedback. Damage producers only enqueue events; the
/// render system creates and animates the UI widgets.
/// </para>
/// <para>
/// 战斗反馈的线程安全队列。伤害产生方只负责入队，渲染系统负责创建和驱动界面控件。
/// </para>
/// </summary>
public static class CombatFeedbackService
{
    private static readonly ConcurrentQueue<DamageFeedbackEvent> DamageEvents = new();
    private static readonly ConcurrentQueue<float> ShakeEvents = new();

    public static void ReportDamage(Vector2 worldPosition, float amount, DamageFeedbackKind kind,
        DamageType damageType)
    {
        if (amount == 0.0F)
        {
            return;
        }

        DamageEvents.Enqueue(new DamageFeedbackEvent(worldPosition, amount, kind, damageType));
        if (amount > 0.0F && kind == DamageFeedbackKind.PlayerHurt)
        {
            ReportShake(3.0F);
        }
    }

    public static void ReportShake(float strength)
    {
        if (strength > 0.0F)
        {
            ShakeEvents.Enqueue(strength);
        }
    }

    internal static bool TryDequeueDamage(out DamageFeedbackEvent feedback)
    {
        return DamageEvents.TryDequeue(out feedback);
    }

    internal static bool TryDequeueShake(out float strength)
    {
        return ShakeEvents.TryDequeue(out strength);
    }
}
