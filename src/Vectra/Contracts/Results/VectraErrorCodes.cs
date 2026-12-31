namespace CoreX.Vectra.Contracts.Results;

/// <summary>Defines standard codes for failures in the request pipeline.</summary>
public static class VectraErrorCodes
{
    /// <summary>An incoming request is invalid.</summary>
    public const string InvalidRequest = "invalid_request";
    /// <summary>The request text could not be parsed.</summary>
    public const string ParseError = "parse_error";
    /// <summary>No command matches the request.</summary>
    public const string CommandNotFound = "command_not_found";
    /// <summary>Multiple commands match the request.</summary>
    public const string AmbiguousCommand = "ambiguous_command";
    /// <summary>The request specifies an invalid command hierarchy.</summary>
    public const string InvalidCommandHierarchy = "invalid_command_hierarchy";
    /// <summary>The request does not match an available command signature.</summary>
    public const string InvalidSignature = "invalid_signature";
    /// <summary>A required parameter is missing.</summary>
    public const string MissingParameter = "missing_parameter";
    /// <summary>A parameter failed conversion or validation.</summary>
    public const string InvalidParameter = "invalid_parameter";
    /// <summary>A handler is not registered.</summary>
    public const string HandlerNotFound = "handler_not_found";
    /// <summary>Command runner metadata is missing or invalid.</summary>
    public const string InvalidCommandMetadata = "invalid_command_metadata";
    /// <summary>A registered handler could not be resolved.</summary>
    public const string HandlerResolutionFailed = "handler_resolution_failed";
    /// <summary>Handler execution failed.</summary>
    public const string ExecutionFailed = "execution_failed";
    /// <summary>Processing was canceled.</summary>
    public const string Canceled = "canceled";
}
