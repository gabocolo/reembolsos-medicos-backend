using FluentValidation.TestHelper;
using Moq;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Application.Validators;
using Xunit;

namespace Reembolsos.Tests.Validators;

/// <summary>
/// Tests unitarios para <see cref="CrearAseguradoValidator"/>.
/// Datos sintéticos según ADR-006 (DLP).
/// </summary>
public class CrearAseguradoValidatorTests
{
    private readonly Mock<IAseguradoRepository> _repoMock;
    private readonly CrearAseguradoValidator _validator;

    // Datos sintéticos (ADR-006)
    private const string DocumentoSintetico = "9999000001";
    private const string PolizaSintetica = "POL-TEST-001";
    private const string EmailSintetico = "test1@sintetico.test";

    public CrearAseguradoValidatorTests()
    {
        _repoMock = new Mock<IAseguradoRepository>();
        _validator = new CrearAseguradoValidator(_repoMock.Object);
    }

    private CrearAseguradoRequest BuildValidRequest(
        string? documento = null,
        string? poliza = null,
        string? email = null,
        int copago = 20) =>
        new(
            TipoDocumento: "CC",
            Documento: documento ?? DocumentoSintetico,
            Nombre: "Test Usuario Uno",
            FechaNacimiento: new DateOnly(1985, 3, 15),
            Genero: "FEMENINO",
            Email: email ?? EmailSintetico,
            Telefono: "3001110001",
            NumeroPoliza: poliza ?? PolizaSintetica,
            Plan: "PREMIUM",
            PeriodoCarenciaDias: 30,
            DeducibleAnual: 500_000m,
            TopeAnual: 50_000_000m,
            CopagoPorcentaje: copago,
            Preexistencias: null
        );

    [Fact]
    public async Task ValidRequest_ShouldPass()
    {
        // GIVEN datos válidos y sin duplicados
        _repoMock.Setup(r => r.ExistsDocumentoAsync(DocumentoSintetico, default)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsNumeroPolizaAsync(PolizaSintetica, default)).ReturnsAsync(false);

        var request = BuildValidRequest();

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN no hay errores
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task DocumentoDuplicado_ShouldFail_RN_A01()
    {
        // GIVEN el documento 9999000001 ya existe (RN-A01 unicidad)
        _repoMock.Setup(r => r.ExistsDocumentoAsync(DocumentoSintetico, default)).ReturnsAsync(true);
        _repoMock.Setup(r => r.ExistsNumeroPolizaAsync(PolizaSintetica, default)).ReturnsAsync(false);

        var request = BuildValidRequest();

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en Documento
        result.ShouldHaveValidationErrorFor(x => x.Documento);
    }

    [Fact]
    public async Task PolizaDuplicada_ShouldFail_RN_A02()
    {
        // GIVEN la póliza POL-TEST-001 ya existe (RN-A02)
        _repoMock.Setup(r => r.ExistsDocumentoAsync(DocumentoSintetico, default)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsNumeroPolizaAsync(PolizaSintetica, default)).ReturnsAsync(true);

        var request = BuildValidRequest();

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en NumeroPoliza
        result.ShouldHaveValidationErrorFor(x => x.NumeroPoliza);
    }

    [Fact]
    public async Task CopagoPorcentaje31_ShouldFail_RN_A03()
    {
        // GIVEN copago de 31% (supera el máximo de 30% según RN-A03)
        _repoMock.Setup(r => r.ExistsDocumentoAsync(DocumentoSintetico, default)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsNumeroPolizaAsync(PolizaSintetica, default)).ReturnsAsync(false);

        var request = BuildValidRequest(copago: 31);

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en CopagoPorcentaje
        result.ShouldHaveValidationErrorFor(x => x.CopagoPorcentaje);
    }

    [Fact]
    public async Task EmailInvalido_ShouldFail()
    {
        // GIVEN un email sin formato válido
        _repoMock.Setup(r => r.ExistsDocumentoAsync(DocumentoSintetico, default)).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsNumeroPolizaAsync(PolizaSintetica, default)).ReturnsAsync(false);

        var request = BuildValidRequest(email: "notanemail");

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en Email
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }
}
