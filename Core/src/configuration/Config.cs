using GlimmerWorks.Core.Log;
using JetBrains.Annotations;
using Tomlyn.Serialization;

namespace GlimmerWorks.Core.Configuration;

public class Config
{
    [UsedImplicitly]
    [TomlPropertyName("engine_config_version")]
    public long EngineConfigVersion { get; set; }
    
    [UsedImplicitly]
    [TomlPropertyName("data_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = PreferenceGroup.Paths)]
    public string DataPackPath { get; set; } = "mods/data_packs";
    
    [UsedImplicitly]
    [TomlPropertyName("save_path")]
    [Preference(PreferenceEditor.InputText, Group = PreferenceGroup.Paths)]
    public string SavePath { get; set; } = "runtime/saves";

    [UsedImplicitly]
    [TomlPropertyName("built_in_data_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = PreferenceGroup.Paths)]
    public string BuiltInDataPackPath { get; set; } = "assets/built_in_mods/data_packs";

    [UsedImplicitly]
    [TomlPropertyName("built_in_assets_pack_path")]
    [Preference(PreferenceEditor.InputText, Group = PreferenceGroup.Paths)]
    public string BuiltInAssetsPackPath { get; set; } = "assets/built_in_mods/assets_pack";

    [UsedImplicitly]
    [TomlPropertyName("cache_path")]
    [Preference(PreferenceEditor.InputText, Group = PreferenceGroup.Paths)]
    public string CachePath { get; set; } = "runtime/.cache";

    [UsedImplicitly]
    [TomlPropertyName("log_level_mask")]
    [Preference(PreferenceEditor.Flags, Group = PreferenceGroup.Debug)]
    public LogLevels LogLevelMask { set; get; } = LogLevels.Debug | LogLevels.Info | LogLevels.Warn | LogLevels.Error;
}