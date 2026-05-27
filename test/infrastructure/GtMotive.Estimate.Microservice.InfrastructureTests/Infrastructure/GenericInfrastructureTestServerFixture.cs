using System;
using System.Reflection;
using Acheve.AspNetCore.TestHost.Security;
using Acheve.TestHost;
using GtMotive.Estimate.Microservice.Api;
using GtMotive.Estimate.Microservice.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: CLSCompliant(false)]

namespace GtMotive.Estimate.Microservice.InfrastructureTests.Infrastructure
{
    public sealed class GenericInfrastructureTestServerFixture : IDisposable
    {
        private readonly IHost _host;

        public GenericInfrastructureTestServerFixture()
        {
            _host = new HostBuilder()
                .ConfigureWebHost(webHostBuilder =>
                {
                    webHostBuilder.UseTestServer();
                    webHostBuilder.UseEnvironment("IntegrationTest");
                    webHostBuilder.UseDefaultServiceProvider(options => { options.ValidateScopes = true; });

                    webHostBuilder.ConfigureServices(services =>
                    {
                        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GenericInfrastructureTestServerFixture).GetTypeInfo().Assembly));

                        services.AddAuthentication(TestServerDefaults.AuthenticationScheme)
                            .AddTestServer();

                        services.AddControllers(ApiConfiguration.ConfigureControllers)
                            .AddJsonOptions(options =>
                            {
                                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                            })
                            .WithApiControllers();

                        services.AddBaseInfrastructure(true);
                    });

                    webHostBuilder.Configure(app =>
                    {
                        app.UseRouting();
                        app.UseAuthentication();
                        app.UseAuthorization();
                        app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapControllers();
                        });
                    });
                })
                .Start();

            Server = _host.GetTestServer();
        }

        public TestServer Server { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            _host?.Dispose();
        }
    }
}
