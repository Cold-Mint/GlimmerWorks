using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.World;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>Handles right-click interaction with circuit switches before station interaction.</para>
/// <para>在加工站交互之前处理电路开关的右键操作。</para>
/// </summary>
[UsedImplicitly]
public class CircuitInteractionSystem : GameSystem
{
    public override int Order => 180;

    public override IReadOnlyList<Type> DependentComponents { get; } = [];

    public override bool Input(SDL.Event sdlEvent)
    {
        if ((SDL.EventType)sdlEvent.Type != SDL.EventType.MouseButtonDown ||
            sdlEvent.Button.Button != 3)
        {
            return false;
        }

        if (!GameWorld.SignalLayerVisible && !GameWorld.CircuitLayerVisible)
        {
            return false;
        }

        var snapshot = GameWorld.RenderSnapshot.Current;
        if (!snapshot.HasCamera)
        {
            return false;
        }

        var target = GetTargetTile(sdlEvent.Button.X, sdlEvent.Button.Y,
            snapshot.CameraCurrent, snapshot.CameraZoom);
        if (!World.CircuitRuntime.TryToggleSwitch(target, GameWorld.SignalLayerVisible,
                GameWorld.CircuitLayerVisible))
        {
            return false;
        }

        LogCat.Info($"[Circuit] toggle switch tile=({target.X},{target.Y})");
        return true;
    }

    private static TileVector GetTargetTile(float mouseX, float mouseY,
        System.Numerics.Vector2 cameraPosition, float cameraZoom)
    {
        var viewSize = RuntimeUniformState.ViewSize;
        var viewWidth = viewSize.X > 0.0F ? viewSize.X : 1920.0F;
        var viewHeight = viewSize.Y > 0.0F ? viewSize.Y : 1080.0F;
        var zoom = cameraZoom > 0.0001F ? cameraZoom : 1.0F;
        var worldX = cameraPosition.X + (mouseX - viewWidth * 0.5F) / zoom;
        var worldY = cameraPosition.Y - (mouseY - viewHeight * 0.5F) / zoom;
        return new TileVector(
            (int)MathF.Floor(worldX / EngineConstant.TilePixelSize),
            (int)MathF.Floor(worldY / EngineConstant.TilePixelSize));
    }
}
