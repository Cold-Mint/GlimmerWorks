namespace GlimmerWorks.Visual.Scene;

public class SceneStackTask
{
    public BaseScene? Scene { get; init; }
    public StackType Type { get; init; }
    public int RequestCode { get; init; }
}