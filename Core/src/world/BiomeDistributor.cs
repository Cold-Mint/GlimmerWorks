using GlimmerWorks.Core.Math;
using GlimmerWorks.Core.Mods.Resources;
using GlimmerWorks.Shared.Resources;

namespace GlimmerWorks.Core.World;

/// <summary>
/// <para>BiomeDistributor</para>
/// <para>生物群系分配器</para>
/// </summary>
public static class BiomeDistributor
{
    /// <summary>
    /// <para>Find the best matching biome for the sample position</para>
    /// <para>为采样位置寻找最匹配的生物群系</para>
    /// </summary>
    /// <param name="loadedDimension">The loaded dimension / 已加载的维度</param>
    /// <param name="sampleVector">The sample tile position / 采样的瓦片位置</param>
    /// <returns>
    /// <para>The resource reference of the best matching biome, or null when no biome matches</para>
    /// <para>最匹配生物群系的资源引用，没有匹配时返回 null</para>
    /// </returns>
    public static ResourceRef? Distributor(LoadedDimension loadedDimension, TileVector sampleVector)
    {
        var noiseField = loadedDimension.DimensionNoiseField;
        var humidityNormalized = noiseField.GetHumidityNormalized(sampleVector);
        var temperatureNormalized = noiseField.GetTemperatureNormalized(sampleVector);
        var weirdnessNormalized = noiseField.GetWeirdnessNormalized(sampleVector);
        var surfaceProximity = noiseField.GetSurfaceProximity(sampleVector);
        var elevationNormalized = noiseField.GetElevationNormalized(sampleVector);
        BiomeResource? bestBiome = null;
        var bestScore = float.PositiveInfinity;
        foreach (var biomeResource in loadedDimension.BiomeResourceList)
        {
            //The lower the weighted difference, the closer the biome matches.
            //加权差值越小，表示该群系的匹配度越高。
            var score = 0.0F;
            score += SquaredDifference(biomeResource.HumidityNormalized, humidityNormalized) *
                     biomeResource.StrictnessHumidity;
            score += SquaredDifference(biomeResource.TemperatureNormalized, temperatureNormalized) *
                     biomeResource.StrictnessTemperature;
            score += SquaredDifference(biomeResource.WeirdnessNormalized, weirdnessNormalized) *
                     biomeResource.StrictnessWeirdness;
            score += SquaredDifference(biomeResource.SurfaceProximity, surfaceProximity) *
                     biomeResource.StrictnessSurfaceProximity;
            score += SquaredDifference(biomeResource.ElevationNormalized, elevationNormalized) *
                     biomeResource.StrictnessElevation;
            if (score < bestScore)
            {
                bestScore = score;
                bestBiome = biomeResource;
            }
        }

        return bestBiome?.ToResourceRef();
    }

    /// <summary>
    /// <para>Calculate the squared difference between the target and actual values</para>
    /// <para>计算目标值与实际值的平方差</para>
    /// </summary>
    /// <param name="target">The target value / 目标值</param>
    /// <param name="actual">The actual value / 实际值</param>
    /// <returns>The squared difference / 平方差</returns>
    private static float SquaredDifference(float target, float actual)
    {
        var difference = target - actual;
        return difference * difference;
    }
}