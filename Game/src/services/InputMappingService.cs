using System.Reflection;
using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Input;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Game.Configuration;
using SDL3;

namespace GlimmerWorks.Game.Services;

/// <summary>
/// <para>
/// Resolves logical <see cref="InputAction"/> values to physical SDL scancodes using the
/// configured <see cref="InputConfig"/>.
/// </para>
/// <para>
/// 使用配置的 <see cref="InputConfig"/> 把逻辑 <see cref="InputAction"/> 解析为物理 SDL scancode。
/// </para>
/// </summary>
public sealed class InputMappingService
{
    private readonly Dictionary<InputAction, HashSet<SDL.Scancode>> _bindings = [];
    private readonly List<SDL.Scancode> _hotbarSlots = [];

    public InputMappingService(InputConfig config)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
        var inputConfigType = typeof(InputConfig);
        var enumerableString = typeof(IEnumerable<string>);
        foreach (var property in inputConfigType.GetProperties(flags))
        {
            var attribute = property.GetCustomAttribute<BindInputAttribute>();
            if (attribute == null ||
                !enumerableString.IsAssignableFrom(property.PropertyType))
            {
                //If there is no BindInputAttribute, or the field type is not a string collection.
                //如果没有BindInputAttribute，或者字段类型不是字符串集合。
                continue;
            }

            _bindings[attribute.Action] = ParseKeys(property.GetValue(config) as IEnumerable<string>, property.Name);
        }

        _hotbarSlots.AddRange(ParseKeys(config.HotbarSlots, "hotbar_slots"));
    }

    /// <summary>
    /// <para>Whether a scancode is bound to the given action.</para>
    /// <para>指定 scancode 是否绑定到该动作。</para>
    /// </summary>
    public bool Matches(InputAction action, SDL.Scancode scancode)
    {
        return _bindings.TryGetValue(action, out var keys) && keys.Contains(scancode);
    }

    /// <summary>
    /// <para>Whether any currently held key is bound to the given action.</para>
    /// <para>当前按住的按键中是否有绑定到该动作的键。</para>
    /// </summary>
    public bool IsAnyPressed(InputAction action, IEnumerable<SDL.Scancode> pressedKeys)
    {
        if (!_bindings.TryGetValue(action, out var keys) || keys.Count == 0)
        {
            return false;
        }

        foreach (var scancode in pressedKeys)
        {
            if (keys.Contains(scancode))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <para>Try to resolve a scancode to a zero-based hotbar slot index.</para>
    /// <para>尝试把 scancode 解析为从零开始的快捷栏槽位索引。</para>
    /// </summary>
    public bool TryGetHotbarSlot(SDL.Scancode scancode, out int slotIndex)
    {
        slotIndex = _hotbarSlots.IndexOf(scancode);
        return slotIndex >= 0;
    }

    private static HashSet<SDL.Scancode> ParseKeys(IEnumerable<string>? keys, string propertyName)
    {
        var result = new HashSet<SDL.Scancode>();
        if (keys == null)
        {
            return result;
        }

        foreach (var key in keys)
        {
            var scancode = TryParseScancode(key);
            if (scancode == SDL.Scancode.Unknown)
            {
                LogCat.Warn(
                    $"[Input] Unknown key name '{key}' in input.{propertyName}; binding ignored.");
                continue;
            }

            result.Add(scancode);
        }

        return result;
    }

    private static SDL.Scancode TryParseScancode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return SDL.Scancode.Unknown;
        }

        var text = value.Trim().ToLowerInvariant();
        if (text.Length == 1 && char.IsDigit(text[0]))
        {
            //This is to match the enum name Alpha1.
            //这里是为了匹配Alpha1，这类枚举名。
            text = $"alpha{text}";
        }

        text = text switch
        {
            "esc" => "escape",
            "enter" => "return",
            "spacebar" => "space",
            "leftarrow" => "left",
            "rightarrow" => "right",
            "uparrow" => "up",
            "downarrow" => "down",
            _ => text
        };

        if (!Enum.TryParse<SDL.Scancode>(text, true, out var parsed) ||
            !Enum.IsDefined(parsed))
        {
            return SDL.Scancode.Unknown;
        }

        return parsed;
    }
}