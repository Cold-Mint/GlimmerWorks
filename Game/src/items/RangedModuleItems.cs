using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>Runtime projectile body module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时弹体模块。</para>
/// </summary>
public sealed class ProjectileModuleItem(ProjectileModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new ProjectileModuleItemResource Resource => (ProjectileModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime direct-damage module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时直接伤害模块。</para>
/// </summary>
public sealed class DamageModuleItem(DamageModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new DamageModuleItemResource Resource => (DamageModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime explosion payload module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时爆炸载荷模块。</para>
/// </summary>
public sealed class ExplosionModuleItem(ExplosionModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new ExplosionModuleItemResource Resource => (ExplosionModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime spread-angle module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时散射角度模块。</para>
/// </summary>
public sealed class SpreadAngleModuleItem(SpreadAngleModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new SpreadAngleModuleItemResource Resource => (SpreadAngleModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime projectile-count module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时散射数量模块。</para>
/// </summary>
public sealed class ProjectileCountModuleItem(ProjectileCountModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new ProjectileCountModuleItemResource Resource => (ProjectileCountModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime sticky module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时黏性模块。</para>
/// </summary>
public sealed class StickyModuleItem(StickyModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new StickyModuleItemResource Resource => (StickyModuleItemResource)Definition;
}

/// <summary>
/// <para>Runtime timed-explosion module for composable ranged weapons.</para>
/// <para>可组合远程武器的运行时定时爆炸模块。</para>
/// </summary>
public sealed class TimedExplosionModuleItem(TimedExplosionModuleItemResource resource, ItemStatus itemStatus)
    : PassiveAbilityItem(resource, itemStatus)
{
    public new TimedExplosionModuleItemResource Resource => (TimedExplosionModuleItemResource)Definition;
}
