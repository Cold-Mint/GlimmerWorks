using System.Text;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander.Command;

[UsedImplicitly]
internal class EndScopeTemplateCommand : ITemplateCommand
{
    public void Execute(AppContext appContext, Stack<VariableMap> variableMapStack, string[] args, StringBuilder buffer,
        Stack<bool> conditionStack,
        string requesterPackId, SystemEnvironmentVariable environment)
    {
        if (variableMapStack.Count > 1)
        {
            variableMapStack.Pop();
        }
    }

    public string GetCommandName()
    {
        return "end_scope";
    }

    public bool ShouldExecuteWhenInactive()
    {
        return true;
    }
}