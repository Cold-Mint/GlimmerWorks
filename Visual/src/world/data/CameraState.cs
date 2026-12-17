using GlimmerWorks.Visual.Ecs.Components;

namespace GlimmerWorks.Visual.World.Data;

/// <summary>
/// <para>Resolved camera state used to build the snapshot.</para>
/// <para>用于构建快照的相机解析状态。</para>
/// </summary>
internal readonly record struct CameraState(bool HasCamera, Transform2D Transform, CameraComponent Camera);