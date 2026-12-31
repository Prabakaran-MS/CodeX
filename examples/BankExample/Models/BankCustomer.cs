namespace CoreX.BankExample.Models;

using System;

internal sealed record BankCustomer(Guid Id, string FullName, string Email, DateTimeOffset CreatedAt);
