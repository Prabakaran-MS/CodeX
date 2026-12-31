namespace CoreX.BankExample.Models;

using System;

internal sealed record BankAccount(
    string AccountNumber,
    Guid CustomerId,
    decimal Balance,
    string Status,
    DateTimeOffset OpenedAt);
