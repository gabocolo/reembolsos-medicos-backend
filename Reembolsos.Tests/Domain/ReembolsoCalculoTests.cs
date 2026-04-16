using FluentAssertions;
using Reembolsos.Domain.Entities;
using Reembolsos.Domain.Enums;
using Reembolsos.Domain.ValueObjects;
using Xunit;

namespace Reembolsos.Tests.Domain;

/// <summary>
/// Tests GWT para el cálculo de reembolso (RN-R11).
/// Verifica deducible, copago, tope anual y casos límite.
/// Todos los datos son sintéticos conforme a ADR-006.
/// </summary>
public class ReembolsoCalculoTests
{
    private const string DocumentoSintetico = "9999000001";
    private const string NitPrestadorSintetico = "900123456";

    private static Reembolso CreateReembolsoEnValidacionCobertura(decimal valorFactura)
    {
        var factura = new Factura($"FAC-TEST-{Guid.NewGuid():N}");
        var prestador = Prestador.Create(NitPrestadorSintetico, "Clinica Test Sintetica");
        var diagnostico = new Diagnostico("Z00.0", "Examen general de salud");
        var fechaServicio = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));

        var reembolso = Reembolso.Radicar(
            factura,
            DocumentoSintetico,
            prestador,
            TipoServicio.CONSULTA,
            diagnostico,
            fechaServicio,
            valorFactura);

        // Avanzar hasta EN_VALIDACION_COBERTURA
        reembolso.CambiarEstado(EstadoReembolso.EN_REVISION_DOCUMENTAL, "revisor.test");
        reembolso.CambiarEstado(EstadoReembolso.EN_AUDITORIA_MEDICA, "auditor.test");
        reembolso.CambiarEstado(EstadoReembolso.EN_VALIDACION_COBERTURA, "cobertura.test");

        return reembolso;
    }

    [Fact]
    public void Deberia_Calcular_Valor_Aprobado_Con_Deducible_Y_Copago()
    {
        // GIVEN un reembolso en EN_VALIDACION_COBERTURA por $2.000.000
        // AND deduciblePendiente=$320.000, copago=20%
        var reembolso = CreateReembolsoEnValidacionCobertura(valorFactura: 2_000_000m);

        // WHEN se aprueba con cálculo
        // valorDespuesDeducible = 2.000.000 - 320.000 = 1.680.000
        // valorAprobado = 1.680.000 * (1 - 0.20) = 1.344.000
        reembolso.AprobarConCalculo(
            deduciblePendiente: 320_000m,
            copagoPorcentaje: 20m,
            topeRestante: 50_000_000m);

        reembolso.CambiarEstado(EstadoReembolso.APROBADO, "aprobador.test");

        // THEN el valor aprobado es $1.344.000 y el estado es APROBADO
        reembolso.ValorAprobado.Should().Be(1_344_000m);
        reembolso.Estado.Should().Be(EstadoReembolso.APROBADO);
    }

    [Fact]
    public void Deberia_Limitar_Por_Tope_Anual()
    {
        // GIVEN un reembolso por $5.000.000
        // AND topeRestante = $2.000.000 (ya se reembolsaron $18.000.000 de $20.000.000)
        var reembolso = CreateReembolsoEnValidacionCobertura(valorFactura: 5_000_000m);

        // WHEN se aprueba (deducible ya consumido, sin copago para simplificar)
        // valorAprobado sin cap = 5.000.000 (deducible=0, copago=0%)
        // pero el tope restante es solo 2.000.000
        reembolso.AprobarConCalculo(
            deduciblePendiente: 0m,
            copagoPorcentaje: 0m,
            topeRestante: 2_000_000m);

        reembolso.CambiarEstado(EstadoReembolso.APROBADO, "aprobador.test");

        // THEN el valor aprobado se limita a $2.000.000
        reembolso.ValorAprobado.Should().Be(2_000_000m);
    }

    [Fact]
    public void Deberia_Aplicar_Solo_Copago_Si_Deducible_Ya_Consumido()
    {
        // GIVEN un reembolso por $1.000.000
        // AND deduciblePendiente=0 (ya totalmente consumido), copago=30%
        var reembolso = CreateReembolsoEnValidacionCobertura(valorFactura: 1_000_000m);

        // WHEN se aprueba
        // valorDespuesDeducible = 1.000.000 - 0 = 1.000.000
        // valorAprobado = 1.000.000 * (1 - 0.30) = 700.000
        reembolso.AprobarConCalculo(
            deduciblePendiente: 0m,
            copagoPorcentaje: 30m,
            topeRestante: 50_000_000m);

        reembolso.CambiarEstado(EstadoReembolso.APROBADO, "aprobador.test");

        // THEN el valor aprobado es $700.000
        reembolso.ValorAprobado.Should().Be(700_000m);
    }

    [Fact]
    public void Deberia_Retornar_Cero_Si_Todo_Es_Deducible()
    {
        // GIVEN un reembolso por $100.000
        // AND deduciblePendiente=$500.000 (la factura queda completamente dentro del deducible)
        var reembolso = CreateReembolsoEnValidacionCobertura(valorFactura: 100_000m);

        // WHEN se aprueba
        // valorDespuesDeducible = max(0, 100.000 - 500.000) = 0
        // valorAprobado = 0
        reembolso.AprobarConCalculo(
            deduciblePendiente: 500_000m,
            copagoPorcentaje: 20m,
            topeRestante: 50_000_000m);

        reembolso.CambiarEstado(EstadoReembolso.APROBADO, "aprobador.test");

        // THEN el valor aprobado es $0
        reembolso.ValorAprobado.Should().Be(0m);
        reembolso.Estado.Should().Be(EstadoReembolso.APROBADO);
    }

    [Fact]
    public void Poliza_CalcularReembolso_Debe_Retornar_Valores_Correctos()
    {
        // GIVEN una póliza con deducible parcialmente consumido
        var poliza = new Poliza
        {
            NumeroPoliza = "POL-TEST-001",
            Plan = Plan.PREMIUM,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            PeriodoCarenciaDias = 30,
            DeducibleAnual = 500_000m,
            DeducibleConsumido = 180_000m,  // pendiente = 320.000
            TopeAnual = 50_000_000m,
            ReembolsadoAnual = 0m,
            CopagoPorcentaje = 20
        };

        // WHEN se calcula el reembolso para una factura de $2.000.000
        var (deduciblePendiente, valorAprobado) = poliza.CalcularReembolso(2_000_000m);

        // THEN los valores son correctos
        deduciblePendiente.Should().Be(320_000m);
        valorAprobado.Should().Be(1_344_000m); // (2.000.000 - 320.000) * 0.80
    }

    [Fact]
    public void Poliza_AplicarAprobacion_Actualiza_Contadores_Correctamente()
    {
        // GIVEN una póliza con contadores iniciales
        var poliza = new Poliza
        {
            NumeroPoliza = "POL-TEST-002",
            Plan = Plan.PLUS,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            PeriodoCarenciaDias = 0,
            DeducibleAnual = 500_000m,
            DeducibleConsumido = 180_000m,
            TopeAnual = 50_000_000m,
            ReembolsadoAnual = 5_000_000m,
            CopagoPorcentaje = 20
        };

        // WHEN se aplica la aprobación
        var actualizada = poliza.AplicarAprobacion(valorFactura: 2_000_000m, valorAprobado: 1_344_000m);

        // THEN los contadores se actualizan:
        // DeducibleConsumido += min(valorFactura, deduciblePendiente) = min(2.000.000, 320.000) = 320.000
        // DeducibleConsumido = 180.000 + 320.000 = 500.000
        // ReembolsadoAnual = 5.000.000 + 1.344.000 = 6.344.000
        actualizada.DeducibleConsumido.Should().Be(500_000m);
        actualizada.ReembolsadoAnual.Should().Be(6_344_000m);

        // Y la instancia original no muta
        poliza.DeducibleConsumido.Should().Be(180_000m);
        poliza.ReembolsadoAnual.Should().Be(5_000_000m);
    }
}
