using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;
using CoreX.BankServer;
using CoreX.BankServer.Endpoints;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.DependencyInjection;
using CoreX.DbNexus.PostgreSql.DependencyInjection;
using CoreX.Networking.Server;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("Config/appsettings.json", optional: false)
    .AddEnvironmentVariables();
IConfiguration configuration = builder.Configuration;

string? connectionString =
    configuration["DBNEXUS_POSTGRES_CONNECTION_STRING"]
    ?? configuration.GetConnectionString("BankDb");

if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains("Password=;", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Set DBNEXUS_POSTGRES_CONNECTION_STRING before starting the bank server.");
}

builder.Services.AddDbNexusPostgreSql(options => options.AddConnection(
    new DatabaseConnectionSettings("bank", "postgresql", connectionString)));

builder.Services.AddSingleton<BankRepository>();
builder.Services.AddSingleton<CustomerApprovalRepository>();
builder.Services.AddSingleton<TransferRepository>();
builder.Services.AddSingleton<BankVectraHandler>();
builder.Services.AddSingleton<BankTokenStore>();
builder.Services.AddSingleton(services => new BankPluginRegistry(services, configuration["BANK_SERVER_PLUGINS"]));

string adminUser = configuration["BankServer:AdminUser"] ?? "admin";
string adminPassword =
    configuration["BANK_SERVER_ADMIN_PASSWORD"]
    ?? configuration["BankServer:AdminPassword"]
    ?? "change-me";

builder.Services.AddSingleton<IPasswordHasher<BankUser>, PasswordHasher<BankUser>>();
builder.Services.AddSingleton<BankUserRepository>();
builder.Services.AddSingleton<IAuthenticationProvider, BankAuthenticationProvider>();
builder.Services.AddSingleton<IAuthenticationService, BankAuthenticationService>();

var policyProvider = new BankAuthorizationPolicyProvider();
policyProvider.RegisterPolicy(new AuthorizationPolicy("BankAuthenticated", Array.Empty<IAuthorizationRequirement>()));
policyProvider.RegisterPolicy(new AuthorizationPolicy(
    "BankRead",
    new[] { new BankPermissionRequirement("bank.read") }));
policyProvider.RegisterPolicy(new AuthorizationPolicy(
    "BankWrite",
    new[] { new BankPermissionRequirement("bank.write") }));
policyProvider.RegisterPolicy(new AuthorizationPolicy(
    "BankManage",
    new[] { new BankPermissionRequirement("bank.manage") }));
builder.Services.AddSingleton<IAuthorizationPolicyProvider>(policyProvider);
builder.Services.AddSingleton<IAuthorizationRequirementHandler, BankPermissionHandler>();
builder.Services.AddSingleton<IAuthorizationService, BankAuthorizationService>();

builder.Services.AddNetworkingServer<BankNetworkHandler>(
    options => options.GrpcMethods.Add("/bank.Bank/Execute"));

var app = builder.Build();

_ = app.Services.GetRequiredService<BankPluginRegistry>();
await app.Services.GetRequiredService<BankRepository>().InitializeAsync();
await app.Services.GetRequiredService<BankUserRepository>().InitializeAsync(adminUser, adminPassword, CancellationToken.None);
await app.Services.GetRequiredService<CustomerApprovalRepository>().InitializeAsync(CancellationToken.None);
await app.Services.GetRequiredService<TransferRepository>().InitializeAsync(CancellationToken.None);

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "CoreX.BankServer" }));

app.MapAuthenticationEndpoints();
app.MapUsersEndpoints();
app.MapCustomersEndpoints();
app.MapCustomerApprovalsEndpoints();
app.MapBeneficiariesEndpoints();
app.MapTransfersEndpoints();
app.MapAccountsEndpoints();
app.MapCommandsEndpoints();

app.MapNetworkingHttp("/network/bank/{**path}");
app.MapNetworkingGrpc();

string url = configuration["BankServer:Url"] ?? "http://127.0.0.1:5090";
app.Urls.Add(url);

Console.WriteLine("CoreX fully integrated BankServer");
Console.WriteLine("REST: " + url);
Console.WriteLine("Networking: " + url + "/network/bank");
await app.RunAsync();
