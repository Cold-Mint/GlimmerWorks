using System.Text.RegularExpressions;

namespace GlimmerWorks.Shared.Extensions;

public static partial class StringExtensions
{
    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex BoundaryRegex { get; }

    [GeneratedRegex("[^a-zA-Z0-9]+")] private static partial Regex NonAlphanumericRegex { get; }

    [GeneratedRegex("_+")] private static partial Regex RepeatedUnderscoreRegex { get; }


    /// <summary>
    /// <para>Whether the string satisfies the wildcard</para>
    /// <para>字符串是否满足统配符</para>
    /// </summary>
    /// <param name="str"></param>
    /// <param name="wildcard"></param>
    /// <returns></returns>
    public static bool WildcardMatch(this string str, string wildcard)
    {
        if (string.IsNullOrWhiteSpace(wildcard))
        {
            return false;
        }
        return Regex.IsMatch(str, "^" + Regex.Escape(wildcard)
            .Replace(@"\*", ".*")
            .Replace(@"\?", ".") + "$", RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// <para>IsSnakeCase</para>
    /// <para>判断字符串是否为蛇形命名法。允许一个可选的 "@" 前缀，例如 "@core"。</para>
    /// </summary>
    /// <param name="str"></param>
    /// <returns></returns>
    public static bool IsSnakeCase(this string str)
    {
        if (string.IsNullOrEmpty(str))
        {
            return false;
        }

        // A single leading "@" is allowed for reserved pack IDs such as "@core".
        // 允许一个 "@" 前缀，用于 "@core" 这类保留包 ID。
        var body = str[0] == '@' ? str[1..] : str;
        return IsSnakeCaseBody(body);
    }

    /// <summary>
    /// <para>Check the part after the optional "@" prefix.</para>
    /// <para>校验可选 "@" 前缀之后的主体部分。</para>
    /// </summary>
    /// <param name="body"></param>
    /// <returns></returns>
    private static bool IsSnakeCaseBody(string body)
    {
        if (body.Length == 0)
        {
            return false;
        }

        if (body[0] == '_' || body[^1] == '_' || char.IsDigit(body[0]))
        {
            return false;
        }

        var prevUnderscore = false;
        foreach (var c in body)
        {
            if (c == '_')
            {
                if (prevUnderscore)
                {
                    //Continuous Underline
                    //连续下划线
                    return false;
                }

                prevUnderscore = true;
                continue;
            }

            if (!IsSnakeCaseChar(c))
            {
                return false;
            }

            prevUnderscore = false;
        }

        return true;
    }

    private static bool IsSnakeCaseChar(char c)
    {
        return c is >= 'a' and <= 'z' or >= '0' and <= '9';
    }
    
    /// <summary>
    /// <para>Divide the string as if it were a path</para>
    /// <para>将字符串看作路径进行分割</para>
    /// </summary>
    /// <param name="str"></param>
    /// <returns></returns>
    public static string[] SplitPath(this string str)
    {
        return str.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.None);
    }

    /// <summary>
    /// <para>Convert the string to snake_case. A leading "@" is preserved, e.g. "@core".</para>
    /// <para>将字符串转换为蛇形命名法。保留开头的 "@"，例如 "@core"。</para>
    /// </summary>
    /// <param name="str"></param>
    /// <returns></returns>
    public static string ToSnakeCase(this string str)
    {
        if (string.IsNullOrEmpty(str))
            return str;

        var prefix = string.Empty;
        var body = str;
        if (body[0] == '@')
        {
            prefix = "@";
            body = body[1..];
            if (body.Length == 0)
            {
                return prefix;
            }
        }

        //Illegal characters → Underline
        //1.非法字符 → 下划线
        var s = NonAlphanumericRegex.Replace(body, "_");

        //2. Convexity boundary → Underline
        //2.驼峰边界 → 下划线
        s = BoundaryRegex.Replace(s, "_$1");

        //3. Lowercase + Folded __ + Remove leading and trailing _
        //3.小写 + 折叠 __ + 去前后 _
        s = s.ToLowerInvariant();
        s = RepeatedUnderscoreRegex.Replace(s, "_");
        return prefix + s.Trim('_');
    }
}