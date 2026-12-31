using System;

namespace VectraCliExample.Cli;

internal sealed class SystemConsoleIO : IConsoleIO
{
    public string? ReadLine() => Console.ReadLine();

    public void Write(string value) => Console.Write(value);

    public void WriteLine(string value) => Console.WriteLine(value);
}