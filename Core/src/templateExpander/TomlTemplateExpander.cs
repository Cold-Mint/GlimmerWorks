using System.Reflection;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander;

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

    public string Expand(AppContext appContext, VirtualPath virtualPath, string packId)
    {
        var text = appContext.VirtualFileSystem.ReadAllText(virtualPath);
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var environment = SystemEnvironmentVariable.FromPath(virtualPath, packId);
        var expansion = new ExpansionState(appContext, virtualPath, packId, environment, _commandMap, text);
        return expansion.Run();
    }
}
