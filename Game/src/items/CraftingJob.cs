using GlimmerWorks.Engine.Mods.Resources;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>One in-progress recipe. Instant recipes have a duration of zero; delayed recipes finish after a number of ticks.</para>
/// <para>一个正在进行的配方。瞬发配方持续时间为零；延迟配方会在指定 Tick 数后完成。</para>
/// </summary>
public sealed class CraftingJob
{
    public CraftingJob(RecipeResource recipe, long startTick, IItemStore store)
    {
        Recipe = recipe;
        Store = store;
        StartTick = startTick;
        DurationTicks = Math.Max(0, recipe.CraftTimeTicks);
        FinishTick = startTick + DurationTicks;
    }

    public RecipeResource Recipe { get; }

    public IItemStore Store { get; }

    public long StartTick { get; }

    public long FinishTick { get; }

    public int DurationTicks { get; }

    public bool IsComplete(long currentTick)
    {
        return currentTick >= FinishTick;
    }

    public long GetRemainingTicks(long currentTick)
    {
        return Math.Max(0, FinishTick - currentTick);
    }

    public float GetProgress(long currentTick)
    {
        if (DurationTicks <= 0)
        {
            return 1.0F;
        }

        return Math.Clamp((currentTick - StartTick) / (float)DurationTicks, 0.0F, 1.0F);
    }
}
