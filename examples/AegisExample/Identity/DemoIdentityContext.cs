namespace CoreX.AegisExample.Identity;

using System;
using System.Collections.Generic;
using System.Security.Claims;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.Aegis.Identity;

/// <summary>Scoped sample identity context; the current principal is never global.</summary>
internal sealed class DemoIdentityContext : IIdentityContext
{
    public UserPrincipal? Current { get; private set; }

    public bool IsAuthenticated => Current?.IsAuthenticated == true;

    public string? IdentityId => Current?.IdentityId;

    public IReadOnlyCollection<Claim> Claims => Current?.Claims ?? Array.Empty<Claim>();

    public void SetPrincipal(UserPrincipal? principal)
    {
        Current = principal;
    }
}
