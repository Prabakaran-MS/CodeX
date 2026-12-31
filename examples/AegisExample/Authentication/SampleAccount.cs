namespace CoreX.AegisExample.Authentication;

using System.Collections.Generic;

internal sealed class SampleAccount
{
    public SampleAccount(string userName, string role, string passwordEnvironmentVariable, params string[] permissions)
    {
        UserName = userName;
        Role = role;
        PasswordEnvironmentVariable = passwordEnvironmentVariable;
        Permissions = permissions;
    }

    public string UserName { get; }

    public string Role { get; }

    public string PasswordEnvironmentVariable { get; }

    public IReadOnlyCollection<string> Permissions { get; }
}
