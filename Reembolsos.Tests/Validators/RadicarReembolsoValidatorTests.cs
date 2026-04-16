using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Application.Validators;
using Reembolsos.Domain.Entities;
using Reembolsos.Domain.Enums;
using Xunit;

namespace Reembolsos.Tests.Validators;

/// <summary>
/// Tests unitarios para <see cref="RadicarReembolsoValidator"/>.
/// Datos sintéticos según ADR-006 (DLP): documentos 9999000001, facturas FAC-TEST-*.
/// </summary>
public class RadicarReembolsoValidatorTests
{
    private readonly Mock<IAseguradoRepository> _aseguradoRepoMock;
    private readonly Mock<IReembolsoRepository> _reembolsoRepoMock;
    private readonly RadicarReembolsoValidator _validator;

    // Datos sintéticos (ADR-006 — nunca PII real)
    private const string DocumentoSintetico = "9999000001";
    private const string FacturaSintetica = "FAC-TEST-001";
    private const string NitValido = "123456789";

    public RadicarReembolsoValidatorTests()
    {
        _aseguradoRepoMock = new Mock<IAseguradoRepository>();
        _reembolsoRepoMock = new Mock<IReembolsoRepository>();
        _validator = new RadicarReembolsoValidator(_aseguradoRepoMock.Object, _reembolsoRepoMock.Object);
    }

    private RadicarReembolsoRequest BuildValidRequest(
        string? numeroFactura = null,
        string? documento = null,
        string? nit = null,
        DateOnly? fechaServicio = null,
        decimal valorFactura = 2_000_000m) =>
        new(
            NumeroFactura: numeroFactura ?? FacturaSintetica,
            DocumentoAsegurado: documento ?? DocumentoSintetico,
            NitPrestador: nit ?? NitValido,
            NombrePrestador: "Clínica Sintética Test",
            TipoServicio: "CONSULTA",
            DiagnosticoCodigo: "Z00.0",
            DiagnosticoDescripcion: "Examen general",
            FechaServicio: fechaServicio ?? DateOnly.FromDateTime(DateTime.Today.AddDays(-5)),
            ValorFactura: valorFactura
        );

    private Asegurado BuildAseguradoConPolizaActiva() =>
        new(
            TipoDocumento.CC,
            DocumentoSintetico,
            "Test Usuario Uno",
            new DateOnly(1985, 3, 15),
            Genero.FEMENINO,
            "test1@sintetico.test",
            "3001110001",
            new Poliza(
                numeroPoliza: "POL-TEST-001",
                plan: Plan.PREMIUM,
                estado: EstadoPoliza.ACTIVA,
                fechaInicio: new DateOnly(2026, 1, 1),
                fechaFin: new DateOnly(2026, 12, 31),
                fechaSuspension: null,
                periodoCarenciaDias: 30,
                deducibleAnual: 500_000m,
                deducibleConsumido: 180_000m,
                topeAnual: 50_000_000m,
                reembolsadoAnual: 0m,
                copagoPorcentaje: 20,
                preexistencias: null,
                motivoEstado: null));

    [Fact]
    public async Task ValidRequest_ShouldPass()
    {
        // GIVEN un asegurado con póliza ACTIVA
        // AND factura FAC-TEST-001 no registrada aún
        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(BuildAseguradoConPolizaActiva());
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(false);

        var request = BuildValidRequest();

        // WHEN se valida la solicitud
        var result = await _validator.TestValidateAsync(request);

        // THEN no hay errores de validación
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task FacturaDuplicada_ShouldFail_RN_R04()
    {
        // GIVEN la factura FAC-TEST-001 ya está radicada (RN-R04)
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(true);
        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(BuildAseguradoConPolizaActiva());

        var request = BuildValidRequest();

        // WHEN se intenta radicar con el mismo número
        var result = await _validator.TestValidateAsync(request);

        // THEN error en NumeroFactura
        result.ShouldHaveValidationErrorFor(x => x.NumeroFactura);
    }

    [Fact]
    public async Task PolizaNoActiva_ShouldFail_RN_R01()
    {
        // GIVEN un asegurado con póliza SUSPENDIDA (RN-R01)
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(false);

        var aseguradoSuspendido = new Asegurado(
            TipoDocumento.CC,
            DocumentoSintetico,
            "Test Usuario Uno",
            new DateOnly(1985, 3, 15),
            Genero.FEMENINO,
            "test1@sintetico.test",
            "3001110001",
            new Poliza(
                "POL-TEST-001", Plan.PREMIUM, EstadoPoliza.SUSPENDIDA,
                new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
                new DateOnly(2026, 3, 1), 30, 500_000m, 0m, 50_000_000m, 0m, 20, null, "Mora"));

        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(aseguradoSuspendido);

        var request = BuildValidRequest();

        // WHEN se intenta radicar con póliza suspendida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en DocumentoAsegurado
        result.ShouldHaveValidationErrorFor(x => x.DocumentoAsegurado);
    }

    [Fact]
    public async Task FechaMasde30Dias_ShouldFail_RN_R02()
    {
        // GIVEN una factura con fecha de servicio hace 35 días (RN-R02)
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(false);
        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(BuildAseguradoConPolizaActiva());

        var request = BuildValidRequest(fechaServicio: DateOnly.FromDateTime(DateTime.Today.AddDays(-35)));

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en FechaServicio por más de 30 días
        result.ShouldHaveValidationErrorFor(x => x.FechaServicio);
        result.Errors.Should().Contain(e =>
            e.PropertyName == nameof(RadicarReembolsoRequest.FechaServicio));
    }

    [Fact]
    public async Task NitInvalido_ShouldFail_RN_R05()
    {
        // GIVEN un NIT con solo 5 dígitos (inválido según RN-R05)
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(false);
        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(BuildAseguradoConPolizaActiva());

        var request = BuildValidRequest(nit: "12345");

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en NitPrestador
        result.ShouldHaveValidationErrorFor(x => x.NitPrestador);
    }

    [Fact]
    public async Task ValorCero_ShouldFail_RN_R07()
    {
        // GIVEN un valor de factura de $0 (inválido según RN-R07)
        _reembolsoRepoMock.Setup(r => r.ExistsNumeroFacturaAsync(FacturaSintetica, default))
            .ReturnsAsync(false);
        _aseguradoRepoMock.Setup(r => r.GetByDocumentoAsync(DocumentoSintetico, default))
            .ReturnsAsync(BuildAseguradoConPolizaActiva());

        var request = BuildValidRequest(valorFactura: 0m);

        // WHEN se valida
        var result = await _validator.TestValidateAsync(request);

        // THEN error en ValorFactura
        result.ShouldHaveValidationErrorFor(x => x.ValorFactura);
    }
}
