using AwesomeAssertions;
using Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;
using Bitakora.ControlAsistencia.Mcp.Asistente.Tests.Soporte;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace Bitakora.ControlAsistencia.Mcp.Asistente.Tests.Infraestructura;

public class LlaveDeFunctionHandlerTests
{
    private static HttpClient CrearCliente(string llave, Action<HttpRequestMessage> capturar) =>
        new(new LlaveDeFunctionHandler(llave) { InnerHandler = new HandlerCapturador(capturar) })
        {
            BaseAddress = new Uri("https://dominio.falso.local")
        };

    [Fact]
    public async Task Send_AgregaElHeaderXFunctionsKey_ConLaLlaveRecibida()
    {
        HttpRequestMessage? capturado = null;
        var cliente = CrearCliente("llave-abc", r => capturado = r);

        await cliente.GetAsync("api/recurso", TestContext.Current.CancellationToken);

        capturado!.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-abc");
    }

    [Fact]
    public async Task Send_DejaUnSoloValor_CuandoElMismoRequestPasaDosVeces()
    {
        var handler = new LlaveDeFunctionHandler("llave-abc") { InnerHandler = new HandlerCapturador(_ => { }) };
        using var invocador = new HttpMessageInvoker(handler);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://dominio.falso.local/api/recurso");

        await invocador.SendAsync(request, TestContext.Current.CancellationToken);
        await invocador.SendAsync(request, TestContext.Current.CancellationToken);

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-abc");
    }

    private static async Task<HandlerEnlatado> EnviarProgramacionDesdeElHost()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(ConfiguracionCompleta())
            .Build();
        var handler = new HandlerEnlatado(HttpStatusCode.Created, "{}");
        var services = new ServiceCollection().ConfigurarServiciosMcp(configuracion);
        services.AddHttpClient<ProgramacionApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        using var proveedor = services.BuildServiceProvider();
        using var alcance = proveedor.CreateScope();
        var solicitud = new SolicitudProgramacionTurno(
            Guid.Parse("8f14e45f-ceea-4b3c-8f0a-0000000000aa"),
            Guid.Parse("8f14e45f-ceea-4b3c-8f0a-000000000001"),
            new ColaboradorSolicitado("1111", "C-1", "Ana Perez"),
            [new DateOnly(2026, 9, 1)],
            null);

        await alcance.ServiceProvider.GetRequiredService<ProgramacionApi>()
            .SolicitarProgramacion(solicitud, TestContext.Current.CancellationToken);
        return handler;
    }

    [Fact]
    public async Task ConfigurarServiciosMcp_EnviaLaLlaveDeProgramacion_EnCadaRequestDeProgramacionApi()
    {
        var handler = await EnviarProgramacionDesdeElHost();

        handler.UltimaRequest!.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-programacion");
    }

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

    private static void ComponerSin(string dominio)
    {
        var valores = ConfiguracionCompleta();
        valores.Remove($"Api:{dominio}:FunctionKey");
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        new ServiceCollection().ConfigurarServiciosMcp(configuracion);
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

    private static void AssertFalta(string dominio)
    {
        var act = () => ComponerSin(dominio);

        act.Should().ThrowExactly<InvalidOperationException>()
            .WithMessage($"*Api__{dominio}__FunctionKey*");
    }
}
