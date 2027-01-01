using GlimmerWorks.Shared;
using GlimmerWorks.Shared.Mods.Packs;
using GlimmerWorks.Shared.Resources;
using GlimmerWorks.Shared.Vfs;
using GlimmerWorks.Visual.Mods.Resources;

namespace GlimmerWorks.Visual.Mods;

public class LocalDataPack(
    GameContext gameContext,
    VirtualPath packRootPath,
    PackManifest manifest)
    : DataPack(gameContext.VirtualFileSystem, gameContext.DataRepository, packRootPath,
        manifest)
{
    private int _stringMatchLevel;
    private readonly List<Resource> _stringResourcesList = [];
    private readonly DataRepository _dataRepository = gameContext.DataRepository;
    private readonly VirtualFileSystem _virtualFileSystem = gameContext.VirtualFileSystem;

    private void RegisterStrings(
        FileEntry fileEntry, VirtualPath path)
    {
        var candidates = LocalizationManager.GetCandidates(gameContext.LocalizationManager.CurrentLanguage);
        var currentFileName = fileEntry.Name?.ToLowerInvariant();
        if (_stringMatchLevel == 0 && currentFileName == "default.strings.toml")
        {
            //Default match.
            //默认匹配。
            var stringFileResources =
                gameContext.VirtualFileSystem.ReadToml<StringSetResource>(path,
                    new TomlContext
                    {
                        VirtualFileSystem = _virtualFileSystem,
                        DataRepository = _dataRepository,
                        RequesterPackId = Manifest.Id
                    });
            if (stringFileResources == null)
            {
                return;
            }

            _stringMatchLevel = 1;
            _stringResourcesList.AddRange(stringFileResources.StringList);
            _stringResourcesList.AddRange(stringFileResources.StringTagList);
        }

        foreach (var candidate in candidates)
        {
            var targetFileName = (candidate + ".strings.toml").ToLowerInvariant();
            if (currentFileName == targetFileName)
            {
                //Best match.
                //最佳匹配。
                var stringFileResources =
                    gameContext.VirtualFileSystem.ReadToml<StringSetResource>(path,
                        new TomlContext
                        {
                            VirtualFileSystem = _virtualFileSystem,
                            DataRepository = _dataRepository,
                            RequesterPackId = Manifest.Id
                        });
                if (stringFileResources == null)
                {
                    return;
                }

                _stringMatchLevel = 2;
                _stringResourcesList.Clear();
                _stringResourcesList.AddRange(stringFileResources.StringList);
                _stringResourcesList.AddRange(stringFileResources.StringTagList);
            }
        }
    }


    protected override List<Resource>? RegisterResourceManually(string resourceType, FileEntry fileEntry)
    {
        var path = fileEntry.Path;
        if (path == null)
        {
            return null;
        }

        if (resourceType == "strings" && _stringMatchLevel < 2)
        {
            RegisterStrings(fileEntry, path);
        }

        return null;
    }


    protected override List<Resource> AfterScanFiles()
    {
        return _stringResourcesList;
    }
}