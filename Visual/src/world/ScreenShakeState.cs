using System.Threading;

namespace GlimmerWorks.Visual.World;

/// <summary>
/// <para>
/// Thread-safe screen-shake amplitude shared between combat (tick thread) and the camera
/// (render thread).
/// </para>
/// <para>
/// 战斗逻辑（Tick 线程）与相机（渲染线程）共享的线程安全屏幕震动幅度。
/// </para>
/// </summary>
public sealed class ScreenShakeState
{
    private int _strengthBits;

    public float Strength
    {
        get => BitConverter.Int32BitsToSingle(Volatile.Read(ref _strengthBits));
        set => Volatile.Write(ref _strengthBits, BitConverter.SingleToInt32Bits(MathF.Max(0.0F, value)));
    }

    public void Add(float strength)
    {
        if (strength <= 0.0F)
        {
            return;
        }

        var current = Strength;
        if (strength > current)
        {
            Strength = strength;
        }
    }

    public void Decay(float deltaSeconds, float decayPerSecond = 24.0F)
    {
        if (deltaSeconds <= 0.0F)
        {
            return;
        }

        var next = Strength - decayPerSecond * deltaSeconds;
        Strength = next > 0.0F ? next : 0.0F;
    }
}
