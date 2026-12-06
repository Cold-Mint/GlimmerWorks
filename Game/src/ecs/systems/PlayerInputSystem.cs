using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;
using JetBrains.Annotations;
using SDL3;

namespace GlimmerWorks.Game.Ecs.systems;

/// <summary>
/// <para>PlayerInputSystem</para>
/// <para>把键盘输入写入玩家的输入组件。</para>
/// </summary>
[UsedImplicitly]
public class PlayerInputSystem : GameSystem
{
    private readonly object _inputLock = new();
    private readonly HashSet<SDL.Scancode> _keys = [];
    private bool _jumpQueued;

    public override int Order => -300;

    public override IReadOnlyList<Type> DependentComponents { get; } = [typeof(PlayerInputComponent)];

    public override bool Input(SDL.Event sdlEvent)
    {
        var eventType = (SDL.EventType)sdlEvent.Type;
        switch (eventType)
        {
            case SDL.EventType.KeyDown:
            {
                var scancode = sdlEvent.Key.Scancode;
                lock (_inputLock)
                {
                    _keys.Add(scancode);
                    if (scancode is SDL.Scancode.Space or SDL.Scancode.W or SDL.Scancode.Up)
                    {
                        _jumpQueued = true;
                    }
                }

                return IsMovementKey(scancode);
            }
            case SDL.EventType.KeyUp:
            {
                var scancode = sdlEvent.Key.Scancode;
                lock (_inputLock)
                {
                    _keys.Remove(scancode);
                }

                return IsMovementKey(scancode);
            }
            default:
                return false;
        }
    }

    public override void OnTick(long deltaMs, long globalTick)
    {
        bool left;
        bool right;
        bool jumpRequested;
        lock (_inputLock)
        {
            left = _keys.Contains(SDL.Scancode.A) || _keys.Contains(SDL.Scancode.Left);
            right = _keys.Contains(SDL.Scancode.D) || _keys.Contains(SDL.Scancode.Right);
            jumpRequested = _jumpQueued;
            _jumpQueued = false;
        }

        var moveAxis = (right ? 1.0F : 0.0F) - (left ? 1.0F : 0.0F);

        var playerEntity = GameWorld.PlayerEntity.GetValueOrDefault();
        if (GameWorld.PlayerEntity.HasValue && Entities.IsAlive(playerEntity) &&
            Entities.TryGetComponent<PlayerInputComponent>(playerEntity, out var input))
        {
            input.MoveAxis = moveAxis;
            input.JumpRequested = jumpRequested;
            Entities.SetComponent(playerEntity, input);
        }
    }

    private static bool IsMovementKey(SDL.Scancode scancode)
    {
        return scancode is SDL.Scancode.A or SDL.Scancode.D or SDL.Scancode.Left or SDL.Scancode.Right or
            SDL.Scancode.W or SDL.Scancode.Up or SDL.Scancode.Space;
    }
}
