namespace GlimmerWorks.Engine.World.Structures;

/// <summary>
/// <para>Maps structure type names to generators. New generators can be registered without changing the placer.</para>
/// <para>把结构类型名映射到生成器。新增生成器时不需要修改放置器。</para>
/// </summary>
public sealed class StructureGeneratorRegistry
{
    private readonly Dictionary<string, IStructureGenerator> _generators =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["static"] = new StaticStructureGenerator(),
            ["tree"] = new TreeStructureGenerator(),
            ["open_pit_mine"] = new OpenPitMineStructureGenerator()
        };

    /// <summary>
    /// <para>Find a generator by type name. Numeric aliases are kept for old data packs.</para>
    /// <para>按类型名查找生成器。为旧数据包保留数字别名。</para>
    /// </summary>
    public IStructureGenerator? Find(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return null;
        }

        var normalized = type.Trim();
        return normalized switch
        {
            "1" => _generators.GetValueOrDefault("static"),
            "2" => _generators.GetValueOrDefault("tree"),
            "0" or "none" => null,
            _ => _generators.GetValueOrDefault(normalized)
        };
    }

    /// <summary>
    /// <para>Register or replace a generator.</para>
    /// <para>注册或替换一个生成器。</para>
    /// </summary>
    public void Register(string type, IStructureGenerator generator)
    {
        if (string.IsNullOrWhiteSpace(type) || generator == null)
        {
            throw new ArgumentException("Generator type and instance are required.", nameof(type));
        }

        _generators[type.Trim()] = generator;
    }
}
