using System.Text;
using GlimmerWorks.Core.Mods;
using GlimmerWorks.Core.Mods.Resources;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander.Command;

[UsedImplicitly]
internal class InsertTemplateCommand : ITemplateCommand
{
    public void Execute(AppContext appContext, Stack<VariableMap> variableMapStack, string[] args, StringBuilder buffer,
        Stack<bool> conditionStack,
        string requesterPackId, SystemEnvironmentVariable environment)
    {
        if (string.IsNullOrWhiteSpace(requesterPackId))
        {
            return;
        }

        foreach (var arg in args)
        {
            var resourceRef = ResourceRef.FromString(environment.Apply(arg), requesterPackId);
            if (resourceRef == null)
            {
                continue;
            }

            var templateResources = appContext.DataRepository.Get<TemplateResource>(resourceRef);
            if (templateResources == null)
            {
                continue;
            }

            var content = templateResources.Content;
            if (content.EndsWith("\r\n"))
            {
                content = content[..^2];
            }
            else if (content.EndsWith('\n') || content.EndsWith('\r'))
            {
                content = content[..^1];
            }

            var templateKey = $"{resourceRef.TargetPackId}:{resourceRef.ResourceId}";
            if (buffer.Length > 0)
            {
                buffer.Append('\n');
            }

            buffer.Append(TemplateInsertMarker.CreateBegin(templateKey));
            buffer.Append('\n');
            if (content.Length > 0)
            {
                buffer.Append(content);
                buffer.Append('\n');
            }

            buffer.Append(TemplateInsertMarker.CreateEnd(templateKey));
        }
    }

    public string GetCommandName()
    {
        return "insert";
    }

    public bool ShouldExecuteWhenInactive()
    {
        return false;
    }
}