using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.World;

namespace GlimmerWorks.Core.Workers.Tasks;

public class LoadChunkTask(LoadedDimension loadedDimension, ChunkVertexVector chunkVertexVector) : BackgroundTask
{
    public override bool Execute()
    {
        // if (loadedDimension.Chunks.ContainsKey(chunkVertexVector))
        // {
        //     LogCat.Warn("Duplicate block detected (x=" + chunkVertexVector.X + ",y=" +
        //                 chunkVertexVector.Y + ".");
        //     return false;
        // }
        

        return true;
    }
}