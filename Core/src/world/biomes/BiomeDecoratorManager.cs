using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Shared.Reflection;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.World.Biomes;

/// <summary>
/// <para>Biome Decoration Manager</para>
/// <para>生物群系装饰管理器</para>
/// </summary>
public class BiomeDecoratorManager
{
    private readonly Dictionary<Type, IBiomeDecorator> _resourceToBiomeDecorator = new();

    internal BiomeDecoratorManager(AppContext appContext)
    {
        var types = ReflectionHelper.Scan(appContext.Config.AssemblyWhiteList,
            ReflectionHelper.Create().AddTypeFilter<IBiomeDecorator>()
                .AddAttributeFilter<BiomeDecoratorAttribute>());
        foreach (var type in types)
        {
            var attr = type.GetCustomAttribute<BiomeDecoratorAttribute>();
            if (attr == null)
            {
                continue;
            }

            var decoratorObj = Activator.CreateInstance(type);
            if (decoratorObj == null)
            {
                continue;
            }

            var biomeDecorator = decoratorObj as IBiomeDecorator;
            if (biomeDecorator == null)
            {
                continue;
            }

            _resourceToBiomeDecorator[type] = biomeDecorator;
        }
    }

    public IBiomeDecorator? GetBiomeDecorator<T>() where T : IBiomeDecorator
    {
        return GetBiomeDecorator(typeof(T));
    }

    /// <summary>
    /// <para>GetBiomeDecorator</para>
    /// <para>获取生物群系装饰器</para>
    /// </summary>
    /// <returns></returns>
    public IBiomeDecorator? GetBiomeDecorator(Type resourceType)
    {
        _resourceToBiomeDecorator.TryGetValue(resourceType, out var decorator);
        return decorator;
    }
}