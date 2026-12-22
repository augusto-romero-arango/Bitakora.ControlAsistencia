using System.Net;
using AwesomeAssertions;
using Bitakora.ControlAsistencia.Colaboradores.SmokeTests.Fixtures;

namespace Bitakora.ControlAsistencia.Colaboradores.SmokeTests.Seguridad;

public class SeguridadSmokeTests(ApiFixture api)
{
    // HttpClient crudo a proposito: el de ApiFixture siempre manda la key, y este negativo debe llegar sin ella.
    [Fact]
    [Trait("Category", "Smoke")]
    public async Task EndpointDeNegocio_Responde401_CuandoNoTraeLaHostKey()
    {
        var ct = TestContext.Current.CancellationToken;
        using var clienteSinKey = new HttpClient { BaseAddress = api.BaseUrl };

        var response = await clienteSinKey.GetAsync("/api/colaboradores/etiquetas/categorias", ct);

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
