namespace CoreX.AegisExample.Authentication;

using CoreX.Aegis.Authentication;

/// <summary>Demo username/password request; never log this request or its password.</summary>
internal sealed class SampleAuthenticationRequest : AuthenticationRequest
{
    public SampleAuthenticationRequest(string userName, string password) : base("sample-password")
    {
        UserName = userName;
        Password = password;
    }

    public string UserName { get; }

    public string Password { get; }
}
