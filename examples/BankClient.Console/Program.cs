namespace CoreX.BankClient.ConsoleApp;

using System.Globalization;
using System.Text;
using System.Text.Json;
using CoreX.BankClient;
using CoreX.Networking.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

internal static class Program
{
    private static readonly JsonSerializerOptions DisplayOptions = new() { WriteIndented = true };

    private static async Task<int> Main()
    {
        string address = Environment.GetEnvironmentVariable("BANK_SERVER_URL") ?? "http://127.0.0.1:5090";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var baseAddress) ||
            (baseAddress.Scheme != Uri.UriSchemeHttp && baseAddress.Scheme != Uri.UriSchemeHttps))
        {
            Console.Error.WriteLine("BANK_SERVER_URL must be an absolute HTTP or HTTPS URL.");
            return 2;
        }

        var services = new ServiceCollection();
        services.AddNetworkingHttpClient(options => { options.BaseAddress = baseAddress; options.AllowAutoRedirect = false; });
        services.AddTransient<BankApiClient>();
        using ServiceProvider provider = services.BuildServiceProvider();
        var bank = provider.GetRequiredService<BankApiClient>();

        try
        {
            Console.WriteLine("BankServer client (test data only)");
            string username = Read("Username: ");
            string password = ReadPassword();
            LoginResponse login = await bank.LoginDetailsAsync(username, password);
            string token = login.Token;
            bool manager = login.Roles.Contains("Manager");
            bool customer = login.Roles.Contains("Customer");
            Console.WriteLine($"Signed in as {login.User} ({string.Join(", ", login.Roles)}).");
            while (true)
            {
                Console.WriteLine("\n1 List customers  2 Get customer  4 Update customer  7 List accounts  10 Passbook  12 Health");
                if (!customer)
                {
                    Console.WriteLine("3 Create customer  5 Delete customer  6 Open account  8 Credit  9 Debit  11 Close account");
                    Console.WriteLine("14 Networking read  17 List customer approvals");
                }
                if (manager)
                    Console.WriteLine("13 Vectra/plugin command  15 List users  16 Create login  18 Decide customer approval  24 Decide transfer");
                if (customer)
                    Console.WriteLine("19 List beneficiaries  20 Add beneficiary  21 Update beneficiary  22 Delete beneficiary  23 Make transfer");
                Console.WriteLine("25 List transfers  0 Exit");
                Console.Write("Select: ");
                string? choice = Console.ReadLine();
                if (choice is null or "0") return 0;
                try
                {
                    switch (choice.Trim())
                    {
                        case "1": Print(await bank.ListCustomersAsync(token)); break;
                        case "2": Print(await bank.GetCustomerAsync(token, ReadGuid("Customer ID: "))); break;
                        case "3": Print(await bank.CreateCustomerAsync(token, Read("Full name: "), Read("Email: "))); break;
                        case "4":
                            Print(await bank.UpdateCustomerAsync(token, ReadGuid("Customer ID: "), Read("Full name: "), Read("Email: ")));
                            break;
                        case "5": Print(await bank.DeleteCustomerAsync(token, ReadGuid("Customer ID: "))); break;
                        case "6": Print(await bank.OpenAccountAsync(token, ReadGuid("Customer ID: "))); break;
                        case "7":
                            string filter = Read("Customer ID (blank for all): ");
                            Print(await bank.ListAccountsAsync(token, string.IsNullOrWhiteSpace(filter) ? null : ParseGuid(filter)));
                            break;
                        case "8":
                        case "9":
                            string account = Read("Account number: ");
                            decimal amount = ReadAmount();
                            string description = Read("Description: ");
                            Print(choice.Trim() == "8"
                                ? await bank.CreditAsync(token, account, amount, description)
                                : await bank.DebitAsync(token, account, amount, description));
                            break;
                        case "10": Print(await bank.PassbookAsync(token, Read("Account number: "))); break;
                        case "11":
                            await bank.CloseAccountAsync(token, Read("Account number: "));
                            Console.WriteLine("Account closed.");
                            break;
                        case "12": Print(await bank.HealthAsync()); break;
                        case "13":
                            string command = Read("Command (customers, accounts, ledger): ");
                            string subcommand = Read("Subcommand: ");
                            string json = Read("JSON payload (use {} if none): ");
                            string parameterName = Read("Query parameter name (id, customerId, account, or blank): ");
                            string? parameterValue = string.IsNullOrWhiteSpace(parameterName) ? null : Read("Parameter value: ");
                            Print(await bank.CommandAsync(token, command, subcommand, json, parameterName, parameterValue));
                            break;
                        case "14": Print(await bank.NetworkReadAsync(token, Read("Resource (health, customers, accounts): "))); break;
                        case "15": Print(await bank.ListUsersAsync(token)); break;
                        case "16":
                            string newUsername = Read("New username: ");
                            string newPassword = ReadPassword();
                            string role = Read("Role (Manager, Employee, Customer): ");
                            string customerId = Read("Customer ID (required for Customer only): ");
                            Print(await bank.CreateUserAsync(token, newUsername, newPassword, role,
                                string.IsNullOrWhiteSpace(customerId) ? null : ParseGuid(customerId)));
                            break;
                        case "17": Print(await bank.ListCustomerApprovalsAsync(token)); break;
                        case "18":
                            Print(await bank.ResolveCustomerApprovalAsync(token, ReadGuid("Approval ID: "), ReadDecision()));
                            break;
                        case "19": Print(await bank.ListBeneficiariesAsync(token)); break;
                        case "20": Print(await bank.AddBeneficiaryAsync(token, Read("Account number: "), Read("Nickname: "))); break;
                        case "21": Print(await bank.UpdateBeneficiaryAsync(token, ReadGuid("Beneficiary ID: "), Read("Nickname: "))); break;
                        case "22": await bank.DeleteBeneficiaryAsync(token, ReadGuid("Beneficiary ID: ")); Console.WriteLine("Beneficiary deleted."); break;
                        case "23":
                            Guid requestId = ReadGuid("Request ID (reuse the same ID to retry): ");
                            Print(await bank.CreateTransferAsync(token, requestId, Read("Source account: "), Read("Destination account: "),
                                ReadAmount(), Read("Description: ")));
                            break;
                        case "24": Print(await bank.ResolveTransferAsync(token, ReadGuid("Transfer ID: "), ReadDecision())); break;
                        case "25": Print(await bank.ListTransfersAsync(token)); break;
                        default: Console.WriteLine("Choose a listed option."); break;
                    }
                }
                catch (BankApiException exception) when (exception.StatusCode == 401)
                {
                    Console.Error.WriteLine("Your session is no longer valid. Sign in again.");
                    return 1;
                }
                catch (Exception exception) when (exception is BankApiException or ArgumentException or FormatException or JsonException or InvalidDataException)
                {
                    Console.Error.WriteLine("Request failed: " + exception.Message);
                }
            }
        }
        catch (BankApiException exception)
        {
            Console.Error.WriteLine("BankServer rejected the request: " + exception.Message);
            return 1;
        }
        catch (HttpRequestException exception)
        {
            Console.Error.WriteLine("Cannot reach BankServer: " + exception.Message);
            return 1;
        }
        catch (TaskCanceledException)
        {
            Console.Error.WriteLine("The BankServer request timed out.");
            return 1;
        }
        catch (InvalidDataException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 1;
        }
        catch (EndOfStreamException)
        {
            Console.Error.WriteLine("Input ended.");
            return 1;
        }
    }

    private static string Read(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    private static Guid ReadGuid(string prompt) => ParseGuid(Read(prompt));

    private static bool ReadDecision()
    {
        string decision = Read("Approve or reject (a/r): ").Trim().ToLowerInvariant();
        return decision switch { "a" => true, "r" => false, _ => throw new ArgumentException("Enter a or r.") };
    }

    private static Guid ParseGuid(string input) =>
        Guid.TryParse(input, out var result) ? result : throw new ArgumentException("Enter a valid customer ID.");

    private static decimal ReadAmount()
    {
        string input = Read("Amount (e.g. 1250.50): ");
        return decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ArgumentException("Enter a valid amount using a decimal point.");
    }

    private static string ReadPassword()
    {
        Console.Write("Password: ");
        if (Console.IsInputRedirected) return Console.ReadLine() ?? throw new EndOfStreamException();
        var password = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return password.ToString(); }
            if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
            else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
        }
    }

    private static void Print<T>(T value) => Console.WriteLine(JsonSerializer.Serialize(value, DisplayOptions));
}
