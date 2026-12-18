using GlimmerWorks.Core.Extensions;
using Xunit;

namespace GlimmerWorks.CoreTests.Extensions;

public class StringExtensionsTests
{
    /// <summary>
    /// <para>Verifies whether the given string is valid snake_case.</para>
    /// <para>验证给定字符串是否为合法的蛇形命名法。</para>
    /// </summary>
    /// <param name="value">The input string. 输入字符串。</param>
    /// <param name="expected">The expected result. 期望结果。</param>
    [Theory]
    [InlineData("hello", true)]
    [InlineData("hello_world", true)]
    [InlineData("hello2_world", true)]
    [InlineData("@core", true)]
    [InlineData("Hello", false)]
    [InlineData("hello__world", false)]
    [InlineData("_hello", false)]
    [InlineData("hello_", false)]
    [InlineData("2hello", false)]
    [InlineData("@", false)]
    [InlineData("", false)]
    public void IsSnakeCase_ValidatesInput(string value, bool expected)
    {
        Assert.Equal(expected, value.IsSnakeCase());
    }

    /// <summary>
    /// <para>Verifies that the given string is converted to snake_case.</para>
    /// <para>验证给定字符串能正确转换为蛇形命名法。</para>
    /// </summary>
    /// <param name="value">The input string. 输入字符串。</param>
    /// <param name="expected">The expected result. 期望结果。</param>
    [Theory]
    [InlineData("HelloWorld", "hello_world")]
    [InlineData("Hello World!", "hello_world")]
    [InlineData("@CorePack", "@core_pack")]
    [InlineData("already_snake", "already_snake")]
    [InlineData("", "")]
    public void ToSnakeCase_ConvertsInput(string value, string expected)
    {
        Assert.Equal(expected, value.ToSnakeCase());
    }
}
