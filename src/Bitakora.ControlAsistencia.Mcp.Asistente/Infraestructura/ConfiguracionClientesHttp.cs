using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;

/// <summary>
/// Seam de composicion de los HttpClients tipados del servidor (MEF-ADR-0029, MEF-ADR-0047
/// decision 3). La base URL y la host key de cada dominio se leen aqui, durante la composicion
/// del host, y no dentro de los delegates de AddHttpClient/AddHttpMessageHandler: esos delegates
/// no corren hasta que alguien resuelve el cliente tipado, asi que un app setting
/// Api__{Dominio}__BaseUrl o Api__{Dominio}__FunctionKey ausente fallaria recien en la primera
/// tool call. Leerlos afuera mueve el fallo al ARRANQUE, que es lo que este seam promete.
/// </summary>
public static class ConfiguracionClientesHttp
{
    public static IServiceCollection ConfigurarClientesHttp(this IServiceCollection services, IConfiguration configuration)
    {
        AgregarCliente<ProgramacionApi>(services, configuration, "Programacion");
        AgregarCliente<SedesApi>(services, configuration, "Sedes");
        AgregarCliente<ColaboradoresApi>(services, configuration, "Colaboradores");
        AgregarCliente<ControlHorasApi>(services, configuration, "ControlHoras");

        return services;
    }

    private static void AgregarCliente<TCliente>(IServiceCollection services, IConfiguration configuration, string dominio)
        where TCliente : class
    {
        var baseUrl = new Uri(LeerSetting(configuration, dominio, "BaseUrl"));
        var llave = LeerSetting(configuration, dominio, "FunctionKey");

        services.AddHttpClient<TCliente>(c => c.BaseAddress = baseUrl)
            .AddHttpMessageHandler<PropagadorIdentidadTenantHandler>()
            .AddHttpMessageHandler(() => new LlaveDeFunctionHandler(llave));
    }

    private static string LeerSetting(IConfiguration configuration, string dominio, string setting)
    {
        var nombre = $"Api__{dominio}__{setting}";
        var valor = configuration[$"Api:{dominio}:{setting}"];
        if (string.IsNullOrWhiteSpace(valor))
            throw new InvalidOperationException($"Falta el app setting {nombre}");

        // App Service entrega el texto literal de una referencia que no pudo resolver (secreto sin
        // sembrar o sin rol Key Vault Secrets User): sin esta guarda el host arrancaria y mandaria la
        // referencia como x-functions-key, y mientras los dominios sigan anonimos nadie lo notaria.
        if (valor.StartsWith("@Microsoft.KeyVault(", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"El app setting {nombre} trae una referencia a Key Vault sin resolver");

        return valor;
    }
}
