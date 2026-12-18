using System.Text;
using GlimmerWorks.Core.Log;
using GlimmerWorks.Core.Vfs;
using AppContext = GlimmerWorks.Core.Contexts.AppContext;

namespace GlimmerWorks.Core.TemplateExpander;

/// <summary>
/// <para>Mutable state and line processing for a single template expansion.</para>
/// <para>单次模板展开的可变状态与行处理逻辑。</para>
/// </summary>
internal sealed class ExpansionState
{
    private const int MaxTemplateInsertDepth = 64;

    private readonly AppContext _appContext;
    private readonly VirtualPath _virtualPath;
    private readonly string _packId;
    private readonly SystemEnvironmentVariable _environment;
    private readonly IReadOnlyDictionary<string, ITemplateCommand> _commandMap;
    private readonly LinkedList<string> _lines;
    private readonly StringBuilder _output = new();
    private readonly StringBuilder _commandBuffer = new();
    private readonly Stack<VariableMap> _variableMapStack = new();
    private readonly Stack<bool> _conditionStack = new();
    private readonly HashSet<string> _activeTemplates = new(StringComparer.Ordinal);
    private readonly HashSet<string> _warnedVariables = new(StringComparer.Ordinal);
    private readonly Stack<string> _templateInsertStack = new();

    private bool _firstOutputLine = true;
    private int _skippedTemplateInsertDepth;

    public ExpansionState(AppContext appContext, VirtualPath virtualPath, string packId,
        SystemEnvironmentVariable environment, IReadOnlyDictionary<string, ITemplateCommand> commandMap,
        string text)
    {
        _appContext = appContext;
        _virtualPath = virtualPath;
        _packId = packId;
        _environment = environment;
        _commandMap = commandMap;
        _lines = new LinkedList<string>(text.Split('\n'));
        _variableMapStack.Push(new VariableMap());
    }

    public string Run()
    {
        while (TryTakeLine(out var line))
        {
            ProcessLine(line);
        }

        return _output.ToString();
    }

    private bool TryTakeLine(out string line)
    {
        var first = _lines.First;
        if (first == null)
        {
            line = string.Empty;
            return false;
        }

        _lines.RemoveFirst();
        line = first.Value;
        if (line.EndsWith('\r'))
        {
            line = line[..^1];
        }

        return true;
    }

    private void ProcessLine(string line)
    {
        if (TemplateInsertMarker.TryParse(line, out var isInsertBegin, out var templateKey))
        {
            ProcessInsertMarker(isInsertBegin, templateKey);
            return;
        }

        if (_skippedTemplateInsertDepth > 0)
        {
            return;
        }

        if (line.StartsWith("#@"))
        {
            ProcessCommandLine(line);
        }
        else if (IsActive())
        {
            AppendLine(line);
        }
    }

    private void ProcessInsertMarker(bool isInsertBegin, string templateKey)
    {
        if (_skippedTemplateInsertDepth > 0)
        {
            UpdateSkippedDepth(isInsertBegin);
            return;
        }

        if (isInsertBegin)
        {
            BeginInsert(templateKey);
        }
        else
        {
            EndInsert(templateKey);
        }
    }

    private void UpdateSkippedDepth(bool isInsertBegin)
    {
        if (isInsertBegin)
        {
            _skippedTemplateInsertDepth++;
        }
        else
        {
            _skippedTemplateInsertDepth--;
        }
    }

    private void BeginInsert(string templateKey)
    {
        if (_activeTemplates.Contains(templateKey))
        {
            LogCat.Error(
                $"Recursive template insertion detected: {templateKey} (file: {_virtualPath.Path})");
            _skippedTemplateInsertDepth = 1;
            return;
        }

        if (_templateInsertStack.Count >= MaxTemplateInsertDepth)
        {
            LogCat.Error(
                $"Template insertion depth exceeded {MaxTemplateInsertDepth}: {templateKey} (file: {_virtualPath.Path})");
            _skippedTemplateInsertDepth = 1;
            return;
        }

        _activeTemplates.Add(templateKey);
        _templateInsertStack.Push(templateKey);
    }

    private void EndInsert(string templateKey)
    {
        if (_templateInsertStack.Count > 0 && _templateInsertStack.Peek() == templateKey)
        {
            _templateInsertStack.Pop();
        }
        else
        {
            LogCat.Error(
                $"Unbalanced template insertion marker: {templateKey} (file: {_virtualPath.Path})");
        }

        _activeTemplates.Remove(templateKey);
    }

    private void ProcessCommandLine(string line)
    {
        var commandLine = line[2..];
        var openParen = commandLine.IndexOf('(');
        if (openParen < 0)
        {
            AppendLine(line);
            return;
        }

        var commandName = commandLine[..openParen];
        if (!_commandMap.TryGetValue(commandName, out var command))
        {
            LogCat.Error($"Unknown template command:{commandName}");
            return;
        }

        var argsString = ExtractArguments(commandLine, openParen);
        ExecuteCommand(command, ParseArguments(argsString));
    }

