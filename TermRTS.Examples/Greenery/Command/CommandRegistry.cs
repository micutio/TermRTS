using System.Diagnostics.CodeAnalysis;

namespace TermRTS.Examples.Greenery.Command;

public sealed class CommandRegistry
{
    private readonly Dictionary<string, ICommand> _commands = new();

    public IReadOnlyDictionary<string, ICommand> Commands => _commands;

    public CommandRegistry Register(ICommand command)
    {
        _commands[command.GetName()] = command;
        return this;
    }

    public bool TryGetCommand(string name, [NotNullWhen(true)] out ICommand? command)
    {
        return _commands.TryGetValue(name, out command);
    }
}
