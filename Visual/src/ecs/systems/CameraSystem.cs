using System.Diagnostics;
using System.Numerics;
using GlimmerWorks.Core;
using GlimmerWorks.Core.World.Ecs;
using GlimmerWorks.Visual.Ecs.Components;
using GlimmerWorks.Visual.Graphics.Rendering;
using GlimmerWorks.Visual.Graphics.Uniform;
using JetBrains.Annotations;

namespace GlimmerWorks.Visual.Ecs.systems;

/// <summary>
/// <para>CameraSystem</para>
/// <para>更新相机跟随，并把相机状态交给渲染器。</para>
/// </summary>
[UsedImplicitly]
public class CameraSystem : GameSystem
{
    public const float MinZoom = 0.5F;
    public const float MaxZoom = 4.0F;

    public override int Order => -100;

    public override IReadOnlyList<Type> DependentComponents { get; } =
        [typeof(CameraComponent), typeof(Transform2D)];

    public override void OnTick(long deltaMs, long globalTick)
    {
        var deltaSeconds = MathF.Min(deltaMs / 1000.0F, 0.1F);
        var cameraEntity = GameWorld.CameraEntity.GetValueOrDefault();
        if (!GameWorld.CameraEntity.HasValue || !Entities.IsAlive(cameraEntity) ||
            !Entities.TryGetComponent<CameraFollowComponent>(cameraEntity, out var follow) ||
            !Entities.TryGetComponent<Transform2D>(cameraEntity, out var cameraTransform) ||
            !Entities.TryGetComponent<CameraComponent>(cameraEntity, out var camera) ||
            !Entities.IsAlive(follow.Target) ||
            !Entities.TryGetComponent<Transform2D>(follow.Target, out var targetTransform))
        {
            return;
        }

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
        var shake = GameWorld.ScreenShake.Strength;
        if (shake > 0.01F)
        {
            var time = (float)(Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency);
            var offset = new Vector2(
                MathF.Sin(time * 97.0F),
                MathF.Cos(time * 73.0F)) * (shake / zoom);
            position += offset;
        }

        renderer.SetCamera(position, zoom);
        RuntimeUniformState.CameraPosition = position;
        RuntimeUniformState.CameraZoom = zoom;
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
