using FluentAssertions;
using Reembolsos.Domain.Entities;
using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Events;
using Reembolsos.Domain.Exceptions;
using Reembolsos.Domain.ValueObjects;
using Xunit;

namespace Reembolsos.Tests.Domain;

/// <summary>
/// Tests GWT para la máquina de estados de Póliza y el agregado Asegurado.
/// Todos los datos son sintéticos conforme a ADR-006.
/// </summary>
public class PolizaStateMachineTests
{
    // Datos sintéticos según ADR-006
    private const string DocumentoSintetico = "9999000001";
    private const string NumeroPolizaSintetico = "POL-TEST-001";

    private static Poliza CreatePolizaActiva(
        decimal deducibleAnual = 500_000m,
        decimal deducibleConsumido = 0m,
        decimal topeAnual = 50_000_000m,
        decimal reembolsadoAnual = 0m,
        int copagoPorcentaje = 20,
        DateOnly? fechaSuspension = null)
    {
        return new Poliza
        {
            NumeroPoliza = NumeroPolizaSintetico,
            Plan = Plan.PREMIUM,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            FechaSuspension = fechaSuspension,
            PeriodoCarenciaDias = 30,
            DeducibleAnual = deducibleAnual,
            DeducibleConsumido = deducibleConsumido,
            TopeAnual = topeAnual,
            ReembolsadoAnual = reembolsadoAnual,
            CopagoPorcentaje = copagoPorcentaje
        };
    }

    private static Asegurado CreateAseguradoConPoliza(Poliza poliza)
    {
        return Asegurado.Create(
            TipoDocumento.CC,
            DocumentoSintetico,
            "Test Usuario Uno",
            new DateOnly(1985, 3, 15),
            Genero.FEMENINO,
            "test1@sintetico.test",
            "3001110001",
            poliza);
    }

    // ─── Transiciones válidas ──────────────────────────────────────────────────

    [Fact]
    public void Deberia_Suspender_Poliza_Activa_Con_Motivo()
    {
        // GIVEN una póliza ACTIVA
        var poliza = CreatePolizaActiva();
        poliza.Estado.Should().Be(EstadoPoliza.ACTIVA);

        // WHEN se suspende con motivo
        var nueva = poliza.CambiarEstado(EstadoPoliza.SUSPENDIDA, "Solicitud del asegurado");

        // THEN la nueva instancia tiene estado SUSPENDIDA y el motivo registrado
        nueva.Estado.Should().Be(EstadoPoliza.SUSPENDIDA);
        nueva.MotivoEstado.Should().Be("Solicitud del asegurado");
        nueva.FechaSuspension.Should().NotBeNull();
    }

    [Fact]
    public void Deberia_Cancelar_Poliza_Activa_Con_Motivo()
    {
        // GIVEN una póliza ACTIVA
        var poliza = CreatePolizaActiva();

        // WHEN se cancela con motivo
        var nueva = poliza.CambiarEstado(EstadoPoliza.CANCELADA, "No renovación");

        // THEN
        nueva.Estado.Should().Be(EstadoPoliza.CANCELADA);
        nueva.MotivoEstado.Should().Be("No renovación");
    }

    [Fact]
    public void Deberia_Cancelar_Poliza_Suspendida()
    {
        // GIVEN una póliza SUSPENDIDA
        var poliza = CreatePolizaActiva()
            .CambiarEstado(EstadoPoliza.SUSPENDIDA, "Falta de pago");

        // WHEN se cancela
        var nueva = poliza.CambiarEstado(EstadoPoliza.CANCELADA, "Incumplimiento persistente");

        // THEN
        nueva.Estado.Should().Be(EstadoPoliza.CANCELADA);
    }

    [Fact]
    public void Deberia_Reactivar_Poliza_Sin_Reset_Si_Menos_90_Dias()
    {
        // GIVEN una póliza suspendida hace 30 días con contadores con valores
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var fechaSuspension = hoy.AddDays(-30);
        var polizaSuspendida = CreatePolizaActiva(deducibleConsumido: 100_000m, reembolsadoAnual: 500_000m)
            with { Estado = EstadoPoliza.SUSPENDIDA, FechaSuspension = fechaSuspension, MotivoEstado = "Prueba" };

        // WHEN se reactiva
        var reactivada = polizaSuspendida.Reactivar(hoy);

        // THEN el estado es ACTIVA y los contadores NO se resetearon
        reactivada.Estado.Should().Be(EstadoPoliza.ACTIVA);
        reactivada.DeducibleConsumido.Should().Be(100_000m);
        reactivada.ReembolsadoAnual.Should().Be(500_000m);
        reactivada.FechaSuspension.Should().BeNull();
    }

    [Fact]
    public void Deberia_Reactivar_Poliza_Con_Reset_Si_Mas_90_Dias()
    {
        // GIVEN una póliza suspendida hace 100 días con contadores en valores no nulos (RN-A09)
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var fechaSuspension = hoy.AddDays(-100);
        var polizaSuspendida = CreatePolizaActiva(deducibleConsumido: 300_000m, reembolsadoAnual: 2_000_000m)
            with { Estado = EstadoPoliza.SUSPENDIDA, FechaSuspension = fechaSuspension, MotivoEstado = "Prueba" };

        // WHEN se reactiva
        var reactivada = polizaSuspendida.Reactivar(hoy);

        // THEN los contadores se resetean a 0
        reactivada.Estado.Should().Be(EstadoPoliza.ACTIVA);
        reactivada.DeducibleConsumido.Should().Be(0m);
        reactivada.ReembolsadoAnual.Should().Be(0m);
    }

