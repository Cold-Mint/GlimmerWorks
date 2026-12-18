using GlimmerWorks.Core.Math;
using Xunit;

namespace GlimmerWorks.CoreTests.Math;

public class BitSetTests
{
    /// <summary>
    /// <para>Verifies that a newly created bit set is all zero.</para>
    /// <para>验证新建的位集合所有位均为 0。</para>
    /// </summary>
    [Fact]
    public void NewBitSet_IsAllZero()
    {
        var bits = new BitSet(10);

        Assert.Equal(10, bits.Size());
        Assert.True(bits.None());
        Assert.False(bits.Any());
        Assert.Equal("0000000000", bits.ToString());
    }

    /// <summary>
    /// <para>Verifies that setting and testing bits works across 64-bit word boundaries.</para>
    /// <para>验证跨 64 位字边界的位设置与读取。</para>
    /// </summary>
    [Fact]
    public void SetAndTest_WorksForBitsAcrossWords()
    {
        var bits = new BitSet(130);

        bits.Set(0);
        bits.Set(63);
        bits.Set(64);
        bits.Set(129);

        Assert.True(bits.Test(0));
        Assert.True(bits.Test(63));
        Assert.True(bits.Test(64));
        Assert.True(bits.Test(129));
        Assert.Equal(4, bits.Count());
    }

    /// <summary>
    /// <para>Verifies that setting all bits does not set unused trailing bits.</para>
    /// <para>验证全置位时不会设置尾部未使用的位。</para>
    /// </summary>
    [Fact]
    public void SetAll_DoesNotSetUnusedBits()
    {
        var bits = new BitSet(70);

        bits.Set();

        Assert.True(bits.All());
        Assert.Equal(70, bits.Count());
    }

    /// <summary>
    /// <para>Verifies that shifts handle word boundaries and mask unused bits.</para>
    /// <para>验证移位操作能正确处理字边界并屏蔽未使用的位。</para>
    /// </summary>
    [Fact]
    public void Shift_HandlesWordBoundariesAndMasksUnusedBits()
    {
        var bits = new BitSet(70);
        bits.Set(0);
        bits.Set(63);

        var left = bits << 1;
        var right = bits >> 1;

        Assert.True(left[1]);
        Assert.True(left[64]);
        Assert.Equal(2, left.Count());
        Assert.True(right[62]);
        Assert.Equal(1, right.Count());
    }

    /// <summary>
    /// <para>Verifies the bitwise OR, AND, XOR and NOT operators.</para>
    /// <para>验证按位或、与、异或及取反运算符。</para>
    /// </summary>
    [Fact]
    public void Operators_CombineBits()
    {
        var left = new BitSet(8);
        var right = new BitSet(8);
        left.Set(1);
        left.Set(2);
        right.Set(2);
        right.Set(3);

        Assert.Equal("00001110", (left | right).ToString());
        Assert.Equal("00000100", (left & right).ToString());
        Assert.Equal("00001010", (left ^ right).ToString());
        Assert.Equal("11111001", (~left).ToString());
    }

    /// <summary>
    /// <para>Verifies that accessing an out-of-range bit index throws an exception.</para>
    /// <para>验证访问越界的位索引时抛出异常。</para>
    /// </summary>
    /// <param name="index">The out-of-range bit index. 越界的位索引。</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(8)]
    public void IndexOutOfRange_Throws(int index)
    {
        var bits = new BitSet(8);

        Assert.Throws<ArgumentOutOfRangeException>(() => bits.Test(index));
    }

    /// <summary>
    /// <para>Verifies that converting a bit set that exceeds 64 bits throws an overflow exception.</para>
    /// <para>验证当位集合超出 64 位时转换为 UInt64 会抛出溢出异常。</para>
    /// </summary>
    [Fact]
    public void ToUInt64_ThrowsWhenBitsDoNotFit()
    {
        var bits = new BitSet(65);
        bits.Set(64);

        Assert.Throws<OverflowException>(() => bits.ToUInt64());
    }
}
