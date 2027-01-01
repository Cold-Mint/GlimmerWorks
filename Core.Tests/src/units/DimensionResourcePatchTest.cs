using GlimmerWorks.Core.Mods.patch;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Shared.Resources;
using Tomlyn;
using Xunit;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.CoreTests.Units;

/// <summary>
/// <para>DimensionResourcePatch tests</para>
/// <para>维度资源补丁测试</para>
/// </summary>
public class DimensionResourcePatchTest
{
    /// <summary>
    /// <para>Applying the patch should append biome references to the target dimension</para>
    /// <para>应用补丁应将生物群系引用追加到目标维度</para>
    /// </summary>
    [Fact]
    public void ApplyPatchAppendsBiomeListToTargetDimension()
    {
        var appContext = new AppContext();
        var dataRepository = appContext.DataRepository;
        var dimension = CreateDimension("overworld");
        Assert.True(dataRepository.Register(dimension));

        var plainsRef = ResourceRef.Create("biome", "@core", "plains");
        var desertRef = ResourceRef.Create("biome", "@core", "desert");
        var patch = new DimensionResourcePatch
        {
            TargetList =
            [
                new ResourceRef
                {
                    RequesterPackId = "@core",
                    TargetPackId = "@core",
                    ResourceType = "dimension",
                    ResourceId = "overworld"
                }
            ],
            AppendBiomeList = [plainsRef, desertRef]
        };

        patch.ApplyPatch(dataRepository);

        Assert.Equal(2, dimension.BiomeList.Count);
        Assert.Same(plainsRef, dimension.BiomeList[0]);
        Assert.Same(desertRef, dimension.BiomeList[1]);
    }

    /// <summary>
    /// <para>Applying the patch should affect every dimension in TargetList</para>
    /// <para>应用补丁应影响目标列表中的每个维度</para>
    /// </summary>
    [Fact]
    public void ApplyPatchAppendsBiomeListToAllTargets()
    {
        var appContext = new AppContext();
        var dataRepository = appContext.DataRepository;
        var firstDimension = CreateDimension("first");
        var secondDimension = CreateDimension("second");
        Assert.True(dataRepository.Register(firstDimension));
        Assert.True(dataRepository.Register(secondDimension));

        var patch = new DimensionResourcePatch
        {
            TargetList =
            [
                CreateDimensionRef("first"),
                CreateDimensionRef("second")
            ],
            AppendBiomeList = [ResourceRef.Create("biome", "@core", "plains")]
        };
        patch.ApplyPatch(dataRepository);

        Assert.Single(firstDimension.BiomeList);
        Assert.Single(secondDimension.BiomeList);
        Assert.Equal("plains", firstDimension.BiomeList[0].ResourceId);
        Assert.Equal("plains", secondDimension.BiomeList[0].ResourceId);
    }

    /// <summary>
    /// <para>Applying the patch should not throw when the target dimension does not exist</para>
    /// <para>目标维度不存在时应用补丁不应抛出异常</para>
    /// </summary>
    [Fact]
    public void ApplyPatchIgnoresMissingDimension()
    {
        var appContext = new AppContext();
        var dataRepository = appContext.DataRepository;
        var patch = new DimensionResourcePatch
        {
            TargetList =
            [
                new ResourceRef
                {
                    RequesterPackId = "@core",
                    TargetPackId = "@core",
                    ResourceType = "dimension",
                    ResourceId = "missing"
                }
            ],
            AppendBiomeList = [ResourceRef.Create("biome", "@core", "plains")]
        };

        var exception = Record.Exception(() => patch.ApplyPatch(dataRepository));

        Assert.Null(exception);
    }

    /// <summary>
    /// <para>Applying the patch should ignore a target reference with a non-dimension resource type</para>
    /// <para>目标引用类型不是维度时应忽略该目标</para>
    /// </summary>
    [Fact]
    public void ApplyPatchIgnoresNonDimensionTarget()
    {
        var appContext = new AppContext();
        var dataRepository = appContext.DataRepository;
        var dimension = CreateDimension("overworld");
        Assert.True(dataRepository.Register(dimension));
        var patch = new DimensionResourcePatch
        {
            TargetList =
            [
                new ResourceRef
                {
                    RequesterPackId = "@core",
                    TargetPackId = "@core",
                    ResourceType = "biome",
                    ResourceId = "overworld"
                }
            ],
            AppendBiomeList = [ResourceRef.Create("biome", "@core", "plains")]
        };

        patch.ApplyPatch(dataRepository);

        Assert.Empty(dimension.BiomeList);
    }

    /// <summary>
    /// <para>Dimension patch TOML should be deserialized into the patch properties</para>
    /// <para>维度补丁 TOML 应能正确反序列化为补丁属性</para>
    /// </summary>
    [Fact]
    public void DimensionPatchIsDeserializedFromToml()
    {
        const string toml = """
                            [[target_list]]
                            target_pack_id = "@core"
                            resource_id = "overworld"
                            resource_type = "dimension"

                            [[append_biome_list]]
                            target_pack_id = "@core"
                            resource_id = "plains"
                            resource_type = "biome"
                            """;

        var patch = TomlSerializer.Deserialize<DimensionResourcePatch>(toml);

        Assert.NotNull(patch);
        var target = Assert.Single(patch.TargetList);
        Assert.Equal("@core", target.TargetPackId);
        Assert.Equal("overworld", target.ResourceId);
        Assert.Equal("dimension", target.ResourceType);
        var biome = Assert.Single(patch.AppendBiomeList);
        Assert.Equal("@core", biome.TargetPackId);
        Assert.Equal("plains", biome.ResourceId);
        Assert.Equal("biome", biome.ResourceType);
    }

    private static DimensionResource CreateDimension(string resourceId)
    {
        var dimension = new DimensionResource
        {
            ResourceId = resourceId
        };
        dimension.AfterCreate("@core");
        return dimension;
    }

    private static ResourceRef CreateDimensionRef(string resourceId)
    {
        return new ResourceRef
        {
            RequesterPackId = "@core",
            TargetPackId = "@core",
            ResourceType = "dimension",
            ResourceId = resourceId
        };
    }
}