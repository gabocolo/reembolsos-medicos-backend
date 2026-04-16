using FluentValidation.TestHelper;
using Moq;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Application.Validators;
using Xunit;

namespace Reembolsos.Tests.Validators;

/// <summary>
/// Tests unitarios para <see cref="ActualizarAseguradoValidator"/>.
/// Datos sintéticos según ADR-006 (DLP).
/// Asegurado sintético: documento 9999000001, deducibleConsumido $300.000, reembolsadoAnual $1.000.000.
/// </summary>
public class ActualizarAseguradoValidatorTests
{
    private readonly Mock<IAseguradoRepository> _repoMock;

    // Datos sintéticos (ADR-006)
    private const string DocumentoSintetico = "9999000001";
    private const decimal DeducibleConsumidoActual = 300_000m;
    private const decimal ReembolsadoAnualActual = 1_000_000m;

    public ActualizarAseguradoValidatorTests()
    {
        _repoMock = new Mock<IAseguradoRepository>();
        // Configura los valores actuales del asegurado sintético
        _repoMock.Setup(r => r.GetDeducibleConsumidoAsync(DocumentoSintetico, default))
            .ReturnsAsync(DeducibleConsumidoActual);
        _repoMock.Setup(r => r.GetReembolsadoAnualAsync(DocumentoSintetico, default))
            .ReturnsAsync(ReembolsadoAnualActual);
    }

    private ActualizarAseguradoValidator BuildValidator() =>
        new(_repoMock.Object, DocumentoSintetico);

    private ActualizarAseguradoRequest BuildValidRequest(
        decimal deducibleAnual = 500_000m,
        decimal topeAnual = 5_000_000m,
        int copago = 20) =>
        new(
            Nombre: "Test Usuario Uno",
            FechaNacimiento: new DateOnly(1985, 3, 15),
            Genero: "FEMENINO",
            Email: "test1@sintetico.test",
            Telefono: "3001110001",
            Plan: "PREMIUM",
            PeriodoCarenciaDias: 30,
            DeducibleAnual: deducibleAnual,
            TopeAnual: topeAnual,
            CopagoPorcentaje: copago,
            Preexistencias: null
        );

    [Fact]
    public async Task ValidRequest_ShouldPass()
    {
        // GIVEN deducible $500.000 >= consumido $300.000 AND tope $5.000.000 >= reembolsado $1.000.000
        var validator = BuildValidator();
        var request = BuildValidRequest(deducibleAnual: 500_000m, topeAnual: 5_000_000m, copago: 20);

        // WHEN se valida
        var result = await validator.TestValidateAsync(request);

        // THEN no hay errores
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task DeducibleMenorAlConsumido_ShouldFail_RN_A04()
    {
        // GIVEN deducible $100.000 < deducible consumido $300.000 (RN-A04)
        var validator = BuildValidator();
        var request = BuildValidRequest(deducibleAnual: 100_000m, topeAnual: 5_000_000m);

        // WHEN se valida
        var result = await validator.TestValidateAsync(request);

        // THEN error en DeducibleAnual
        result.ShouldHaveValidationErrorFor(x => x.DeducibleAnual);
    }

    [Fact]
    public async Task TopeMenorAlReembolsado_ShouldFail_RN_A05()
    {
        // GIVEN tope $500.000 < reembolsado anual $1.000.000 (RN-A05)
        var validator = BuildValidator();
        var request = BuildValidRequest(deducibleAnual: 500_000m, topeAnual: 500_000m);

        // WHEN se valida
        var result = await validator.TestValidateAsync(request);

        // THEN error en TopeAnual
        result.ShouldHaveValidationErrorFor(x => x.TopeAnual);
    }
}
