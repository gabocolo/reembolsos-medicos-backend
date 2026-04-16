using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using Reembolsos.Application.DTOs.Requests;
using Reembolsos.Application.Interfaces;
using Reembolsos.Application.Validators;
using Reembolsos.Domain.Enums;
using Xunit;

namespace Reembolsos.Tests.Validators;

/// <summary>
/// Tests unitarios para <see cref="CambiarEstadoPolizaValidator"/>.
/// Datos sintéticos según ADR-006 (DLP).
/// </summary>
public class CambiarEstadoPolizaValidatorTests
{
    private readonly Mock<IAseguradoRepository> _repoMock;

    // Datos sintéticos (ADR-006)
    private const string DocumentoSintetico = "9999000001";

    public CambiarEstadoPolizaValidatorTests()
    {
        _repoMock = new Mock<IAseguradoRepository>();
    }

    private CambiarEstadoPolizaValidator BuildValidator(EstadoPoliza estadoActual) =>
        new(_repoMock.Object, DocumentoSintetico, estadoActual);

    [Fact]
    public async Task SuspendidaSinMotivo_ShouldFail_RN_A07()
    {
        // GIVEN póliza ACTIVA, intento de suspender sin motivo (RN-A07)
        _repoMock.Setup(r => r.HasReembolsosEnTramiteAsync(DocumentoSintetico, default))
            .ReturnsAsync(false);

        var request = new CambiarEstadoPolizaRequest(
            NuevoEstado: "SUSPENDIDA",
            Motivo: null);

        // WHEN se valida
        var result = await BuildValidator(EstadoPoliza.ACTIVA).TestValidateAsync(request);

        // THEN error en Motivo
        result.ShouldHaveValidationErrorFor(x => x.Motivo);
    }

    [Fact]
    public async Task CanceladaConReembolsosEnTramite_ShouldFail_RN_A08()
    {
        // GIVEN póliza ACTIVA con reembolsos en trámite, intento de cancelar (RN-A08)
        _repoMock.Setup(r => r.HasReembolsosEnTramiteAsync(DocumentoSintetico, default))
            .ReturnsAsync(true);

        var request = new CambiarEstadoPolizaRequest(
            NuevoEstado: "CANCELADA",
            Motivo: "Test motivo");

        // WHEN se valida
        var result = await BuildValidator(EstadoPoliza.ACTIVA).TestValidateAsync(request);

        // THEN error indicando que no se puede cancelar con reembolsos en trámite
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage.Contains("No se puede cancelar la póliza con reembolsos en trámite (RN-A08)."));
    }

    [Fact]
    public async Task ActivaValida_ShouldPass()
    {
        // GIVEN póliza SUSPENDIDA, reactivación a ACTIVA sin reembolsos en trámite
        // (reactivación no requiere motivo — RN-A07 aplica solo a SUSPENDIDA y CANCELADA)
        _repoMock.Setup(r => r.HasReembolsosEnTramiteAsync(DocumentoSintetico, default))
            .ReturnsAsync(false);

        var request = new CambiarEstadoPolizaRequest(
            NuevoEstado: "ACTIVA",
            Motivo: null);

        // WHEN se valida
        var result = await BuildValidator(EstadoPoliza.SUSPENDIDA).TestValidateAsync(request);

        // THEN no hay errores
        result.ShouldNotHaveAnyValidationErrors();
    }
}
