using System.Text;
using JetBrains.Annotations;

namespace GlimmerWorks.Shared.TemplateExpander.Command;

[UsedImplicitly]
internal class EndIfDefTemplateCommand : ITemplateCommand
{
    public void Execute(DataRepository dataRepository, Stack<VariableMap> variableMapStack, string[] args,
        StringBuilder buffer,
        Stack<bool> conditionStack, string requesterPackId, SystemEnvironmentVariable environment)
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