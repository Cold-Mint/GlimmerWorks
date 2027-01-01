namespace GlimmerWorks.Shared.Reflection;

/// <summary>
/// <para>Reflection Helper Builder</para>
/// <para>反射助手构建器</para>
/// </summary>
public class ReflectionHelperBuilder
{
    //The type scanned must be a subclass of this TypeFilter.
    //要求扫描到的类型必须是这个TypeFilter的子类。
    private readonly List<Type> _typeFilter = new();

    //Require that the scanned type partially matches.
    //要求扫描到的类型部分匹配。
    public bool TypeFilterAnyMatch { get; private set; }

    //The type being scanned must have this annotation.
    //要求扫描到的类型必须带有这个注解。
    private readonly List<Type> _attributeFilter = new();

    public ClassFilters ClassFilters { get; set; } = ClassFilters.None;

    public Type[] GetTypeFilter()
    {
        return _typeFilter.ToArray();
    }

    public Type[] GetAttributeFilter()
    {
        return _attributeFilter.ToArray();
    }

    public ReflectionHelperBuilder SetClassFilter(ClassFilters classFilters)
    {
        ClassFilters = classFilters;
        return this;
    }

    public ReflectionHelperBuilder SetTypeFilterAnyMatch(bool typeFilterAnyMatch)
    {
        TypeFilterAnyMatch = typeFilterAnyMatch;
        return this;
    }


    /// <summary>
    /// <para>Add type filter</para>
    /// <para>添加类型过滤</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public ReflectionHelperBuilder AddTypeFilter<T>()
    {
        _typeFilter.Add(typeof(T));
        return this;
    }

    public ReflectionHelperBuilder AddTypeFilter(Type type)
    {
        _typeFilter.Add(type);
        return this;
    }

    /// <summary>
    /// <para>AddAttributeFilter</para>
    /// <para>添加Attribute过滤</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public ReflectionHelperBuilder AddAttributeFilter<T>() where T : Attribute
    {
        _attributeFilter.Add(typeof(T));
        return this;
    }

    public ReflectionHelperBuilder AddAttributeFilter(Type type)
    {
        _attributeFilter.Add(type);
        return this;
    }
}