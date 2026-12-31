namespace CoreX.BankExample.Models;

using System;

internal sealed record PassbookEntry(
    long EntryId,
    string TransactionType,
    decimal Amount,
    decimal BalanceAfter,
    string Description,
    DateTimeOffset CreatedAt);
