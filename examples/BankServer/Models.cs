namespace CoreX.BankServer;

public sealed record CustomerResponse(Guid Id, string FullName, string Email, DateTimeOffset CreatedAt);

public sealed record AccountResponse(
    string AccountNumber,
    Guid CustomerId,
    decimal Balance,
    string Status,
    DateTimeOffset OpenedAt);

public sealed record PassbookEntryResponse(
    long EntryId,
    string TransactionType,
    decimal Amount,
    decimal BalanceAfter,
    string Description,
    DateTimeOffset CreatedAt);

public sealed record CreateCustomerRequest(string FullName, string Email);

public sealed record UpdateCustomerRequest(string FullName, string Email);

public sealed record OpenAccountRequest(Guid CustomerId);

public sealed record TransactionRequest(decimal Amount, string Description);

public sealed record LoginRequest(string Username, string Password);
