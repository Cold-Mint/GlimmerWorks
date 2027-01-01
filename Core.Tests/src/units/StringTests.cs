using GlimmerWorks.Shared.Extensions;
using Xunit;

namespace GlimmerWorks.CoreTests.Units;

public class StringTests
{
    /// <summary>
    /// <para>TestWildcardMatch</para>
    /// <para>测试通配符匹配</para>
    /// </summary>
    [Fact]
    public void TestWildcardMatch()
    {
        Assert.True("book".WildcardMatch("*"));
        Assert.True("book".WildcardMatch("book"));
        Assert.True("book".WildcardMatch("b?ok"));
        Assert.True("book".WildcardMatch("b??k"));
        Assert.True("book".WildcardMatch("????"));
        Assert.True("book".WildcardMatch("b*k"));
        Assert.False("book".WildcardMatch("b*kk"));
        Assert.False("book".WildcardMatch("book1"));
        Assert.False("book".WildcardMatch(""));
        Assert.False("book".WildcardMatch(" "));
        Assert.False("".WildcardMatch(""));
        Assert.False("".WildcardMatch(" "));
        Assert.False("".WildcardMatch(" book"));
    }
}