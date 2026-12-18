using System.Text;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander.Command;

[UsedImplicitly]
internal class EndIfDefTemplateCommand : ITemplateCommand
{
    public void Execute(AppContext appContext, Stack<VariableMap> variableMapStack, string[] args, StringBuilder buffer,
        Stack<bool> conditionStack,
        string requesterPackId, SystemEnvironmentVariable environment)
    {
        if (conditionStack.Count > 0)
        {
            conditionStack.Pop();
        }
    }

    public string GetCommandName()
    {
        return "end_if_def";
    }

    public bool ShouldExecuteWhenInactive()
    {
        return true;
    }
}