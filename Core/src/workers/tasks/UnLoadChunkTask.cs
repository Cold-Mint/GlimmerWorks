using GlimmerWorks.Core.World;

namespace GlimmerWorks.Core.Workers.Tasks;

public class UnLoadChunkTask(LoadedDimension loadedDimension) : BackgroundTask
{
    public override bool Execute()
    {
        return false;
    }
}