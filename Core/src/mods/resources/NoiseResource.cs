using GlimmerWorks.Core.Math;
using GlimmerWorks.Shared.Attributes;
using GlimmerWorks.Shared.Resources;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Mods.Resources;

/// <summary>
/// <para>NoiseResource</para>
/// <para>噪声资源</para>
/// </summary>
[UsedImplicitly]
[DataPackResource("noise")]
public class NoiseResource : Resource
{
    private readonly FastNoiseLite _fastNoiseLite = new();

    /// <summary>
    /// <para>FractalType</para>
    /// <para>分型噪声类型</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("fractal_type")]
    public FastNoiseLite.FractalType FractalType { get; set; }

    /// <summary>
    /// <para>NoiseType</para>
    /// <para>噪声类型</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("noise_type")]
    public FastNoiseLite.NoiseType NoiseType { get; set; }

    /// <summary>
    /// <para>Frequency</para>
    /// <para>频率</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("frequency")]
    public float Frequency { get; set; } = 0.01f;


    /// <summary>
    /// <para>Set seed</para>
    /// <para>设置种子</para>
    /// </summary>
    /// <param name="seed"></param>
    public void SetSeed(int seed)
    {
        _fastNoiseLite.SetSeed(seed);
    }

    /// <summary>
    /// <para>GetNoise</para>
    /// <para>获取噪声值</para>
    /// </summary>
    /// <param name="tileVector"></param>
    /// <returns>
    ///<para>返回值已归一化为0-1</para>
    /// </returns>
    public float GetNoise(TileVector tileVector)
    {
        return (_fastNoiseLite.GetNoise(tileVector.X, tileVector.Y) + 1F) * 0.5F;
    }

    public override void AfterCreate(string packId)
    {
        base.AfterCreate(packId);
        _fastNoiseLite.SetFractalType(FractalType);
        _fastNoiseLite.SetNoiseType(NoiseType);
        _fastNoiseLite.SetFrequency(Frequency);
    }
}