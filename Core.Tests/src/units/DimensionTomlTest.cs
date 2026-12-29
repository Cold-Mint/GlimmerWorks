using GlimmerWorks.Core.Mods.Resources;
using Tomlyn;
using Xunit;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>Dimension TOML syntax tests</para>
/// <para>维度 TOML 语法测试</para>
/// </summary>
public class DimensionTomlTest
{
    /// <summary>
    /// <para>Nested table syntax under the array of tables</para>
    /// <para>数组表下的嵌套表写法</para>
    /// </summary>
    private const string NestedTileResourceRef = """
        [[override_terrain_to_tile]]
        tile_layer_type = 4
        terrain_type = 0
        [override_terrain_to_tile.tile_resource_ref]
        target_pack_id = "@core"
        resource_id = "void"
        resource_type = "tile"
        """;

    /// <summary>
    /// <para>Root-level table syntax</para>
    /// <para>根级表写法</para>
    /// </summary>
    private const string FlatTileResourceRef = """
        [[override_terrain_to_tile]]
        tile_layer_type = 4
        terrain_type = 0
        [tile_resource_ref]
        target_pack_id = "@core"
        resource_id = "void"
        resource_type = "tile"
        """;

    /// <summary>
    /// <para>Nested table syntax should be deserialized into the array item's TileResourceRef</para>
    /// <para>嵌套表写法应能正确反序列化到数组项中的 TileResourceRef</para>
    /// </summary>
    [Fact]
    public void NestedTileResourceRefIsDeserialized()
    {
        var resource = TomlSerializer.Deserialize<DimensionResource>(NestedTileResourceRef);
        Assert.NotNull(resource);
        var terrainToTile = Assert.Single(resource.OverrideTerrainToTile);
        Assert.NotNull(terrainToTile.TileResourceRef);
        Assert.Equal("@core", terrainToTile.TileResourceRef.TargetPackId);
        Assert.Equal("tile", terrainToTile.TileResourceRef.ResourceType);
        Assert.Equal("void", terrainToTile.TileResourceRef.ResourceId);
    }

    /// <summary>
    /// <para>Root-level table syntax should not be bound to the array item's TileResourceRef</para>
    /// <para>根级表写法不会被绑定到数组项中的 TileResourceRef</para>
    /// </summary>
    [Fact]
    public void FlatTileResourceRefIsNotBoundToArrayItem()
    {
        var resource = TomlSerializer.Deserialize<DimensionResource>(FlatTileResourceRef);
        Assert.NotNull(resource);
        //Verifies that the given collection contains only a single element of the given type.
        //验证给定集合是否仅包含指定类型的单个元素
        var terrainToTile = Assert.Single(resource.OverrideTerrainToTile);
        Assert.Null(terrainToTile.TileResourceRef);
    }
}
