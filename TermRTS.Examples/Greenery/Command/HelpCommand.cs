using System.Text;
using TermRTS.Algorithms;
using TermRTS.Event;
using TermRTS.Storage;

namespace TermRTS.Examples.Greenery.Command;

public class HelpCommand : ICommand
{
    private const string CmdName = "help";

    private const string CmdDescription =
        "Shows all available commands or details about a command.";

    private const string CmdUsage = "help [command]";

    private const string ErrorTooManyArgs = "< Too many arguments!";
    private const string ErrorInvalidCmd = "< Invalid command!";

    private readonly string? _helpOutput;
    private readonly Dictionary<string, ICommand> _commands;

    public HelpCommand(string? helpOutput, Dictionary<string, ICommand> commands)
    {
        _helpOutput = helpOutput;
        _commands = commands;
    }

    /// <inheritdoc />
    public string GetName()
    {
        return CmdName;
    }

    /// <inheritdoc />
    public string GetDescription()
    {
        return CmdDescription;
    }

    /// <inheritdoc />
    public string GetUsage()
    {
        return CmdUsage;
    }

    /// <inheritdoc />
    public CommandInitResult CreateNew(IReadOnlyList<Token> tokens)
    {
        if (tokens.Count > 2) return new CommandInitResult(null, ErrorTooManyArgs);

        if (tokens.Count == 1)
        {
            var sb = new StringBuilder();
            foreach (var (cmdName, cmdObj) in _commands)
            {
                sb.Append(cmdName).Append(' ').Append(cmdObj.GetDescription()).Append('\n');
            }

            return new CommandInitResult(null, sb.ToString());
        }

        var cmdToHelp = tokens[1];
        if (cmdToHelp is not { TokenType: TokenType.Identifier })
            return new CommandInitResult(null, ErrorInvalidCmd);

        return _commands.TryGetValue(cmdToHelp.Lexeme, out var cmd)
            ? new CommandInitResult(this, cmd.GetUsage())
            : new CommandInitResult(null, ErrorInvalidCmd);
    }

    /// <inheritdoc />
    public void Execute(ulong timeStepSizeMs, in IReadonlyStorage storage,
        in List<ScheduledEvent> emittedEvents)
    {
        throw new NotImplementedException();
    }
}