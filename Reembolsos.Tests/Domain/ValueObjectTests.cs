using FluentAssertions;
using Reembolsos.Domain.Enums;
using Reembolsos.Domain.Exceptions;
using Reembolsos.Domain.ValueObjects;
using Xunit;

namespace Reembolsos.Tests.Domain;

/// <summary>
/// Tests de inmutabilidad, igualdad estructural y validación de los value objects.
/// Todos los datos son sintéticos conforme a ADR-006.
/// </summary>
public class ValueObjectTests
{
    // ─── Factura ──────────────────────────────────────────────────────────────

    [Fact]
    public void Factura_Con_Mismos_Valores_Son_Iguales()
    {
        // GIVEN dos instancias de Factura con el mismo número
        var factura1 = new Factura("FAC-TEST-001");
        var factura2 = new Factura("FAC-TEST-001");

        // THEN son iguales por valor (igualdad estructural de record)
        factura1.Should().Be(factura2);
        factura1.Should().BeEquivalentTo(factura2);
    }

    [Fact]
    public void Factura_Con_Diferente_Numero_No_Son_Iguales()
    {
        // GIVEN dos facturas con números distintos
        var factura1 = new Factura("FAC-TEST-001");
        var factura2 = new Factura("FAC-TEST-002");

        // THEN son instancias distintas con valores distintos
        factura2.Should().NotBe(factura1);
        factura2.NumeroFactura.Should().Be("FAC-TEST-002");
        factura1.NumeroFactura.Should().Be("FAC-TEST-001");
    }

    [Fact]
    public void Factura_Con_Numero_Vacio_Lanza_DomainException()
    {
        // WHEN se crea una factura con número vacío
        Action act = () => _ = new Factura("");

        // THEN lanza DomainException
        act.Should().Throw<DomainException>();
    }

    // ─── Prestador ────────────────────────────────────────────────────────────

    [Fact]
    public void Prestador_Con_Nit_Valido_Se_Crea()
    {
        // WHEN se crea un prestador con NIT de 9 dígitos
        var prestador = Prestador.Create("900123456", "Clinica Test Sintetica");

        // THEN se crea sin errores
        prestador.Nit.Should().Be("900123456");
        prestador.Nombre.Should().Be("Clinica Test Sintetica");
    }

    [Fact]
    public void Prestador_Con_Nit_De_10_Digitos_Se_Crea()
    {
        // WHEN se crea con NIT de 10 dígitos
        var prestador = Prestador.Create("9001234560", "Laboratorio Sintetico");

        // THEN se crea sin errores
        prestador.Nit.Should().Be("9001234560");
    }

    [Fact]
    public void Prestador_Con_Nit_Invalido_5_Digitos_Lanza_DomainException()
    {
        // WHEN el NIT tiene solo 5 dígitos (RN-R05: debe tener 9-10)
        Action act = () => Prestador.Create("12345", "Prestador Test");

        // THEN lanza DomainException
        act.Should().Throw<DomainException>()
            .WithMessage("*NIT*inválido*");
    }

    [Fact]
    public void Prestador_Con_Nit_Con_Letras_Lanza_DomainException()
    {
        // WHEN el NIT contiene letras
        Action act = () => Prestador.Create("ABC123456", "Prestador Test");

        // THEN lanza DomainException
        act.Should().Throw<DomainException>()
            .WithMessage("*NIT*inválido*");
    }

    // ─── Diagnostico ──────────────────────────────────────────────────────────

    [Fact]
    public void Diagnostico_Con_PII_Salud_Se_Crea()
    {
        // WHEN se crea un diagnóstico con código CIE-10 sintético
        var diagnostico = new Diagnostico("Z00.0", "Examen general de salud");

        // THEN se crea sin errores
        diagnostico.CodigoCIE10.Should().Be("Z00.0");
        diagnostico.Descripcion.Should().Be("Examen general de salud");
    }

    [Fact]
    public void Diagnostico_Igualdad_Por_Valor()
    {
        // GIVEN dos diagnósticos con los mismos valores
        var d1 = new Diagnostico("Z00.0", "Examen general de salud");
        var d2 = new Diagnostico("Z00.0", "Examen general de salud");

        // THEN son iguales por valor
        d1.Should().Be(d2);
    }

    [Fact]
    public void Diagnostico_Con_Codigo_Vacio_Lanza_DomainException()
    {
        // WHEN el código CIE-10 está vacío
        Action act = () => _ = new Diagnostico("", "Descripción");

        // THEN lanza DomainException
        act.Should().Throw<DomainException>();
    }

    // ─── Poliza ───────────────────────────────────────────────────────────────

    [Fact]
    public void Poliza_Es_Inmutable_Cambiar_Estado_Retorna_Nueva_Instancia()
    {
        // GIVEN una póliza ACTIVA
        var original = new Poliza
        {
            NumeroPoliza = "POL-TEST-001",
            Plan = Plan.PREMIUM,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            PeriodoCarenciaDias = 30,
            DeducibleAnual = 500_000m,
            TopeAnual = 50_000_000m,
            CopagoPorcentaje = 20
        };

        // WHEN se cambia al estado SUSPENDIDA
        var nueva = original.CambiarEstado(EstadoPoliza.SUSPENDIDA, "Motivo test");

        // THEN el original NO muta y la nueva instancia tiene el nuevo estado
        original.Estado.Should().Be(EstadoPoliza.ACTIVA);
        nueva.Estado.Should().Be(EstadoPoliza.SUSPENDIDA);
        ReferenceEquals(original, nueva).Should().BeFalse();
    }

    [Fact]
    public void Poliza_With_Mismos_Campos_Son_Iguales()
    {
        // GIVEN dos pólizas con los mismos valores
        var p1 = new Poliza
        {
            NumeroPoliza = "POL-TEST-001",
            Plan = Plan.BASICO,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            PeriodoCarenciaDias = 0,
            DeducibleAnual = 1_000_000m,
            TopeAnual = 20_000_000m,
            CopagoPorcentaje = 30
        };
        var p2 = p1 with { };

        // THEN son iguales por valor (igualdad estructural de record)
        p1.Should().Be(p2);
    }

    [Fact]
    public void Poliza_CanTransitionTo_Retorna_Falso_Para_Transicion_Invalida()
    {
        // GIVEN una póliza ACTIVA
        var poliza = new Poliza
        {
            NumeroPoliza = "POL-TEST-001",
            Plan = Plan.PLUS,
            Estado = EstadoPoliza.ACTIVA,
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = new DateOnly(2026, 12, 31),
            PeriodoCarenciaDias = 0,
            DeducibleAnual = 750_000m,
            TopeAnual = 35_000_000m,
            CopagoPorcentaje = 25
        };

        // WHEN se verifica una transición inválida
        var resultado = poliza.CanTransitionTo(EstadoPoliza.PENDIENTE_ACTIVACION);

        // THEN retorna false
        resultado.Should().BeFalse();
    }
}
