namespace Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;

public sealed class LlaveDeFunctionHandler(string llave) : DelegatingHandler
{
    internal const string HeaderLlave = "x-functions-key";
    private readonly string _llave = llave;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
