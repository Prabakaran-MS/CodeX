namespace CoreX.BankClient.Web.Pages;

using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public sealed class IndexModel : PageModel
{
    private const string TokenKey = "BankToken";
    private const string RoleKey = "BankRole";
    private const string TransferRequestKey = "TransferRequestId";
    private const string ResultKey = "BankResult";
    private readonly BankApiClient _bank;

    public IndexModel(BankApiClient bank) => _bank = bank;

    public bool SignedIn => HttpContext.Session.GetString(TokenKey) is not null;
    public string? Role => HttpContext.Session.GetString(RoleKey);
    public bool IsManager => Role == "Manager";
    public bool IsCustomer => Role == "Customer";
    public string TransferRequestId { get; private set; } = "";
    public Customer[] Customers { get; private set; } = Array.Empty<Customer>();
    public Account[] Accounts { get; private set; } = Array.Empty<Account>();
    public BankUser[] Users { get; private set; } = Array.Empty<BankUser>();
    public CustomerApproval[] Approvals { get; private set; } = Array.Empty<CustomerApproval>();
    public Beneficiary[] Beneficiaries { get; private set; } = Array.Empty<Beneficiary>();
    public Transfer[] Transfers { get; private set; } = Array.Empty<Transfer>();
    public PassbookEntry[]? Passbook { get; private set; }
    public Customer? SelectedCustomer { get; private set; }
    public string? Result { get; private set; }
    public string? Error { get; private set; }

    [TempData]
    public string? Notice { get; set; }

    public async Task OnGetAsync(string? customerId, string? filterCustomerId, string? accountNumber, CancellationToken cancellationToken)
    {
        Result = HttpContext.Session.GetString(ResultKey);
        HttpContext.Session.Remove(ResultKey);
        string? token = HttpContext.Session.GetString(TokenKey);
        if (token is null) return;
        if (IsCustomer)
        {
            TransferRequestId = HttpContext.Session.GetString(TransferRequestKey) ?? Guid.NewGuid().ToString("D");
            HttpContext.Session.SetString(TransferRequestKey, TransferRequestId);
        }
        try
        {
            Customers = await _bank.ListCustomersAsync(token, cancellationToken);
            Guid? filter = string.IsNullOrWhiteSpace(filterCustomerId) ? null : ParseGuid(filterCustomerId);
            Accounts = await _bank.ListAccountsAsync(token, filter, cancellationToken);
            Transfers = await _bank.ListTransfersAsync(token, cancellationToken);
            if (IsManager) Users = await _bank.ListUsersAsync(token, cancellationToken);
            if (!IsCustomer) Approvals = await _bank.ListCustomerApprovalsAsync(token, cancellationToken);
            if (IsCustomer) Beneficiaries = await _bank.ListBeneficiariesAsync(token, cancellationToken);
            if (!string.IsNullOrWhiteSpace(customerId))
                SelectedCustomer = await _bank.GetCustomerAsync(token, ParseGuid(customerId), cancellationToken);
            if (!string.IsNullOrWhiteSpace(accountNumber))
                Passbook = await _bank.PassbookAsync(token, accountNumber, cancellationToken);
        }
        catch (BankApiException exception)
        {
            Error = exception.StatusCode == 401 ? "Session expired. Please sign in again." : exception.Message;
            if (exception.StatusCode == 401) HttpContext.Session.Remove(TokenKey);
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidDataException or ArgumentException or TaskCanceledException)
        {
            Error = "Request failed: " + exception.Message;
        }
    }

    public async Task<IActionResult> OnPostAsync(
        string action, string? username, string? password, string? customerId,
        string? fullName, string? email, string? accountNumber, string? amount,
        string? description, string? command, string? subcommand, string? json,
        string? parameterName, string? parameterValue, string? resource,
        string? role, string? approvalId, string? beneficiaryId, string? nickname,
        string? requestId, string? sourceAccount, string? destinationAccount, string? transferId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (action == "login")
            {
                LoginResponse login = await _bank.LoginDetailsAsync(username ?? "", password ?? "", cancellationToken);
                HttpContext.Session.Clear();
                HttpContext.Session.SetString(TokenKey, login.Token);
                HttpContext.Session.SetString(RoleKey, login.Roles[0]);
                Notice = $"Signed in as {login.User} ({login.Roles[0]}).";
                return RedirectToPage();
            }
            if (action == "logout")
            {
                HttpContext.Session.Clear();
                Notice = "Signed out.";
                return RedirectToPage();
            }

            string tokenValue = HttpContext.Session.GetString(TokenKey)
                ?? throw new BankApiException(401, "Please sign in.");
            switch (action)
            {
                case "createCustomer":
                    var created = await _bank.CreateCustomerAsync(tokenValue, fullName ?? "", email ?? "", cancellationToken);
                    Notice = created.Approval is not null
                        ? $"Change submitted for approval: {created.Approval.Id}."
                        : $"Created customer {created.Customer!.Id}.";
                    break;
                case "updateCustomer":
                    var updated = await _bank.UpdateCustomerAsync(tokenValue, ParseGuid(customerId), fullName ?? "", email ?? "", cancellationToken);
                    Notice = updated.Approval is not null ? $"Change submitted for approval: {updated.Approval.Id}." : "Customer updated.";
                    break;
                case "deleteCustomer":
                    var deleted = await _bank.DeleteCustomerAsync(tokenValue, ParseGuid(customerId), cancellationToken);
                    Notice = deleted.Approval is not null ? $"Change submitted for approval: {deleted.Approval.Id}." : "Customer deleted.";
                    break;
                case "createUser":
                    var user = await _bank.CreateUserAsync(tokenValue, username ?? "", password ?? "", role ?? "",
                        string.IsNullOrWhiteSpace(customerId) ? null : ParseGuid(customerId), cancellationToken);
                    Notice = $"Created {user.Role} login {user.Username}.";
                    break;
                case "approveCustomer":
                case "rejectCustomer":
                    var approval = await _bank.ResolveCustomerApprovalAsync(tokenValue, ParseGuid(approvalId), action == "approveCustomer", cancellationToken);
                    Notice = $"Customer change {approval.Id}: {approval.Status}.";
                    break;
                case "addBeneficiary":
                    await _bank.AddBeneficiaryAsync(tokenValue, accountNumber ?? "", nickname ?? "", cancellationToken);
                    Notice = "Beneficiary added.";
                    break;
                case "updateBeneficiary":
                    await _bank.UpdateBeneficiaryAsync(tokenValue, ParseGuid(beneficiaryId), nickname ?? "", cancellationToken);
                    Notice = "Beneficiary updated.";
                    break;
                case "deleteBeneficiary":
                    await _bank.DeleteBeneficiaryAsync(tokenValue, ParseGuid(beneficiaryId), cancellationToken);
                    Notice = "Beneficiary deleted.";
                    break;
                case "transfer":
                    Guid transferRequestId = ParseGuid(requestId);
                    HttpContext.Session.SetString(TransferRequestKey, transferRequestId.ToString("D"));
                    var transfer = await _bank.CreateTransferAsync(tokenValue, transferRequestId, sourceAccount ?? "",
                        destinationAccount ?? "", ParseAmount(amount), description ?? "", cancellationToken);
                    HttpContext.Session.Remove(TransferRequestKey);
                    Notice = $"Transfer {transfer.Id}: {transfer.Status}.";
                    break;
                case "approveTransfer":
                case "rejectTransfer":
                    var resolved = await _bank.ResolveTransferAsync(tokenValue, ParseGuid(transferId), action == "approveTransfer", cancellationToken);
                    Notice = $"Transfer {resolved.Id}: {resolved.Status}.";
                    break;
                case "openAccount":
                    var opened = await _bank.OpenAccountAsync(tokenValue, ParseGuid(customerId), cancellationToken);
                    Notice = $"Opened account {opened.AccountNumber}.";
                    break;
                case "credit":
                case "debit":
                    decimal value = ParseAmount(amount);
                    var balance = action == "credit"
                        ? await _bank.CreditAsync(tokenValue, accountNumber ?? "", value, description ?? "", cancellationToken)
                        : await _bank.DebitAsync(tokenValue, accountNumber ?? "", value, description ?? "", cancellationToken);
                    Notice = $"Transaction completed. New balance: {balance.Balance:0.00}.";
                    break;
                case "close":
                    await _bank.CloseAccountAsync(tokenValue, accountNumber ?? "", cancellationToken);
                    Notice = "Account closed.";
                    break;
                case "command":
                    var result = await _bank.CommandAsync(tokenValue, command ?? "", subcommand ?? "", json ?? "{}",
                        parameterName, parameterValue, cancellationToken);
                    HttpContext.Session.SetString(ResultKey, result.ToString());
                    Notice = "Command completed.";
                    break;
                case "network":
                    var network = await _bank.NetworkReadAsync(tokenValue, resource ?? "", cancellationToken);
                    HttpContext.Session.SetString(ResultKey, network.ToString());
                    Notice = "Networking request completed.";
                    break;
                case "health":
                    var health = await _bank.HealthAsync(cancellationToken);
                    HttpContext.Session.SetString(ResultKey, health.ToString());
                    Notice = "Health check completed.";
                    break;
                default:
                    throw new ArgumentException("Unknown action.");
            }
        }
        catch (BankApiException exception)
        {
            if (exception.StatusCode == 401) HttpContext.Session.Remove(TokenKey);
            Notice = "Request failed: " + exception.Message;
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidDataException or ArgumentException or JsonException or TaskCanceledException)
        {
            Notice = "Request failed: " + exception.Message;
        }
        return RedirectToPage();
    }

    private static Guid ParseGuid(string? input) =>
        Guid.TryParse(input, out var value) ? value : throw new ArgumentException("Enter a valid customer ID.");

    private static decimal ParseAmount(string? input) =>
        decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ArgumentException("Enter a valid amount using a decimal point.");
}
