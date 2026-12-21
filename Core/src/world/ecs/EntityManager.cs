using ArchWorld = Arch.Core.World;

namespace GlimmerWorks.Core.World.Ecs;

/// <summary>
/// <para>EntityManager</para>
/// <para>实体管理器。负责创建/销毁实体，以及挂载、读取和移除组件。</para>
/// </summary>
public sealed class EntityManager
{
    private readonly ArchWorld _world = ArchWorld.Create();
    private readonly List<Entity> _entities = [];

    /// <summary>
    /// <para>Components to quantity</para>
    /// <para>组件到数量</para>
    /// </summary>
    private readonly Dictionary<Type, long> _components = new();

    internal EntityManager()
    {
    }

    /// <summary>
    /// <para>CreateEntity</para>
    /// <para>创建实体</para>
    /// </summary>
    /// <returns></returns>
    public Entity CreateEntity()
    {
        var archEntity = _world.Create();
        var entity = new Entity(archEntity);
        _entities.Add(entity);
        return entity;
    }

    /// <summary>
    /// <para>AddComponent</para>
    /// <para>添加组件</para>
    /// </summary>
    /// <param name="entity"></param>
    /// <typeparam name="T"></typeparam>
    public ref T AddComponent<T>(Entity entity) where T : struct, IComponent
    {
        if (!_world.IsAlive(entity.Handle))
        {
            throw new InvalidOperationException("Entity is not alive.");
        }

        var has = _world.Has<T>(entity.Handle);
        if (has)
        {
            throw new InvalidOperationException("Component already exists");
        }

        ref var component = ref _world.AddOrGet<T>(entity.Handle);
        var type = typeof(T);
        _components[type] = _components.GetValueOrDefault(type) + 1;
        return ref component;
    }

    /// <summary>
    /// <para>CountComponents</para>
    /// <para>组件数量</para>
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public long CountComponents<T>() where T : struct, IComponent
    {
        return _components.GetValueOrDefault(typeof(T), 0);
    }

    /// <summary>
    /// <para>CountComponents</para>
    /// <para>组件数量</para>
    /// </summary>
    /// <param name="type"></param>
    /// <returns></returns>
    public long CountComponents(Type type)
    {
        return _components.GetValueOrDefault(type, 0);
    }

    /// <summary>
    /// <para>RemoveComponent</para>
    /// <para>移除组件</para>
    /// </summary>
    /// <param name="entity"></param>
    /// <typeparam name="T"></typeparam>
    public void RemoveComponent<T>(Entity entity) where T : struct, IComponent
    {
        if (!_world.IsAlive(entity.Handle))
        {
            throw new InvalidOperationException("Entity is not alive.");
        }

        _world.Remove<T>(entity.Handle);
        var type = typeof(T);
        if (_components.TryGetValue(type, out var count))
        {
            _components[type] = count - 1;
        }
    }

    /// <summary>
    /// <para>HasComponent</para>
    /// <para>实体是否拥有指定组件</para>
    /// </summary>
    /// <param name="entity"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public bool HasComponent<T>(Entity entity) where T : struct, IComponent
    {
        return _world.IsAlive(entity.Handle) && _world.Has<T>(entity.Handle);
    }

    /// <summary>
    /// <para>GetComponent</para>
    /// <para>获取组件引用</para>
    /// </summary>
    /// <param name="entity"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public ref T GetComponent<T>(Entity entity) where T : struct, IComponent
    {
        if (!_world.IsAlive(entity.Handle))
        {
            throw new InvalidOperationException("Entity is not alive.");
        }

        return ref _world.Get<T>(entity.Handle);
    }

    /// <summary>
    /// <para>DestroyEntity</para>
    /// <para>删除实体</para>
    /// </summary>
    /// <param name="entity"></param>
    public void DestroyEntity(Entity entity)
    {
        if (_entities.Remove(entity))
        {
            _world.Destroy(entity.Handle);
        }
    }

    public List<Entity> GetEntitiesWithComponent<T>() where T : struct, IComponent
    {
        return _entities.Where(entity => HasComponent<T>(entity)).ToList();
    }

    public List<Entity> GetEntitiesWithComponents<T1, T2>()
        where T1 : struct, IComponent
        where T2 : struct, IComponent
    {
        return _entities
            .Where(entity => HasComponent<T1>(entity) && HasComponent<T2>(entity))
            .ToList();
    }

    public List<Entity> GetEntitiesWithComponents<T1, T2, T3>()
        where T1 : struct, IComponent
        where T2 : struct, IComponent
        where T3 : struct, IComponent
    {
        return _entities
            .Where(entity =>
                HasComponent<T1>(entity) &&
                HasComponent<T2>(entity) &&
                HasComponent<T3>(entity))
            .ToList();
    }
    
}