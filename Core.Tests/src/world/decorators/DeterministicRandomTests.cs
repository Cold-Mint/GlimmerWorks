using GlimmerWorks.Core.World.Decorators;
using Xunit;

namespace GlimmerWorks.CoreTests.World.Decorators;

public class DeterministicRandomTests
{
    /// <summary>
    /// <para>Verifies that the same inputs always produce the same index within the requested range.</para>
    /// <para>验证相同输入总是产生相同且位于指定范围内的索引。</para>
    /// </summary>
    [Fact]
    public void NextIndex_IsDeterministicForSameInputs()
    {
        var first = DeterministicRandom.NextIndex(16, 12345, 2, -3, 4, 5, 7, 99UL);
        var second = DeterministicRandom.NextIndex(16, 12345, 2, -3, 4, 5, 7, 99UL);

        Assert.Equal(first, second);
        Assert.InRange(first, 0, 15);
    }

    /// <summary>
    /// <para>Verifies that a non-positive count returns -1.</para>
    /// <para>验证当数量非正时返回 -1。</para>
    /// </summary>
    [Fact]
    public void NextIndex_ReturnsMinusOneWhenCountIsNotPositive()
    {
        Assert.Equal(-1, DeterministicRandom.NextIndex(0, 1, 0, 0, 0, 0, 0, 0));
        Assert.Equal(-1, DeterministicRandom.NextIndex(-5, 1, 0, 0, 0, 0, 0, 0));
    }
}
