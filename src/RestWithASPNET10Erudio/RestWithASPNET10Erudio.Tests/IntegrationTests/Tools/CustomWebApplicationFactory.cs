using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestWithASPNET10Erudio.Model.Context;
using System.Reflection;

namespace RestWithASPNET10Erudio.Tests.IntegrationTests.Tools
{
    public class CustomWebApplicationFactory<TProgram>
        : WebApplicationFactory<TProgram>
        where TProgram : class
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                var testConfigPath = Path.Combine(
                    Path.GetDirectoryName(
                        Assembly.GetExecutingAssembly().Location)!,
                    "appsettings.Test.json");

                config.Sources.Clear();

                config.AddJsonFile(
                    testConfigPath,
                    optional: false,
                    reloadOnChange: false);

                var pipelineConnectionString =
                    Environment.GetEnvironmentVariable(
                        "MSSQLServerSQLConnection__MSSQLServerSQLConnectionString");

                if (!string.IsNullOrWhiteSpace(pipelineConnectionString))
                {
                    config.AddInMemoryCollection(
                    [
                        new KeyValuePair<string, string?>(
                            "MSSQLServerSQLConnection:MSSQLServerSQLConnectionString",
                            pipelineConnectionString)
                    ]);
                }
            });

            builder.ConfigureServices((context, services) =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType ==
                         typeof(DbContextOptions<MSSQLContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                var connectionString =
                    context.Configuration[
                        "MSSQLServerSQLConnection:MSSQLServerSQLConnectionString"];

                ArgumentException.ThrowIfNullOrWhiteSpace(
                    connectionString,
                    nameof(connectionString));

                services.AddDbContext<MSSQLContext>(options =>
                    options.UseSqlServer(connectionString));
            });
        }
    }
}