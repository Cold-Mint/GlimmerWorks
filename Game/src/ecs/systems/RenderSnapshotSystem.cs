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

    public override int Order => 900;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(PlayerComponent), typeof(CameraComponent), typeof(Transform2D)];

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
            sprites[entity] = Entities.GetComponent<SpriteComponent>(entity);
        }

        var playerEntity = default(Entity);
        var playerTransform = default(Transform2D);
        var playerComponent = default(PlayerComponent);
        var hasPlayer = false;
        if (GameWorld.PlayerEntity is { } storedPlayer && Entities.IsAlive(storedPlayer) &&
            Entities.TryGetComponent<Transform2D>(storedPlayer, out var foundPlayerTransform) &&
            Entities.TryGetComponent<PlayerComponent>(storedPlayer, out var foundPlayerComponent))
        {
            playerEntity = storedPlayer;
            playerTransform = foundPlayerTransform;
            playerComponent = foundPlayerComponent;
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

        GameWorld.RenderSnapshot.Publish(new RenderFrameSnapshot
        {
            Transforms = transforms,
            Sprites = sprites,
            HasPlayer = hasPlayer,
            PlayerEntity = playerEntity,
            PlayerPrevious = playerTransform.PreviousPosition,
            PlayerCurrent = playerTransform.Position,
            PlayerBodySize = playerComponent.BodySize,
            HasCamera = hasCamera,
            CameraPrevious = cameraTransform.PreviousPosition,
            CameraCurrent = cameraTransform.Position,
            CameraZoom = camera.Zoom > 0.0001F ? camera.Zoom : 1.0F,
            Tick = tick
        });
    }
}
