// Guarda de regresion (MEF-ADR-0032 seccion 2): toda Function HTTP de negocio exige la host key.
// Enumera los triggers desde el ensamblado, asi una Function nueva que nazca anonima rompe el build.

using System.Reflection;
using AwesomeAssertions;
using Microsoft.Azure.Functions.Worker;
using ComposicionDelDominio = Bitakora.ControlAsistencia.Colaboradores.Infraestructura.ComposicionServicios;

namespace Bitakora.ControlAsistencia.Colaboradores.Tests.Infraestructura;

public class NivelDeAutorizacionHttpTests
{
    private static readonly string[] RutasDeSondas = ["health", "version", "ready"];

    private static List<(string Funcion, HttpTriggerAttribute Trigger)> TriggersHttp() =>
        typeof(ComposicionDelDominio).Assembly.GetTypes()
            .SelectMany(tipo => tipo.GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(metodo => metodo.GetParameters()
                .Select(parametro => parametro.GetCustomAttribute<HttpTriggerAttribute>())
                .Where(trigger => trigger is not null)
                .Select(trigger => ($"{metodo.DeclaringType!.FullName}.{metodo.Name}", trigger!)))
            .ToList();

    private static bool EsSonda(HttpTriggerAttribute trigger) =>
        trigger.Route is not null && RutasDeSondas.Contains(trigger.Route);

    [Fact]
    public void FunctionsHttpDeNegocio_ExigenLaHostKey_CuandoNoSonSondas()
    {
        var triggers = TriggersHttp();

        var negocio = triggers.Where(t => !EsSonda(t.Trigger)).ToList();
        negocio.Should().NotBeEmpty();
        var anonimas = negocio
            .Where(t => t.Trigger.AuthLevel != AuthorizationLevel.Function)
            .Select(t => $"{t.Funcion} ({t.Trigger.AuthLevel})")
            .ToList();

        anonimas.Should().BeEmpty();
    }

    [Fact]
    public void SondasHttp_SiguenAnonimas_CuandoSonHealthVersionOReady()
    {
        var sondas = TriggersHttp().Where(t => EsSonda(t.Trigger)).ToList();

        sondas.Select(t => t.Trigger.Route).Should().BeEquivalentTo(RutasDeSondas);
        sondas.Should().OnlyContain(t => t.Trigger.AuthLevel == AuthorizationLevel.Anonymous);
    }
}
