using System.Reflection;
using AwesomeAssertions;
using Microsoft.Azure.Functions.Worker;
using ComposicionDelDominio = Bitakora.ControlAsistencia.Colaboradores.Infraestructura.ComposicionServicios;

namespace Bitakora.ControlAsistencia.Colaboradores.Tests.Infraestructura;

public class WolverineDurabilityPassFunctionTests
{
    private static List<MethodInfo> FuncionesDeDurabilityPass() =>
        typeof(ComposicionDelDominio).Assembly.GetTypes()
            .SelectMany(tipo => tipo.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(metodo => metodo.GetCustomAttribute<FunctionAttribute>()?.Name == "WolverineDurabilityPass")
            .ToList();

    [Fact]
    public void WolverineDurabilityPass_EstaDeclaradaUnaSolaVez_CuandoSeInspeccionaElEnsambladoDelDominio()
    {
        FuncionesDeDurabilityPass().Should().ContainSingle();
    }

    [Fact]
    public void WolverineDurabilityPass_SeDisparaCadaMinuto_CuandoSeInspeccionaSuTimerTrigger()
    {
        var triggers = FuncionesDeDurabilityPass()
            .SelectMany(metodo => metodo.GetParameters())
            .Select(parametro => parametro.GetCustomAttribute<TimerTriggerAttribute>())
            .OfType<TimerTriggerAttribute>();

        triggers.Should().ContainSingle()
            .Which.Schedule.Should().Be("0 * * * * *");
    }
}
