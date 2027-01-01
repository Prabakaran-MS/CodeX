namespace CoreX.BankServer.Tests;

using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using CoreX.BankClient;
using CoreX.Networking.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

public sealed class BankDatabaseFactAttribute : FactAttribute
{
    public BankDatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BANK_SERVER_TEST_CONNECTION_STRING")))
            Skip = "Set BANK_SERVER_TEST_CONNECTION_STRING to a disposable PostgreSQL test database.";
    }
}

public sealed class BankServerIntegrationTests
{
    [Fact]
    public async Task DuplicateDeclarativePluginPathsPreventStartup()
    {
        string root = FindRoot();
        var target = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        string framework = target.Name;
        string configuration = target.Parent!.Name;
        string serverDll = Path.Combine(root, "examples", "BankServer", "bin", configuration, framework, "CoreX.BankServer.dll");
        string pluginDll = Path.Combine(root, "examples", "BankServer.SamplePlugin", "bin", configuration, framework, "CoreX.BankServer.SamplePlugin.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(serverDll);
        start.Environment["DBNEXUS_POSTGRES_CONNECTION_STRING"] = "Host=127.0.0.1;Database=unused;Username=unused;Password=unused";
        start.Environment["BANK_SERVER_PLUGINS"] = pluginDll + Path.PathSeparator + pluginDll;
        using Process process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start BankServer.");
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains("Multiple runners declare the command path", await stderr);
        await stdout;
    }

    [BankDatabaseFact]
    public async Task PersistentLoginsAndDynamicallyLoadedPluginEnforcePermissions()
    {
        string connectionString = Environment.GetEnvironmentVariable("BANK_SERVER_TEST_CONNECTION_STRING")!;
        string schema = "banktest_" + Guid.NewGuid().ToString("N");
        await using var adminConnection = new NpgsqlConnection(connectionString);
        await adminConnection.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE SCHEMA \"{schema}\"", adminConnection))
            await create.ExecuteNonQueryAsync();

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString) { SearchPath = schema, Pooling = false };
            string password = Guid.NewGuid().ToString("N");
            string root = FindRoot();
            var target = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            string framework = target.Name;
            string configuration = target.Parent!.Name;
            string serverDll = Path.Combine(root, "examples", "BankServer", "bin", configuration, framework, "CoreX.BankServer.dll");
            string pluginDll = Path.Combine(root, "examples", "BankServer.SamplePlugin", "bin", configuration, framework, "CoreX.BankServer.SamplePlugin.dll");

            for (int run = 0; run < 2; run++)
            {
                int port = FreePort();
                var start = new ProcessStartInfo("dotnet")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                start.ArgumentList.Add(serverDll);
                start.Environment["DBNEXUS_POSTGRES_CONNECTION_STRING"] = builder.ConnectionString;
                start.Environment["BANK_SERVER_ADMIN_PASSWORD"] = password;
                start.Environment["BANK_SERVER_PLUGINS"] = pluginDll;
                start.Environment["BankServer__AdminUser"] = "admin";
                start.Environment["BankServer__Url"] = $"http://127.0.0.1:{port}";
                using Process process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start BankServer.");
                process.OutputDataReceived += (_, _) => { };
                process.ErrorDataReceived += (_, _) => { };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                try
                {
                    using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
                    await WaitForServerAsync(client, process);
                    string managerToken = await LoginAsync(client, "admin", password);
                    client.DefaultRequestHeaders.Add("X-Bank-Token", managerToken);
                    if (run == 0)
                    {
                        using HttpResponseMessage customer = await client.PostAsJsonAsync("/api/v1/customers",
                            new { fullName = "Test Customer", email = "test@example.invalid" });
                        customer.EnsureSuccessStatusCode();
                        using JsonDocument customerJson = JsonDocument.Parse(await customer.Content.ReadAsStringAsync());
                        Guid customerId = customerJson.RootElement.GetProperty("id").GetGuid();
                        using HttpResponseMessage employeeCreated = await client.PostAsJsonAsync("/api/v1/users",
                            new { username = "employee", password, role = "Employee", customerId = (Guid?)null });
                        Assert.Equal(HttpStatusCode.Created, employeeCreated.StatusCode);
                        using HttpResponseMessage customerCreated = await client.PostAsJsonAsync("/api/v1/users",
                            new { username = "customer", password, role = "Customer", customerId });
                        Assert.Equal(HttpStatusCode.Created, customerCreated.StatusCode);
                        var services = new ServiceCollection();
                        services.AddNetworkingHttpClient(options => options.BaseAddress = client.BaseAddress!);
                        services.AddTransient<BankApiClient>();
                        using (ServiceProvider provider = services.BuildServiceProvider())
                        {
                            var bank = provider.GetRequiredService<BankApiClient>();
                            LoginResponse employeeLogin = await bank.LoginDetailsAsync("employee", password);
                            Assert.Contains("Employee", employeeLogin.Roles);
                            CustomerChange submitted = await bank.CreateCustomerAsync(employeeLogin.Token, "Pending Client", "pending-client@example.invalid");
                            Assert.Null(submitted.Customer);
                            Assert.Equal("PENDING", submitted.Approval!.Status);
                            CustomerChange deleted = await bank.DeleteCustomerAsync(employeeLogin.Token, customerId);
                            Assert.Equal("DELETE", deleted.Approval!.Operation);
                            Assert.Equal("PENDING", deleted.Approval.Status);
                            CustomerChange immediate = await bank.UpdateCustomerAsync(managerToken, customerId, "Test Customer", "test@example.invalid");
                            Assert.Equal(customerId, immediate.Customer!.Id);
                            Assert.Null(immediate.Approval);
                        }
                        await VerifyTransfersAsync(client, managerToken, customerId, password);
                        await VerifyWebClientAsync(root, configuration, framework, port, password);
                    }

                    using HttpResponseMessage managerPlugin = await client.PostAsJsonAsync("/api/v1/commands/bank-info?subcommand=show", new { });
                    Assert.Equal(HttpStatusCode.OK, managerPlugin.StatusCode);
                    using HttpResponseMessage describe = await client.PostAsJsonAsync(
                        "/api/v1/commands/BANK-INFO?subcommand=DESCRIBE&topic=accounts&limit=2&tag=one&tag=two", new { });
                    Assert.Equal(HttpStatusCode.OK, describe.StatusCode);
                    using (var result = JsonDocument.Parse(await describe.Content.ReadAsStringAsync()))
                    {
                        JsonElement data = result.RootElement.GetProperty("data");
                        Assert.Equal("bank-info describe", data.GetProperty("command").GetString());
                        Assert.Equal("accounts", data.GetProperty("topic").GetString());
                        Assert.Equal(2, data.GetProperty("limit").GetInt32());
                        Assert.Equal(new[] { "one", "two" }, data.GetProperty("tags").EnumerateArray().Select(value => value.GetString()));
                        Assert.Equal("admin", data.GetProperty("user").GetString());
                    }
                    foreach (string query in new[]
                    {
                        "subcommand=describe", "subcommand=describe&topic=", "subcommand=describe&topic=x&limit=bad",
                        "subcommand=describe&topic=x&topic=y", "subcommand=describe&topic=x&unknown=1",
                        "subcommand=describe&topic=x&bank.principal=fake"
                    })
                    {
                        using HttpResponseMessage invalid = await client.PostAsJsonAsync("/api/v1/commands/bank-info?" + query, new { });
                        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
                    }
                    using (HttpResponseMessage unknown = await client.PostAsJsonAsync("/api/v1/commands/bank-info?subcommand=unknown", new { }))
                        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
                    string employeeToken = await LoginAsync(client, "employee", password);
                    client.DefaultRequestHeaders.Remove("X-Bank-Token");
                    client.DefaultRequestHeaders.Add("X-Bank-Token", employeeToken);
                    using HttpResponseMessage employeePlugin = await client.PostAsJsonAsync("/api/v1/commands/bank-info?subcommand=show", new { });
                    Assert.Equal(HttpStatusCode.OK, employeePlugin.StatusCode);
                    using HttpResponseMessage users = await client.GetAsync("/api/v1/users");
                    Assert.Equal(HttpStatusCode.Forbidden, users.StatusCode);
                    if (run == 0)
                    {
                        using HttpResponseMessage employeeChange = await client.PostAsJsonAsync("/api/v1/customers",
                            new { fullName = "Unapproved", email = "unapproved@example.invalid" });
                        Assert.Equal(HttpStatusCode.Accepted, employeeChange.StatusCode);
                        using JsonDocument pending = JsonDocument.Parse(await employeeChange.Content.ReadAsStringAsync());
                        Guid approvalId = pending.RootElement.GetProperty("id").GetGuid();
                        using var before = JsonDocument.Parse(await client.GetStringAsync("/api/v1/customers"));
                        Assert.DoesNotContain(before.RootElement.EnumerateArray(), item =>
                            item.GetProperty("email").GetString() == "unapproved@example.invalid");
                        client.DefaultRequestHeaders.Remove("X-Bank-Token");
                        client.DefaultRequestHeaders.Add("X-Bank-Token", managerToken);
                        using HttpResponseMessage approved = await client.PostAsync($"/api/v1/customer-approvals/{approvalId}/approve", null);
                        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
                        using HttpResponseMessage duplicate = await client.PostAsync($"/api/v1/customer-approvals/{approvalId}/approve", null);
                        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
                        using var after = JsonDocument.Parse(await client.GetStringAsync("/api/v1/customers"));
                        Assert.Contains(after.RootElement.EnumerateArray(), item =>
                            item.GetProperty("email").GetString() == "unapproved@example.invalid");
                    }

                    static async Task VerifyTransfersAsync(HttpClient client, string managerToken, Guid customerId, string password)
                    {
                        Guid otherCustomer = await CreateCustomerAsync(client, "Recipient", "recipient@example.invalid");
                        string source = await OpenAccountAsync(client, customerId);
                        string destination = await OpenAccountAsync(client, otherCustomer);
                        string secondDestination = await OpenAccountAsync(client, otherCustomer);
                        string rejectedDestination = await OpenAccountAsync(client, otherCustomer);
                        using (HttpResponseMessage credit = await client.PostAsJsonAsync($"/api/v1/accounts/{source}/credit",
                            new { amount = 40000m, description = "Test funds" }))
                            Assert.Equal(HttpStatusCode.OK, credit.StatusCode);

                        string customerToken = await LoginAsync(client, "customer", password);
                        SetToken(client, customerToken);
                        using (HttpResponseMessage beneficiary = await client.PostAsJsonAsync("/api/v1/beneficiaries",
                            new { accountNumber = destination, nickname = "Recipient" }))
                            Assert.Equal(HttpStatusCode.Created, beneficiary.StatusCode);
                        using var beneficiaryList = JsonDocument.Parse(await client.GetStringAsync("/api/v1/beneficiaries"));
                        Assert.Single(beneficiaryList.RootElement.EnumerateArray());

                        Guid firstId = Guid.NewGuid();
                        var first = new { requestId = firstId, sourceAccount = source, destinationAccount = destination,
                            amount = 5000.01m, description = "First transfer" };
                        using (HttpResponseMessage pending = await client.PostAsJsonAsync("/api/v1/transfers", first))
                            Assert.Equal(HttpStatusCode.Accepted, pending.StatusCode);
                        using (HttpResponseMessage blocked = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = Guid.NewGuid(), sourceAccount = source, destinationAccount = destination, amount = 1m, description = "Blocked" }))
                            Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
                        using (HttpResponseMessage denied = await client.PostAsync($"/api/v1/transfers/{firstId}/approve", null))
                            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

                        SetToken(client, managerToken);
                        using (HttpResponseMessage approved = await client.PostAsync($"/api/v1/transfers/{firstId}/approve", null))
                            Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
                        using (HttpResponseMessage duplicateApproval = await client.PostAsync($"/api/v1/transfers/{firstId}/approve", null))
                            Assert.Equal(HttpStatusCode.Conflict, duplicateApproval.StatusCode);
                        SetToken(client, customerToken);
                        using (HttpResponseMessage retried = await client.PostAsJsonAsync("/api/v1/transfers", first))
                            Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
                        using (HttpResponseMessage reused = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = firstId, sourceAccount = source, destinationAccount = destination, amount = 1m, description = "Different" }))
                            Assert.Equal(HttpStatusCode.Conflict, reused.StatusCode);
                        using (HttpResponseMessage subsequent = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = Guid.NewGuid(), sourceAccount = source, destinationAccount = destination, amount = 6000m, description = "Subsequent" }))
                            Assert.Equal(HttpStatusCode.Created, subsequent.StatusCode);
                        using (HttpResponseMessage threshold = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = Guid.NewGuid(), sourceAccount = source, destinationAccount = secondDestination, amount = 5000m, description = "Threshold" }))
                            Assert.Equal(HttpStatusCode.Created, threshold.StatusCode);
                        using (HttpResponseMessage foreignSource = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = Guid.NewGuid(), sourceAccount = destination, destinationAccount = source, amount = 1m, description = "Forbidden" }))
                            Assert.Equal(HttpStatusCode.Conflict, foreignSource.StatusCode);

                        Guid rejectedId = Guid.NewGuid();
                        using (HttpResponseMessage pending = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = rejectedId, sourceAccount = source, destinationAccount = rejectedDestination, amount = 5001m, description = "Reject" }))
                            Assert.Equal(HttpStatusCode.Accepted, pending.StatusCode);
                        SetToken(client, managerToken);
                        using (HttpResponseMessage rejected = await client.PostAsync($"/api/v1/transfers/{rejectedId}/reject", null))
                            Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
                        SetToken(client, customerToken);
                        using (HttpResponseMessage retryRejected = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = rejectedId, sourceAccount = source, destinationAccount = rejectedDestination, amount = 5001m, description = "Reject" }))
                        {
                            Assert.Equal(HttpStatusCode.OK, retryRejected.StatusCode);
                            using var body = JsonDocument.Parse(await retryRejected.Content.ReadAsStringAsync());
                            Assert.Equal("REJECTED", body.RootElement.GetProperty("status").GetString());
                        }
                        using (HttpResponseMessage resubmitted = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = Guid.NewGuid(), sourceAccount = source, destinationAccount = rejectedDestination, amount = 5001m, description = "Retry" }))
                            Assert.Equal(HttpStatusCode.Accepted, resubmitted.StatusCode);

                        SetToken(client, managerToken);
                        string raceSource = await OpenAccountAsync(client, customerId);
                        string raceDestination = await OpenAccountAsync(client, otherCustomer);
                        using (HttpResponseMessage credit = await client.PostAsJsonAsync($"/api/v1/accounts/{raceSource}/credit",
                            new { amount = 6000m, description = "Race funds" }))
                            Assert.Equal(HttpStatusCode.OK, credit.StatusCode);
                        SetToken(client, customerToken);
                        Guid raceId1 = Guid.NewGuid();
                        Guid raceId2 = Guid.NewGuid();
                        HttpResponseMessage[] race = await Task.WhenAll(
                            client.PostAsJsonAsync("/api/v1/transfers",
                                new { requestId = raceId1, sourceAccount = raceSource, destinationAccount = raceDestination, amount = 5001m, description = "Race" }),
                            client.PostAsJsonAsync("/api/v1/transfers",
                                new { requestId = raceId2, sourceAccount = raceSource, destinationAccount = raceDestination, amount = 5001m, description = "Race" }));
                        Assert.Single(race, response => response.StatusCode == HttpStatusCode.Accepted);
                        Assert.Single(race, response => response.StatusCode == HttpStatusCode.Conflict);
                        Guid pendingRace = race[0].StatusCode == HttpStatusCode.Accepted ? raceId1 : raceId2;
                        foreach (HttpResponseMessage response in race) response.Dispose();
                        SetToken(client, managerToken);
                        using (HttpResponseMessage debit = await client.PostAsJsonAsync($"/api/v1/accounts/{raceSource}/debit",
                            new { amount = 2000m, description = "Reduce funds" }))
                            Assert.Equal(HttpStatusCode.OK, debit.StatusCode);
                        using (HttpResponseMessage insufficient = await client.PostAsync($"/api/v1/transfers/{pendingRace}/approve", null))
                            Assert.Equal(HttpStatusCode.Conflict, insufficient.StatusCode);
                        using (HttpResponseMessage rejectedRace = await client.PostAsync($"/api/v1/transfers/{pendingRace}/reject", null))
                            Assert.Equal(HttpStatusCode.OK, rejectedRace.StatusCode);
                        using var destinationEntries = JsonDocument.Parse(await client.GetStringAsync($"/api/v1/accounts/{raceDestination}/passbook"));
                        Assert.Single(destinationEntries.RootElement.EnumerateArray());
                        using (HttpResponseMessage credit = await client.PostAsJsonAsync($"/api/v1/accounts/{raceSource}/credit",
                            new { amount = 2000m, description = "Restore funds" }))
                            Assert.Equal(HttpStatusCode.OK, credit.StatusCode);
                        SetToken(client, customerToken);
                        Guid decisionRaceId = Guid.NewGuid();
                        using (HttpResponseMessage pending = await client.PostAsJsonAsync("/api/v1/transfers",
                            new { requestId = decisionRaceId, sourceAccount = raceSource, destinationAccount = raceDestination, amount = 5001m, description = "Decision race" }))
                            Assert.Equal(HttpStatusCode.Accepted, pending.StatusCode);
                        SetToken(client, managerToken);
                        HttpResponseMessage[] decisions = await Task.WhenAll(
                            client.PostAsync($"/api/v1/transfers/{decisionRaceId}/approve", null),
                            client.PostAsync($"/api/v1/transfers/{decisionRaceId}/reject", null));
                        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.OK);
                        Assert.Single(decisions, response => response.StatusCode == HttpStatusCode.Conflict);
                        bool completed = decisions[0].StatusCode == HttpStatusCode.OK;
                        foreach (HttpResponseMessage response in decisions) response.Dispose();
                        using var destinationAfter = JsonDocument.Parse(await client.GetStringAsync($"/api/v1/accounts/{raceDestination}/passbook"));
                        Assert.Equal(completed ? 2 : 1, destinationAfter.RootElement.GetArrayLength());
                        SetToken(client, customerToken);
                        using var raceEntries = JsonDocument.Parse(await client.GetStringAsync($"/api/v1/accounts/{raceSource}/passbook"));
                        Assert.Equal(completed ? 5 : 4, raceEntries.RootElement.GetArrayLength());
                        using var accounts = JsonDocument.Parse(await client.GetStringAsync("/api/v1/accounts"));
                        JsonElement own = Assert.Single(accounts.RootElement.EnumerateArray(),
                            account => account.GetProperty("accountNumber").GetString() == source);
                        Assert.Equal(23999.99m, own.GetProperty("balance").GetDecimal());
                        using var entries = JsonDocument.Parse(await client.GetStringAsync($"/api/v1/accounts/{source}/passbook"));
                        Assert.Equal(5, entries.RootElement.GetArrayLength());
                        SetToken(client, managerToken);
                        using (HttpResponseMessage recipient = await client.PostAsJsonAsync("/api/v1/users",
                            new { username = "recipient", password, role = "Customer", customerId = otherCustomer }))
                            Assert.Equal(HttpStatusCode.Created, recipient.StatusCode);
                        SetToken(client, await LoginAsync(client, "recipient", password));
                        using (HttpResponseMessage foreignTransfer = await client.GetAsync($"/api/v1/transfers/{firstId}"))
                            Assert.Equal(HttpStatusCode.Forbidden, foreignTransfer.StatusCode);
                        using (HttpResponseMessage foreignPassbook = await client.GetAsync($"/api/v1/accounts/{source}/passbook"))
                            Assert.Equal(HttpStatusCode.Forbidden, foreignPassbook.StatusCode);
                        using var otherTransfers = JsonDocument.Parse(await client.GetStringAsync("/api/v1/transfers"));
                        Assert.Empty(otherTransfers.RootElement.EnumerateArray());
                        using var otherBeneficiaries = JsonDocument.Parse(await client.GetStringAsync("/api/v1/beneficiaries"));
                        Assert.Empty(otherBeneficiaries.RootElement.EnumerateArray());
                        SetToken(client, managerToken);
                    }

                    static async Task<Guid> CreateCustomerAsync(HttpClient client, string name, string email)
                    {
                        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/customers", new { fullName = name, email });
                        response.EnsureSuccessStatusCode();
                        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                        return body.RootElement.GetProperty("id").GetGuid();
                    }

                    static async Task<string> OpenAccountAsync(HttpClient client, Guid customerId)
                    {
                        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/accounts", new { customerId });
                        response.EnsureSuccessStatusCode();
                        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                        return body.RootElement.GetProperty("accountNumber").GetString()!;
                    }

                    static void SetToken(HttpClient client, string token)
                    {
                        client.DefaultRequestHeaders.Remove("X-Bank-Token");
                        client.DefaultRequestHeaders.Add("X-Bank-Token", token);
                    }

                    string customerToken = await LoginAsync(client, "customer", password);
                    client.DefaultRequestHeaders.Remove("X-Bank-Token");
                    client.DefaultRequestHeaders.Add("X-Bank-Token", customerToken);
                    using HttpResponseMessage customerPlugin = await client.PostAsJsonAsync("/api/v1/commands/bank-info?subcommand=show", new { });
                    Assert.Equal(HttpStatusCode.Forbidden, customerPlugin.StatusCode);
                    using HttpResponseMessage customerDescribe = await client.PostAsJsonAsync("/api/v1/commands/bank-info?subcommand=describe&topic=accounts", new { });
                    Assert.Equal(HttpStatusCode.Forbidden, customerDescribe.StatusCode);
                    using HttpResponseMessage network = await client.GetAsync("/network/bank/customers");
                    Assert.Equal(HttpStatusCode.Forbidden, network.StatusCode);
                    using var visibleCustomers = JsonDocument.Parse(await client.GetStringAsync("/api/v1/customers"));
                    Assert.Single(visibleCustomers.RootElement.EnumerateArray());
                    using HttpResponseMessage otherCustomer = await client.GetAsync($"/api/v1/customers/{Guid.NewGuid():D}");
                    Assert.Equal(HttpStatusCode.Forbidden, otherCustomer.StatusCode);
                }
                finally
                {
                    if (!process.HasExited) process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }
            }
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP SCHEMA \"{schema}\" CASCADE", adminConnection);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static async Task VerifyWebClientAsync(string root, string configuration, string framework, int serverPort, string password)
    {
        int port = FreePort();
        string webDll = Path.Combine(root, "examples", "BankClient.Web", "bin", configuration, framework, "CoreX.BankClient.Web.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        start.ArgumentList.Add(webDll);
        start.Environment["BANK_SERVER_URL"] = $"http://127.0.0.1:{serverPort}";
        start.Environment["BANK_CLIENT_WEB_URL"] = $"http://127.0.0.1:{port}";
        using Process process = Process.Start(start) ?? throw new InvalidOperationException("Failed to start BankClient.Web.");
        process.OutputDataReceived += (_, _) => { };
        process.ErrorDataReceived += (_, _) => { };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        try
        {
            foreach (string role in new[] { "admin", "employee", "customer" })
            {
                using var handler = new HttpClientHandler { UseCookies = true };
                using var browser = new HttpClient(handler) { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
                await WaitForServerAsync(browser, process, "/");
                string page = await browser.GetStringAsync("/");
                using HttpResponseMessage login = await browser.PostAsync("/", Form(page,
                    ("action", "login"), ("username", role), ("password", password)));
                login.EnsureSuccessStatusCode();
                page = await login.Content.ReadAsStringAsync();
                if (role == "admin")
                {
                    Assert.Contains("Role: Manager", page);
                    Assert.Contains("<h2>Logins</h2>", page);
                }
                else if (role == "employee")
                {
                    Assert.Contains("Role: Employee", page);
                    Assert.DoesNotContain("<h2>Logins</h2>", page);
                    using HttpResponseMessage change = await browser.PostAsync("/", Form(page,
                        ("action", "createCustomer"), ("fullName", "Web Pending"), ("email", "web-pending@example.invalid")));
                    change.EnsureSuccessStatusCode();
                    Assert.Contains("Change submitted for approval", await change.Content.ReadAsStringAsync());
                }
                else
                {
                    Assert.Contains("Role: Customer", page);
                    Assert.Contains("<h2>Beneficiaries</h2>", page);
                    Assert.DoesNotContain("<h3>Create</h3>", page);
                }
            }
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
    }

    private static FormUrlEncodedContent Form(string page, params (string Key, string Value)[] fields)
    {
        Match token = Regex.Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
        Assert.True(token.Success, "Anti-forgery token was not found.");
        return new FormUrlEncodedContent(fields.Append(("__RequestVerificationToken", WebUtility.HtmlDecode(token.Groups[1].Value)))
            .Select(field => new KeyValuePair<string, string>(field.Item1, field.Item2)));
    }

    private static async Task<string> LoginAsync(HttpClient client, string username, string password)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        using JsonDocument result = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return result.RootElement.GetProperty("token").GetString()!;
    }

    private static async Task WaitForServerAsync(HttpClient client, Process process, string path = "/health")
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            if (process.HasExited) throw new InvalidOperationException($"BankServer exited with code {process.ExitCode}.");
            try
            {
                using HttpResponseMessage response = await client.GetAsync(path);
                if (response.IsSuccessStatusCode) return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(100);
        }
        throw new TimeoutException("BankServer did not start.");
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string FindRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CodeX.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
