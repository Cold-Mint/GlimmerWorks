using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.World.Ecs;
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

        var target = ScreenCoordinateConverter.ScreenToTile(sdlEvent.Button.X,
            sdlEvent.Button.Y, snapshot.CameraCurrent, snapshot.CameraZoom);
        if (!World.CircuitRuntime.TryToggleSwitch(target, GameWorld.SignalLayerVisible,
                GameWorld.CircuitLayerVisible))
        {
            return false;
        }

        LogCat.Info($"[Circuit] toggle switch tile=({target.X},{target.Y})");
        return true;
    }

}
