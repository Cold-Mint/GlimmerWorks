using System.Reflection;
using GlimmerWorks.Core.Attributes;
using GlimmerWorks.Core.Mods.Resources;

namespace GlimmerWorks.Core.Items;

public class ItemFactory
{
    /// <summary>
    /// <para>Runtime item type mappings keyed by their item resource type.</para>
    /// <para>以物品资源类型为键的运行时物品类型映射。</para>
    /// </summary>
    private readonly Dictionary<Type, Type> _itemTypes = new();

    public ItemFactory()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            foreach (var type in assembly.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters)
                {
                    continue;
                }

                if (!typeof(IItem).IsAssignableFrom(type))
                {
                    continue;
                }

                foreach (var attribute in type.GetCustomAttributes(inherit: false))
                {
                    var attributeType = attribute.GetType();
                    if (!attributeType.IsGenericType ||
                        attributeType.GetGenericTypeDefinition() != typeof(ItemAttribute<>))
                    {
                        continue;
                    }

                    var resourceType = attributeType.GetGenericArguments()[0];
                    _itemTypes.TryAdd(resourceType, type);
                }
            }
        }
    }

    /// <summary>
    /// <para>Create</para>
    /// <para>创建物品</para>
    /// </summary>
    /// <param name="resource"></param>
    /// <param name="itemStatus"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public IItem? Create<T>(T resource, ItemStatus itemStatus) where T : ItemResource
    {
        if (!_itemTypes.TryGetValue(typeof(T), out var type))
        {
            return null;
        }
        try
        {
            return Activator.CreateInstance(
                type,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                binder: null,
                args: [resource, itemStatus],
                culture: null) as IItem;
        }
        catch (TargetInvocationException)
        {
            return null;
        }
        catch (MissingMethodException)
        {
            return null;
        }
    }
}