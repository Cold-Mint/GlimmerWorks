using GlimmerWorks.Engine.Attributes;
using GlimmerWorks.Engine.Log;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Engine;

public class EngineConfig
{
    [UsedImplicitly]
    [TomlPropertyName("engine_config_version")]
    public long EngineConfigVersion { get; set; }


    [UsedImplicitly]
    [TomlPropertyName("data_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = "Paths", Order = 100, RestartRequired = true)]
    public string DataPackPath { get; set; } = "mods/data_packs";

    [UsedImplicitly]
    [TomlPropertyName("built_in_data_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = "Paths", Order = 101, RestartRequired = true)]
    public string BuiltInDataPackPath { get; set; } = "assets/built_in_mods/data_packs";

    [UsedImplicitly]
    [TomlPropertyName("built_in_assets_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = "Paths", Order = 102, RestartRequired = true)]
    public string BuiltInAssetsPackPath { get; set; } = "assets/built_in_mods/assets_pack";

    [UsedImplicitly]
    [TomlPropertyName("cache_path")]
    [Preference(PreferenceEditor.InputText, Group = "Paths", Order = 103, RestartRequired = true)]
    public string CachePath { get; set; } = "runtime/.cache";

    [UsedImplicitly]
    [TomlPropertyName("log_level_mask")]
    [Preference(PreferenceEditor.Flags, Group = "Debug", Order = 200)]
    public LogLevels LogLevelMask { set; get; } = LogLevels.Debug | LogLevels.Info | LogLevels.Warn | LogLevels.Error;
}