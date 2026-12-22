using System.Net;
using AwesomeAssertions;
using Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;
using Bitakora.ControlAsistencia.Mcp.Asistente.Tests.Soporte;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bitakora.ControlAsistencia.Mcp.Asistente.Tests.Infraestructura;

public class ConfiguracionClientesHttpTests
{
    [Fact]
    public async Task ConfigurarServiciosMcp_EnviaLaLlaveDeProgramacion_EnCadaRequestDeProgramacionApi()
    {
        var request = await EnviarDesdeElHost<ProgramacionApi>((api, ct) => api.ObtenerTurno("turno-1", ct));

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-programacion");
    }

    [Fact]
    public async Task ConfigurarServiciosMcp_EnviaLaLlaveDeSedes_EnCadaRequestDeSedesApi()
    {
        var request = await EnviarDesdeElHost<SedesApi>((api, ct) => api.ListarFichas(ct));

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-sedes");
    }

    [Fact]
    public async Task ConfigurarServiciosMcp_EnviaLaLlaveDeColaboradores_EnCadaRequestDeColaboradoresApi()
    {
        var request = await EnviarDesdeElHost<ColaboradoresApi>((api, ct) => api.ObtenerFicha("1111", ct));

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-colaboradores");
    }

    [Fact]
    public async Task ConfigurarServiciosMcp_EnviaLaLlaveDeControlHoras_EnCadaRequestDeControlHorasApi()
    {
        var request = await EnviarDesdeElHost<ControlHorasApi>((api, ct) =>
            api.ConsultarTurnosVigentes(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 7), null, null, null, null, ct));

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-control-horas");
    }

    [Fact]
    public void ConfigurarServiciosMcp_Falla_CuandoFaltaLaLlaveDeProgramacion() =>
        AssertFalta("Programacion");

    [Fact]
    public void ConfigurarServiciosMcp_Falla_CuandoFaltaLaLlaveDeSedes() =>
        AssertFalta("Sedes");

    [Fact]
    public void ConfigurarServiciosMcp_Falla_CuandoFaltaLaLlaveDeColaboradores() =>
        AssertFalta("Colaboradores");

    [Fact]
    public void ConfigurarServiciosMcp_Falla_CuandoFaltaLaLlaveDeControlHoras() =>
        AssertFalta("ControlHoras");

    [Fact]
    public void ConfigurarServiciosMcp_Falla_CuandoLaReferenciaAKeyVaultDeLaLlaveNoSeResolvio()
    {
        var valores = ConfiguracionCompleta();
        valores["Api:Sedes:FunctionKey"] = "@Microsoft.KeyVault(SecretUri=https://kv-falso.vault.azure.net/secrets/mcp-asistente-key-sedes)";

        var componer = () => new ServiceCollection().ConfigurarServiciosMcp(Configuracion(valores));

        componer.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage("*Api__Sedes__FunctionKey*Key Vault sin resolver*");
    }

    // Solo se reemplaza el handler primario: los DelegatingHandler que registra el host (identidad
    // y llave) siguen en la cadena, que es justo lo que se verifica.
    private static async Task<HttpRequestMessage> EnviarDesdeElHost<TCliente>(Func<TCliente, CancellationToken, Task> enviar)
        where TCliente : class
    {
        var handler = new HandlerEnlatado(HttpStatusCode.OK, "{}");
        var services = new ServiceCollection().ConfigurarServiciosMcp(Configuracion(ConfiguracionCompleta()));
        services.AddHttpClient<TCliente>().ConfigurePrimaryHttpMessageHandler(() => handler);
        using var proveedor = services.BuildServiceProvider();
        using var alcance = proveedor.CreateScope();

        await enviar(alcance.ServiceProvider.GetRequiredService<TCliente>(), TestContext.Current.CancellationToken);
        return handler.UltimaRequest!;
    }

    private static void AssertFalta(string dominio)
    {
        var valores = ConfiguracionCompleta();
        valores.Remove($"Api:{dominio}:FunctionKey");

        var componer = () => new ServiceCollection().ConfigurarServiciosMcp(Configuracion(valores));

        componer.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage($"*Api__{dominio}__FunctionKey*");
    }

    private static IConfiguration Configuracion(Dictionary<string, string?> valores) =>
        new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

    private static Dictionary<string, string?> ConfiguracionCompleta() => new()
    {
        ["Api:Programacion:BaseUrl"] = "https://programacion.falso.local",
        ["Api:Sedes:BaseUrl"] = "https://sedes.falso.local",
        ["Api:Colaboradores:BaseUrl"] = "https://colaboradores.falso.local",
        ["Api:ControlHoras:BaseUrl"] = "https://controlhoras.falso.local",
        ["Api:Programacion:FunctionKey"] = "llave-programacion",
        ["Api:Sedes:FunctionKey"] = "llave-sedes",
        ["Api:Colaboradores:FunctionKey"] = "llave-colaboradores",
        ["Api:ControlHoras:FunctionKey"] = "llave-control-horas",
    };
}
