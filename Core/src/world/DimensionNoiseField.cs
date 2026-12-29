using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;

namespace GlimmerWorks.Core.World;

/// <summary>
/// <para>DimensionNoiseField</para>
/// <para>维度的噪声场</para>
/// </summary>
public class DimensionNoiseField
{
    private readonly NoiseResource _surfaceNoise;
    private readonly NoiseResource _temperatureNoise;
    private readonly NoiseResource _humidityNoise;
    private readonly NoiseResource _weirdnessNoise;
    private readonly float _differenceNormalized;
    private readonly DimensionResource _dimensionResource;
    private readonly DimensionManifest _dimensionManifest;

    internal DimensionNoiseField(DataRepository dataRepository, LoadedDimension loadedDimension)
    {
        _dimensionResource = loadedDimension.DimensionResource;
        _dimensionManifest = loadedDimension.DimensionManifest;
        var surfaceNoiseRef = _dimensionResource.SurfaceNoiseRef;
        if (surfaceNoiseRef == null)
        {
            throw new InvalidOperationException("surfaceNoiseRef is null.");
        }

        _surfaceNoise = dataRepository.Get<NoiseResource>(surfaceNoiseRef) ??
                        throw new InvalidOperationException("surfaceNoise is null.");
        var temperatureNoiseRef = _dimensionResource.TemperatureNoiseRef;
        if (temperatureNoiseRef == null)
        {
            throw new InvalidOperationException("temperatureNoiseRef is null.");
        }

        _temperatureNoise = dataRepository.Get<NoiseResource>(temperatureNoiseRef) ??
                            throw new InvalidOperationException("temperatureNoise is null.");

        var humidityNoiseRef = _dimensionResource.HumidityNoiseRef;
        if (humidityNoiseRef == null)
        {
            throw new InvalidOperationException("humidityNoiseRef is null.");
        }

        _humidityNoise = dataRepository.Get<NoiseResource>(humidityNoiseRef) ??
                         throw new InvalidOperationException("humidityNoise is null.");

        var weirdnessNoiseRef = _dimensionResource.WeirdnessNoiseRef;
        if (weirdnessNoiseRef == null)
        {
            throw new InvalidOperationException("weirdnessNoiseRef is null.");
        }

        _weirdnessNoise = dataRepository.Get<NoiseResource>(weirdnessNoiseRef) ??
                          throw new InvalidOperationException("weirdnessNoise is null.");
        _differenceNormalized = _dimensionResource.MaxLandHeightNormalized -
                                _dimensionResource
                                    .MinLandHeightNormalized;
    }


    /// <summary>
    /// <para>GetWeirdnessNormalized</para>
    /// <para>获取奇异度的归一化</para>
    /// </summary>
    /// <param name="sampleVector"></param>
    /// <returns></returns>
    public float GetWeirdnessNormalized(TileVector sampleVector)
    {
        return _weirdnessNoise.GetNoise(sampleVector);
    }

    /// <summary>
    /// <para>GetHumidityNormalized</para>
    /// <para>获取湿度的归一化</para>
    /// </summary>
    /// <param name="sampleVector"></param>
    /// <returns></returns>
    public float GetHumidityNormalized(TileVector sampleVector)
    {
        return _humidityNoise.GetNoise(sampleVector);
    }

    /// <summary>
    /// <para>GetTemperatureNormalized</para>
    /// <para>获取温度的归一化</para>
    /// </summary>
    /// <param name="sampleVector"></param>
    /// <returns></returns>
    public float GetTemperatureNormalized(TileVector sampleVector)
    {
        return _temperatureNoise.GetNoise(sampleVector);
    }

    /// <summary>
    /// <para>Get the normalized value of surface height</para>
    /// <para>获取地表高度的归一值</para>
    /// </summary>
    /// <param name="sampleVector"></param>
    /// <returns></returns>
    public float GetSurfaceHeightNormalized(TileVector sampleVector)
    {
        return _surfaceNoise.GetNoise(sampleVector);
    }

    /// <summary>
    /// <para>GetSurfaceHeight</para>
    /// <para>获取地表高度</para>
    /// </summary>
    /// <param name="x"></param>
    /// <returns></returns>
    public int GetSurfaceHeight(int x)
    {
        var sampleVector = new TileVector
        {
            Y = _dimensionResource.SurfaceNoiseYSampling,
            X = x
        };
        var surfaceHeightNormalized = GetSurfaceHeightNormalized(sampleVector);
        //Convert noise into elevation values.(Round to the nearest whole number)
        //把噪声转为高度值。(四舍五入)
        var heightNormalized = _dimensionResource.MinLandHeightNormalized +
                               _differenceNormalized * surfaceHeightNormalized;
        return (int)MathF.Round(heightNormalized *
                                _dimensionManifest.Height +
                                _dimensionResource.MinY, MidpointRounding.AwayFromZero);
    }
}