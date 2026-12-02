using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Vfs;
using Tomlyn;

namespace GlimmerWorks.Game.Configuration;

/// <summary>
/// <para>UserConfigStore</para>
/// <para>读取和保存用户配置。用户配置位于 runtime/config.toml，优先于 assets/config.toml。</para>
/// </summary>
public static class UserConfigStore
{
    private static readonly VirtualPath RuntimeDirectory = new("runtime");
    private static readonly VirtualPath UserConfigPath = new("runtime", "config.toml");
    private static readonly VirtualPath DefaultConfigPath = new("assets", "config.toml");

    /// <summary>
    /// <para>Get the configuration file to load at startup.</para>
    /// <para>获取启动时需要读取的配置文件。</para>
    /// </summary>
    public static VirtualPath? GetConfigPath(GameAppContext appContext)
    {
        if (appContext.VirtualFileSystem.FileExists(UserConfigPath))
        {
            return UserConfigPath;
        }

        return appContext.VirtualFileSystem.FileExists(DefaultConfigPath)
            ? DefaultConfigPath
            : null;
    }

    /// <summary>
    /// <para>Save the current configuration to runtime/config.toml.</para>
    /// <para>把当前配置保存到 runtime/config.toml。</para>
    /// </summary>
    public static bool Save(GameAppContext appContext, GameConfig config)
    {
        try
        {
            appContext.VirtualFileSystem.Mkdir(RuntimeDirectory);
            var toml = TomlSerializer.Serialize(config);
            appContext.VirtualFileSystem.WriteText(UserConfigPath, toml);
            return appContext.VirtualFileSystem.FileExists(UserConfigPath);
        }
        catch (Exception exception)
        {
            LogCat.Error($"Failed to save settings: {exception.Message}");
            return false;
        }
    }
}