    private static string ExtractArguments(string commandLine, int openParen)
    {
        var closeParen = commandLine.LastIndexOf(')');
        return closeParen < 0
            ? commandLine[(openParen + 1)..]
            : commandLine.Substring(openParen + 1, closeParen - openParen - 1);
    }

    private void ExecuteCommand(ITemplateCommand command, string[] args)
    {
        _commandBuffer.Clear();
        if (command.ShouldExecuteWhenInactive() || IsActive())
        {
            command.Execute(_appContext, _variableMapStack, args, _commandBuffer, _conditionStack, _packId,
                _environment);
        }

        EnqueueBufferLines(_commandBuffer.ToString());
    }

    private void EnqueueBufferLines(string bufferText)
    {
        if (bufferText.Length == 0)
        {
            return;
        }

        var bufferLines = bufferText.Split('\n');
        for (var i = bufferLines.Length - 1; i >= 0; i--)
        {
            _lines.AddFirst(bufferLines[i]);
        }
    }

    private bool IsActive()
    {
        return _conditionStack.Count == 0 || _conditionStack.All(static condition => condition);
    }

    private void AppendLine(string line)
    {
        var outputLine = SubstituteVariables(line, _variableMapStack.Peek(), _warnedVariables, _virtualPath.Path,
            _environment);
        if (!_firstOutputLine)
        {
            _output.Append('\n');
        }

        _output.Append(outputLine);
        _firstOutputLine = false;
    }

    private static string SubstituteVariables(string line, VariableMap variableMap, HashSet<string> warnedVariables,
        string filePath, SystemEnvironmentVariable environment)
    {
        var cursor = 0;
        StringBuilder? builder = null;

        while (cursor < line.Length)
        {
            var open = line.IndexOf('{', cursor);
            if (open < 0)
            {
                break;
            }

            var close = line.IndexOf('}', open + 1);
            if (close < 0)
            {
                break;
            }

            builder ??= new StringBuilder(line.Length);
            builder.Append(line, cursor, open - cursor);

            // A nested '{' means this pair of braces is not a variable, but a literal
            // construct such as an inline TOML table that contains a variable inside it.
            // In that case emit only the opening brace and keep scanning after it, so the
            // inner placeholder is not swallowed.
            // 出现嵌套 '{' 时，这对花括号不是变量，而是包含变量字面量结构（例如内联表）。
            // 此时只输出外层 '{' 并继续向后扫描，避免吞掉内部的占位符。
            if (line.IndexOf('{', open + 1, close - open - 1) >= 0)
            {
                builder.Append(line, open, 1);
                cursor = open + 1;
                continue;
            }

            var key = line.Substring(open + 1, close - open - 1);
            var isValidKey = IsVariableKey(key);
            var value = isValidKey ? environment.GetValue(key) ?? variableMap.GetValue(key) : null;
            if (value is not null)
            {
                builder.Append(value);
            }
            else
            {
                builder.Append(line, open, close - open + 1);
                if (isValidKey && warnedVariables.Add(key))
                {
                    LogCat.Warn($"Unknown template variable: {{{key}}} (file: {filePath})");
                }
            }

            cursor = close + 1;
        }

        if (builder == null)
        {
            return line;
        }

        if (cursor < line.Length)
        {
            builder.Append(line, cursor, line.Length - cursor);
        }

        return builder.ToString();
    }

    private static bool IsVariableKey(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return false;
        }

        // "@" is reserved for system variables and can only appear as the first character.
        // "@" 保留给系统变量，且只能出现在首字符。
        var start = key[0] == '@' ? 1 : 0;
        if (start >= key.Length)
        {
            return false;
        }

        for (var i = start; i < key.Length; i++)
        {
            if (!char.IsAsciiLetterOrDigit(key[i]) && key[i] != '_')
            {
                return false;
            }
        }

        return true;
    }

    private static string[] ParseArguments(string argsStr)
    {
        if (string.IsNullOrWhiteSpace(argsStr))
        {
            return [];
        }

        List<string> args = [];
        var current = new StringBuilder();
        var inQuotes = false;
        foreach (var c in argsStr)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                current.Append(c);
                continue;
            }

            if (c == ',' && !inQuotes)
            {
                args.Add(NormalizeArgument(current.ToString()));
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        args.Add(NormalizeArgument(current.ToString()));
        return [.. args];
    }

    private static string NormalizeArgument(string arg)
    {
        var trimmed = arg.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
        {
            return trimmed[1..^1];
        }

        return trimmed;
    }
}
