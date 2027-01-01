using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Shared.Resources;
using Xunit;

namespace GlimmerWorks.CoreTests.Units;

public class ResourceTest
{
    /// <summary>
    /// <para>Test Resources to References</para>
    /// <para>测试资源转到引用</para>
    /// </summary>
    [Fact]
    public void TestToRef()
    {
        var tileResource = new TileResource
        {
            ResourceId = "testTile"
        };
        tileResource.AfterCreate("testPack");
        var resourceRef = tileResource.ToResourceRef();
        Assert.NotNull(resourceRef);
        Assert.Equal("testTile", resourceRef.ResourceId);
        Assert.Equal("testPack", resourceRef.TargetPackId);
        Assert.Equal("tile", resourceRef.ResourceType);
        var resource = new Resource
        {
            ResourceId = "testRes"
        };
        resource.AfterCreate("testPack");
        var nullResourceRef = resource.ToResourceRef();
        Assert.Null(nullResourceRef);
    }
}