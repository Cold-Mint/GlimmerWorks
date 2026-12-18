using GlimmerWorks.Core.Mods.Resources.World;
using GlimmerWorks.Core.World.Runtime;

namespace GlimmerWorks.CoreTests.world;

public class ChunkTests
{
    public void s()
    {
        var appContext = new Core.AppContext();
        var worldSettings = new WorldSettings();
        var worldContext = new WorldContext(worldSettings, appContext,new DimensionResource());
    }
}