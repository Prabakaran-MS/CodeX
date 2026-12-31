namespace CoreX.DbNexusExample;

using System;
using System.Threading.Tasks;
using CoreX.DbNexus.Contracts;
using CoreX.DbNexus.DependencyInjection;
using CoreX.DbNexus.PostgreSql.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

internal static class Program
{
    private static async Task<int> Main()
    {
        string? connectionString = Environment.GetEnvironmentVariable("DBNEXUS_POSTGRES_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Set DBNEXUS_POSTGRES_CONNECTION_STRING to run the PostgreSQL example.");
            return 2;
        }

        var services = new ServiceCollection();
        services.AddDbNexusPostgreSql(options => options.AddConnection(
            new DatabaseConnectionSettings("primary", "postgresql", connectionString)));

        using ServiceProvider serviceProvider = services.BuildServiceProvider(validateScopes: true);
        IDatabaseHealthCheck healthCheck = serviceProvider.GetRequiredService<IDatabaseHealthCheck>();
        DatabaseHealthResult health = await healthCheck.CheckAsync("primary").ConfigureAwait(false);
        if (!health.IsHealthy)
        {
            Console.Error.WriteLine("The configured PostgreSQL database did not pass its health check.");
            return 1;
        }

        IDatabaseConnectionManager connectionManager =
            serviceProvider.GetRequiredService<IDatabaseConnectionManager>();
        IDatabaseCommandExecutor commandExecutor =
            serviceProvider.GetRequiredService<IDatabaseCommandExecutor>();

        await using var connection = await connectionManager.OpenConnectionAsync("primary").ConfigureAwait(false);
        var greeting = await commandExecutor.QueryAsync(
            connection,
            "SELECT @message::text",
            reader => reader.GetString(0),
            new[] { new DatabaseParameter("message", "Hello from DbNexus") }).ConfigureAwait(false);
        Console.WriteLine(greeting[0]);

        int transactionResult = await commandExecutor.ExecuteInTransactionAsync(
            connection,
            async (transactionConnection, transaction, cancellationToken) =>
            {
                var values = await commandExecutor.QueryAsync(
                    transactionConnection,
                    "SELECT 1",
                    reader => reader.GetInt32(0),
                    transaction: transaction,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
                return values.Count;
            }).ConfigureAwait(false);
        Console.WriteLine("Transaction completed; statement count: " + transactionResult);
        return 0;
    }
}
