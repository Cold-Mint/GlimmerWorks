using System.Numerics;

namespace GlimmerWorks.Engine.Math;

/// <summary>
/// <para>BitSet</para>
/// <para>对外公开的Api模仿C++</para>
/// </summary>
public sealed class BitSet : IEquatable<BitSet>
{
    private readonly ulong[] _data;
    private readonly int _bitCount;

    public BitSet(int bitCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bitCount);

        _bitCount = bitCount;

        //Round up to +63.
        //+63向上取整。
        var wordCount = (bitCount + 63L) / 64L;
        _data = new ulong[(int)wordCount];
    }

    /// <summary>
    /// <para>Copy constructor.</para>
    /// <para>复制构造函数。</para>
    /// </summary>
    public BitSet(BitSet other)
    {
        ArgumentNullException.ThrowIfNull(other);

        _bitCount = other._bitCount;
        _data = new ulong[other._data.Length];
        Array.Copy(other._data, _data, _data.Length);
    }

    /// <summary>
    /// <para>Number of bits in this set.</para>
    /// <para>位集合中的位数。</para>
    /// </summary>
    public int Size() => _bitCount;

    /// <summary>
    /// <para>Get or set a bit. Equivalent to the non-const operator[] of std::bitset.</para>
    /// <para>获取或设置某一位。等价于 std::bitset 的非 const operator[]。</para>
    /// </summary>
    public bool this[int index]
    {
        get => Test(index);
        set => Set(index, value);
    }

    /// <summary>
    /// <para>Set all the bits to 1</para>
    /// <para>设置所有的位为1</para>
    /// </summary>
    public void Set()
    {
        for (var i = 0; i < _data.Length; i++)
        {
            _data[i] = ulong.MaxValue;
        }

        MaskUnusedBits();
    }

    /// <summary>
    /// <para>Set the bit at the given index to 1.</para>
    /// <para>将指定索引的位设置为 1。</para>
    /// </summary>
    /// <param name="index">Zero-based bit index. 从 0 开始的位索引。</param>
    public void Set(int index) => Set(index, true);

    /// <summary>
    /// <para>Set the bit at the given index to the specified value.</para>
    /// <para>将指定索引的位设置为指定值。</para>
    /// </summary>
    public void Set(int index, bool value)
    {
        EnsureIndex(index);

        var wordIndex = index / 64;
        var bitOffset = index % 64;
        var mask = 1UL << bitOffset;

        if (value)
        {
            _data[wordIndex] |= mask;
        }
        else
        {
            _data[wordIndex] &= ~mask;
        }
    }

    /// <summary>
    /// <para>Set all the bits to 0.</para>
    /// <para>将所有位设置为 0。</para>
    /// </summary>
    public void Reset() => Array.Clear(_data);

    /// <summary>
    /// <para>Set the bit at the given index to 0.</para>
    /// <para>将指定索引的位设置为 0。</para>
    /// </summary>
    public void Reset(int index)
    {
        EnsureIndex(index);

        var wordIndex = index / 64;
        var bitOffset = index % 64;
        _data[wordIndex] &= ~(1UL << bitOffset);
    }

    /// <summary>
    /// <para>Toggle all the bits.</para>
    /// <para>翻转所有位。</para>
    /// </summary>
    public void Flip()
    {
        for (var i = 0; i < _data.Length; i++)
        {
            _data[i] = ~_data[i];
        }

        MaskUnusedBits();
    }

    /// <summary>
    /// <para>Toggle the bit at the given index.</para>
    /// <para>翻转指定索引的位。</para>
    /// </summary>
    public void Flip(int index)
    {
        EnsureIndex(index);

        var wordIndex = index / 64;
        var bitOffset = index % 64;
        _data[wordIndex] ^= 1UL << bitOffset;
    }

    /// <summary>
    /// <para>Test the bit at the given index.</para>
    /// <para>测试指定索引的位。</para>
    /// </summary>
    public bool Test(int index)
    {
        EnsureIndex(index);

        var wordIndex = index / 64;
        var bitOffset = index % 64;
        return (_data[wordIndex] & (1UL << bitOffset)) != 0;
    }

    /// <summary>
    /// <para>Number of bits that are set to 1.</para>
    /// <para>被设置为 1 的位数。</para>
    /// </summary>
    public int Count()
    {
        var count = 0;
        foreach (var word in _data)
        {
            count += BitOperations.PopCount(word);
        }

        return count;
    }

    /// <summary>
    /// <para>Whether any bit is set to 1.</para>
    /// <para>是否存在被设置为 1 的位。</para>
    /// </summary>
    public bool Any()
    {
        foreach (var word in _data)
        {
            if (word != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <para>Whether all bits are set to 0.</para>
    /// <para>是否所有位都为 0。</para>
    /// </summary>
    public bool None() => !Any();

    /// <summary>
    /// <para>Whether all bits are set to 1. An empty set returns true.</para>
    /// <para>是否所有位都为 1。空集合返回 true。</para>
    /// </summary>
    public bool All()
    {
        if (_bitCount == 0)
        {
            return true;
        }

        var fullWordCount = _bitCount / 64;
        for (var i = 0; i < fullWordCount; i++)
        {
            if (_data[i] != ulong.MaxValue)
            {
                return false;
            }
        }

        var remainingBits = _bitCount % 64;
        return remainingBits == 0 || _data[fullWordCount] == (1UL << remainingBits) - 1;
    }

    /// <summary>
    /// <para>Convert the set to an unsigned 64-bit integer.</para>
    /// <para>将位集合转换为无符号 64 位整数。</para>
    /// </summary>
    /// <exception cref="OverflowException">The value does not fit in 64 bits. 值无法放入 64 位整数。</exception>
    public ulong ToUInt64()
    {
        for (var i = 1; i < _data.Length; i++)
        {
            if (_data[i] != 0)
            {
                throw new OverflowException("The bit set does not fit into a 64-bit unsigned integer.");
            }
        }

        return _data.Length == 0 ? 0 : _data[0];
    }

    /// <summary>
    /// <para>Convert the set to a binary string, highest bit first.</para>
    /// <para>将位集合转换为二进制字符串，最高位在前。</para>
    /// </summary>
    public override string ToString()
    {
        var length = _bitCount;
        var characters = new char[length];
        for (var i = 0; i < length; i++)
        {
            characters[i] = Test(_bitCount - 1 - i) ? '1' : '0';
        }

        return new string(characters);
    }

    /// <summary>
    /// <para>Create a copy of this bit set.</para>
    /// <para>创建当前位集合的副本。</para>
    /// </summary>
    public BitSet Clone() => new(this);

    public bool Equals(BitSet? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (_bitCount != other._bitCount)
        {
            return false;
        }

        for (var i = 0; i < _data.Length; i++)
        {
            if (_data[i] != other._data[i])
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is BitSet other && Equals(other);

    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(_bitCount);
        foreach (var word in _data)
        {
            hashCode.Add(word);
        }

        return hashCode.ToHashCode();
    }

    public static bool operator ==(BitSet? left, BitSet? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return left is not null && left.Equals(right);
    }

    public static bool operator !=(BitSet? left, BitSet? right) => !(left == right);

    public static BitSet operator &(BitSet left, BitSet right)
    {
        EnsureSameSize(left, right);

        var result = new BitSet(left._bitCount);
        for (var i = 0; i < left._data.Length; i++)
        {
            result._data[i] = left._data[i] & right._data[i];
        }

        return result;
    }

    public static BitSet operator |(BitSet left, BitSet right)
    {
        EnsureSameSize(left, right);

        var result = new BitSet(left._bitCount);
        for (var i = 0; i < left._data.Length; i++)
        {
            result._data[i] = left._data[i] | right._data[i];
        }

        return result;
    }

    public static BitSet operator ^(BitSet left, BitSet right)
    {
        EnsureSameSize(left, right);

        var result = new BitSet(left._bitCount);
        for (var i = 0; i < left._data.Length; i++)
        {
            result._data[i] = left._data[i] ^ right._data[i];
        }

        return result;
    }

    public static BitSet operator ~(BitSet value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var result = new BitSet(value._bitCount);
        for (var i = 0; i < value._data.Length; i++)
        {
            result._data[i] = ~value._data[i];
        }

        result.MaskUnusedBits();
        return result;
    }

    public static BitSet operator <<(BitSet value, int shift)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(shift);

        var result = new BitSet(value._bitCount);
        if (shift == 0)
        {
            return value.Clone();
        }

        if (value._bitCount == 0 || shift >= value._bitCount)
        {
            return result;
        }

        var wordShift = shift / 64;
        var bitShift = shift % 64;

        for (var destination = value._data.Length - 1; destination >= 0; destination--)
        {
            var source = destination - wordShift;
            if (source < 0)
            {
                continue;
            }

            var word = value._data[source] << bitShift;
            if (bitShift != 0 && source > 0)
            {
                word |= value._data[source - 1] >> (64 - bitShift);
            }

            result._data[destination] = word;
        }

        result.MaskUnusedBits();
        return result;
    }

    public static BitSet operator >> (BitSet value, int shift)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(shift);

        var result = new BitSet(value._bitCount);
        if (shift == 0)
        {
            return value.Clone();
        }

        if (value._bitCount == 0 || shift >= value._bitCount)
        {
            return result;
        }

        var wordShift = shift / 64;
        var bitShift = shift % 64;

        for (var destination = 0; destination < value._data.Length; destination++)
        {
            var source = destination + wordShift;
            if (source >= value._data.Length)
            {
                continue;
            }

            var word = value._data[source] >> bitShift;
            if (bitShift != 0 && source + 1 < value._data.Length)
            {
                word |= value._data[source + 1] << (64 - bitShift);
            }

            result._data[destination] = word;
        }

        result.MaskUnusedBits();
        return result;
    }

    private void EnsureIndex(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _bitCount);
    }

    private void MaskUnusedBits()
    {
        var remainingBits = _bitCount % 64;
        if (remainingBits != 0)
        {
            _data[^1] &= (1UL << remainingBits) - 1;
        }
    }

    private static void EnsureSameSize(BitSet left, BitSet right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left._bitCount != right._bitCount)
        {
            throw new ArgumentException("Bit sets must have the same size.", nameof(right));
        }
    }
}