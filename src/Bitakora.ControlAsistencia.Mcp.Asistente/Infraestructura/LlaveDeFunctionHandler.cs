namespace Bitakora.ControlAsistencia.Mcp.Asistente.Infraestructura;

/// <summary>
/// Envia la host key del Function App de dominio al que apunta su cliente tipado (MEF-ADR-0032
/// seccion 2). Un handler por dominio, construido con la key de ese dominio: el propagador de
/// identidad es compartido y no sabe a que dominio va cada request.
/// </summary>
public sealed class LlaveDeFunctionHandler(string llave) : DelegatingHandler
{
    internal const string HeaderLlave = "x-functions-key";
    private readonly string _llave = llave;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Remove antes de agregar: un reintento reusa el HttpRequestMessage.
        request.Headers.Remove(HeaderLlave);
        request.Headers.TryAddWithoutValidation(HeaderLlave, _llave);

        return base.SendAsync(request, cancellationToken);
    }
}
