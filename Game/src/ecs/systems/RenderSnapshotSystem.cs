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
    private readonly List<Entity> _players = [];
    private readonly List<Entity> _cameras = [];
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
        Entities.Query<PlayerComponent, Transform2D>(_players);
        Entities.Query<CameraComponent, Transform2D>(_cameras);
        Entities.Query<Transform2D, SpriteComponent>(_spriteEntities);

        var transforms = new Dictionary<Entity, RenderTransform>(_spriteEntities.Count);
        foreach (var entity in _spriteEntities)
        {
            var transform = Entities.GetComponent<Transform2D>(entity);
            transforms[entity] = new RenderTransform(transform.PreviousPosition, transform.Position);
        }

        var hasPlayer = _players.Count > 0;
        var playerEntity = hasPlayer ? _players[0] : default;
        var playerTransform = hasPlayer ? Entities.GetComponent<Transform2D>(playerEntity) : default;

        var hasCamera = _cameras.Count > 0;
        var cameraEntity = hasCamera ? _cameras[0] : default;
        var cameraTransform = hasCamera ? Entities.GetComponent<Transform2D>(cameraEntity) : default;
        var camera = hasCamera ? Entities.GetComponent<CameraComponent>(cameraEntity) : default;

        GameWorld.RenderSnapshot.Publish(new RenderFrameSnapshot
        {
            Transforms = transforms,
            HasPlayer = hasPlayer,
            PlayerEntity = playerEntity,
            PlayerPrevious = playerTransform.PreviousPosition,
            PlayerCurrent = playerTransform.Position,
            HasCamera = hasCamera,
            CameraPrevious = cameraTransform.PreviousPosition,
            CameraCurrent = cameraTransform.Position,
            CameraZoom = camera.Zoom > 0.0001F ? camera.Zoom : 1.0F,
            Tick = tick
        });
    }
}
