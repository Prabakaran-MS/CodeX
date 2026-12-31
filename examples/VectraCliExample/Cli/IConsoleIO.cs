namespace VectraCliExample.Cli;

internal interface IConsoleIO
{
    string? ReadLine();
    void Write(string value);
    void WriteLine(string value);
}