    // ─── Validaciones obligatorias ────────────────────────────────────────────

    [Fact]
    public void Deberia_Requerir_Motivo_Al_Suspender()
    {
        // GIVEN una póliza ACTIVA
        var poliza = CreatePolizaActiva();

        // WHEN se intenta suspender sin motivo
        Action act = () => poliza.CambiarEstado(EstadoPoliza.SUSPENDIDA, null);

        // THEN lanza DomainException (RN-A07)
        act.Should().Throw<DomainException>()
            .WithMessage("*motivo*obligatorio*");
    }

    [Fact]
    public void Deberia_Requerir_Motivo_Al_Cancelar()
    {
        // GIVEN una póliza ACTIVA
        var poliza = CreatePolizaActiva();

        // WHEN se intenta cancelar sin motivo
        Action act = () => poliza.CambiarEstado(EstadoPoliza.CANCELADA, "   ");

        // THEN lanza DomainException (RN-A07)
        act.Should().Throw<DomainException>()
            .WithMessage("*motivo*obligatorio*");
    }

    [Fact]
    public void Deberia_Fallar_Transicion_Invalida_De_Activa_A_PendienteActivacion()
    {
        // GIVEN una póliza ACTIVA
        var poliza = CreatePolizaActiva();

        // WHEN se intenta una transición inválida
        Action act = () => poliza.CambiarEstado(EstadoPoliza.PENDIENTE_ACTIVACION, null);

        // THEN lanza InvalidStateTransitionException
        act.Should().Throw<InvalidStateTransitionException>()
            .WithMessage("*ACTIVA*PENDIENTE_ACTIVACION*");
    }

    // ─── Reglas de negocio en Asegurado ───────────────────────────────────────

    [Fact]
    public void Deberia_Fallar_Cancelar_Con_Reembolsos_En_Tramite()
    {
        // GIVEN un asegurado con póliza ACTIVA y reembolsos en trámite (RN-A08)
        var asegurado = CreateAseguradoConPoliza(CreatePolizaActiva());

        // WHEN se intenta cancelar con reembolsos en trámite
        Action act = () => asegurado.CambiarEstadoPoliza(EstadoPoliza.CANCELADA, "Motivo", tieneReembolsosEnTramite: true);

        // THEN lanza DomainException
        act.Should().Throw<DomainException>()
            .WithMessage("*reembolsos en trámite*");
    }

    [Fact]
    public void Deberia_Emitir_Evento_PolizaSuspendida_Al_Suspender()
    {
        // GIVEN un asegurado con póliza ACTIVA
        var asegurado = CreateAseguradoConPoliza(CreatePolizaActiva());
        asegurado.ClearRaisedEvents();

        // WHEN se suspende la póliza
        asegurado.CambiarEstadoPoliza(EstadoPoliza.SUSPENDIDA, "Solicitud del asegurado", tieneReembolsosEnTramite: false);

        // THEN se emite evento PolizaSuspendida
        asegurado.RaisedEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PolizaSuspendida>()
            .Which.DocumentoAsegurado.Should().Be(DocumentoSintetico);
    }

    [Fact]
    public void Deberia_Emitir_Evento_PolizaReactivada_Con_ContadoresReseteados_True_Si_Mas_90_Dias()
    {
        // GIVEN un asegurado con póliza suspendida hace 100 días
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var polizaSuspendida = CreatePolizaActiva()
            with { Estado = EstadoPoliza.SUSPENDIDA, FechaSuspension = hoy.AddDays(-100), MotivoEstado = "Prueba" };
        var asegurado = CreateAseguradoConPoliza(polizaSuspendida);
        asegurado.ClearRaisedEvents();

        // WHEN se reactiva
        asegurado.Reactivar(hoy);

        // THEN el evento indica contadores reseteados
        asegurado.RaisedEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PolizaReactivada>()
            .Which.ContadoresReseteados.Should().BeTrue();
    }

    [Fact]
    public void Deberia_Emitir_Evento_PolizaReactivada_Con_ContadoresReseteados_False_Si_Menos_90_Dias()
    {
        // GIVEN un asegurado con póliza suspendida hace 30 días
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var polizaSuspendida = CreatePolizaActiva()
            with { Estado = EstadoPoliza.SUSPENDIDA, FechaSuspension = hoy.AddDays(-30), MotivoEstado = "Prueba" };
        var asegurado = CreateAseguradoConPoliza(polizaSuspendida);
        asegurado.ClearRaisedEvents();

        // WHEN se reactiva
        asegurado.Reactivar(hoy);

        // THEN el evento indica contadores NO reseteados
        asegurado.RaisedEvents.Should().ContainSingle()
            .Which.Should().BeOfType<PolizaReactivada>()
            .Which.ContadoresReseteados.Should().BeFalse();
    }
}
