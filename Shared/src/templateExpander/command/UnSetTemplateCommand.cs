using System.Text;
using JetBrains.Annotations;

namespace GlimmerWorks.Shared.TemplateExpander.Command;

[UsedImplicitly]
internal class UnSetTemplateCommand : ITemplateCommand
{
    public void Execute(DataRepository dataRepository, Stack<VariableMap> variableMapStack, string[] args,
        StringBuilder buffer,
        Stack<bool> conditionStack, string requesterPackId, SystemEnvironmentVariable environment)
    {
        if (variableMapStack.Count <= 0)
        {
            return;
        }

        var variableMap = variableMapStack.Peek();
        foreach (var arg in args)
        {
            variableMap.RemoveKey(arg);
        }
    }

    public string GetCommandName()
    {
        return "unset";
    }

    public bool ShouldExecuteWhenInactive()
    {
        return false;
    }
}