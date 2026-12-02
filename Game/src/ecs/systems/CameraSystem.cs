using System.Numerics;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using GlimmerWorks.Game.Graphics.Rendering;
using GlimmerWorks.Game.Graphics.Uniform;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>CameraSystem</para>
/// <para>更新相机跟随，并把相机状态交给渲染器。</para>
/// </summary>
[UsedImplicitly]
public class CameraSystem : GameSystem
{
    public const float MinZoom = 0.5F;
    public const float MaxZoom = 4.0F;

    private readonly List<Entity> _tickCameras = [];

    public override int Order => -100;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CameraComponent), typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        Entities.Query<Transform2D, CameraComponent, CameraFollowComponent>(_tickCameras);
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);

        foreach (var cameraEntity in _tickCameras)
        {
            var follow = Entities.GetComponent<CameraFollowComponent>(cameraEntity);
            if (!Entities.IsAlive(follow.Target) || !Entities.HasComponent<Transform2D>(follow.Target))
            {
                continue;
            }

            var cameraTransform = Entities.GetComponent<Transform2D>(cameraEntity);
            var camera = Entities.GetComponent<CameraComponent>(cameraEntity);
            var targetTransform = Entities.GetComponent<Transform2D>(follow.Target);
            var desired = targetTransform.Position + follow.Offset;

            if (follow.Smoothing > 0.0F && deltaSeconds > 0.0F)
            {
                var weight = 1.0F - MathF.Exp(-follow.Smoothing * deltaSeconds);
                cameraTransform.Position = Vector2.Lerp(cameraTransform.Position, desired, weight);
            }
            else
            {
                cameraTransform.Position = desired;
            }

            var cameraPosition = cameraTransform.Position;
            ClampToWorld(ref cameraPosition, camera.Zoom);
            cameraTransform.Position = cameraPosition;
            Entities.SetComponent(cameraEntity, cameraTransform);
        }
    }

    public override void OnDraw(Renderer2D renderer)
    {
        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return;
        }

        var position = Vector2.Lerp(snapshot.CameraPrevious, snapshot.CameraCurrent,
            renderer.InterpolationAlpha);
        var zoom = snapshot.CameraZoom > 0.0001F ? snapshot.CameraZoom : 1.0F;
        renderer.SetCamera(position, zoom);
        RuntimeUniformState.CameraPosition = position;
        RuntimeUniformState.CameraZoom = zoom;
    }

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.MouseWheel)
        {
            return false;
        }

        if (!Entities.TryGetFirst<CameraComponent>(out var cameraEntity))
        {
            return false;
        }

        var camera = Entities.GetComponent<CameraComponent>(cameraEntity);
        var factor = 1.0F + sdlEvent.Wheel.Y * 0.12F;
        camera.Zoom = Math.Clamp(camera.Zoom * factor, MinZoom, MaxZoom);
        Entities.SetComponent(cameraEntity, camera);
        return true;
    }

    private void ClampToWorld(ref Vector2 position, float zoom)
    {
        zoom = zoom > 0.0001F ? zoom : 1.0F;
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : AppContext.GameConfig.Window.Width;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : AppContext.GameConfig.Window.Height;
        var halfViewWidth = viewWidth * 0.5F / zoom;
        var halfViewHeight = viewHeight * 0.5F / zoom;

        ClampAxis(ref position.X, World.WorldLeftPixels, World.WorldRightPixels, halfViewWidth);
        ClampAxis(ref position.Y, 0.0F, World.WorldHeightPixels, halfViewHeight);
    }

    private static void ClampAxis(ref float position, float worldMin, float worldMax, float halfViewSize)
    {
        if (worldMax <= worldMin)
        {
            position = (worldMin + worldMax) * 0.5F;
            return;
        }

        var min = worldMin + halfViewSize;
        var max = worldMax - halfViewSize;
        if (min > max)
        {
            position = (worldMin + worldMax) * 0.5F;
            return;
        }

        position = Math.Clamp(position, min, max);
    }
}
