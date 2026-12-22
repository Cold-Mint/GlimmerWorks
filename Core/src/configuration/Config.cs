using GlimmerWorks.Core.Log;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Configuration;

public class Config
{
    /// <summary>
    /// <para>How many Ticks are executed per second</para>
    /// <para>每秒执行多少Tick</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("ticks_per_second")]
    public int TicksPerSecond { get; set; } = 25;

    [UsedImplicitly]
    [TomlPropertyName("data_pack_path")]
    public string DataPackPath { get; set; } = "mods/data_packs";

    [UsedImplicitly]
    [TomlPropertyName("archive_path")]
    public string ArchivePath { get; set; } = "runtime/archives";

    [UsedImplicitly]
    [TomlPropertyName("built_in_data_pack_path")]
    public string BuiltInDataPackPath { get; set; } = "assets/built_in_mods/data_packs";

    [UsedImplicitly]
    [TomlPropertyName("built_in_assets_pack_path")]
    public string BuiltInAssetsPackPath { get; set; } = "assets/built_in_mods/assets_pack";

    [UsedImplicitly]
    [TomlPropertyName("cache_path")]
    public string CachePath { get; set; } = "runtime/.cache";

    /// <summary>
    /// <para>When executing reflection to locate resources, the assemblies scanned</para>
    /// <para>执行反射查找资源时，扫描的程序集</para>
    /// </summary>
    [UsedImplicitly]
    [TomlPropertyName("assembly_white_list")]
    public List<string> AssemblyWhiteList { get; set; } = ["Core", "Core.Tests", "Visual"];

    [UsedImplicitly]
    [TomlPropertyName("log_level_mask")]
    public LogLevels LogLevelMask { set; get; } = LogLevels.Debug | LogLevels.Info | LogLevels.Warn | LogLevels.Error;
}