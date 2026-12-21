using System.Net;
using Microsoft.Extensions.Configuration;

namespace Bitakora.ControlAsistencia.Programacion.SmokeTests.Fixtures;

public class ApiFixture : IAsyncLifetime
{
    // Deben casar con los headers que lee TenantContextMiddleware. Los valores salen de IdentidadDePrueba.
    private const string HeaderTenantId = "X-Tenant-Id";
    private const string HeaderUserId = "X-User-Id";
    private const string HeaderOrganizationMembershipId = "X-Organization-Membership-Id";
    private const string HeaderFunctionKey = "x-functions-key";

    public HttpClient Client { get; private set; } = null!;

    public Uri BaseUrl { get; private set; } = null!;

    // Oraculo con que se compara la identidad que estampan el event store y el bus.
    public string OrganizationMembershipId { get; private set; } = null!;

    private Uri _baseUrl = null!;
    private string _functionKey = null!;
    private IdentidadDePrueba _identidad = null!;

    public HttpClient CrearClienteParaTenant(string tenantId)
    {
        var cliente = new HttpClient { BaseAddress = _baseUrl };
        cliente.DefaultRequestHeaders.Add(HeaderFunctionKey, _functionKey);
        cliente.DefaultRequestHeaders.Add(HeaderTenantId, tenantId);
        cliente.DefaultRequestHeaders.Add(HeaderUserId, _identidad.UserId);
        cliente.DefaultRequestHeaders.Add(HeaderOrganizationMembershipId, _identidad.OrganizationMembershipId);
        return cliente;
    }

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

        _functionKey = configuration["Api:FunctionKey"]
            ?? throw new InvalidOperationException(
                "Api:FunctionKey no esta configurado. Usa appsettings.local.json o la variable de entorno Api__FunctionKey.");

        _baseUrl = new Uri(baseUrl);
        BaseUrl = _baseUrl;
        _identidad = IdentidadDePrueba.Desde(configuration);
        Client = CrearClienteParaTenant(_identidad.TenantId);
        OrganizationMembershipId = _identidad.OrganizationMembershipId;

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
