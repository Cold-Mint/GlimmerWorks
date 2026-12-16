using System.Collections.Concurrent;
using GlimmerWorks.Engine;
using GlimmerWorks.Engine.Items;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Math;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Mods.Resources;
using GlimmerWorks.Engine.World;
using GlimmerWorks.Game.World;

namespace GlimmerWorks.Game.Items;

/// <summary>
/// <para>
/// Game-layer presentation for tile damage: plays hit and break sounds, rolls loot, and
/// spawns dropped items. The actual damage and breaking calculation lives in
/// <see cref="TileDamageResolver"/> in the engine layer.
/// </para>
/// <para>
/// 瓦片伤害的游戏层表现：播放受击与破坏音效、抽取战利品并生成掉落物。实际的伤害与
/// 破坏计算位于引擎层的 <see cref="TileDamageResolver"/>。
/// </para>
/// </summary>
public static class TileDamageService
{
    private static readonly ConcurrentDictionary<(TileVector Tile, TileLayerTypes Layer, string Source), long>
        LastHitSoundTicks = [];

    public static TileDamageResult ApplyDamage(GameWorldContext world, TileVector tile,
        TileLayerTypes layer, float damage, string source, int hitSoundCooldownMs = 0)
    {
        var outcome = TileDamageResolver.ApplyDamage(world, tile, layer, damage);
        switch (outcome.Result)
        {
            case TileDamageResult.None:
                return TileDamageResult.None;
            case TileDamageResult.Damaged:
                PlayHitSound(world, outcome.TileResource, tile, layer, source, hitSoundCooldownMs);
                return TileDamageResult.Damaged;
        }

        LogCat.Info(
            $"[TileDamage] break source={source} origin=({outcome.Origin.X},{outcome.Origin.Y}) " +
            $"size={outcome.Width}x{outcome.Height} layer={layer}");
        world.Audio.PlaySound(outcome.TileResource?.BreakSound ?? new ResourceRef(),
            outcome.DropPosition);
        if (outcome.TileResource?.LootTable is { } lootTable)
        {
            var drops = LootTableService.Roll(world.AppContext, lootTable);
            foreach (var drop in drops)
            {
                ItemDropFactory.Spawn(world, outcome.DropPosition, drop);
            }
        }

        return TileDamageResult.Destroyed;
    }

    private static void PlayHitSound(GameWorldContext world, TileResource? tileResource,
        TileVector tile, TileLayerTypes layer, string source, int cooldownMs)
    {
        if (tileResource?.HitSound is not { } hitSound)
        {
            return;
        }

        if (cooldownMs > 0)
        {
            var now = Environment.TickCount64;
            var key = (tile, layer, source);
            if (LastHitSoundTicks.TryGetValue(key, out var last) &&
                now - last < cooldownMs)
            {
                return;
            }

            LastHitSoundTicks[key] = now;
        }

        var position = new System.Numerics.Vector2(
            (tile.X + 0.5F) * EngineConstant.TilePixelSize,
            (tile.Y + 0.5F) * EngineConstant.TilePixelSize);
        world.Audio.PlaySound(hitSound, position);
    }
}
