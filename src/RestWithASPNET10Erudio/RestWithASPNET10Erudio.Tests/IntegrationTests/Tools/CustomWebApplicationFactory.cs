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
                    Environment.GetEnvironmentVariable("ConnectionStrings__SQLConnection");

                if (!string.IsNullOrWhiteSpace(pipelineConnectionString))
                {
                    config.AddInMemoryCollection(
                    [
                        new KeyValuePair<string, string?>(
                            "ConnectionStrings:SQLConnection",
                            pipelineConnectionString)
                    ]);
                }
            });

            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType ==
                         typeof(DbContextOptions<MSSQLContext>));

                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                var serviceProvider = services.BuildServiceProvider();

                using var scope = serviceProvider.CreateScope();

                var configuration =
                    scope.ServiceProvider.GetRequiredService<IConfiguration>();

                var connectionString =
                    configuration.GetConnectionString("SQLConnection");

                ArgumentException.ThrowIfNullOrWhiteSpace(
                    connectionString,
                    nameof(connectionString));

                services.AddDbContext<MSSQLContext>(options =>
                    options.UseSqlServer(connectionString));
            });
        }
    }
}