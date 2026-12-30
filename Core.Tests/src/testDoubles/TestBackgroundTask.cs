using GlimmerWorks.Core.Workers;

namespace GlimmerWorks.CoreTests.TestDoubles;

public class TestBackgroundTask : BackgroundTask
{

    private int _number;

    /// <summary>
    /// <para>获取Number</para>
    /// <para>GetNumber</para>
    /// </summary>
    /// <returns></returns>
    public int GetNumber()
    {
        return _number;
    }

    public override bool Execute()
    {
        _number++;
        return true;
    }
}