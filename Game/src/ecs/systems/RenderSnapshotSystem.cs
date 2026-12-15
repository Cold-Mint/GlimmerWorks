using System.Numerics;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.World;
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
    private readonly List<Entity> _creatureEntities = [];

    public override int Order => 900;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(CreatureComponent), typeof(CameraComponent), typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Publish(globalTick);
    }

    public override void OnActivateStatusChanged(bool activate)
    {
        if (activate)
        {
            Publish(0);
        }
    }

    private void Publish(long tick)
    {
        Entities.Query<Transform2D, SpriteComponent>(_spriteEntities);

        var transforms = new Dictionary<Entity, RenderTransform>(_spriteEntities.Count);
        var sprites = new Dictionary<Entity, SpriteComponent>(_spriteEntities.Count);
        foreach (var entity in _spriteEntities)
        {
            var transform = Entities.GetComponent<Transform2D>(entity);
            transforms[entity] = new RenderTransform(transform.PreviousPosition, transform.Position);
            var sprite = Entities.GetComponent<SpriteComponent>(entity);
            if (Entities.TryGetComponent<ProjectileComponent>(entity, out var projectile) &&
                projectile.RotateMaterialToVelocity &&
                Entities.TryGetComponent<VelocityComponent>(entity, out var velocity) &&
                velocity.Value.LengthSquared() > 0.0001F)
            {
                // Texture top is +Y; rotate it toward the projectile velocity direction.
                // 纹理上方为 +Y；将其旋转到抛射体的速度方向。
                sprite.RotationDegrees = MathF.Atan2(velocity.Value.Y, velocity.Value.X) *
                                         (180.0F / MathF.PI) - 90.0F;
            }

            sprites[entity] = sprite;
        }

        // Assembled creatures are drawn part by part. Their whole-creature SpriteComponent,
        // when present, is ignored so the body is not drawn twice.
        // 已装配生物按部件绘制；即使存在整只生物的 SpriteComponent 也忽略它，避免重复绘制。
        var partSprites = new List<RenderPartSprite>();
        Entities.Query<Transform2D, CreatureComponent>(_creatureEntities);
        foreach (var entity in _creatureEntities)
        {
            if (!Entities.TryGetComponent<Transform2D>(entity, out var creatureTransform) ||
                !Entities.TryGetComponent<CreatureComponent>(entity, out var assembledCreature))
            {
                continue;
            }

            transforms[entity] = new RenderTransform(creatureTransform.PreviousPosition, creatureTransform.Position);
            sprites.Remove(entity);
            var hitFlash = assembledCreature.HitFlashSeconds > 0.0F;

            var animation = assembledCreature.SkeletalAnimation is { IsValid: true }
                ? AppContext.DataRepository.Get<SkeletalAnimationResource>(assembledCreature.SkeletalAnimation)
                : null;
            var frame = animation?.GetFrame(assembledCreature.AnimationClip,
                assembledCreature.AnimationTime);
            Dictionary<string, SkeletalAnimationSlotFrameResource>? frameSlots = null;
            if (frame != null)
            {
                frameSlots = new Dictionary<string, SkeletalAnimationSlotFrameResource>(
                    StringComparer.OrdinalIgnoreCase);
                foreach (var slot in frame.Slots)
                {
                    if (!string.IsNullOrWhiteSpace(slot.Slot))
                    {
                        frameSlots[slot.Slot] = slot;
                    }
                }
            }

            var rig = assembledCreature.SkeletonRig;
            if (rig != null)
            {
                foreach (var slot in rig.Slots)
                {
                    SkeletalAnimationSlotFrameResource? frameSlot = null;
                    frameSlots?.TryGetValue(slot.Id, out frameSlot);

                    var scaleX = MathF.Max(0.0F, frameSlot?.ScaleX ?? 1.0F);
                    var scaleY = MathF.Max(0.0F, frameSlot?.ScaleY ?? 1.0F);
                    var width = (int)MathF.Round(slot.SpriteWidth * scaleX);
                    var height = (int)MathF.Round(slot.SpriteHeight * scaleY);
                    if (width <= 0 || height <= 0)
                    {
                        continue;
                    }

                    var offsetX = rig.OffsetX + slot.OffsetX + (frameSlot?.OffsetX ?? 0.0F);
                    var offsetY = rig.OffsetY + slot.OffsetY + (frameSlot?.OffsetY ?? 0.0F);
                    var color = frameSlot != null && !string.IsNullOrWhiteSpace(frameSlot.SpriteColor)
                        ? ColorParser.Parse(frameSlot.SpriteColor, slot.SpriteColor)
                        : slot.SpriteColor;
                    if (hitFlash)
                    {
                        color = new Color(255, 255, 255, 255);
                    }

                    var zOrder = frameSlot?.SpriteZOrder ?? slot.SpriteZOrder;
                    var material = frameSlot?.Material is { IsValid: true } frameMaterial
                        ? frameMaterial
                        : slot.GetMaterial();

                    partSprites.Add(new RenderPartSprite(
                        entity,
                        new Vector2(offsetX, offsetY),
                        new SpriteComponent
                        {
                            Size = new Size(width, height),
                            Tint = color,
                            ZOrder = zOrder,
                            Material = material
                        }));
                }

                continue;
            }

            if (assembledCreature.SpriteSize.X <= 0 || assembledCreature.SpriteSize.Y <= 0)
            {
                continue;
            }

            partSprites.Add(new RenderPartSprite(
                entity,
                Vector2.Zero,
                new SpriteComponent
                {
                    Size = assembledCreature.SpriteSize,
                    Tint = hitFlash ? new Color(255, 255, 255, 255) : assembledCreature.SpriteColor,
                    ZOrder = assembledCreature.SpriteZOrder,
                    Material = assembledCreature.Material is { IsValid: true } ? assembledCreature.Material : null
                }));
        }

        var playerEntity = default(Entity);
        var playerTransform = default(Transform2D);
        var creature = default(CreatureComponent);
        var hasPlayer = false;
        if (GameWorld.PlayerEntity is { } storedPlayer && Entities.IsAlive(storedPlayer) &&
            Entities.TryGetComponent<Transform2D>(storedPlayer, out var foundPlayerTransform) &&
            Entities.TryGetComponent<CreatureComponent>(storedPlayer, out var foundCreature))
        {
            playerEntity = storedPlayer;
            playerTransform = foundPlayerTransform;
            creature = foundCreature;
            hasPlayer = true;
        }

        var cameraEntity = default(Entity);
        var cameraTransform = default(Transform2D);
        var camera = default(CameraComponent);
        var hasCamera = false;
        if (GameWorld.CameraEntity is { } storedCamera && Entities.IsAlive(storedCamera) &&
            Entities.TryGetComponent<Transform2D>(storedCamera, out var foundCameraTransform) &&
            Entities.TryGetComponent<CameraComponent>(storedCamera, out var foundCamera))
        {
            cameraEntity = storedCamera;
            cameraTransform = foundCameraTransform;
            camera = foundCamera;
            hasCamera = true;
        }

        if (hasPlayer)
        {
            GameWorld.Audio.SetListener(playerTransform.Position);
        }
        else if (hasCamera)
        {
            GameWorld.Audio.SetListener(cameraTransform.Position);
        }

        var playerCollider = hasPlayer
            ? ResolvePlayerCollider(playerEntity, playerTransform.Position, creature)
            : default;

        GameWorld.RenderSnapshot.Publish(new RenderFrameSnapshot
        {
            Transforms = transforms,
            Sprites = sprites,
            PartSprites = partSprites,
            Particles = GameWorld.Particles.CreateRenderSnapshot(),
            HasPlayer = hasPlayer,
            PlayerEntity = playerEntity,
            PlayerPrevious = playerTransform.PreviousPosition,
            PlayerCurrent = playerTransform.Position,
            PlayerCollider = playerCollider,
            PlayerBodySize = playerCollider.Size,
            PlayerHealth = creature.Health,
            PlayerMaxHealth = creature.MaxHealth,
            PlayerHunger = creature.Hunger,
            PlayerMaxHunger = creature.MaxHunger,
            PlayerMagic = creature.Magic,
            PlayerMaxMagic = creature.MaxMagic,
            HasCamera = hasCamera,
            CameraPrevious = cameraTransform.PreviousPosition,
            CameraCurrent = cameraTransform.Position,
            CameraZoom = camera.Zoom > 0.0001F ? camera.Zoom : 1.0F,
            TimeOfDay = GameWorld.TimeOfDay,
            Tick = tick
        });
    }

    private BodyCollider ResolvePlayerCollider(Entity playerEntity, Vector2 position,
        CreatureComponent creature)
    {
        if (Entities.TryGetComponent<ColliderComponent>(playerEntity, out var collider) &&
            collider.Size.X > 0 && collider.Size.Y > 0)
        {
            return collider.ToBodyCollider(position);
        }

        return new BodyCollider(position, creature.BodySize);
    }
}
