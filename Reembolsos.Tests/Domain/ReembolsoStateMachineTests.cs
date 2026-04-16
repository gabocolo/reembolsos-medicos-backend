using FluentAssertions;
using Reembolsos.Domain.Entities;
using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Events;
using Reembolsos.Domain.Exceptions;
using Reembolsos.Domain.ValueObjects;
using Xunit;

namespace Reembolsos.Tests.Domain;

/// <summary>
/// Tests GWT para la máquina de estados del agregado Reembolso.
/// Todos los datos son sintéticos conforme a ADR-006.
/// </summary>
public class ReembolsoStateMachineTests
{
    // Datos sintéticos según ADR-006 (rango 9999000001-9999000099)
    private const string DocumentoSintetico = "9999000001";
    private const string NumeroFacturaSintetico = "FAC-TEST-001";
    private const string NitPrestadorSintetico = "900123456";
    private const string CodigoCIE10Sintetico = "Z00.0";
    private const string Responsable = "auditor.test";

    private static Reembolso CreateTestReembolso()
    {
        var factura = new Factura(NumeroFacturaSintetico);
        var prestador = Prestador.Create(NitPrestadorSintetico, "Clinica Test Sintetica");
        var diagnostico = new Diagnostico(CodigoCIE10Sintetico, "Examen general de salud");
        var fechaServicio = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));

        return Reembolso.Radicar(
            factura,
            DocumentoSintetico,
            prestador,
            TipoServicio.CONSULTA,
            diagnostico,
            fechaServicio,
            valorFactura: 2_000_000m);
    }

    // ─── Transiciones válidas ──────────────────────────────────────────────────

    [Fact]
    public void Deberia_Transicionar_De_Radicado_A_EnRevisionDocumental()
    {
        // GIVEN un reembolso en estado RADICADO
        var reembolso = CreateTestReembolso();
        reembolso.Estado.Should().Be(EstadoReembolso.RADICADO);

        // WHEN se cambia a EN_REVISION_DOCUMENTAL
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);

        // THEN el estado es EN_REVISION_DOCUMENTAL y el historial tiene 2 entradas
        reembolso.Estado.Should().Be(EstadoReembolso.EN_REVISION_DOCUMENTAL);
        reembolso.Historial.Should().HaveCount(2);
    }

    [Fact]
    public void Deberia_Transicionar_De_EnRevisionDocumental_A_EnAuditoriaMedica()
    {
        // GIVEN un reembolso en EN_REVISION_DOCUMENTAL
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);

        // WHEN se avanza a EN_AUDITORIA_MEDICA
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.EN_AUDITORIA_MEDICA);
    }

    [Fact]
    public void Deberia_Transicionar_De_EnRevisionDocumental_A_DevueltoPorDocumentos()
    {
        // GIVEN un reembolso en EN_REVISION_DOCUMENTAL
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);

        // WHEN se devuelve por documentos incompletos
        reembolso.CambiarEstado(EstadoReembolso.DEVUELTO_POR_DOCUMENTOS, Responsable, observacion: "Falta factura original");

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.DEVUELTO_POR_DOCUMENTOS);
    }

    [Fact]
    public void Deberia_Transicionar_De_DevueltoPorDocumentos_A_Radicado()
    {
        // GIVEN un reembolso en DEVUELTO_POR_DOCUMENTOS (corrige y re-radica)
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.DEVUELTO_POR_DOCUMENTOS, Responsable);

        // WHEN el asegurado corrige y re-radica
        reembolso.CambiarEstado(EstadoReembolso.RADICADO, "asegurado.test");

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.RADICADO);
    }

    [Fact]
    public void Deberia_Transicionar_De_EnAuditoriaMedica_A_EnValidacionCobertura()
    {
        // GIVEN un reembolso en EN_AUDITORIA_MEDICA
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);

        // WHEN pasa a validación de cobertura
        reembolso.CambiarEstado(EstadoReembolso.EN_VALIDACION_COBERTURA, Responsable);

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.EN_VALIDACION_COBERTURA);
    }

    [Fact]
    public void Deberia_Transicionar_De_EnAuditoriaMedica_A_RechazadoMedico_ConMotivo()
    {
        // GIVEN un reembolso en EN_AUDITORIA_MEDICA
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);

        // WHEN se rechaza con motivo
        reembolso.CambiarEstado(EstadoReembolso.RECHAZADO_MEDICO, Responsable, motivoRechazo: "Servicio no pertinente médicamente");

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.RECHAZADO_MEDICO);
        reembolso.MotivoRechazo.Should().Be("Servicio no pertinente médicamente");
    }

    [Fact]
    public void Deberia_Transicionar_De_EnValidacionCobertura_A_Aprobado()
    {
        // GIVEN un reembolso en EN_VALIDACION_COBERTURA con cálculo previo
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_VALIDACION_COBERTURA, Responsable);
        reembolso.AprobarConCalculo(deduciblePendiente: 320_000m, copagoPorcentaje: 20m, topeRestante: 50_000_000m);

        // WHEN se aprueba
        reembolso.CambiarEstado(EstadoReembolso.APROBADO, Responsable);

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.APROBADO);
    }

    [Fact]
    public void Deberia_Transicionar_De_EnValidacionCobertura_A_RechazadoCobertura_ConMotivo()
    {
        // GIVEN un reembolso en EN_VALIDACION_COBERTURA
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_VALIDACION_COBERTURA, Responsable);

        // WHEN se rechaza por cobertura
        reembolso.CambiarEstado(EstadoReembolso.RECHAZADO_COBERTURA, Responsable, motivoRechazo: "Servicio no cubierto por el plan");

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.RECHAZADO_COBERTURA);
        reembolso.MotivoRechazo.Should().Be("Servicio no cubierto por el plan");
    }

    [Fact]
    public void Deberia_Transicionar_De_Aprobado_A_Pagado()
    {
        // GIVEN un reembolso en estado APROBADO
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_VALIDACION_COBERTURA, Responsable);
        reembolso.AprobarConCalculo(0m, 20m, 50_000_000m);
        reembolso.CambiarEstado(EstadoReembolso.APROBADO, Responsable);

        // WHEN se marca como pagado
        reembolso.CambiarEstado(EstadoReembolso.PAGADO, "tesoreria.test");

        // THEN
        reembolso.Estado.Should().Be(EstadoReembolso.PAGADO);
    }

    // ─── Transiciones inválidas ────────────────────────────────────────────────

    [Fact]
    public void Deberia_Fallar_Transicion_Invalida_De_Radicado_A_Aprobado()
    {
        // GIVEN un reembolso en estado RADICADO
        var reembolso = CreateTestReembolso();

        // WHEN se intenta saltar directamente a APROBADO
        Action act = () => reembolso.CambiarEstado(EstadoReembolso.APROBADO, Responsable);

        // THEN lanza InvalidStateTransitionException
        act.Should().Throw<InvalidStateTransitionException>()
            .WithMessage("*RADICADO*APROBADO*");
    }

    [Fact]
    public void Deberia_Requerir_Motivo_Al_Rechazar()
    {
        // GIVEN un reembolso en EN_AUDITORIA_MEDICA
        var reembolso = CreateTestReembolso();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);

        // WHEN se intenta rechazar sin motivo
        Action act = () => reembolso.CambiarEstado(EstadoReembolso.RECHAZADO_MEDICO, Responsable, motivoRechazo: null);

        // THEN lanza DomainException
        act.Should().Throw<DomainException>()
            .WithMessage("*motivo*");
    }

    // ─── Historial de estados (RN-R13) ────────────────────────────────────────

    [Fact]
    public void Deberia_Registrar_HistorialEstado_En_Cada_Transicion()
    {
        // GIVEN un reembolso recién radicado (1 entrada en historial)
        var reembolso = CreateTestReembolso();
        reembolso.Historial.Should().HaveCount(1);
        reembolso.Historial[0].EstadoAnterior.Should().BeNull();
        reembolso.Historial[0].EstadoNuevo.Should().Be(EstadoReembolso.RADICADO);

        // WHEN se realizan dos transiciones
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);

        // THEN el historial tiene 3 entradas con los estados correctos
        reembolso.Historial.Should().HaveCount(3);
        reembolso.Historial[1].EstadoAnterior.Should().Be(EstadoReembolso.RADICADO);
        reembolso.Historial[1].EstadoNuevo.Should().Be(EstadoReembolso.EN_REVISION_DOCUMENTAL);
        reembolso.Historial[2].EstadoAnterior.Should().Be(EstadoReembolso.EN_REVISION_DOCUMENTAL);
        reembolso.Historial[2].EstadoNuevo.Should().Be(EstadoReembolso.EN_AUDITORIA_MEDICA);
    }

    // ─── Eventos de dominio ────────────────────────────────────────────────────

    [Fact]
    public void Deberia_Emitir_Evento_ReembolsoRechazado_Con_TipoRechazo()
    {
        // GIVEN un reembolso en EN_AUDITORIA_MEDICA
        var reembolso = CreateTestReembolso();
        reembolso.ClearRaisedEvents();
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, Responsable);
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, Responsable);
        reembolso.ClearRaisedEvents();

        // WHEN se rechaza médicamente
        reembolso.CambiarEstado(EstadoReembolso.RECHAZADO_MEDICO, Responsable, motivoRechazo: "No pertinente");

        // THEN se emite evento con tipo MEDICO
        reembolso.RaisedEvents.Should().ContainSingle()
            .Which.Should().BeOfType<ReembolsoRechazado>()
            .Which.TipoRechazo.Should().Be("MEDICO");
    }

    [Fact]
    public void Deberia_Emitir_Evento_ReembolsoRadicado_Al_Crear()
    {
        // WHEN se radica un reembolso
        var reembolso = CreateTestReembolso();

        // THEN se emite evento ReembolsoRadicado
        reembolso.RaisedEvents.Should().ContainSingle()
            .Which.Should().BeOfType<ReembolsoRadicado>()
            .Which.DocumentoAsegurado.Should().Be(DocumentoSintetico);
    }
}
