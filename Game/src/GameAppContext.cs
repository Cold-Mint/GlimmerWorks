using System.Globalization;
using FontStashSharp;
using GlimmerWorks.Engine.Extensions;
using GlimmerWorks.Engine.Log;
using GlimmerWorks.Engine.Mods;
using GlimmerWorks.Engine.Vfs;
using GlimmerWorks.Game.Graphics;
using GlimmerWorks.Game.Graphics.Pipeline;
using GlimmerWorks.Game.Graphics.Uniform;
using GlimmerWorks.Game.Configuration;
using GlimmerWorks.Game.Graphics.Vertex;
using GlimmerWorks.Game.Mods;
using GlimmerWorks.Game.Audio;
using GlimmerWorks.Game.Scene;
using GlimmerWorks.Game.Ui;
using GlimmerWorks.Game.Ui.Theme;
using AppContext = GlimmerWorks.Engine.AppContext;
using Microsoft.Extensions.Localization;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using SDL3;

namespace GlimmerWorks.Game;

public class GameAppContext : AppContext
{
    private const string AssetsDirectory = "assets";

    public SceneStack SceneStack { get; } = new();

    public GameConfig GameConfig { get; } = new();

    public AssetsPackManager AssetsPackManager { get; } = new();

    public RuntimeUniformManager RuntimeUniformManager { get; } = new();

    public DataPackManager DataPackManager { get; } = new();

    private AudioManager? _audio;

    /// <summary>
    /// <para>The global audio manager for music and world sound effects.</para>
    /// <para>用于音乐和世界音效的全局音频管理器。</para>
    /// </summary>
    public AudioManager Audio => _audio ??= new AudioManager(this);

    public LocalizationManager LocalizationManager { get; } = new();
    public IStringLocalizer Localizer => LocalizationManager;
    public GameTheme Theme { get; } = new();
    public GameDialogService Dialogs { get; }

    private readonly List<IDisposable> _deferredDisposables = [];


    /// <summary>
    /// <para>The Myra UI manager, created once during startup.</para>
    /// <para>Myra UI 管理器，在启动时创建一次。</para>
    /// </summary>
    internal MyraGameUi? Ui { get; private set; }

    /// <summary>
    /// <para>InitializeUi</para>
    /// <para>使用给定的设备和窗口信息初始化 Myra UI。该操作幂等，仅在启动时调用一次。</para>
    /// </summary>
    /// <returns>UI 创建成功或已存在时返回 <c>true</c>；初始化失败时返回 <c>false</c>。</returns>
    internal bool InitializeUi(IntPtr device, IntPtr window, SDL.GPUTextureFormat swapchainFormat)
    {
        if (Ui != null)
        {
            return true;
        }

        if (device == IntPtr.Zero || window == IntPtr.Zero)
        {
            return false;
        }

        CompiledShader? vertexShader = null;
        CompiledShader? fragmentShader = null;

        if (AssetsPackManager.PackCount > 0)
        {
            var vertexResult = AssetsPackManager.FindAsset<CompiledShader>(this,
                ResourceRef.Create(ResourceType.VertShader, ResourceRef.CoreDataPackId, "ui"));
            var fragmentResult = AssetsPackManager.FindAsset<CompiledShader>(this,
                ResourceRef.Create(ResourceType.FragShader, ResourceRef.CoreDataPackId, "ui"));
            vertexShader = vertexResult.Exist ? vertexResult.Result : null;
            fragmentShader = fragmentResult.Exist ? fragmentResult.Result : null;
        }

        // The splash screen needs UI before asset packs are loaded.
        // 启动画面需要在资产包加载前使用 UI。
        vertexShader ??= ShaderCompiler.Compile(true, "builtin_ui.vert",
            System.Text.Encoding.UTF8.GetBytes(BuiltInUiShaders.Vertex));
        fragmentShader ??= ShaderCompiler.Compile(false, "builtin_ui.frag",
            System.Text.Encoding.UTF8.GetBytes(BuiltInUiShaders.Fragment));

        if (vertexShader == null || fragmentShader == null)
        {
            LogCat.Error("Failed to create the Myra UI shaders.");
            return false;
        }

        var pipeline = new GraphicsPipeline
        {
            BlendMode = BlendMode.Alpha,
            VertexShader = vertexShader,
            FragmentShader = fragmentShader,
            VertexLayout = VertexLayout.PositionTextureColor
        };
        ConfigureTooltips();
        Ui = new MyraGameUi(device, window, swapchainFormat, pipeline);
        LogCat.Info("Myra UI initialized.");
        return true;
    }

