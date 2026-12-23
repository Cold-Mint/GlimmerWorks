using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using Xunit;

namespace GlimmerWorks.CoreTests.Units;

public class ResourceTest
{
    [Fact]
    public void TestToRef()
    {
        var tileResource = new TileResource
        {
            ResourceId = "testTile",
            PackId = "testPack"
        };
        var resourceRef = tileResource.ToResourceRef();
        Assert.NotNull(resourceRef);
        Assert.Equal("testTile", resourceRef.ResourceId);
        Assert.Equal("testPack", resourceRef.TargetPackId);
        var resource = new Resource
        {
            ResourceId = "testRes",
            PackId = "testPack"
        };
        var nullResourceRef = resource.ToResourceRef();
        Assert.Null(nullResourceRef);
    }
}