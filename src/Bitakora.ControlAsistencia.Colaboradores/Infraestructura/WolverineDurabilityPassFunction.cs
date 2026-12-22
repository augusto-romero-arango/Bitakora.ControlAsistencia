using Microsoft.Azure.Functions.Worker;
using Wolverine;
using Wolverine.Runtime;

namespace Bitakora.ControlAsistencia.Colaboradores.Infraestructura;

public class WolverineDurabilityPassFunction(IWolverineRuntime runtime)
{
    // En modo ServerlessWithOutbox nada corre en segundo plano: sin esta funcion no se reenvia
    // lo que quedo en el outbox.
    [Function("WolverineDurabilityPass")]
    public Task Run([TimerTrigger("0 * * * * *")] TimerInfo timer, CancellationToken cancellationToken) =>
        runtime.RunDurabilityPassAsync(token: cancellationToken);
}