    private void ConfigureTooltips()
    {
        MyraEnvironment.TooltipDelayInMs = 250;
        MyraEnvironment.TooltipCreator = source =>
        {
            var label = new Myra.Graphics2D.UI.Label
            {
                Text = source.Tooltip ?? string.Empty,
                Font = Theme.GetFont(ThemeFontKind.Small),
                TextColor = new FSColor(255, 255, 255),
                MinHeight = 0,
                TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Left
            };
            return new Panel
            {
                Tag = source,
                Background = new SolidBrush(new FSColor(20, 20, 24, 240)),
                Padding = new Thickness(8, 4),
                Widgets = { label }
            };
        };
    }

    public GameAppContext()
    {
        Dialogs = new GameDialogService(this);

        // User settings override the default config file.
        // 用户设置优先于默认配置文件。
        var configPath = UserConfigStore.GetConfigPath(this);
        var gameConfig = configPath == null ? null : VirtualFileSystem.ReadToml<GameConfig>(configPath);
        if (gameConfig != null)
        {
            GameConfig = gameConfig;
        }

        EngineConfig = GameConfig;
        LogCat.Debug("Update LogLevelMask.");
        LogCat.LogLevelMask = GameConfig.LogLevelMask;
        if (!CacheManager.ReadCacheManifest(this))
        {
            LogCat.Debug("Read cache manifest fail.");
        }

        AssetsPackManager.Order = GameConfig.AssetsPackOrder;
        // Use the configured language if set, otherwise follow the system UI language.
        // 配置了语言则使用配置语言，否则跟随系统 UI 语言。
        ChangeLanguage(string.IsNullOrWhiteSpace(GameConfig.Language)
            ? CultureInfo.CurrentUICulture.Name
            : GameConfig.Language);
    }

    /// <summary>
    /// <para>Apply settings that can take effect without restarting.</para>
    /// <para>应用无需重启即可生效的设置。</para>
    /// </summary>
    public void ApplyPreferenceChanges()
    {
        LogCat.LogLevelMask = GameConfig.LogLevelMask;
    }

    /// <summary>
    /// <para>Write the current configuration to runtime/config.toml.</para>
    /// <para>把当前配置写入 runtime/config.toml。</para>
    /// </summary>
    public bool SavePreferences()
    {
        var saved = UserConfigStore.Save(this, GameConfig);
        if (saved)
        {
            ApplyPreferenceChanges();
        }

        return saved;
    }

    /// <summary>
    /// <para>Dispose resources after the tick thread has stopped.</para>
    /// <para>延迟释放资源，确保 Tick 线程停止后再执行。</para>
    /// </summary>
    public void DeferDispose(IDisposable disposable)
    {
        _deferredDisposables.Add(disposable);
    }

    /// <summary>
    /// <para>Dispose all deferred resources.</para>
    /// <para>释放所有延迟资源。</para>
    /// </summary>
    public void DisposeDeferred()
    {
        for (var i = _deferredDisposables.Count - 1; i >= 0; i--)
        {
            _deferredDisposables[i].Dispose();
        }

        _deferredDisposables.Clear();
    }

    /// <summary>
    /// <para>Load the built-in packs in read-only mode. This only runs once at startup.</para>
    /// <para>以只读方式加载内置包。该操作只在启动阶段执行一次。</para>
    /// </summary>
    public void LoadBuiltInPacks()
    {
        LoadBuiltInPacksAsync().GetAwaiter().GetResult();
    }

    private async Task LoadBuiltInPacksAsync()
    {
        var dataPackCount = await DataPackManager.ScanAndLoad(this,
            new VirtualPath(GameConfig.BuiltInDataPackPath.SplitPath()), LogBuiltInPackMessage,
            append: false, readOnly: true);
        if (dataPackCount < 0)
        {
            LogCat.Error("Built-in data pack scan failed.");
        }
        else
        {
            LogCat.Info($"Loaded {dataPackCount} built-in data packs.");
        }

        var assetsPackCount = await AssetsPackManager.ScanAndLoad(this,
            new VirtualPath(GameConfig.BuiltInAssetsPackPath.SplitPath()), LogBuiltInPackMessage,
            append: false, readOnly: true);
        if (assetsPackCount < 0)
        {
            LogCat.Error("Built-in asset pack scan failed.");
        }
        else
        {
            LogCat.Info($"Loaded {assetsPackCount} built-in asset packs.");
        }
    }

