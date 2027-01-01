namespace CoreX.Licentara.Models;

using System;

public sealed record ActivationResult(bool Succeeded, string Code, string Message);
