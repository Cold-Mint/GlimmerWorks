using System.Text;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander.Command;

[UsedImplicitly]
internal class UnSetTemplateCommand : ITemplateCommand
{
    public void Execute(AppContext appContext, Stack<VariableMap> variableMapStack, string[] args, StringBuilder buffer,
        Stack<bool> conditionStack,
        string requesterPackId, SystemEnvironmentVariable environment)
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