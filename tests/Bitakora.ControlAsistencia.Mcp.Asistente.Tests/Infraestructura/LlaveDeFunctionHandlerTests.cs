using AwesomeAssertions;
using Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;

namespace Bitakora.ControlAsistencia.Mcp.Asistente.Tests.Infraestructura;

public class LlaveDeFunctionHandlerTests
{
    [Fact]
    public async Task Send_AgregaElHeaderXFunctionsKey_ConLaLlaveRecibida()
    {
        HttpRequestMessage? capturado = null;
        using var cliente = new HttpClient(CrearHandler(r => capturado = r)) { BaseAddress = new Uri("https://dominio.falso.local") };

        await cliente.GetAsync("api/recurso", TestContext.Current.CancellationToken);

        capturado!.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-abc");
    }

    [Fact]
    public async Task Send_DejaUnSoloValor_CuandoElMismoRequestPasaDosVeces()
    {
        using var invocador = new HttpMessageInvoker(CrearHandler(_ => { }));
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://dominio.falso.local/api/recurso");

        await invocador.SendAsync(request, TestContext.Current.CancellationToken);
        await invocador.SendAsync(request, TestContext.Current.CancellationToken);

        request.Headers.GetValues("x-functions-key").Should().ContainSingle().Which.Should().Be("llave-abc");
    }

    private static LlaveDeFunctionHandler CrearHandler(Action<HttpRequestMessage> capturar) =>
        new("llave-abc") { InnerHandler = new HandlerCapturador(capturar) };
}
