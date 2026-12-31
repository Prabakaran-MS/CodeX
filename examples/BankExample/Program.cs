namespace CoreX.BankExample;

using System;
using System.Globalization;
using System.Threading.Tasks;
using CoreX.BankExample.Data;
using CoreX.BankExample.Models;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.DependencyInjection;
using CoreX.DbNexus.PostgreSql.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

internal static class Program
{
    private static async Task<int> Main()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("Config/appsettings.json", optional: false)
            .AddEnvironmentVariables()
            .Build();

        string? connectionString =
            configuration["DBNEXUS_POSTGRES_CONNECTION_STRING"]
            ?? configuration.GetConnectionString("BankDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Set DBNEXUS_POSTGRES_CONNECTION_STRING before running the bank demo.");
            return 2;
        }

        var services = new ServiceCollection();
        services.AddDbNexusPostgreSql(options => options.AddConnection(
            new DatabaseConnectionSettings("bank", "postgresql", connectionString)));
        services.AddSingleton<BankDatabaseInitializer>();
        services.AddSingleton<BankService>();

        using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);
        var initializer = provider.GetRequiredService<BankDatabaseInitializer>();
        var bank = provider.GetRequiredService<BankService>();

        try
        {
            await initializer.InitializeAsync().ConfigureAwait(false);
        }
        catch
        {
            Console.Error.WriteLine("Unable to initialize the bank demo database. Database details were not printed.");
            return 1;
        }

        Console.WriteLine("CoreX.DbNexus Indian Bank Demo (test data only; not a real banking system)");
        Console.WriteLine("Amounts are INR. Account balances change only through credit/debit ledger entries.");

        bool running = true;
        while (running)
        {
            PrintMenu();
            Console.Write("Select: ");
            string choice = Console.ReadLine()?.Trim() ?? string.Empty;

            try
            {
                switch (choice)
                {
                    case "1": await CreateCustomerAsync(bank).ConfigureAwait(false); break;
                    case "2": await ListCustomersAsync(bank).ConfigureAwait(false); break;
                    case "3": await UpdateCustomerAsync(bank).ConfigureAwait(false); break;
                    case "4": await DeleteCustomerAsync(bank).ConfigureAwait(false); break;
                    case "5": await OpenAccountAsync(bank).ConfigureAwait(false); break;
                    case "6": await ListAccountsAsync(bank).ConfigureAwait(false); break;
                    case "7": await CreditAsync(bank).ConfigureAwait(false); break;
                    case "8": await DebitAsync(bank).ConfigureAwait(false); break;
                    case "9": await CloseAccountAsync(bank).ConfigureAwait(false); break;
                    case "10": await PrintPassbookAsync(bank).ConfigureAwait(false); break;
                    case "0": running = false; break;
                    default: Console.WriteLine("Choose one of the listed menu numbers."); break;
                }
            }
            catch (ArgumentException exception)
            {
                Console.WriteLine("Invalid input: " + exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                Console.WriteLine("Operation not completed: " + exception.Message);
            }
            catch
            {
                Console.WriteLine("Database operation failed. Sensitive connection details were not shown.");
            }

            Console.WriteLine();
        }

        Console.WriteLine("Bank demo closed.");
        return 0;
    }

    private static void PrintMenu()
    {
        Console.WriteLine("1. Create customer");
        Console.WriteLine("2. List customers");
        Console.WriteLine("3. Update customer");
        Console.WriteLine("4. Delete customer (only without accounts)");
        Console.WriteLine("5. Open account");
        Console.WriteLine("6. List accounts");
        Console.WriteLine("7. Credit / deposit");
        Console.WriteLine("8. Debit / withdrawal");
        Console.WriteLine("9. Close account");
        Console.WriteLine("10. View passbook");
        Console.WriteLine("0. Exit");
    }

    private static async Task CreateCustomerAsync(BankService bank)
    {
        Console.Write("Full name: ");
        string fullName = Console.ReadLine() ?? string.Empty;
        Console.Write("Email: ");
        string email = Console.ReadLine() ?? string.Empty;
        BankCustomer customer = await bank.CreateCustomerAsync(fullName, email).ConfigureAwait(false);
        Console.WriteLine($"Created customer {customer.FullName}, ID {customer.Id}.");
    }

    private static async Task ListCustomersAsync(BankService bank)
    {
        var customers = await bank.ListCustomersAsync().ConfigureAwait(false);
        if (customers.Count == 0)
        {
            Console.WriteLine("No customers found.");
            return;
        }

        foreach (BankCustomer customer in customers)
        {
            Console.WriteLine($"{customer.Id} | {customer.FullName} | {customer.Email} | {customer.CreatedAt:yyyy-MM-dd}");
        }
    }

    private static async Task UpdateCustomerAsync(BankService bank)
    {
        Guid id = ReadGuid("Customer ID: ");
        Console.Write("New full name: ");
        string fullName = Console.ReadLine() ?? string.Empty;
        Console.Write("New email: ");
        string email = Console.ReadLine() ?? string.Empty;
        BankCustomer customer = await bank.UpdateCustomerAsync(id, fullName, email).ConfigureAwait(false);
        Console.WriteLine("Updated customer " + customer.FullName + ".");
    }

    private static async Task DeleteCustomerAsync(BankService bank)
    {
        Guid id = ReadGuid("Customer ID: ");
        await bank.DeleteCustomerAsync(id).ConfigureAwait(false);
        Console.WriteLine("Customer deleted.");
    }

    private static async Task OpenAccountAsync(BankService bank)
    {
        Guid customerId = ReadGuid("Customer ID: ");
        BankAccount account = await bank.OpenAccountAsync(customerId).ConfigureAwait(false);
        Console.WriteLine($"Opened demo account {account.AccountNumber} with balance {FormatInr(account.Balance)}.");
    }

    private static async Task ListAccountsAsync(BankService bank)
    {
        Console.Write("Filter by customer ID, or press Enter for all accounts: ");
        string input = Console.ReadLine() ?? string.Empty;
        Guid? customerId = string.IsNullOrWhiteSpace(input) ? null : Guid.Parse(input);
        var accounts = await bank.ListAccountsAsync(customerId).ConfigureAwait(false);
        if (accounts.Count == 0)
        {
            Console.WriteLine("No accounts found.");
            return;
        }

        foreach (BankAccount account in accounts)
        {
            Console.WriteLine($"{account.AccountNumber} | Customer {account.CustomerId} | " +
                $"{FormatInr(account.Balance)} | {account.Status} | opened {account.OpenedAt:yyyy-MM-dd}");
        }
    }

    private static async Task CreditAsync(BankService bank)
    {
        string accountNumber = ReadAccountNumber();
        decimal amount = ReadAmount();
        Console.Write("Description: ");
        string description = Console.ReadLine() ?? string.Empty;
        decimal balance = await bank.CreditAsync(accountNumber, amount, description).ConfigureAwait(false);
        Console.WriteLine("Credit posted. New balance: " + FormatInr(balance));
    }

    private static async Task DebitAsync(BankService bank)
    {
        string accountNumber = ReadAccountNumber();
        decimal amount = ReadAmount();
        Console.Write("Description: ");
        string description = Console.ReadLine() ?? string.Empty;
        decimal balance = await bank.DebitAsync(accountNumber, amount, description).ConfigureAwait(false);
        Console.WriteLine("Debit posted. New balance: " + FormatInr(balance));
    }

    private static async Task CloseAccountAsync(BankService bank)
    {
        string accountNumber = ReadAccountNumber();
        await bank.CloseAccountAsync(accountNumber).ConfigureAwait(false);
        Console.WriteLine("Account closed. Its ledger and passbook history were retained.");
    }

    private static async Task PrintPassbookAsync(BankService bank)
    {
        string accountNumber = ReadAccountNumber();
        var entries = await bank.GetPassbookAsync(accountNumber).ConfigureAwait(false);
        Console.WriteLine("PASSBOOK | Account " + accountNumber);
        Console.WriteLine("Date/time                 Type      Amount          Balance         Description");
        foreach (PassbookEntry entry in entries)
        {
            Console.WriteLine($"{entry.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}  " +
                $"{entry.TransactionType,-9} {FormatInr(entry.Amount),-15} " +
                $"{FormatInr(entry.BalanceAfter),-15} {entry.Description}");
        }

        if (entries.Count == 0)
        {
            Console.WriteLine("No passbook entries found.");
        }
    }

    private static Guid ReadGuid(string prompt)
    {
        Console.Write(prompt);
        if (!Guid.TryParse(Console.ReadLine(), out Guid value))
        {
            throw new ArgumentException("Enter a valid GUID.");
        }
        return value;
    }

    private static string ReadAccountNumber()
    {
        Console.Write("Account number: ");
        return Console.ReadLine() ?? string.Empty;
    }

    private static decimal ReadAmount()
    {
        Console.Write("Amount (INR): ");
        string input = Console.ReadLine() ?? string.Empty;
        if (!decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount))
        {
            throw new ArgumentException("Enter an amount using digits and a decimal point, for example 1250.50.");
        }
        return amount;
    }

    private static string FormatInr(decimal amount) =>
        amount.ToString("C2", CultureInfo.GetCultureInfo("en-IN"));
}
