using System.Net;
using Microsoft.Extensions.Configuration;

namespace Bitakora.ControlAsistencia.Colaboradores.SmokeTests.Fixtures;

public class ApiFixture : IAsyncLifetime
{
    // Deben casar con los headers que lee TenantContextMiddleware. Los valores salen de IdentidadDePrueba.
    private const string HeaderTenantId = "X-Tenant-Id";
    private const string HeaderUserId = "X-User-Id";
    private const string HeaderOrganizationMembershipId = "X-Organization-Membership-Id";
    private const string HeaderFunctionKey = "x-functions-key";

    public HttpClient Client { get; private set; } = null!;

    public Uri BaseUrl { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.local.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var baseUrl = configuration["Api:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Api:BaseUrl no esta configurado. Usa appsettings.json, appsettings.local.json o la variable de entorno Api__BaseUrl.");

        var functionKey = configuration["Api:FunctionKey"]
            ?? throw new InvalidOperationException(
                "Api:FunctionKey no esta configurado. Usa appsettings.local.json o la variable de entorno Api__FunctionKey.");

        BaseUrl = new Uri(baseUrl);
        Client = new HttpClient { BaseAddress = BaseUrl };
        Client.DefaultRequestHeaders.Add(HeaderFunctionKey, functionKey);
        var identidad = IdentidadDePrueba.Desde(configuration);
        Client.DefaultRequestHeaders.Add(HeaderTenantId, identidad.TenantId);
        Client.DefaultRequestHeaders.Add(HeaderUserId, identidad.UserId);
        Client.DefaultRequestHeaders.Add(HeaderOrganizationMembershipId, identidad.OrganizationMembershipId);

        var response = await Client.GetAsync("/api/health");
        if (response.StatusCode != HttpStatusCode.OK)
            throw new InvalidOperationException(
                $"El entorno {baseUrl} no esta disponible. Health check retorno {response.StatusCode}.");
    }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        return ValueTask.CompletedTask;
    }
}
