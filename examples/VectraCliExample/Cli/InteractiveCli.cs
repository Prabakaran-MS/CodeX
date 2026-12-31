using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VectraCliExample.Routing;

namespace VectraCliExample.Cli;

internal sealed class InteractiveCli
{
    private readonly IConsoleIO _console;
    private readonly ICommandDispatcher _dispatcher;

    public InteractiveCli(IConsoleIO console, ICommandDispatcher dispatcher)
    {
        _console = console;
        _dispatcher = dispatcher;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        _console.WriteLine("VECTRA CLI example. Type 'help' to list commands, 'exit' to quit.");

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _console.Write("vectra> ");
            var input = _console.ReadLine();
            if (input is null)
                break;

            var tokens = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
                continue;

            var commandName = tokens[0];
            if (IsExitCommand(commandName))
                break;

            if (IsHelpCommand(commandName))
            {
                PrintHelp();
                continue;
            }

            try
            {
                var result = await _dispatcher.DispatchAsync(input, cancellationToken);
                var message = result.Success
                    ? result.Message ?? "Command completed."
                    : $"Command failed: {result.Message ?? result.Code ?? "Unknown error"}";
                _console.WriteLine(message);
            }
            catch (OperationCanceledException)
            {
                _console.WriteLine("Command canceled.");
            }
            catch (Exception exception)
            {
                _console.WriteLine($"Command failed: {exception.Message}");
            }
        }

        _console.WriteLine("Goodbye.");
    }

    private void PrintHelp()
    {
        _console.WriteLine("Available commands:");
        foreach (var route in _dispatcher.Commands.OrderBy(route => route.Name, StringComparer.Ordinal))
            _console.WriteLine($"  {route.Name,-16} {route.Description}");

        _console.WriteLine("  help     Show this list");
        _console.WriteLine("  exit     Quit the application");
    }

    private static bool IsHelpCommand(string commandName) =>
        commandName.Equals("help", StringComparison.OrdinalIgnoreCase);

    private static bool IsExitCommand(string commandName) =>
        commandName.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
        commandName.Equals("quit", StringComparison.OrdinalIgnoreCase);
}