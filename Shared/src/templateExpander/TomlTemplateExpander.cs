using System.Reflection;
using GlimmerWorks.Shared.Log;
using GlimmerWorks.Shared.Vfs;

namespace GlimmerWorks.Shared.TemplateExpander;

internal class TomlTemplateExpander
{
    private readonly Dictionary<string, ITemplateCommand> _commandMap = new();

    public TomlTemplateExpander()
    {
        var interfaceType = typeof(ITemplateCommand);
        var assembly = Assembly.GetExecutingAssembly();

        var commandTypes = assembly.GetTypes()
            .Where(t =>
                t is { IsInterface: false, IsAbstract: false }
                && interfaceType.IsAssignableFrom(t));

        foreach (var type in commandTypes)
        {
            var cmd = Activator.CreateInstance(type) as ITemplateCommand;
            if (cmd == null)
            {
                continue;
            }

            var name = cmd.GetCommandName();
            if (!_commandMap.TryAdd(name, cmd))
            {
                LogCat.Error(
                    $"Template command has the same name: {name}, type: {type.FullName ?? type.Name}");
                continue;
            }

            LogCat.Info($"Register template command: {name}");
        }
    }

    public string Expand(DataRepository dataRepository, VirtualFileSystem virtualFileSystem, VirtualPath virtualPath,
        string packId)
    {
        var text = virtualFileSystem.ReadAllText(virtualPath);
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var environment = SystemEnvironmentVariable.FromPath(virtualPath, packId);
        var expansion = new ExpansionState(dataRepository, virtualPath, packId, environment, _commandMap, text);
        return expansion.Run();
    }
}