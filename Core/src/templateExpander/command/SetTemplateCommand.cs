using System.Text;
using GlimmerWorks.Core.Log;
using JetBrains.Annotations;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander.Command;

[UsedImplicitly]
internal class SetTemplateCommand : ITemplateCommand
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
        //If the number is odd, then skip the last element.
        //如果是奇数，那么跳过最后一个元素。
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            var key = args[i];
            if (key.StartsWith('@'))
            {
                // The "@" prefix is reserved for system variables.
                // "@" 前缀保留给系统变量。
                LogCat.Warn($"Template variable '{key}' is reserved for system variables and cannot be set.");
                continue;
            }

            var value = args[i + 1];
            variableMap.SetValue(key, value);
        }
    }

    public string GetCommandName()
    {
        return "set";
    }

    public bool ShouldExecuteWhenInactive()
    {
        return false;
    }
}