    /// <summary>
    /// <para>Load the user asset packs. This must run before fonts and graphics are initialized.</para>
    /// <para>加载用户资源包。必须在字体和图形初始化之前执行。</para>
    /// </summary>
    public bool LoadUserAssetPacks()
    {
        var assetsPackCount = AssetsPackManager.ScanAndLoad(this,
            new VirtualPath(GameConfig.AssetsPackPath.SplitPath()), LogBuiltInPackMessage,
            append: true).GetAwaiter().GetResult();
        if (assetsPackCount < 0)
        {
            LogCat.Error("Asset pack scan failed.");
            return false;
        }

        LogCat.Info($"Loaded {assetsPackCount} asset packs.");
        return true;
    }

    private void LogBuiltInPackMessage(PackMessage packMessage)
    {
        var message = Localizer[packMessage.Name, packMessage.Args].Value;
        if (packMessage.Path != null)
        {
            message = Localizer["In {0}: {1}", packMessage.Path.Path, message].Value;
        }

        switch (packMessage.Level)
        {
            case LogLevels.Info:
                LogCat.Info(message);
                break;
            case LogLevels.Warn:
                LogCat.Warn(message);
                break;
            case LogLevels.Error:
                LogCat.Error(message);
                break;
        }
    }

    /// <summary>
    /// <para>ChangeLanguage</para>
    /// <para>改变语言</para>
    /// </summary>
    /// <param name="language"></param>
    private void ChangeLanguage(string language)
    {
        LocalizationManager.Clear();
        LocalizationManager.CurrentLanguage = language;

        // Stop at the first candidate whose language file loads successfully.
        // 加载第一个成功的语言文件后停止。
        _ = LocalizationManager.GetCandidates(language).Any(TryLoadLanguage);
    }

    /// <summary>
    /// <para>Try to load the .po file for a language candidate.</para>
    /// <para>尝试加载语言候选对应的 .po 文件。</para>
    /// </summary>
    private bool TryLoadLanguage(string candidate)
    {
        var poFile = new VirtualPath(AssetsDirectory, "langs", $"{candidate}.po");
        return VirtualFileSystem.FileExists(poFile) &&
               LocalizationManager.LoadPoFile(VirtualFileSystem, poFile);
    }

    /// <summary>
    /// <para>Load theme fonts from the asset packs. This must run after the asset packs are loaded.</para>
    /// <para>从资源包加载界面字体。必须在资源包加载完成后执行。</para>
    /// </summary>
    public bool LoadThemeFonts()
    {
        // Stop at the first candidate font that loads successfully.
        // 加载第一个成功的候选字体后停止。
        var loaded = LocalizationManager.GetCandidates(LocalizationManager.CurrentLanguage)
            .Any(TryLoadFont);

        if (!loaded)
        {
            loaded = TryLoadFont("default");
        }

        if (!loaded)
        {
            LogCat.Error("No UI font was found in the loaded asset packs.");
        }

        return loaded;
    }

    /// <summary>
    /// <para>Try to load a font asset with the given resource id from the asset packs.</para>
    /// <para>尝试从资源包加载指定资源 ID 的字体。</para>
    /// </summary>
    private bool TryLoadFont(string candidate)
    {
        // Core fonts live under fonts/@core and may be overridden by user asset packs.
        // 核心字体位于 fonts/@core，用户资源包可以覆盖它们。
        return TryApplyFont(AssetsPackManager.FindAsset<FontAsset>(this,
            ResourceRef.Create("font", ResourceRef.CoreDataPackId, candidate)));
    }

    private bool TryApplyFont(AssetResult<FontAsset> result)
    {
        if (!result.Exist || result.Result is not { Data.Length: > 0 } font)
        {
            return false;
        }

        Theme.AddFont(new MemoryStream(font.Data));
        return true;
    }
}