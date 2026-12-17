using GlimmerWorks.Engine.World.Ecs;
using GlimmerWorks.Game.Ecs.Components;

namespace GlimmerWorks.Game.World.Data;

/// <summary>
/// <para>Resolved player state used to build the snapshot.</para>
/// <para>用于构建快照的玩家解析状态。</para>
/// </summary>
internal readonly record struct PlayerState(
    bool HasPlayer,
    Entity Entity,
    Transform2D Transform,
    MobComponent Creature);