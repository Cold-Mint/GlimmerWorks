using System.Text;
using JetBrains.Annotations;

namespace GlimmerWorks.Shared.TemplateExpander.Command;

[UsedImplicitly]
internal class EndScopeTemplateCommand : ITemplateCommand
{
    public void Execute(DataRepository dataRepository, Stack<VariableMap> variableMapStack, string[] args,
        StringBuilder buffer,
        Stack<bool> conditionStack, string requesterPackId, SystemEnvironmentVariable environment)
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