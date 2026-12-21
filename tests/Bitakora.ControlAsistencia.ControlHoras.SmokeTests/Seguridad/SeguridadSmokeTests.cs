using System.Net;
using AwesomeAssertions;
using Bitakora.ControlAsistencia.ControlHoras.SmokeTests.Fixtures;

namespace Bitakora.ControlAsistencia.ControlHoras.SmokeTests.Seguridad;

public class SeguridadSmokeTests(ApiFixture api)
{
    // HttpClient crudo a proposito: el de ApiFixture siempre manda la key, y este negativo debe llegar sin ella.
    [Fact]
    [Trait("Category", "Smoke")]
    public async Task EndpointDeNegocio_Responde401_CuandoNoTraeLaHostKey()
    {
        var ct = TestContext.Current.CancellationToken;
        using var clienteSinKey = new HttpClient { BaseAddress = api.BaseUrl };

        // El host rechaza la request antes del handler: el colaborador y la fecha no necesitan existir.
        var response = await clienteSinKey.GetAsync("/api/control-horas/turnos-vigentes/COD-SMOKE/2026-04-09", ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("Category", "Smoke")]
    public async Task Health_Responde200_CuandoNoTraeLaHostKey()
    {
        var ct = TestContext.Current.CancellationToken;
        using var clienteSinKey = new HttpClient { BaseAddress = api.BaseUrl };

        var response = await clienteSinKey.GetAsync("/api/health", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
