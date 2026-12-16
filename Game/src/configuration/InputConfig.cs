using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Input;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Game.Configuration;

/// <summary>
/// <para>
/// Key bindings for logical game actions. Each action accepts a list of SDL scancode names.
/// </para>
/// <para>
/// 游戏逻辑动作的按键绑定。每个动作接受一组 SDL scancode 名称。
/// </para>
/// </summary>
[UsedImplicitly]
public sealed class InputConfig
{
    [UsedImplicitly]
    [TomlPropertyName("move_left")]
    [BindInput(InputAction.MoveLeft)]
    public List<string> MoveLeft { get; set; } = ["a", "left"];

    [UsedImplicitly]
    [TomlPropertyName("move_right")]
    [BindInput(InputAction.MoveRight)]
    public List<string> MoveRight { get; set; } = ["d", "right"];

    [UsedImplicitly]
    [TomlPropertyName("jump")]
    [BindInput(InputAction.Jump)]
    public List<string> Jump { get; set; } = ["space", "w", "up"];

    [UsedImplicitly]
    [TomlPropertyName("rotate_tile")]
    [BindInput(InputAction.RotateTile)]
    public List<string> RotateTile { get; set; } = ["o"];

    [UsedImplicitly]
    [TomlPropertyName("hotbar_slots")]
    public List<string> HotbarSlots { get; set; } =
        ["alpha1", "alpha2", "alpha3", "alpha4", "alpha5", "alpha6", "alpha7", "alpha8", "alpha9"];

    [UsedImplicitly]
    [TomlPropertyName("backpack")]
    [BindInput(InputAction.Backpack)]
    public List<string> Backpack { get; set; } = ["e"];

    [UsedImplicitly]
    [TomlPropertyName("cancel")]
    [BindInput(InputAction.Cancel)]
    public List<string> Cancel { get; set; } = ["escape"];

    [UsedImplicitly]
    [TomlPropertyName("toggle_debug_panel")]
    [BindInput(InputAction.ToggleDebugPanel)]
    public List<string> ToggleDebugPanel { get; set; } = ["f3"];

    [UsedImplicitly]
    [TomlPropertyName("save_game")]
    [BindInput(InputAction.SaveGame)]
    public List<string> SaveGame { get; set; } = ["f5"];
}
