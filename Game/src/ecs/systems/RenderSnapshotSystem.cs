using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
using GlimmerWorks.Game.World.Data;
using JetBrains.Annotations;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>RenderSnapshotSystem</para>
/// <para>Tick 末尾把玩家和相机的插值状态发布给渲染线程。</para>
/// </summary>
[UsedImplicitly]
public class RenderSnapshotSystem : GameSystem
{
    private readonly List<Entity> _spriteEntities = [];

    /// <summary>
    /// <para>Execution order of this system; runs late in the tick before rendering.</para>
    /// <para>该系统的执行顺序；在 Tick 末尾、渲染之前运行。</para>
    /// </summary>
    public override int Order => 900;

    /// <summary>
    /// <para>Components this system depends on.</para>
    /// <para>该系统依赖的组件类型。</para>
    /// </summary>
    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(MobComponent), typeof(CameraComponent), typeof(Transform2D)];

    /// <summary>
    /// <para>Publishes a render snapshot at the end of each simulation tick.</para>
    /// <para>在每个模拟 Tick 末尾发布一次渲染快照。</para>
    /// </summary>
    /// <param name="deltaMs">Elapsed time since the previous tick, in milliseconds / 距上一 Tick 的毫秒数</param>
    /// <param name="globalTick">Global tick counter / 全局 Tick 计数</param>
    public override void OnTick(long deltaMs, long globalTick)
    {
        Publish(globalTick);
    }

    /// <summary>
    /// <para>Publishes an immediate snapshot when the system becomes active.</para>
    /// <para>系统激活时立即发布一次快照。</para>
    /// </summary>
    /// <param name="activate">Whether the system is now active / 系统当前是否激活</param>
    public override void OnActivateStatusChanged(bool activate)
    {
        if (activate)
        {
            Publish(0);
        }
    }


   
    /// <summary>
    /// <para>Collects sprite and creature data and publishes a render frame snapshot.</para>
    /// <para>收集精灵与生物数据，并发布一帧渲染快照。</para>
    /// </summary>
    /// <param name="tick">Global tick counter / 全局 Tick 计数</param>
    private void Publish(long tick)
    {
        var transforms = new Dictionary<Entity, RenderTransform>();
        var sprites = new Dictionary<Entity, SpriteComponent>();
        CollectSpriteEntities(transforms, sprites);

        var player = ResolvePlayerState();
        var camera = ResolveCameraState();
        UpdateAudioListener(player, camera);
        var playerCollider = player.HasPlayer
            ? ResolvePlayerCollider(player.Entity, player.Transform.Position, player.Creature)
            : default;

        GameWorld.RenderSnapshot.Publish(new RenderFrameSnapshot
        {
            Transforms = transforms,
            Sprites = sprites,
            Particles = GameWorld.Particles.CreateRenderSnapshot(),
            HasPlayer = player.HasPlayer,
            PlayerEntity = player.Entity,
            PlayerPrevious = player.Transform.PreviousPosition,
            PlayerCurrent = player.Transform.Position,
            PlayerCollider = playerCollider,
            PlayerBodySize = playerCollider.Size,
            PlayerHealth = player.Creature.Health,
            PlayerMaxHealth = player.Creature.MaxHealth,
            PlayerHunger = player.Creature.Hunger,
            PlayerMaxHunger = player.Creature.MaxHunger,
            PlayerMagic = player.Creature.Magic,
            PlayerMaxMagic = player.Creature.MaxMagic,
            HasCamera = camera.HasCamera,
            CameraPrevious = camera.Transform.PreviousPosition,
            CameraCurrent = camera.Transform.Position,
            CameraZoom = camera.Camera.Zoom > 0.0001F ? camera.Camera.Zoom : 1.0F,
            TimeOfDay = GameWorld.TimeOfDay,
            Tick = tick
        });
    }

    /// <summary>
    /// <para>Collects interpolated transforms and sprites for all sprite entities.</para>
    /// <para>收集所有精灵实体的插值变换与精灵组件。</para>
    /// </summary>
    /// <param name="transforms">Target transform dictionary / 目标变换字典</param>
    /// <param name="sprites">Target sprite dictionary / 目标精灵字典</param>
    private void CollectSpriteEntities(Dictionary<Entity, RenderTransform> transforms,
        Dictionary<Entity, SpriteComponent> sprites)
    {
        Entities.Query<Transform2D, SpriteComponent>(_spriteEntities);
        foreach (var entity in _spriteEntities)
        {
            var transform = Entities.GetComponent<Transform2D>(entity);
            transforms[entity] = new RenderTransform(transform.PreviousPosition, transform.Position);
            var sprite = Entities.GetComponent<SpriteComponent>(entity);
            ApplyMobVisuals(entity, ref sprite);
            RotateProjectileTowardVelocity(entity, ref sprite);
            sprites[entity] = sprite;
        }
    }

    /// <summary>
    /// <para>Applies a mob's material, color, size and hit flash to its sprite snapshot.</para>
    /// <para>将生物的材料、颜色、尺寸和受击闪烁应用到精灵快照。</para>
    /// </summary>
    /// <param name="entity">Sprite entity / 精灵实体</param>
    /// <param name="sprite">Sprite component to update / 需要更新的精灵组件</param>
    private void ApplyMobVisuals(Entity entity, ref SpriteComponent sprite)
    {
        if (!Entities.TryGetComponent<MobComponent>(entity, out var creature))
        {
            return;
        }

        var hitFlash = creature.HitFlashSeconds > 0.0F;
        sprite.Size = creature.SpriteSize;
        sprite.Tint = hitFlash ? new Color(255, 255, 255) : creature.SpriteColor;
        sprite.ZOrder = creature.SpriteZOrder;
        sprite.Material = string.IsNullOrWhiteSpace(creature.Material.ResourceId)
            ? null
            : creature.Material;
    }

    /// <summary>
    /// <para>Rotates a projectile sprite so its texture top points along its velocity.</para>
    /// <para>将抛射体精灵旋转到纹理上方朝向速度方向。</para>
    /// </summary>
    /// <param name="entity">Projectile entity / 抛射体实体</param>
    /// <param name="sprite">Sprite component to update / 需要更新的精灵组件</param>
    private void RotateProjectileTowardVelocity(Entity entity, ref SpriteComponent sprite)
    {
        if (!Entities.TryGetComponent<ProjectileComponent>(entity, out var projectile) ||
            !projectile.RotateMaterialToVelocity ||
            !Entities.TryGetComponent<VelocityComponent>(entity, out var velocity) ||
            velocity.Value.LengthSquared() <= 0.0001F)
        {
            return;
        }

        // Texture top is +Y; rotate it toward the projectile velocity direction.
        // 纹理上方为 +Y；将其旋转到抛射体的速度方向。
        sprite.RotationDegrees = MathF.Atan2(velocity.Value.Y, velocity.Value.X) *
            (180.0F / MathF.PI) - 90.0F;
    }

    /// <summary>
    /// <para>Resolves the stored player entity's transform and creature state.</para>
    /// <para>解析已保存的玩家实体的变换与生物状态。</para>
    /// </summary>
    /// <returns>The resolved player state, or default when the player is unavailable /
    /// 玩家解析状态；玩家不可用时返回默认值</returns>
    private PlayerState ResolvePlayerState()
    {
        if (GameWorld.PlayerEntity is not { } storedPlayer || !Entities.IsAlive(storedPlayer) ||
            !Entities.TryGetComponent<Transform2D>(storedPlayer, out var transform) ||
            !Entities.TryGetComponent<MobComponent>(storedPlayer, out var creature))
        {
            return default;
        }

        return new PlayerState(true, storedPlayer, transform, creature);
    }

    /// <summary>
    /// <para>Resolves the stored camera entity's transform and camera state.</para>
    /// <para>解析已保存的相机实体的变换与相机状态。</para>
    /// </summary>
    /// <returns>The resolved camera state, or default when the camera is unavailable /
    /// 相机解析状态；相机不可用时返回默认值</returns>
    private CameraState ResolveCameraState()
    {
        if (GameWorld.CameraEntity is not { } storedCamera || !Entities.IsAlive(storedCamera) ||
            !Entities.TryGetComponent<Transform2D>(storedCamera, out var transform) ||
            !Entities.TryGetComponent<CameraComponent>(storedCamera, out var camera))
        {
            return default;
        }

        return new CameraState(true, transform, camera);
    }

    /// <summary>
    /// <para>Places the audio listener at the player position, falling back to the camera.</para>
    /// <para>将音频监听位置设置在玩家处，玩家不存在时回退到相机位置。</para>
    /// </summary>
    /// <param name="player">Resolved player state / 玩家解析状态</param>
    /// <param name="camera">Resolved camera state / 相机解析状态</param>
    private void UpdateAudioListener(PlayerState player, CameraState camera)
    {
        if (player.HasPlayer)
        {
            GameWorld.Audio.SetListener(player.Transform.Position);
        }
        else if (camera.HasCamera)
        {
            GameWorld.Audio.SetListener(camera.Transform.Position);
        }
    }

    /// <summary>
    /// <para>Resolves the player's body collider from its component or creature body size.</para>
    /// <para>从玩家的碰撞体组件或生物体型解析玩家身体碰撞体。</para>
    /// </summary>
    /// <param name="playerEntity">Player entity / 玩家实体</param>
    /// <param name="position">Player world position / 玩家世界坐标</param>
    /// <param name="creature">Player creature component / 玩家生物组件</param>
    /// <returns>The resolved body collider / 解析后的身体碰撞体</returns>
    private BodyCollider ResolvePlayerCollider(Entity playerEntity, Vector2 position,
        MobComponent creature)
    {
        if (Entities.TryGetComponent<ColliderComponent>(playerEntity, out var collider) &&
            collider.Size.X > 0 && collider.Size.Y > 0)
        {
            return collider.ToBodyCollider(position);
        }

        return new BodyCollider(position, creature.BodySize);
    }
}