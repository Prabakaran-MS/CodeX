namespace CoreX.BankServer.Plugins;

using CoreX.Aegis.Identity;
using CoreX.Vectra.Contracts.Abstractions;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;

/// <summary>A trusted bank plugin operation declared with Vectra command attributes.</summary>
public interface IBankDeclarativeCommand : IDeclarativeRunner
{
    /// <summary>The permission required before this operation is invoked.</summary>
    string RequiredPermission { get; }
}

/// <summary>Provides access to the authenticated user of a declarative bank command.</summary>
public static class BankCommandContext
{
    /// <summary>Reserved execution-context parameter containing the authenticated user.</summary>
    public const string PrincipalParameter = "bank.principal";

    /// <summary>Gets the principal supplied by BankServer.</summary>
    public static UserPrincipal GetPrincipal(VectraExecutionContext context) =>
        context.Parameters.TryGetValue(PrincipalParameter, out object? value) && value is UserPrincipal principal
            ? principal
            : throw new InvalidOperationException("The authenticated bank principal is missing.");
}
